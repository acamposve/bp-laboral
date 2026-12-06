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
/// The probe owns one logical open per call: it creates one short-lived connection with pooling
/// disabled, awaits the open to completion and disposes it. What it does <b>not</b> own is how many TCP
/// connections the provider issues for that single open: a failed open can produce more than one,
/// depending on the failure mode, which both server behaviours below make observable. An exact
/// "one accepted connection per probe" assertion would therefore encode the provider's internal retry
/// behaviour rather than a property of the probe, and would break on a provider upgrade. The
/// assertions here target what the probe is responsible for:
/// </para>
/// <list type="bullet">
/// <item><description>the probe reaches the configured destination — at least one connection is
/// accepted, so a probe that never connects cannot pass;</description></item>
/// <item><description>a bounded answer per probe, decided by the probe's own socket timeout;</description></item>
/// <item><description>every accepted connection reaches a terminal state before the snapshot: an orderly
/// close by the peer, or an abort (a reset). A connection that is still open at that point makes the
/// wait throw;</description></item>
/// <item><description>no faulted task survives to be reported as an unobserved exception.</description></item>
/// </list>
/// <para>
/// Two server behaviours are used. <b>FATAL</b>: refuses SSL on the same socket and answers the
/// startup message with an error, so the failure is immediate and deterministic. <b>Stall</b>: accepts
/// and never answers, so the open can only end through the probe's socket timeout.
/// </para>
/// <para>
/// The server records <b>how</b> each accepted connection ended, because the counter alone would be
/// misleading: a read of zero is counted as an orderly close, a read that fails with an I/O error is
/// counted as an abort, and a connection with neither is still open. A reader failing with anything else,
/// or the accept loop failing while the server is running, is a defect in this server, not a
/// disconnection: it is recorded and the wait throws, so it can never be counted as a normal close. Both
/// counters describe what the reader observed, not the peer's intent: a
/// reset can reach the application as an end of stream or as a read error depending on platform and timing
/// (measured: a Python client closing with <c>SO_LINGER 0</c> produced a reset error on Windows and Linux,
/// while the .NET reader in this test observed that scenario as an orderly EOF). Asserting
/// <c>accepted == orderly + aborts</c> is therefore a statement about terminal states, not a claim that the
/// peer closed every socket gracefully or that a reset was classified as such.
/// </para>
/// <para>
/// The counters are read as one atomic snapshot, and only after a bounded wait that also requires
/// <b>nothing waiting to be accepted</b> and <b>no accept in flight</b>. Those two checks close the
/// windows in which a connection has left the listener's queue but is not counted yet: the pending check
/// covers a connection still queued (<see cref="TcpListener.Pending"/>), and the in-flight flag covers the
/// instant between the accept call returning and the counter being incremented. Neither depends on the
/// order in which connections are dequeued. What the wait does not cover is a connection that reaches the
/// listener after the observation — the tests stop issuing requests before waiting, so they cannot create
/// one — and an undrained queue or an open connection is a failure: the wait is bounded and throws instead
/// of returning a partial view.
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
    private const int ProbeCount = 6;

    /// <summary>
    /// Per-probe ceiling. With a 1 s budget the socket timeout must decide well inside this window;
    /// the registration timeout is 3 s, so a slower answer here means the probe abandoned its work.
    /// </summary>
    private static readonly TimeSpan PerProbeCeiling = TimeSpan.FromSeconds(2.5);

    [Fact]
    public async Task Probes_reach_the_dependency_and_release_every_connection()
    {
        using UnobservedTaskExceptionProbe unobserved = new();

        using var server = new StalledPostgresServer(answerWithFatalError: true);
        using var settings = new ReadinessSettings(ConnectionStringFor(server.Port), ProbeBudgetSeconds);
        using WebApplicationFactory<Program> factory = new ReadinessFactory();
        using HttpClient client = factory.CreateClient();

        await RunProbesAsync(client);
        var batch = await server.WaitForQuiescenceAsync(TimeSpan.FromSeconds(10));

        // Without this, a probe that never reached the configured destination would pass while
        // opening no connection at all.
        Assert.True(
            batch.Accepted > 0,
            "the probe never opened a connection to the configured destination");

        // Nothing abandoned: every accepted connection reached a terminal state — an orderly close by
        // the peer or an abort — before the snapshot was taken.
        Assert.Equal(batch.Accepted, batch.OrderlyCloses + batch.Aborts);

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

        await RunProbesAsync(client);

        // Same properties as the deterministic scenario, but the open ends through the socket timeout.
        // The wait distinguishes the ways a connection can end: an orderly close by the peer, an abort
        // (a reset), or nothing yet. A difference between the accepted count and the sum of the two
        // terminal counts is an open connection at the moment of the snapshot, and the wait throws
        // instead of returning that partial view.
        var batch = await server.WaitForQuiescenceAsync(TimeSpan.FromSeconds(15));
        Assert.True(
            batch.Accepted > 0,
            "the probe never opened a connection to the configured destination");
        Assert.Equal(batch.Accepted, batch.OrderlyCloses + batch.Aborts);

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

        // The budget is what this scenario tests, and the same terminal-state property as the stalled
        // scenario: every accepted connection either closed orderly or aborted before the snapshot.
        var batch = await server.WaitForQuiescenceAsync(TimeSpan.FromSeconds(10));
        Assert.True(
            batch.Accepted > 0,
            "the probe never opened a connection to the configured destination");
        Assert.Equal(batch.Accepted, batch.OrderlyCloses + batch.Aborts);
    }

    [Fact]
    public async Task Quiescence_wait_does_not_return_while_a_connection_is_still_queued()
    {
        using var server = new StalledPostgresServer(answerWithFatalError: false);

        // A first connection, accepted and closed, leaves the counters in a quiescent-looking state.
        await ConnectAndCloseAsync(server.Port);
        var accepted = await server.WaitForQuiescenceAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(1, accepted.Accepted);

        // With acceptance parked, a second connection stays in the listener's queue and the counters
        // remain 1/1 and stable: exactly the state a counters-only wait would accept.
        server.PauseAcceptance();
        await ConnectAndCloseAsync(server.Port);

        await Assert.ThrowsAsync<TimeoutException>(
            () => server.WaitForQuiescenceAsync(TimeSpan.FromSeconds(1)));

        // Once acceptance resumes, the queued connection is accepted and the wait returns the complete
        // snapshot instead of the partial one.
        server.ResumeAcceptance();
        var complete = await server.WaitForQuiescenceAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, complete.Accepted);
        Assert.Equal(complete.Accepted, complete.OrderlyCloses + complete.Aborts);
    }

    private static async Task ConnectAndCloseAsync(int port)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, port);
        await client.GetStream().WriteAsync(new byte[] { (byte)'x' });
    }

    private static async Task RunProbesAsync(HttpClient client)
    {
        for (int probe = 1; probe <= ProbeCount; probe++)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            HttpResponseMessage response = await client.GetAsync("/health");
            stopwatch.Stop();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            AssertWithinCeiling(stopwatch.Elapsed, probe);
        }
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
    /// that records how every accepted connection ended: an orderly close by the peer, an abort
    /// (reset or read failure), or nothing yet.
    /// </summary>
    private sealed class StalledPostgresServer : IDisposable
    {
        private readonly TcpListener listener;
        private readonly CancellationTokenSource stopping = new();
        private readonly List<Task> readers = [];
        private readonly Lock gate = new();
        private readonly ManualResetEventSlim accepting = new(initialState: true);
        private readonly Task acceptLoop;
        private readonly bool answerWithFatalError;
        private volatile TaskCompletionSource? parked;
        private int accepted;
        private int orderlyCloses;
        private int aborts;
        private bool acceptInFlight;
        private Exception? unexpectedFailure;

        internal StalledPostgresServer(bool answerWithFatalError)
        {
            this.answerWithFatalError = answerWithFatalError;
            this.listener = new TcpListener(IPAddress.Loopback, 0);
            this.listener.Start();
            this.Port = ((IPEndPoint)this.listener.LocalEndpoint).Port;
            this.acceptLoop = this.AcceptLoopAsync();
        }

        internal int Port { get; }

        /// <summary>Connections the listener has accepted, whatever happened to them afterwards.</summary>
        internal int Accepted
        {
            get { lock (this.gate) { return this.accepted; } }
        }

        /// <summary>
        /// Accepted connections that ended with an orderly close by the peer (the reader observed EOF).
        /// A connection reset is <b>not</b> counted here; it is counted as an abort.
        /// </summary>
        internal int OrderlyCloses
        {
            get { lock (this.gate) { return this.orderlyCloses; } }
        }

        /// <summary>
        /// Accepted connections whose reader failed with an I/O error while the server was running. They
        /// are closed, but not through an orderly close, so they are counted separately.
        /// </summary>
        /// <remarks>
        /// These counters describe what the reader observed, not the peer's intent: a reset can reach the
        /// application as either a read error or an end of stream depending on platform and timing
        /// (measured: a Python client closing with <c>SO_LINGER 0</c> produced a reset error on Windows
        /// and Linux, while the .NET reader in this test observed the same scenario as an orderly EOF).
        /// That is why no assertion here distinguishes reset from orderly close; both are terminal states.
        /// A reader failure that is not an I/O error is a defect in this server, not a disconnection, and
        /// is never counted here.
        /// </remarks>
        internal int Aborts
        {
            get { lock (this.gate) { return this.aborts; } }
        }

        /// <summary>
        /// Counters and the accept-in-flight flag, read under one lock. The flag is true while the accept
        /// loop is inside an accept call, which closes the window in which a connection has left the
        /// listener's queue but has not been counted yet.
        /// </summary>
        internal (int Accepted, int OrderlyCloses, int Aborts, bool AcceptInFlight) Snapshot()
        {
            lock (this.gate)
            {
                return (this.accepted, this.orderlyCloses, this.aborts, this.acceptInFlight);
            }
        }

        /// <summary>
        /// Waits until the listener has caught up and returns the snapshot it validated: at least one
        /// connection accepted, every accepted connection in a terminal state (orderly close or abort),
        /// nothing waiting to be accepted, no accept in flight, and the counters unchanged across the
        /// observation. Throws instead of returning a partial view when the condition never holds.
        /// </summary>
        /// <remarks>
        /// Three things can hide a connection from the counters, and the wait checks all of them.
        /// (1) A connection can sit in the listener's accept queue while the counters look stable and
        /// terminal; <see cref="TcpListener.Pending"/> reports that, so a queued connection prevents the
        /// return. (2) A connection can have left the queue but not yet been counted, because the accept
        /// call returned and the loop has not incremented the counter; the accept-in-flight flag is part
        /// of both snapshots, so that window prevents the return too. (3) A connection can be accepted and
        /// still open; requiring every accepted connection to be in a terminal state covers it.
        /// </remarks>
        /// <remarks>
        /// This is not a claim about the order in which connections are dequeued — neither the runtime nor
        /// POSIX guarantees that, and no assertion depends on it. What it does not cover: a connection that
        /// reaches the listener after the observation; the tests stop issuing requests before waiting, so
        /// they cannot create one. An undrained queue or an open connection is a failure, not a pass: the
        /// wait is bounded and throws with the counters it saw.
        /// </remarks>
        internal async Task<(int Accepted, int OrderlyCloses, int Aborts, bool AcceptInFlight)> WaitForQuiescenceAsync(
            TimeSpan timeout)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;

            while (DateTimeOffset.UtcNow < deadline)
            {
                Exception? unexpectedFailure;
                lock (this.gate)
                {
                    unexpectedFailure = this.unexpectedFailure;
                }

                if (unexpectedFailure is not null)
                {
                    // A failure that is not a peer disconnection is a defect in this server; surface it
                    // instead of waiting for a quiescence that may never arrive.
                    throw unexpectedFailure;
                }

                (int Accepted, int OrderlyCloses, int Aborts, bool AcceptInFlight) before = this.Snapshot();
                bool nothingPending = !this.HasPendingAcceptance();
                (int Accepted, int OrderlyCloses, int Aborts, bool AcceptInFlight) after = this.Snapshot();

                if (nothingPending
                    && before == after
                    && !after.AcceptInFlight
                    && after.Accepted > 0
                    && after.OrderlyCloses + after.Aborts == after.Accepted)
                {
                    return after;
                }

                await Task.Delay(25);
            }

            (int Accepted, int OrderlyCloses, int Aborts, bool AcceptInFlight) last = this.Snapshot();
            throw new TimeoutException(
                $"The test server did not reach quiescence within {timeout.TotalSeconds:F1} s: " +
                $"{last.Accepted} accepted, {last.OrderlyCloses} orderly close(s), {last.Aborts} abort(s), " +
                $"pending accept: {this.HasPendingAcceptance()}, accept in flight: {last.AcceptInFlight}.");
        }

        /// <summary>
        /// True when a connection is waiting in the listener's accept queue. False after the listener
        /// stops, which only happens at teardown.
        /// </summary>
        private bool HasPendingAcceptance()
        {
            try
            {
                return this.listener.Pending();
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public void Dispose()
        {
            this.stopping.Cancel();
            this.accepting.Set();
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

            this.accepting.Dispose();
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

        /// <summary>
        /// Accepts while the acceptance gate is open and parks at the gate while it is closed. Polling
        /// instead of blocking inside accept is what lets a test stop acceptance deterministically with
        /// a connection already queued, which is the state the pending-accept check must detect.
        /// </summary>
        private async Task AcceptLoopAsync()
        {
            while (!this.stopping.IsCancellationRequested)
            {
                if (!this.accepting.IsSet)
                {
                    this.parked?.TrySetResult();

                    try
                    {
                        this.accepting.Wait(this.stopping.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        return;
                    }

                    continue;
                }

                if (!this.HasPendingAcceptance())
                {
                    try
                    {
                        await Task.Delay(2, this.stopping.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        return;
                    }

                    continue;
                }

                TcpClient client;

                lock (this.gate)
                {
                    this.acceptInFlight = true;
                }

                try
                {
                    client = this.listener.AcceptTcpClient();
                }
                catch (Exception) when (this.stopping.IsCancellationRequested)
                {
                    // Expected stop: teardown cancels first and only then stops the listener, so an accept
                    // failing after cancellation is the normal shutdown path and is not a failure.
                    lock (this.gate)
                    {
                        this.acceptInFlight = false;
                    }

                    return;
                }
                catch (Exception exception)
                {
                    // Not a stop: the accept loop failed. Clear the flag on this path too, record the
                    // failure so the wait reports it, and end the loop instead of quietly observing a
                    // server that stopped accepting.
                    lock (this.gate)
                    {
                        this.acceptInFlight = false;
                    }

                    this.RecordUnexpectedFailure("The accept loop", exception);
                    return;
                }

                lock (this.gate)
                {
                    this.accepted++;
                    this.acceptInFlight = false;
                }

                Task reader = this.ReadAsync(client);
                lock (this.gate)
                {
                    this.readers.Add(reader);
                }
            }
        }

        /// <summary>Parks the accept loop before its next accept and waits until it has parked.</summary>
        internal void PauseAcceptance()
        {
            var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            this.parked = signal;
            this.accepting.Reset();

            if (!signal.Task.Wait(TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException("The accept loop did not park within 5 s.");
            }
        }

        /// <summary>Lets a parked accept loop resume.</summary>
        internal void ResumeAcceptance() => this.accepting.Set();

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
                            this.RecordOrderlyClose();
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
                            this.RecordOrderlyClose();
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
                            this.RecordOrderlyClose();
                            return;
                        }
                    }
                }
            }
            catch (IOException) when (!this.stopping.IsCancellationRequested)
            {
                // The peer reset the connection: the read failed while the server was running. The
                // connection ended, but not with an orderly close.
                this.RecordAbort();
            }
            catch (Exception exception) when (!this.stopping.IsCancellationRequested)
            {
                // Not a peer event: a reader failing this way is a defect in the test server, so it is
                // recorded and surfaced by the wait instead of being counted as a disconnection.
                this.RecordUnexpectedFailure("A connection reader", exception);
            }
            catch (Exception)
            {
                // Server teardown: not a peer event, so no counter is incremented.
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

        /// <summary>Records an orderly close by the peer: the reader observed EOF.</summary>
        private void RecordOrderlyClose()
        {
            lock (this.gate)
            {
                this.orderlyCloses++;
            }
        }

        /// <summary>
        /// Records an abort: the reader failed with an I/O error while the server was running, which is
        /// how a peer reset reaches the application. The connection ended, but not with an orderly close.
        /// </summary>
        private void RecordAbort()
        {
            lock (this.gate)
            {
                this.aborts++;
            }
        }

        /// <summary>
        /// Records the failure of a server component that is not a peer event. That is a defect in this
        /// test server, not a disconnection, so it is kept and surfaced by the wait exactly as observed.
        /// </summary>
        private void RecordUnexpectedFailure(string component, Exception exception)
        {
            lock (this.gate)
            {
                this.unexpectedFailure ??= new InvalidOperationException(
                    $"{component} failed with {exception.GetType().Name}.",
                    exception);
            }
        }
    }
}