using RabbitMQ.Client;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

internal class OutboxMessage
{
    [Key] public Guid EventId {get;set;}
    public required string EventType {get;set;}
    public required string Body {get;set;}
    public DateTime OccurredAt {get;set;}
    public DateTime? PublishedAt {get;set;}
}

internal abstract class BusinessDb(DbContextOptions options):DbContext(options)
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    protected override void ConfigureConventions(ModelConfigurationBuilder b) =>
        b.Properties<DateTime>().HaveConversion<Utc>();
    private sealed class Utc():ValueConverter<DateTime,DateTime>(v=>v,v=>DateTime.SpecifyKind(v,DateTimeKind.Utc));

    public Guid Emit<T>(int entity,int? actor,DateTime time,T payload,Guid? id=null)
    {
        var envelope=new EventEnvelope<T> {
            EventId=id??Guid.NewGuid(),EventType=typeof(T).Name,SchemaVersion=1,EntityId=entity,
            ActorUserId=actor,OccurredAt=time,Payload=payload,TraceParent=Activity.Current?.Id,TraceState=Activity.Current?.TraceStateString
        };
        OutboxMessages.Add(new() { EventId=envelope.EventId,EventType=envelope.EventType,OccurredAt=time,
            Body=JsonSerializer.Serialize(envelope,JsonSerializerOptions.Web) });
        return envelope.EventId;
    }
}

internal sealed class Publisher<T>(IServiceScopeFactory scopes,ILoggerFactory factoryLog):BackgroundService where T:BusinessDb
{
    readonly ILogger log = factoryLog.CreateLogger("Books");
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        int delay=1;
        while(!ct.IsCancellationRequested)
        {
            try
            {
                using var scope=scopes.CreateScope();
                var db=scope.ServiceProvider.GetRequiredService<T>();
                var pending=await db.OutboxMessages.Where(x=>x.PublishedAt==null).OrderBy(x=>x.OccurredAt).Take(100).ToListAsync(ct);
                Interlocked.Exchange(ref Telemetry.Pending, pending.Count < 100 ? pending.Count :
                    await db.OutboxMessages.LongCountAsync(x=>x.PublishedAt==null,ct));
                if(pending.Count>0) await Send(db,pending,ct);
                delay=1;
            }
            catch(Exception e) when(!ct.IsCancellationRequested)
            {
                Telemetry.Event(log,"outbox","retry");
                log.LogWarning("Outbox retry: {Reason}",e.GetType().Name);
                delay=Math.Min(30,delay*2);
            }
            await Task.Delay(TimeSpan.FromSeconds(delay),ct);
        }
    }

    private async Task Send(T db,List<OutboxMessage> batch,CancellationToken ct)
    {
        const string exchange="books.events.v1";
        var factory=new ConnectionFactory {HostName="rabbit",UserName="books",Password=Secret("BROKER_PASSWORD"),AutomaticRecoveryEnabled=false};
        await using var connection=await factory.CreateConnectionAsync(ct);
        await using var channel=await connection.CreateChannelAsync(new CreateChannelOptions(true,true),ct);
        await channel.ExchangeDeclareAsync(exchange,ExchangeType.Direct,durable:true,cancellationToken:ct);
        foreach(var type in batch.Select(x=>x.EventType).Distinct())
        {
            var queue=type=="BookDeleted"?"community.v1":"statistics.v1";
            await channel.QueueDeclareAsync(queue,true,false,false,cancellationToken:ct);
            await channel.QueueBindAsync(queue,exchange,type,cancellationToken:ct);
        }
        foreach(var msg in batch)
        {
            var envelope=JsonSerializer.Deserialize<EventEnvelope<JsonElement>>(msg.Body,JsonSerializerOptions.Web)!;
            using var span=Telemetry.Message(msg.EventType,ActivityKind.Producer,envelope.TraceParent);
            var props=new BasicProperties {Persistent=true,
                Headers=new Dictionary<string,object?> {["traceparent"]=span?.Id ?? envelope.TraceParent ?? ""},MessageId=msg.EventId.ToString(),Type=msg.EventType,ContentType="application/json"};
            await channel.BasicPublishAsync(exchange,msg.EventType,true,props,Encoding.UTF8.GetBytes(msg.Body),ct);
            Telemetry.Event(log,msg.EventType,"published");
            msg.PublishedAt=DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }
}
