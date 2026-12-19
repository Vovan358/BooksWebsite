using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

internal static class Telemetry
{
    const string Name = "BooksWebsite";
    static readonly Meter Meter = new(Name);
    static readonly ActivitySource Source = new(Name);
    static readonly Histogram<double> Requests = Meter.CreateHistogram<double>("books_http_ms");
    static readonly Histogram<double> Delivery = Meter.CreateHistogram<double>("books_delivery_ms");
    static readonly Counter<long> Events = Meter.CreateCounter<long>("books_events");
    static readonly Counter<long> Orders = Meter.CreateCounter<long>("books_orders");
    public static long Pending = 0;
    static string service = "";

    public static void Configure(WebApplicationBuilder builder, string app)
    {
        service = app;
        Meter.CreateObservableGauge("books_alive", () => new Measurement<int>(1, new KeyValuePair<string,object?>("app", service)));
        if (service != "Statistics")
            Meter.CreateObservableGauge("books_pending", () => new Measurement<long>(Interlocked.Read(ref Pending),
                new KeyValuePair<string,object?>("app", service)));

        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
        builder.Logging.AddFilter("System.Net.Http", LogLevel.Warning);
        builder.Logging.AddFilter<OpenTelemetryLoggerProvider>((category, level) =>
            category is "Books" && level >= LogLevel.Information);
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(app))
            .WithLogging(o => o.AddOtlpExporter(), o => o.IncludeFormattedMessage = true)
            .WithMetrics(m => m.AddMeter(Name)
                .AddView("books_*_ms", new ExplicitBucketHistogramConfiguration {
                    Boundaries = [1,5,10,25,50,100,250,500,1000,2500,5000,10000,30000,60000] })
                .AddOtlpExporter())
            .WithTracing(t => t.AddSource(Name)
                .AddAspNetCoreInstrumentation(o => o.Filter = c => IsApi(c.Request.Path))
                .AddHttpClientInstrumentation(o => o.FilterHttpRequestMessage = _ => Activity.Current?.Parent != null)
#if !STATISTICS
                .AddSqlClientInstrumentation(o => o.Filter = _ => Activity.Current?.Parent != null)
#endif
                .AddProcessor(new SafeTags())
                .AddOtlpExporter());
    }

    sealed class SafeTags : BaseProcessor<Activity>
    {
        public override void OnEnd(Activity span)
        {
            foreach (var key in new[]{"url.query","url.full","http.url","http.target","db.statement","db.query.text","user_agent.original"})
                span.SetTag(key, null);
        }
    }

    static bool IsApi(PathString path) => path.StartsWithSegments("/api") || path.StartsWithSegments("/internal");

    public static async Task Measure(HttpContext ctx, RequestDelegate next)
    {
        if (!IsApi(ctx.Request.Path)) { await next(ctx); return; }
        var start = Stopwatch.GetTimestamp();
        await next(ctx);
        var route = (ctx.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unknown";
        var method = ctx.Request.Method;
        var status = ctx.Response.StatusCode;
        var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var operation = method == "POST" && ctx.Request.Path == "/api/v1/orders" ? "checkout" : "other";
        Requests.Record(ms, new TagList {{"app",service},{"operation",operation},{"status",status}});
        var log = ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Books");
        log.Log(status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information,
            "{Method} {Route} HTTP {Status} {Duration} ms {Code} trace={Trace} span={Span}",
            method, route, status, Math.Round(ms,1), ctx.Items["errorCode"] ?? "", Activity.Current?.TraceId, Activity.Current?.SpanId);
    }

    public static void Initialize()
    {
        if (service == "Store") Orders.Add(0, new TagList {{"app",service}});
        foreach (var outcome in new[]{"published","handled","retry","failed"})
            Events.Add(0, new TagList {{"app",service},{"event_type","idle"},{"outcome",outcome}});
    }

    public static void Ordered() => Orders.Add(1, new TagList {{"app",service}});

    public static Activity? Message(string type, ActivityKind kind, string? parent)
    {
        ActivityContext.TryParse(parent, null, true, out var context);
        var span = Source.StartActivity((kind == ActivityKind.Producer ? "publish " : "consume ") + type, kind, context);
        span?.SetTag("messaging.system","rabbitmq");
        span?.SetTag("messaging.destination.name","books.events.v1");
        return span;
    }

    public static void Event(ILogger log, string type, string outcome, DateTime? occurred = null)
    {
        var tags = new TagList {{"app",service},{"event_type",type},{"outcome",outcome}};
        Events.Add(1,tags);
        if (occurred.HasValue) Delivery.Record(Math.Max(0,(DateTime.UtcNow-occurred.Value).TotalMilliseconds),tags);
        bool failed = outcome is "retry" or "failed";
        if (failed) Activity.Current?.SetStatus(ActivityStatusCode.Error);
        log.Log(failed ? LogLevel.Warning : LogLevel.Information,
            "RabbitMQ {EventType} {Outcome} trace={Trace} span={Span}", type, outcome, Activity.Current?.TraceId, Activity.Current?.SpanId);
    }
}
