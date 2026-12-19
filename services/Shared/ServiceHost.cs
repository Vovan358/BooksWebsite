using System.Net.Sockets;
using System.Net.Http.Headers;
using RabbitMQ.Client;
#if !STATISTICS
using Microsoft.Data.SqlClient;
#endif

internal static class ServiceHost
{
    static string Setting(string key) => Environment.GetEnvironmentVariable(key)
        ?? throw new InvalidOperationException($"Missing {key}");

    public static async Task RunAsync(string service, string[] args,
        Action<WebApplicationBuilder> configure, Func<WebApplication, Task> start)
    {
        if (args.Contains("--probe"))
        {
            using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            Environment.ExitCode = (await probe.GetAsync("http://localhost:8080/health/ready")).IsSuccessStatusCode ? 0 : 1;
            return;
        }
        var builder = WebApplication.CreateBuilder(args);
        configure(builder);
        Telemetry.Configure(builder, service);
        var app = builder.Build();
        app.Use(Telemetry.Measure);
        app.UseSwaggerUI(o =>
        {
            o.RoutePrefix = "swagger";
            o.SwaggerEndpoint("openapi.json", service + " v1");
        });
        app.MapGet("/swagger/openapi.json", () =>
            Results.File($"/contracts/{service}Service.json", "application/json"));
        app.MapGet("/health/live", () => Results.Ok(new { service }));
        app.MapGet("/health/ready", async (CancellationToken token) =>
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(6));
            var ct = timeout.Token;
            var checks = new Dictionary<string, bool>();
            async Task Check(string name, Func<Task> test)
            {
                try { await test(); checks[name] = true; }
                catch (Exception ex)
                {
                    app.Logger.LogWarning("Probe {Name} failed: {Type}", name, ex.GetType().Name);
                    checks[name] = false;
                }
            }
#if STATISTICS
            await Check("influx", async () =>
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Token", Setting("INFLUX_TOKEN"));
                using var response = await http.GetAsync("http://influx:8086/api/v2/buckets?name=books_stats", ct);
                response.EnsureSuccessStatusCode();
                using var data = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                if (data.RootElement.GetProperty("buckets").GetArrayLength() != 1) throw new InvalidDataException();
            });
#else
            await Check("sql", async () =>
            {
                var settings = new SqlConnectionStringBuilder
                {
                    DataSource = "sql", InitialCatalog = service + "Db", UserID = service + "App",
                    Password = Setting("DB_PASSWORD"), ConnectTimeout = 3, TrustServerCertificate = true
                };
                await using var db = new SqlConnection(settings.ConnectionString);
                await db.OpenAsync(ct);
                await using var query = new SqlCommand("SELECT DB_NAME()", db);
                if ((string?)await query.ExecuteScalarAsync(ct) != service + "Db") throw new InvalidDataException();
            });
#endif
            if (service == "Store")
                await Check("redis", async () =>
                {
                    using var tcp = new TcpClient();
                    await tcp.ConnectAsync("redis", 6379, ct);
                    var stream = tcp.GetStream();
                    await stream.WriteAsync("PING\r\n"u8.ToArray(), ct);
                    var result = new byte[7];
                    await stream.ReadExactlyAsync(result, ct);
                    if (!result.AsSpan().SequenceEqual("+PONG\r\n"u8)) throw new InvalidDataException();
                });
            await Check("rabbit", async () =>
            {
                var factory = new ConnectionFactory
                {
                    HostName = "rabbit", UserName = "books", Password = Setting("BROKER_PASSWORD"),
                    AutomaticRecoveryEnabled = false
                };
                await using var connection = await factory.CreateConnectionAsync(ct);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
                if (!channel.IsOpen) throw new IOException();
            });
            return Results.Json(new { service, checks }, statusCode: checks.Values.All(ok => ok) ? 200 : 503);
        });

        await start(app);
        app.Lifetime.ApplicationStarted.Register(Telemetry.Initialize);
        await app.RunAsync();
    }
}
