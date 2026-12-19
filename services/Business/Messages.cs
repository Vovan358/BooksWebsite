using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Diagnostics;
using System.Security.Claims;

internal record Person(int UserId,string Username,bool ProfileAvailable);
internal sealed class DirectoryClient(IHttpClientFactory clients)
{
    public async Task<T> Read<T>(string host,string path)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,$"http://{host}:8080/internal/v1/{path}");
        request.Headers.Add("X-Service-Key",Secret(Secret("APP").ToUpperInvariant()+"_KEY"));
        using var http=clients.CreateClient("directory");
        using var result=await http.SendAsync(request);
        result.EnsureSuccessStatusCode();
        return await result.Content.ReadFromJsonAsync<T>()??throw new HttpRequestException();
    }
    public static string Ids(IEnumerable<int> ids)=>string.Join("&",ids.Select(i=>"ids="+i));
    public async Task<Dictionary<int,Person>> People(IEnumerable<int> ids)
    {
        var people=new Dictionary<int,Person>();
        foreach(var group in ids.Distinct().Chunk(200))
            foreach(var p in await Read<Person[]>("identity","users?"+Ids(group))) people[p.UserId]=p;
        return people;
    }
    public Task<ProfileAccessResponse> Access(int id)=>Read<ProfileAccessResponse>("identity",$"users/{id}/access");
    public static async Task<bool> Active(HttpContext ctx,int id)=>
        (await ctx.RequestServices.GetRequiredService<DirectoryClient>().Access(id)).Exists;
    public async Task Check(int id,ClaimsPrincipal caller,Func<ProfileAccessResponse,bool> permission)
    {
        Require(id>0);
        var access=await Access(id);
        Require(access.Exists,404,"USER_NOT_FOUND","Профиль не найден.");
        Require(permission(access)||caller.Admin()||caller.FindFirstValue("sub")==id.ToString(),403,"PRIVATE_SECTION","Раздел скрыт.");
    }
}

internal interface IHandler
{
    Task Handle(EventEnvelope<JsonElement> message,CancellationToken ct);
}
internal sealed class Receiver(IServiceScopeFactory scopes,ILoggerFactory logs):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var log=logs.CreateLogger("Books");
        var stats=Secret("APP")=="Statistics";
        var queue=stats?"statistics.v1":"community.v1";
        string[] types=stats?["UserRegistered","OrderCreated","ReviewChanged","UserDeleted"]:["BookDeleted"];
        var factory=new ConnectionFactory {HostName="rabbit",UserName="books",Password=Secret("BROKER_PASSWORD"),AutomaticRecoveryEnabled=false};
        while(!ct.IsCancellationRequested)
        {
            try
            {
                await using var connection=await factory.CreateConnectionAsync(ct);
                await using var ch=await connection.CreateChannelAsync(new CreateChannelOptions(true,true),ct);
                await ch.ExchangeDeclareAsync("books.events.v1",ExchangeType.Direct,true,cancellationToken:ct);
                await ch.QueueDeclareAsync(queue,true,false,false,cancellationToken:ct);
                await ch.QueueDeclareAsync(queue+".errors",true,false,false,cancellationToken:ct);
                foreach(var type in types)
                    await ch.QueueBindAsync(queue,"books.events.v1",type,cancellationToken:ct);
                await ch.BasicQosAsync(0,1,false,ct);
                var consumer=new AsyncEventingBasicConsumer(ch);
                consumer.ReceivedAsync+=async (_,delivery)=>{
                    try
                    {
                        var msg=JsonSerializer.Deserialize<EventEnvelope<JsonElement>>(delivery.Body.Span,JsonSerializerOptions.Web);
                        if(msg==null || msg.EventId==Guid.Empty || !types.Contains(msg.EventType) || msg.SchemaVersion!=1 ||
                            msg.EntityId<=0 || msg.OccurredAt.Kind!=DateTimeKind.Utc) throw new InvalidDataException();
                        var parent=delivery.BasicProperties.Headers?.TryGetValue("traceparent",out var header)==true && header is byte[] bytes
                            ? Encoding.UTF8.GetString(bytes) : msg.TraceParent;
                        using var activity=Telemetry.Message(msg.EventType,ActivityKind.Consumer,parent);
                        for(var i=0;;i++)
                        {
                            try
                            {
                                using var scope=scopes.CreateScope();
                                await scope.ServiceProvider.GetRequiredService<IHandler>().Handle(msg,ct);
                                Telemetry.Event(log,msg.EventType,"handled",msg.OccurredAt);
                                break;
                            }
                            catch(Exception e) when(i<3 && e is not InvalidDataException && !ct.IsCancellationRequested)
                            { Telemetry.Event(log,msg.EventType,"retry"); await Task.Delay(TimeSpan.FromSeconds(1<<i),ct); }
                            catch { Telemetry.Event(log,msg.EventType,"failed"); throw; }
                        }
                    }
                    catch(Exception e) when(!ct.IsCancellationRequested)
                    {
                        log.LogError("Rejected {Id}: {Reason}",delivery.BasicProperties.MessageId,e.GetType().Name);
                        await ch.BasicPublishAsync("",queue+".errors",true,new BasicProperties{Persistent=true,MessageId=delivery.BasicProperties.MessageId},delivery.Body,ct);
                    }
                    await ch.BasicAckAsync(delivery.DeliveryTag,false,ct);
                };
                await ch.BasicConsumeAsync(queue,false,consumer,ct);
                while(ch.IsOpen && connection.IsOpen) await Task.Delay(1500,ct);
            }
            catch(Exception e) when(!ct.IsCancellationRequested)
            {
                log.LogWarning("Broker reconnect: {Reason}",e.GetType().Name);
                await Task.Delay(3000,ct);
            }
        }
    }
}
