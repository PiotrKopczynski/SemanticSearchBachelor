using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Helpers;
using SemanticSearch.Server.Services;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddSingleton<IImageAnalysisService, ImageAnalysisService>();

builder.Services.AddSingleton<IAzureStorageService, AzureStorageService>();

builder.Services.AddSingleton<IGremlinService, GremlinService>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add repositories
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<ISearchTableRepository, SearchTableRepository>();
builder.Services.AddScoped<IMetadataRepository, MetadataRepository>();
// Add Cors
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// Add repositories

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

// Add the Elasticsearch service
await builder.Services.AddElasticSearch(builder.Configuration, loggerFactory.CreateLogger("Elasticsearch"));

// Register the StopWordFilter. This is registered as a singleton such that the hashset of
// stopword gets created only once during the applications lifetime.
builder.Services.AddSingleton<IStopWordFilter, StopWordFilter>();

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
