using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Formatting.Compact;
using Syrinxia.Contracts;
using Syrinxia.Workers.Data;
using Syrinxia.Workers.Services;
using Wolverine;
using Wolverine.RabbitMQ;
using Wolverine.Postgresql;
using System.Globalization;

var builder = Host.CreateApplicationBuilder(args);

var loggerConfig = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", builder.Environment.ApplicationName);

if (builder.Environment.IsDevelopment())
    loggerConfig.WriteTo.Console(formatProvider: CultureInfo.InvariantCulture);
else
    loggerConfig.WriteTo.Console(new CompactJsonFormatter());

builder.Logging.AddSerilog(loggerConfig.CreateLogger());

var connStr = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is required");

var amqpUrl = builder.Configuration["AMQP_URL"]
    ?? throw new InvalidOperationException("AMQP_URL is required");

builder.Services.Configure<S3Options>(builder.Configuration.GetSection(S3Options.SectionName));

builder.Services.AddDbContext<WorkersDbContext>(opts => opts.UseNpgsql(connStr));
builder.Services.AddHostedService<AnalyticsScheduler>();

builder.Services.AddSingleton<IAmazonS3>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<S3Options>>().Value;
    var useHttp = opts.Endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    Amazon.AWSConfigsS3.UseSignatureVersion4 = true;

    return new AmazonS3Client(opts.AccessKey, opts.SecretKey, new AmazonS3Config
    {
        ServiceURL = opts.Endpoint,
        ForcePathStyle = true,
        UseHttp = useHttp,
        AuthenticationRegion = opts.Region
    });
});

builder.UseWolverine(opts =>
{
    opts.UseRabbitMq(new Uri(amqpUrl))
        .AutoProvision();

    opts.PersistMessagesWithPostgresql(connStr, "wolverine");

    opts.ListenToRabbitQueue("files.uploaded");
    opts.ListenToRabbitQueue("jobs.transcode");
    opts.ListenToRabbitQueue("jobs.normalize");
});

var host = builder.Build();
await host.RunAsync();
