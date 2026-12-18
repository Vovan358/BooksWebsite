using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Writers;
using Swashbuckle.AspNetCore.Swagger;
using Swashbuckle.AspNetCore.SwaggerGen;
using Contracts;

namespace DesignSupport;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ContractAccessAttribute(string access) : Attribute
{
    public string Access { get; } = access;
}

public sealed class AccessFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var access = context.MethodInfo.GetCustomAttribute<ContractAccessAttribute>()?.Access ?? "Public";
        operation.OperationId = context.MethodInfo.DeclaringType!.Name + "_" + context.MethodInfo.Name;
        operation.Description = $"**Проектный доступ: {access}.** Все операции этого стенда возвращают 501; успешные ответы ниже описывают будущую реализацию.\n\n" + operation.Description;
        var owner = context.MethodInfo.DeclaringType!.Name;
        var action = context.MethodInfo.Name;
        string[] sorts = owner switch {
            "AdminUsersController" => ["username", "createdAt"],
            "AdminStoreController" when action == "Orders" => ["date", "totalPrice"],
            "AdminStoreController" => ["title", "price", "stock", "createdAt"],
            "AdminReviewsController" => ["createdAt", "rating", "reportsCount"],
            "LeaderboardController" => ["booksBought", "moneySpent", "commentsLeft"],
            _ => []
        };
        foreach (var parameter in operation.Parameters)
        {
            parameter.Name = char.ToLowerInvariant(parameter.Name[0]) + parameter.Name[1..];
            if (sorts.Length > 0 && new[] { "search", "sortBy", "descending", "pageNumber", "pageSize" }.Contains(parameter.Name)) {
                parameter.Required = false;
                parameter.Schema.Default = parameter.Name switch {
                    "sortBy" => new OpenApiString(sorts[0]), "descending" => new OpenApiBoolean(true),
                    "pageNumber" => new OpenApiInteger(1), "pageSize" => new OpenApiInteger(20), _ => null
                };
                if (parameter.Name == "sortBy") parameter.Schema.Enum = sorts.Select(x => (IOpenApiAny)new OpenApiString(x)).ToList();
                if (owner == "LeaderboardController" && parameter.Name == "descending") parameter.Schema.Enum = [new OpenApiBoolean(true)];
            }
            if (parameter.Name == "ids") { parameter.Schema.MinItems = 1; parameter.Schema.MaxItems = 200; parameter.Schema.Items.Minimum = 1; }
            if (parameter.Name == "version") { parameter.Required = true; parameter.Schema.Type = "string"; parameter.Schema.Format = "byte"; parameter.Schema.MinLength = 12; parameter.Schema.MaxLength = 12; parameter.Schema.Pattern = "^[A-Za-z0-9+/]{11}=$"; }
            if (parameter.Name == "eventId") parameter.Description = "Непустой UUID события, принадлежащего инициатору; чужие/неизвестные дают одинаковый Processed=false.";
        }
        if (access != "Public")
        {
            operation.Security = [new OpenApiSecurityRequirement {
                [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = access == "Service" ? "ServiceKey" : "Bearer" } }] = Array.Empty<string>()
            }];
            if (access == "Optional") operation.Security.Add(new OpenApiSecurityRequirement());
        }
        operation.Responses["501"] = new OpenApiResponse {
            Description = "DESIGN_ONLY — контракт показан, бизнес-операция не реализована",
            Content = { ["application/json"] = new OpenApiMediaType { Schema = context.SchemaGenerator.GenerateSchema(typeof(ApiError), context.SchemaRepository) } }
        };
        foreach (var pair in operation.Responses)
        {
            if (pair.Key == "501") continue;
            pair.Value.Description = pair.Key switch {
                "400" => "VALIDATION_ERROR — неверные входные данные",
                "401" => "UNAUTHENTICATED / INVALID_CREDENTIALS — отсутствует или недействительна авторизация",
                "403" => "FORBIDDEN / PRIVATE_SECTION / OWN_REVIEW_ACTION — недостаточно прав",
                "404" => "NOT_FOUND / USER_NOT_FOUND / BOOK_NOT_FOUND / REVIEW_NOT_FOUND — объект недоступен или отсутствует",
                "409" => "CONFLICT — нарушено бизнес-правило или конфликт версий; конкретные коды в описании операции",
                "503" => "DEPENDENCY_UNAVAILABLE — необходимая зависимость недоступна",
                "500" => "INTERNAL_ERROR — непредвиденная ошибка, подробности только в безопасных логах",
                "204" => "Успех без тела ответа",
                "201" => "Объект создан; бизнес-событие сохранено для последующей обработки",
                _ => "Успешный результат"
            };
        }
    }
}

