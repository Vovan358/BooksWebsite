await ServiceHost.RunAsync("Statistics",args,b=>{
    Common(b);
    b.Services.AddHttpClient("influx",c=>{
        c.BaseAddress=new Uri("http://influx:8086/api/v2/");
        c.Timeout=TimeSpan.FromSeconds(6);
    });
    b.Services.AddScoped<Facts>();
    b.Services.AddScoped<IHandler,Facts>();
    b.Services.AddHostedService<Receiver>();
},app=>{
    Pipeline(app,[],DirectoryClient.Active);
    return Task.CompletedTask;
});
