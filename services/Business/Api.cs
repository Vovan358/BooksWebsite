global using Contracts;
#if !STATISTICS
global using Microsoft.EntityFrameworkCore;
#endif
global using Microsoft.AspNetCore.Mvc;
global using System.ComponentModel.DataAnnotations;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using Microsoft.IdentityModel.Tokens;
global using static Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
#if !STATISTICS
using Microsoft.Data.SqlClient;
#endif
using System.Diagnostics;
using System.Security.Claims;

internal sealed class Failure(int status, string code, string message) : Exception(message)
{
    public int Status => status;
    public string Code => code;
}

internal static class Api
{
    public static string Secret(string name) => Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException(name);
    public static void Require(bool ok, int status=400, string code="VALIDATION_ERROR", string message="Проверьте параметры запроса.")
    {
        if (!ok) throw new Failure(status, code, message);
    }
    public static void Conflict() => throw new Failure(409,"CONCURRENCY_CONFLICT","Данные изменились. Обновите страницу.");
    public static int Actor(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue("sub")!);
    public static bool Admin(this ClaimsPrincipal user) => user.IsInRole("Admin");
    public static ApiError Error(string code,string message) => new()
    {
        Code=code, Message=message, TraceId=Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N")
    };
    public static Page<T> Slice<T>(IEnumerable<T> rows,ListQuery q)
    {
        var list=rows.ToList();
        return new() { Items=list.Skip((int)Math.Min(int.MaxValue,(long)(q.PageNumber-1)*q.PageSize)).Take(q.PageSize).ToArray(),
            TotalItems=list.Count, PageSize=q.PageSize, PageNumber=q.PageNumber };
    }
    public static void Common(WebApplicationBuilder b)
    {
        var rsa=RSA.Create();
        rsa.ImportFromPem(File.ReadAllText("/jwt.pem"));
        var key=new RsaSecurityKey(rsa);
        b.Services.AddSingleton(key);
        b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
            o.MapInboundClaims=false;
            o.IncludeErrorDetails=false;
            o.TokenValidationParameters=new() {
                ValidateIssuer=true, ValidIssuer="Books.Identity", ValidateAudience=true, ValidAudience="Books",
                ValidateIssuerSigningKey=true, IssuerSigningKey=key, ValidAlgorithms=[SecurityAlgorithms.RsaSha256],
                ValidateLifetime=true, ClockSkew=TimeSpan.Zero, RoleClaimType="role", NameClaimType="sub"
            };
        });
        b.Services.AddAuthorization();
        b.Services.AddControllers().ConfigureApiBehaviorOptions(o=>{
            o.SuppressMapClientErrors=true;
            o.InvalidModelStateResponseFactory=_=>new BadRequestObjectResult(Error("VALIDATION_ERROR","Проверьте поля запроса."));
        });
        b.Services.AddHttpClient("directory",c=>c.Timeout=TimeSpan.FromSeconds(3));
        b.Services.AddScoped<DirectoryClient>();
        b.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command",LogLevel.Warning);
    }
#if !STATISTICS
    public static void Configure<T>(WebApplicationBuilder b,string name) where T:BusinessDb
    {
        Common(b);
        var sql=new SqlConnectionStringBuilder { DataSource="sql", InitialCatalog=name+"Db", UserID=name+"App",
            Password=Secret("DB_PASSWORD"), TrustServerCertificate=true };
        b.Services.AddDbContext<T>(o=>o.UseSqlServer(sql.ConnectionString,sql=>sql.UseCompatibilityLevel(160)));
        b.Services.AddHostedService<Publisher<T>>();
    }
#endif
    public static void Pipeline(WebApplication app, string[] allowed, Func<HttpContext,int,Task<bool>> active)
    {
        app.Use(async (ctx,next)=>{
            try
            {
                await next();
                if (ctx.Response.StatusCode>=400 && !ctx.Response.HasStarted && ctx.Response.ContentType==null)
                {
                    int s=ctx.Response.StatusCode;
                    await ctx.Response.WriteAsJsonAsync(Error(s switch {401=>"UNAUTHORIZED",403=>"FORBIDDEN",404=>"NOT_FOUND",415=>"UNSUPPORTED_MEDIA_TYPE",_=>"REQUEST_ERROR"},
                        s switch {401=>"Требуется вход.",403=>"Нет доступа.",404=>"Не найдено.",415=>"Требуется тело запроса в формате JSON.",_=>"Запрос отклонён."}));
                }
            }
            catch(Exception e) when (!ctx.Response.HasStarted)
            {
                var f=e switch {
                    Failure known=>known,
#if !STATISTICS
                    DbUpdateConcurrencyException=>new Failure(409,"CONCURRENCY_CONFLICT","Данные изменились."),
                    SqlException=>new Failure(503,"DEPENDENCY_UNAVAILABLE","Database unavailable"),
#endif
                    OverflowException=>new Failure(400,"VALIDATION_ERROR","Слишком большое число."),
                    HttpRequestException or TaskCanceledException=>new Failure(503,"DEPENDENCY_UNAVAILABLE","Сервис временно недоступен."),
                    _=>new Failure(500,"INTERNAL_ERROR","Не удалось выполнить операцию.")
                };
                if(f.Status>=500) app.Logger.LogError("Request failed: {Type} {TraceId}",e.GetType().Name,Activity.Current?.TraceId);
                ctx.Items["errorCode"]=f.Code;
                ctx.Response.Clear();
                ctx.Response.StatusCode=f.Status;
                await ctx.Response.WriteAsJsonAsync(Error(f.Code,f.Message));
            }
        });
        app.UseAuthentication();
        app.Use(async (ctx,next)=>{
            if(ctx.Request.Path.StartsWithSegments("/internal"))
            {
                var bytes=Encoding.UTF8.GetBytes(ctx.Request.Headers["X-Service-Key"].ToString());
                Require(allowed.Any(k=>CryptographicOperations.FixedTimeEquals(bytes,Encoding.UTF8.GetBytes(Secret(k)))),401,"UNAUTHORIZED","Неверный ключ.");
            }
            else if(ctx.Request.Path.StartsWithSegments("/api") && ctx.Request.Headers.ContainsKey("Authorization"))
            {
                Require(ctx.User.Identity?.IsAuthenticated==true && await active(ctx,ctx.User.Actor()),401,"UNAUTHORIZED","Сеанс недействителен.");
            }
            await next();
        });
        app.UseAuthorization();
        app.MapControllers();
    }
}
