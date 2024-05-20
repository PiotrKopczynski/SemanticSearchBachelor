using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Identity.Web;
using NServiceBus.Extensions.Logging;
using NServiceBus.Logging;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.ExceptionHandling;
using SemanticSearch.Server.Middlewares;
using SemanticSearch.Server.Services;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add service for representing failed requests
builder.Services.AddProblemDetails();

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

// Add services
builder.Services.AddSingleton<IImageAnalysisService, ImageAnalysisService>();

builder.Services.AddSingleton<IAzureStorageService, AzureStorageService>();

builder.Services.AddSingleton<IGremlinService, GremlinService>();

builder.Services.AddSingleton<IDocumentService, DocumentService>();

builder.Services.AddScoped<IUserPermissionsService, UserPermissionsService>();

// Add the Elasticsearch service
await builder.Services.AddElasticSearch(builder.Configuration, loggerFactory.CreateLogger("Elasticsearch"));

// Add repositories
builder.Services.AddScoped<ISearchTableRepository, SearchTableRepository>();
builder.Services.AddScoped<IMetadataRepository, MetadataRepository>();
builder.Services.AddScoped<IBlobStorageRepository, BlobStorageRepository>();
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

// Set up authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("Entra"));


builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", policy =>
    policy.RequireAssertion(context =>
        context.User.HasClaim(c =>
            //c.Type == "groups" && c.Value == "5ba2e72f-db99-473e-9fac-67fadd4bec17")));
            // The groups claim can be an array if the user is part of multiple groups.
            c.Type == "groups" && c.Value.Split(' ').Any(e => e == builder.Configuration["AzureADGroupId:AdminGroup"]))));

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

var app = builder.Build();

//app.MapIdentityApi<AppUser>();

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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();

// Create a public class of the top-level statement for integration testing
public partial class Program { }