public sealed class ContractSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        var type = context.Type.Name;
        foreach (var (name, property) in schema.Properties)
        {
            if (name == "password") { property.Format = "password"; property.WriteOnly = true; property.MinLength = type == "RegisterRequest" ? 8 : 1; }
            if (name == "username" || (type == "BookUpsertRequest" && new[] {"title", "author"}.Contains(name)) || (type == "CreateOrderRequest" && name == "deliveryAddress")) property.MinLength = 1;
            if (type == "VoteRequest" && name == "value") property.Enum = [new OpenApiInteger(-1), new OpenApiInteger(1)];
            if (type == "OrderLineRequest" && name == "bookId") property.Minimum = 1;
            if (name == "rowVersion") { property.Description = "8 байтов SQL rowversion в Base64. В BookUpsertRequest: отсутствует при создании, обязателен при обновлении."; property.MinLength = 12; property.MaxLength = 12; property.Pattern = "^[A-Za-z0-9+/]{11}=$"; }
            if (type == "OrderResponse" && name == "deliveryAddress") property.Description = "Только владелец/Admin. Для остальных поле полностью отсутствует, а не заполнено чужим адресом.";
            if (type == "BookResponse" && name == "social") property.Description = "null при недоступности Community; отсутствие отзывов обозначается объектом с нулевым CommentsCount и AverageRating=null.";
            if (name == "role") property.Enum = [new OpenApiString("User"), new OpenApiString("Admin")];
            if (name == "email") property.Description = "Пустая строка разрешена; непустая должна иметь формат email.";
            if (name == "idempotencyKey") property.Description = "Непустой UUID одной попытки покупки. Повтор с прежней нагрузкой возвращает старый заказ, с другой — 409.";
        }
    }
}

public sealed class EventSchemas : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        var assembly = Assembly.GetEntryAssembly()!;
        var envelope = assembly.GetType("Contracts.EventEnvelope`1");
        // Outbound HTTP contracts are needed for cross-service review even when
        // no controller in this service returns them directly.
        foreach (var name in new[] { "ProfileAccessResponse", "UserSummary", "BookLookupResponse" }) {
            var outbound = assembly.GetType("Contracts." + name);
            if (outbound != null) context.SchemaGenerator.GenerateSchema(outbound, context.SchemaRepository);
        }
        foreach (var name in new[] { "UserRegistered", "OrderCreated", "ReviewChanged", "BookDeleted", "UserDeleted" })
        {
            var type = assembly.GetType("Contracts." + name);
            if (type != null && envelope != null) context.SchemaGenerator.GenerateSchema(envelope.MakeGenericType(type), context.SchemaRepository);
        }
    }
}

public static class DesignHost
{
    public static async Task RunAsync(string[] args, string name, int port)
    {
        var exporting = args.Length == 2 && args[0] == "--export";
        var builder = WebApplication.CreateBuilder(exporting ? [] : args);
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
        builder.Services.AddSwaggerGen(options => {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = name + " — проект API", Version = "v1", Description = "TASK 2.4. Только контракты, все операции возвращают 501 DESIGN_ONLY. Локальный HTTP служит просмотру; внешний API проходит через Nginx по HTTPS. Внутренние методы доступны только в сети сервисов. Схемы EventEnvelope относятся к RabbitMQ, не к HTTP-эндпоинтам. User = аутентифицированный User или Admin; Optional = гость либо JWT; Admin = только администратор; Service = разрешённый служебный клиент." });
            options.AddServer(new OpenApiServer { Url = $"http://localhost:{port}", Description = "Локальный стенд контрактов" });
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, name + ".xml"));
            options.SupportNonNullableReferenceTypes();
            options.UseAllOfToExtendReferenceSchemas();
            options.SchemaFilter<ContractSchemaFilter>();
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT", Description = "Проектный JWT с sub/role/iss/aud/exp. Стенд не проверяет токен и не выдаёт реальные данные." });
            options.AddSecurityDefinition("ServiceKey", new OpenApiSecurityScheme { Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = "X-Service-Key", Description = "Секрет разрешённого сервиса из окружения; не пользовательский JWT. На стенде секрет не требуется и не проверяется." });
            options.OperationFilter<AccessFilter>();
            options.DocumentFilter<EventSchemas>();
        });
        var app = builder.Build();
        app.MapControllers();
        if (exporting)
        {
            var doc = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
            using var text = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            doc.SerializeAsV3(new OpenApiJsonWriter(text));
            var path = Path.GetFullPath(args[1]);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, text.ToString());
            return;
        }
        app.UseSwagger();
        app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", name); c.DocumentTitle = name + " — контракт без реализации"; });
        app.Use(async (context, next) => {
            if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/internal")) {
                context.Response.StatusCode = 501;
                await context.Response.WriteAsJsonAsync(new ApiError { Code = "DESIGN_ONLY", Message = "Это проект API. Бизнес-операция не реализована.", TraceId = context.TraceIdentifier });
                return;
            }
            await next();
        });
        app.MapGet("/", () => Results.Redirect("/swagger"));
        await app.RunAsync();
    }
}
