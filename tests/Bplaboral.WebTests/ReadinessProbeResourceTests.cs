using System.Net;
using System.Net.Sockets;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bplaboral.WebTests;

/// <summary>
/// Resource behaviour of the PostgreSQL readiness probe under stress (T0-05b, audit finding A-1).
/// </summary>
/// <remarks>
/// <para>
/// The probe must bound itself at the socket and must never leave work running behind the response.
/// This test attacks the question directly: a server that accepts TCP connections and then never
/// answers stalls the PostgreSQL handshake, so the probe can only finish in bounded time if its own
/// connection timeout ends the open. Returning at the budget proves the socket timeout decided the
/// outcome; the health-check registration timeout is deliberately larger, so a pass cannot come from
/// the outer cancellation.
/// </para>
/// <para>
/// The test then proves cleanup from the server's side: every connection the client opened must be
/// closed by the client, no connection may be left half-open, and no faulted task may survive to be
/// reported as an unobserved exception. A client that abandoned its operation without closing the
/// socket would leave connections open here.
/// </para>
/// <para>
/// Assigned to <see cref="EnvironmentMutationCollection"/> for the same reason as the other
/// readiness tests: the connection string and probe budget are read while the host is built.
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
    public async Task Probes_are_bounded_and_every_connection_is_released()
    {
        int unobservedTaskExceptions = 0;
        EventHandler<UnobservedTaskExceptionEventArgs> handler = (_, args) =>
        {
            Interlocked.Increment(ref unobservedTaskExceptions);
            args.SetObserved();
        };

        TaskScheduler.UnobservedTaskException += handler;

        try
        {
            using var server = new SilentPostgresServer();
            using var settings = new ReadinessSettings(
                $"Host=127.0.0.1;Port={server.Port};Database=bplaboral_probe;Username=probe;Timeout=30",
                ProbeBudgetSeconds);
            using WebApplicationFactory<Program> factory = new ReadinessFactory();
            using HttpClient client = factory.CreateClient();

            for (int probe = 1; probe <= ProbeCount; probe++)
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                HttpResponseMessage response = await client.GetAsync("/health");
                stopwatch.Stop();

                // Not ready, never a server error, and never the outer registration timeout.
                Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
                Assert.True(
                    stopwatch.Elapsed < PerProbeCeiling,
                    $"Probe {probe} took {stopwatch.Elapsed.TotalSeconds:F2} s, which exceeds the " +
                    $"{PerProbeCeiling.TotalSeconds:F1} s ceiling for a {ProbeBudgetSeconds} s budget.");
            }

            // One connection per probe, and all of them closed by the client. The wait is a barrier
            // for the harness, not a weakening: the listener's accept loop may not have registered
            // the last connection at the instant the response returns, so the exact equality is
            // asserted once every expected connection has been observed and closed. A hidden retry
            // would push Accepted above the probe count and fail the equality below.
            await server.WaitForSettledAsync(ProbeCount, TimeSpan.FromSeconds(10));
            Assert.Equal(ProbeCount, server.Accepted);
            Assert.Equal(server.Accepted, server.ClosedByClient);

            // No abandoned operation may survive to be reported later.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assert.Equal(0, unobservedTaskExceptions);

            // The host is still usable after the storm.
            using HttpResponseMessage alive = await client.GetAsync("/alive");
            Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
            using HttpResponseMessage after = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, after.StatusCode);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= handler;
        }
    }

    [Fact]
    public async Task Probe_budget_bounds_an_infinite_connection_timeout()
    {
        using var server = new SilentPostgresServer();

        // Npgsql reads Timeout=0 as "no timeout". The probe budget must still decide, or a
        // misconfigured environment would leave a readiness request open forever.
        using var settings = new ReadinessSettings(
            $"Host=127.0.0.1;Port={server.Port};Database=bplaboral_probe;Username=probe;Timeout=0",
            ProbeBudgetSeconds);
        using WebApplicationFactory<Program> factory = new ReadinessFactory();
        using HttpClient client = factory.CreateClient();

        // The test cancels itself rather than hanging the suite if the bound regresses.
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        HttpResponseMessage response = await client.GetAsync("/health", guard.Token);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.True(
            stopwatch.Elapsed < PerProbeCeiling,
            $"Probe took {stopwatch.Elapsed.TotalSeconds:F2} s with an infinite configured timeout.");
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

        internal ReadinessSettings(string? connectionString, int probeSeconds)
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
    /// A TCP server that accepts connections and never answers, so the PostgreSQL handshake stalls.
    /// Counts connections accepted and connections the client closed.
    /// </summary>
    private sealed class SilentPostgresServer : IDisposable
    {
        private readonly TcpListener listener;
        private readonly CancellationTokenSource stopping = new();
        private readonly List<Task> readers = [];
        private readonly Lock gate = new();
        private readonly Task acceptLoop;
        private int accepted;
        private int closedByClient;

        internal SilentPostgresServer()
        {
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

        /// <summary>
        /// Waits until at least <paramref name="expected"/> connections have been accepted and every
        /// accepted connection has been closed by the client, or until the timeout expires. Callers
        /// then assert the exact counts; this only removes the harness race between the last
        /// response and the listener's accept/read loops.
        /// </summary>
        internal async Task WaitForSettledAsync(int expected, TimeSpan timeout)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
            while (DateTimeOffset.UtcNow < deadline)
            {
                int acceptedNow;
                int closedNow;
                lock (this.gate)
                {
                    acceptedNow = this.accepted;
                    closedNow = this.closedByClient;
                }

                if (acceptedNow >= expected && closedNow >= acceptedNow)
                {
                    return;
                }

                await Task.Delay(50);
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

                Task reader = this.ReadUntilClientClosesAsync(client);
                lock (this.gate)
                {
                    this.readers.Add(reader);
                }
            }
        }

        private async Task ReadUntilClientClosesAsync(TcpClient client)
        {
            try
            {
                using (client)
                {
                    NetworkStream stream = client.GetStream();
                    byte[] buffer = new byte[256];

                    while (!this.stopping.IsCancellationRequested)
                    {
                        int read = await stream.ReadAsync(buffer, this.stopping.Token);
                        if (read == 0)
                        {
                            lock (this.gate)
                            {
                                this.closedByClient++;
                            }

                            return;
                        }

                        // Deliberately silent: never answer, so the handshake never completes.
                    }
                }
            }
            catch (Exception)
            {
                // Connection reset or server teardown; the client-closed counter stays authoritative.
            }
        }
    }
}