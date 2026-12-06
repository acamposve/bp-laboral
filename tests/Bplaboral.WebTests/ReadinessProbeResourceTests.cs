using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bplaboral.WebTests;

/// <summary>
/// Resource behaviour of the PostgreSQL readiness probe (T0-05b, audit finding A-1).
/// </summary>
/// <remarks>
/// <para>
/// The probe owns one short-lived connection per call: it creates it with pooling disabled, awaits the
/// open to completion and disposes it. What it does <b>not</b> own is how many TCP connections the
/// provider opens for that single open. Measured on this toolchain: three per call against a server
/// that refuses TLS and answers FATAL, one or two against a server that stalls, one per call when the
/// check is invoked directly. An exact "one accepted connection per probe" assertion would therefore
/// encode Npgsql's internal retry behaviour rather than a property of the probe, and would break on a
/// provider upgrade. The assertions here target what the probe is responsible for:
/// </para>
/// <list type="bullet">
/// <item><description>a bounded answer per probe, decided by the probe's own socket timeout;</description></item>
/// <item><description>every connection the provider opened is closed by the client — nothing abandoned;</description></item>
/// <item><description>no growth between two consecutive batches of probes — nothing accumulates;</description></item>
/// <item><description>no faulted task survives to be reported as an unobserved exception.</description></item>
/// </list>
/// <para>
/// Two server behaviours are used. <b>FATAL</b>: refuses SSL on the same socket and answers the
/// startup message with an error, so the failure is immediate and deterministic. <b>Stall</b>: accepts
/// and never answers, so the open can only end through the probe's socket timeout.
/// </para>
/// <para>
/// Assigned to <see cref="EnvironmentMutationCollection"/> for the same reason as the other readiness
/// tests: the connection string and probe budget are read while the host is built.
/// </para>
/// </remarks>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class ReadinessProbeResourceTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";
    private const string ProbeTimeoutVariable = "Health__PostgresProbeTimeoutSeconds";
    private const int ProbeBudgetSeconds = 1;
    private const int BatchSize = 6;

    /// <summary>
    /// Per-probe ceiling. With a 1 s budget the socket timeout must decide well inside this window;
    /// the registration timeout is 3 s, so a slower answer here means the probe abandoned its work.
    /// </summary>
    private static readonly TimeSpan PerProbeCeiling = TimeSpan.FromSeconds(2.5);

    [Fact]
    public async Task Probes_do_not_accumulate_connections_and_release_all_of_them()
    {
        using UnobservedTaskExceptionProbe unobserved = new();

        using var server = new StalledPostgresServer(answerWithFatalError: true);
        using var settings = new ReadinessSettings(ConnectionStringFor(server.Port), ProbeBudgetSeconds);
        using WebApplicationFactory<Program> factory = new ReadinessFactory();
        using HttpClient client = factory.CreateClient();

        await RunBatchAsync(client, server, firstProbeNumber: 1);
        int afterFirstBatch = server.Accepted;

        await RunBatchAsync(client, server, firstProbeNumber: BatchSize + 1);
        int afterSecondBatch = server.Accepted;

        // Linear, not quadratic: a second, identical batch must cost the same as the first. A probe
        // that accumulated a connection per call would grow faster than this, and a probe that
        // abandoned one would fail the release assertion below.
        Assert.Equal(afterFirstBatch, afterSecondBatch - afterFirstBatch);

        await server.WaitForClosedAsync(TimeSpan.FromSeconds(10));
        Assert.True(
            server.ClosedByClient >= afterSecondBatch,
            $"client closed {server.ClosedByClient} of {afterSecondBatch} connections");

        Assert.Equal(0, unobserved.Count);
        await AssertHostStillUsableAsync(client);
    }

    [Fact]
    public async Task Probes_are_bounded_and_release_every_connection_when_the_server_stalls()
    {
        using UnobservedTaskExceptionProbe unobserved = new();

        using var server = new StalledPostgresServer(answerWithFatalError: false);
        using var settings = new ReadinessSettings(ConnectionStringFor(server.Port), ProbeBudgetSeconds);
        using WebApplicationFactory<Program> factory = new ReadinessFactory();
        using HttpClient client = factory.CreateClient();

        await RunBatchAsync(client, server, firstProbeNumber: 1);

        await server.WaitForClosedAsync(TimeSpan.FromSeconds(15));
        Assert.True(
            server.ClosedByClient >= server.Accepted,
            $"client closed {server.ClosedByClient} of {server.Accepted} connections");

        Assert.Equal(0, unobserved.Count);
        await AssertHostStillUsableAsync(client);
    }

    [Fact]
    public async Task Probe_budget_bounds_an_infinite_connection_timeout()
    {
        using var server = new StalledPostgresServer(answerWithFatalError: false);

        // Npgsql reads Timeout=0 as "no timeout". The probe budget must still decide, or a
        // misconfigured environment would leave a readiness request open forever.
        using var settings = new ReadinessSettings(
            $"{ConnectionStringFor(server.Port)};Timeout=0",
            ProbeBudgetSeconds);
        using WebApplicationFactory<Program> factory = new ReadinessFactory();
        using HttpClient client = factory.CreateClient();

        // The test cancels itself rather than hanging the suite if the bound regresses.
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        HttpResponseMessage response = await client.GetAsync("/health", guard.Token);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertWithinCeiling(stopwatch.Elapsed, probe: 1);
    }

    private static async Task RunBatchAsync(HttpClient client, StalledPostgresServer server, int firstProbeNumber)
    {
        for (int offset = 0; offset < BatchSize; offset++)
        {
            int probe = firstProbeNumber + offset;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            HttpResponseMessage response = await client.GetAsync("/health");
            stopwatch.Stop();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            AssertWithinCeiling(stopwatch.Elapsed, probe);
        }

        // Barrier for the harness: the listener's accept loop may not have registered the last
        // connection at the instant the last response returns. It waits; it does not assert.
        await server.WaitForProgressAsync(TimeSpan.FromSeconds(5));
    }

    private static string ConnectionStringFor(int port)
    {
        return $"Host=127.0.0.1;Port={port};Database=bplaboral_probe;Username=probe;Timeout=30";
    }

    private static void AssertWithinCeiling(TimeSpan elapsed, int probe)
    {
        Assert.True(
            elapsed < PerProbeCeiling,
            $"Probe {probe} took {elapsed.TotalSeconds:F2} s, which exceeds the " +
            $"{PerProbeCeiling.TotalSeconds:F1} s ceiling for a {ProbeBudgetSeconds} s budget.");
    }

    private static async Task AssertHostStillUsableAsync(HttpClient client)
    {
        using HttpResponseMessage alive = await client.GetAsync("/alive");
        Assert.Equal(HttpStatusCode.OK, alive.StatusCode);

        using HttpResponseMessage after = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, after.StatusCode);
    }

    /// <summary>Counts unobserved task exceptions for the lifetime of a test.</summary>
    private sealed class UnobservedTaskExceptionProbe : IDisposable
    {
        private readonly EventHandler<UnobservedTaskExceptionEventArgs> handler;
        private int count;

        internal UnobservedTaskExceptionProbe()
        {
            this.handler = (_, args) =>
            {
                Interlocked.Increment(ref this.count);
                args.SetObserved();
            };

            TaskScheduler.UnobservedTaskException += this.handler;
        }

        internal int Count
        {
            get
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                return Volatile.Read(ref this.count);
            }
        }

        public void Dispose() => TaskScheduler.UnobservedTaskException -= this.handler;
    }

    private sealed class ReadinessFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
        }
    }

    /// <summary>
    /// Applies the connection string and probe budget for the duration of a test, restoring the
    /// previous environment afterwards so an ambient value cannot decide the outcome.
    /// </summary>
    private sealed class ReadinessSettings : IDisposable
    {
        private readonly string? previousConnectionString;
        private readonly string? previousProbeTimeout;

        internal ReadinessSettings(string connectionString, int probeSeconds)
        {
            this.previousConnectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);
            this.previousProbeTimeout = Environment.GetEnvironmentVariable(ProbeTimeoutVariable);

            Environment.SetEnvironmentVariable(ConnectionStringVariable, connectionString);
            Environment.SetEnvironmentVariable(
                ProbeTimeoutVariable,
                probeSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public void Dispose()
        {
            Environment.SetEnvironmentVariable(ConnectionStringVariable, this.previousConnectionString);
            Environment.SetEnvironmentVariable(ProbeTimeoutVariable, this.previousProbeTimeout);
        }
    }

    /// <summary>
    /// A listener that behaves like a PostgreSQL server without TLS that cannot serve the probe, and
    /// that counts the connections it accepted and the ones the client closed.
    /// </summary>
    private sealed class StalledPostgresServer : IDisposable
    {
        private readonly TcpListener listener;
        private readonly CancellationTokenSource stopping = new();
        private readonly List<Task> readers = [];
        private readonly Lock gate = new();
        private readonly Task acceptLoop;
        private readonly bool answerWithFatalError;
        private int accepted;
        private int closedByClient;

        internal StalledPostgresServer(bool answerWithFatalError)
        {
            this.answerWithFatalError = answerWithFatalError;
            this.listener = new TcpListener(IPAddress.Loopback, 0);
            this.listener.Start();
            this.Port = ((IPEndPoint)this.listener.LocalEndpoint).Port;
            this.acceptLoop = this.AcceptLoopAsync();
        }

        internal int Port { get; }

        internal int Accepted
        {
            get { lock (this.gate) { return this.accepted; } }
        }

        internal int ClosedByClient
        {
            get { lock (this.gate) { return this.closedByClient; } }
        }

        internal async Task WaitForClosedAsync(TimeSpan timeout)
        {
            await this.WaitAsync(() => this.ClosedByClient >= this.Accepted, timeout);
        }

        /// <summary>Waits, without asserting, until the accept loop has caught up with the last request.</summary>
        internal async Task WaitForProgressAsync(TimeSpan timeout)
        {
            int observed = -1;
            DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;

            while (DateTimeOffset.UtcNow < deadline)
            {
                int current = this.Accepted;
                if (current == observed)
                {
                    return;
                }

                observed = current;
                await Task.Delay(100);
            }
        }

        public void Dispose()
        {
            this.stopping.Cancel();
            this.listener.Stop();

            TryWait(this.acceptLoop);

            Task[] pending;
            lock (this.gate)
            {
                pending = [.. this.readers];
            }

            foreach (Task reader in pending)
            {
                TryWait(reader);
            }

            this.stopping.Dispose();
        }

        private static void TryWait(Task task)
        {
            try
            {
                task.Wait(TimeSpan.FromSeconds(5));
            }
            catch (AggregateException)
            {
                // Teardown must not mask the assertion result.
            }
        }

        private static byte[] BuildFatalErrorResponse(string message)
        {
            var fields = new List<byte>();

            fields.Add((byte)'S');
            fields.AddRange(Encoding.ASCII.GetBytes("FATAL"));
            fields.Add(0);

            fields.Add((byte)'M');
            fields.AddRange(Encoding.ASCII.GetBytes(message));
            fields.Add(0);

            fields.Add(0);

            var payload = new byte[1 + 4 + fields.Count];
            payload[0] = (byte)'E';
            BinaryPrimitives.WriteInt32BigEndian(payload.AsSpan(1), 4 + fields.Count);
            fields.CopyTo(payload, 5);

            return payload;
        }

        private async Task WaitAsync(Func<bool> condition, TimeSpan timeout)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
            while (DateTimeOffset.UtcNow < deadline)
            {
                if (condition())
                {
                    return;
                }

                await Task.Delay(50);
            }
        }

        private async Task AcceptLoopAsync()
        {
            while (!this.stopping.IsCancellationRequested)
            {
                TcpClient client;

                try
                {
                    client = await this.listener.AcceptTcpClientAsync(this.stopping.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (SocketException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                lock (this.gate)
                {
                    this.accepted++;
                }

                Task reader = this.ReadAsync(client);
                lock (this.gate)
                {
                    this.readers.Add(reader);
                }
            }
        }

        private async Task ReadAsync(TcpClient client)
        {
            try
            {
                using (client)
                {
                    NetworkStream stream = client.GetStream();

                    // Read the 8-byte prologue to completion: the first packet can arrive split
                    // across TCP segments, and missing an SSLRequest would let the TLS negotiation
                    // time out instead of being refused.
                    byte[] prologue = new byte[8];
                    int buffered = 0;
                    while (buffered < prologue.Length)
                    {
                        int read = await stream.ReadAsync(prologue.AsMemory(buffered), this.stopping.Token);
                        if (read == 0)
                        {
                            this.RecordClientClosed();
                            return;
                        }

                        buffered += read;
                    }

                    bool isSslRequest = prologue[4] == 0x04
                        && prologue[5] == 0xD2
                        && prologue[6] == 0x16
                        && prologue[7] == 0x2F;

                    if (isSslRequest)
                    {
                        // Refuse SSL on the same socket, exactly as a server without TLS does.
                        await stream.WriteAsync(new byte[] { (byte)'N' }, this.stopping.Token);
                    }

                    if (this.answerWithFatalError)
                    {
                        // Consume the whole startup message before answering it. Answering a
                        // half-received message desynchronises the protocol and the provider reacts
                        // to that, not to what the probe did.
                        if (!await this.ConsumeStartupAsync(stream, isSslRequest ? [] : prologue))
                        {
                            this.RecordClientClosed();
                            return;
                        }

                        await stream.WriteAsync(
                            BuildFatalErrorResponse("readiness probe test server refuses the connection"),
                            this.stopping.Token);
                    }

                    // Drain until the client closes. Without a FATAL answer the handshake simply
                    // never completes, which is the stalled-server scenario.
                    byte[] drain = new byte[256];
                    while (!this.stopping.IsCancellationRequested)
                    {
                        int read = await stream.ReadAsync(drain, this.stopping.Token);
                        if (read == 0)
                        {
                            this.RecordClientClosed();
                            return;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Connection reset or server teardown; the client-closed counter stays authoritative.
            }
        }

        /// <summary>
        /// Reads a PostgreSQL startup message: int32 length (which counts itself) followed by the
        /// body. <paramref name="prologue"/> holds bytes already read that belong to the message —
        /// 8 when the prologue was the message itself, empty after an SSL refusal.
        /// </summary>
        private async Task<bool> ConsumeStartupAsync(NetworkStream stream, byte[] prologue)
        {
            int consumedBeforeLength = Math.Min(prologue.Length, 4);

            byte[] lengthBytes = new byte[4];
            Array.Copy(prologue, lengthBytes, consumedBeforeLength);

            int lengthRead = consumedBeforeLength;
            while (lengthRead < lengthBytes.Length)
            {
                int read = await stream.ReadAsync(lengthBytes.AsMemory(lengthRead), this.stopping.Token);
                if (read == 0)
                {
                    return false;
                }

                lengthRead += read;
            }

            int messageLength = BinaryPrimitives.ReadInt32BigEndian(lengthBytes);

            // Bytes of the message already consumed: the prologue plus any length bytes just read.
            int consumed = Math.Max(prologue.Length, 4);
            int remaining = messageLength - consumed;
            if (remaining <= 0)
            {
                return true;
            }

            byte[] body = new byte[remaining];
            int bodyRead = 0;
            while (bodyRead < body.Length)
            {
                int read = await stream.ReadAsync(body.AsMemory(bodyRead), this.stopping.Token);
                if (read == 0)
                {
                    return false;
                }

                bodyRead += read;
            }

            return true;
        }

        private void RecordClientClosed()
        {
            lock (this.gate)
            {
                this.closedByClient++;
            }
        }
    }
}