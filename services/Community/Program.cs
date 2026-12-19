await ServiceHost.RunAsync("Community",args,b=>{
    Configure<SocialDb>(b,"Community");
    b.Services.AddScoped<Community>();
    b.Services.AddScoped<IHandler,Deletions>();
    b.Services.AddHostedService<Receiver>();
},async app=>{
    using var scope=app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<SocialDb>().Database.EnsureCreatedAsync();
    Pipeline(app,["STORE_KEY"],DirectoryClient.Active);
});
