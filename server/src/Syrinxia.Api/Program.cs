using FastEndpoints;
using FastEndpoints.Swagger;
using Microsoft.AspNetCore.Identity;
using Scalar.AspNetCore;
using Serilog;
using Syrinxia.Api.Configurations;
using Syrinxia.Api.Domain;
using Syrinxia.Messages;
using Wolverine;
using Wolverine.RabbitMQ;
using Wolverine.Postgresql;

var builder = WebApplication.CreateBuilder(args);

builder.AddLoggerConfigs();

builder.Services.AddOptionConfigs(builder.Configuration, builder);
builder.Services.AddServiceConfigs(builder);

// FastEndpoints + Swagger/Scalar
builder.Services.AddFastEndpoints()
    .SwaggerDocument(o =>
    {
        o.ShortSchemaNames = true;
        o.ExcludeNonFastEndpoints = true;
        o.RemoveEmptyRequestSchema = true;
        o.DocumentSettings = s =>
        {
            s.Title = "Syrinxia API";
            s.Version = "v1";
        };
    });

// Identity (HTTP-only cookie auth)
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireDigit = false;
        options.Lockout.MaxFailedAccessAttempts = 10;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        options.User.RequireUniqueEmail = false;
    })
    .AddEntityFrameworkStores<Syrinxia.Api.Infrastructure.Data.AppDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = ".syrinxia.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    // Return 401/403 JSON instead of redirect for API callers
    options.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (builder.Environment.IsDevelopment())
            policy.WithOrigins("http://localhost:5173");
        else
            policy.WithOrigins(
                builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? []);

        policy.AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    });
});

// Wolverine (message bus + transactional outbox)
// Skipped in the "Testing" environment so integration tests need no RabbitMQ/outbox infrastructure.
// ApiFactory registers a NSubstitute IMessageBus stub via ConfigureTestServices instead.
var isTestEnvironment = builder.Environment.IsEnvironment("Testing");
if (!isTestEnvironment)
{
    var amqpUrl = builder.Configuration["AMQP_URL"]
        ?? throw new InvalidOperationException("AMQP_URL is required");
    var connStr = builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("ConnectionStrings:Default is required");

    builder.Host.UseWolverine(opts =>
    {
        opts.UseRabbitMq(new Uri(amqpUrl))
            .AutoProvision();

        opts.PersistMessagesWithPostgresql(connStr, "wolverine");

        // Route outgoing messages to RabbitMQ queues consumed by Syrinxia.Workers
        opts.PublishMessage<FileUploadedEvent>().ToRabbitQueue("files.uploaded");
        opts.PublishMessage<JobCreatedEvent>().ToRabbitQueue("jobs.transcode");
    });
}

var app = builder.Build();

await app.UseAppMiddlewareAndSeedDatabase();

app.UseSerilogRequestLogging(o =>
{
    o.MessageTemplate = "HTTP {RequestMethod} {RequestPath} → {StatusCode} in {Elapsed:0}ms";
    o.GetLevel = (ctx, elapsed, ex) => ex is not null || ctx.Response.StatusCode >= 500
        ? Serilog.Events.LogEventLevel.Error
        : Serilog.Events.LogEventLevel.Information;
});

app.UseCors();
app.UseAuthentication()
   .UseAuthorization();
app.UseFastEndpoints(c =>
{
    c.Endpoints.NameGenerator = ctx =>
    {
        var name = ctx.EndpointType.Name;
        return name.EndsWith("Endpoint", StringComparison.Ordinal) ? name[..^8] : name;
    };
});

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerGen(options => options.Path = "/openapi/{documentName}.json");
    app.MapScalarApiReference();
}

await app.RunAsync();

public partial class Program
{
    protected Program() { }
}
