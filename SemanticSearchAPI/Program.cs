using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SemanticSearchAPI.Data;
using SemanticSearchAPI.Embedding;
using SemanticSearchAPI.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "SearchDoe Demo API",
    Version = "v1",
    Description = "Search your documents with local ranking and compare it with exact keyword matching."
}));

// Preserve SQL Server for installations that supply a connection string.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        var databasePath = Path.GetFullPath(
            builder.Configuration["Database:SqlitePath"] ?? "semantic-search.db",
            builder.Environment.ContentRootPath);
        options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
        {
            DataSource = databasePath
        }.ToString());
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

var embeddingsOptions = builder.Configuration.GetSection("Embedding").Get<EmbeddingOptions>() ?? new();
var modelPath = Path.GetFullPath(embeddingsOptions.OnnxModelPath, builder.Environment.ContentRootPath);
var useOnnx = embeddingsOptions.Provider.Equals("Onnx", StringComparison.OrdinalIgnoreCase)
    || (embeddingsOptions.Provider.Equals("Auto", StringComparison.OrdinalIgnoreCase)
        && File.Exists(modelPath) && File.Exists(Path.Combine(Path.GetDirectoryName(modelPath)!, "vocab.txt")));

if (useOnnx)
{
    builder.Services.AddSingleton<IEmbeddingProvider>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<OnnxEmbeddingProvider>>();
        return new OnnxEmbeddingProvider(logger, modelPath, embeddingsOptions.OnnxMinimumSimilarity);
    });
}
else
{
    builder.Services.AddSingleton<IEmbeddingProvider, AdvancedLocalEmbeddingProvider>();
}

var app = builder.Build();

// Serve frontend static files from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// Apply migrations + seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var embeddings = scope.ServiceProvider.GetRequiredService<IEmbeddingProvider>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<DataSeeder>>();
    if (db.Database.IsSqlite())
        await db.Database.EnsureCreatedAsync();
    else
        await db.Database.MigrateAsync();

    await DataSeeder.SeedAsync(db, embeddings, logger);
    await DataSeeder.RefreshEmbeddingsAsync(db, embeddings, logger);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "SearchDoe API documentation";
        options.SwaggerEndpoint("v1/swagger.json", "SearchDoe Demo API v1");
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
