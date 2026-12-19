using StackExchange.Redis;
await ServiceHost.RunAsync("Store",args,b=>{
    Configure<StoreDb>(b,"Store");
    b.Services.AddHttpClient("internal",c=>c.Timeout=TimeSpan.FromSeconds(3));
    b.Services.AddScoped<Dependencies>();
    b.Services.AddScoped<Catalog>();
    b.Services.AddScoped<Orders>();
    b.Services.AddSingleton<IConnectionMultiplexer>(_=>ConnectionMultiplexer.Connect(
        "redis:6379,abortConnect=false,connectTimeout=800,connectRetry=1,asyncTimeout=800"));
},async app=>{
    using var scope=app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<StoreDb>().Database.EnsureCreatedAsync();
    Pipeline(app,["COMMUNITY_KEY"],async (ctx,id)=>
        (await ctx.RequestServices.GetRequiredService<Dependencies>().Access(id)).Exists);
});
