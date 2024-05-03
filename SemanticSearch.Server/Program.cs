using Microsoft.AspNetCore.Http.Features;
using NServiceBus.Extensions.Logging;
using NServiceBus.Logging;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.ExceptionHandling;
using SemanticSearch.Server.Middlewares;
using SemanticSearch.Server.Services;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddSingleton<IImageAnalysisService, ImageAnalysisService>();

builder.Services.AddSingleton<IAzureStorageService, AzureStorageService>();

builder.Services.AddSingleton<IGremlinService, GremlinService>();

builder.Services.AddSingleton<IDocumentService, DocumentService>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add service for representing failed requests
builder.Services.AddProblemDetails();

// Add repositories
builder.Services.AddScoped<ISearchTableRepository, SearchTableRepository>();
builder.Services.AddScoped<IMetadataRepository, MetadataRepository>();
builder.Services.AddScoped<IExceptionHandler, ExceptionHandler>();
// Add Cors
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// Configure the file size limit for upload to the endpoints
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 5_000_000_000;
    options.ValueCountLimit = 10_000;
});

// Add logging
var loggerConfiguration = new LoggerConfiguration()
    .MinimumLevel.Information() // levels: Trace < Information < Warning < Error < Fatal
    .WriteTo.File($"Logs/app_{DateTime.Now:yyyyMMdd_HHmmss}.log");

loggerConfiguration.Filter.ByExcluding(e => e.Properties.TryGetValue("SourceContext", out var value) && //Filters out unnecessary string from the log file
                           e.Level == LogEventLevel.Information &&
                           e.MessageTemplate.Text.Contains("Executed DbCommand"));

var logger = loggerConfiguration.CreateLogger();
builder.Logging.AddSerilog(logger);

var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddSerilog(logger);
});

var serviceBusConnectionString = builder.Configuration["AzureServiceBus:ConnectionString"];
var tableStorageConnectionString = builder.Configuration["AzureTableStorage:ConnectionString"];
var tableStorageTableName = builder.Configuration["AzureTableStorage:TableName"];
var nServiceBusLicense = builder.Configuration["NServiceBus:License"];
var nServiceBusQueue = builder.Configuration["AzureServiceBus:Queue"];
var nServiceBusTopic = builder.Configuration["AzureServiceBus:Topic"];

if (!string.IsNullOrWhiteSpace(serviceBusConnectionString) && 
    !string.IsNullOrWhiteSpace(tableStorageConnectionString) &&
    !string.IsNullOrWhiteSpace(tableStorageTableName) &&
    !string.IsNullOrWhiteSpace(nServiceBusLicense) &&
    !string.IsNullOrWhiteSpace(nServiceBusQueue) &&
    !string.IsNullOrWhiteSpace(nServiceBusTopic))
{
    LogManager.UseFactory(new ExtensionsLoggerFactory(loggerFactory));
    builder.Host.UseNServiceBus(context =>
    {
        var endpointConfiguration = new EndpointConfiguration(nServiceBusQueue);

        var transport = endpointConfiguration.UseTransport<AzureServiceBusTransport>();
        transport.ConnectionString(serviceBusConnectionString);
        transport.TopicName(nServiceBusTopic);

        var persistence = endpointConfiguration.UsePersistence<AzureTablePersistence>();
        persistence.UseTableServiceClient(new Azure.Data.Tables.TableServiceClient(tableStorageConnectionString));
        persistence.DefaultTable(tableStorageTableName);

        var recoverability = endpointConfiguration.Recoverability().OnConsecutiveFailures(10, new RateLimitSettings(
        timeToWaitBetweenThrottledAttempts: TimeSpan.FromSeconds(5),
        onRateLimitStarted: ct => {
            logger.Warning("Rate limiting for NServiceBus message retries started");
            return Task.CompletedTask;
            },
        onRateLimitEnded: cts => {
            logger.Information("Rate limiting for NServiceBus message retries stopped");
            return Task.CompletedTask;
            }));

        endpointConfiguration.UseSerialization<XmlSerializer>();

        endpointConfiguration.License(nServiceBusLicense);

        return endpointConfiguration;
    });
}
else
{
    logger.Error("Failed to get necessary configuration for NServiceBus");
    throw new InvalidOperationException("Failed to get necessary configuration for NServiceBus");
}

// Add the Elasticsearch service
await builder.Services.AddElasticSearch(builder.Configuration, loggerFactory.CreateLogger("Elasticsearch"));

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseDefaultFiles();
app.UseStaticFiles();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors();

//app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();

// Create a public class of the top-level statement for integration testing
public partial class Program { }