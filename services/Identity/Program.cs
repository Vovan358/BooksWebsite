await ServiceHost.RunAsync("Identity",args,b=>{
    Configure<IdentityDb>(b,"Identity");
    b.Services.AddScoped<Accounts>();
},async app=>{
    using var scope=app.Services.CreateScope();
    var db=scope.ServiceProvider.GetRequiredService<IdentityDb>();
    await db.Database.EnsureCreatedAsync();
    if(!await db.Users.AnyAsync())
        await scope.ServiceProvider.GetRequiredService<Accounts>().Register("admin",Secret("BOOTSTRAP_ADMIN"),true);
    Pipeline(app,["STORE_KEY","COMMUNITY_KEY","STATISTICS_KEY"],(ctx,id)=>
        ctx.RequestServices.GetRequiredService<Accounts>().Active.AnyAsync(u=>u.Id==id));
});
