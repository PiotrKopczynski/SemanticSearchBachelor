using Azure.Storage.Blobs;
using Microsoft.Extensions.DependencyInjection;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Services;
using Serilog;
using Serilog.Events;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddSingleton<IKeyVaultService, KeyVaultService>();
builder.Services.AddSingleton<IImageAnalysisService, ImageAnalysisService>();

builder.Services.AddSingleton<IAzureStorageService, AzureStorageService>();
/*builder.Services.AddSingleton(serviceProvider =>
{
    var keyVaultService = serviceProvider.GetRequiredService<IKeyVaultService>();
    var connectionString = keyVaultService.GetSecret("Image-Document-storage-key").Result;
    return new BlobServiceClient(connectionString);
});*/

builder.Services.AddSingleton<IAzureStorageService, AzureStorageService>();

// Add HostedService to initialize other services 
builder.Services.AddHostedService<ServiceInitializer>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Add the Elasticsearch service
await builder.Services.AddElasticSearch(builder.Configuration);
// Add repositories
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IImageRepository, ImageRepository>();
builder.Services.AddScoped<ISearchTableRepository, SearchTableRepository>();
// Add Cors
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// Add repositories
builder.Services.AddScoped<IOCRRepository, OCRRepository>();

// Add logging
var loggerConfiguration = new LoggerConfiguration()
    .MinimumLevel.Information() // levels: Trace < Information < Warning < Error < Fatal
    .WriteTo.File($"Logs/app_{DateTime.Now:yyyyMMdd_HHmmss}.log");

loggerConfiguration.Filter.ByExcluding(e => e.Properties.TryGetValue("SourceContext", out var value) && //Filters out unnecessary string from the log file
                           e.Level == LogEventLevel.Information &&
                           e.MessageTemplate.Text.Contains("Executed DbCommand"));

var logger = loggerConfiguration.CreateLogger();
builder.Logging.AddSerilog(logger);

var app = builder.Build();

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
