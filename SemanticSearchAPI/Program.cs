using Microsoft.EntityFrameworkCore;
using SemanticSearchAPI.Data;
using SemanticSearchAPI.Embedding;
using SemanticSearchAPI.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// EF Core
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure embedding options
builder.Services.Configure<EmbeddingOptions>(
    builder.Configuration.GetSection("Embedding"));

// Register embedding provider based on configuration
var embeddingProvider = builder.Configuration["Embedding:Provider"] ?? "TfIdf";

if (embeddingProvider.Equals("Onnx", StringComparison.OrdinalIgnoreCase))
{
    // Use ONNX-based embedding provider (pre-trained neural network)
    var modelPath = builder.Configuration["Embedding:OnnxModelPath"] ?? "models/all-MiniLM-L6-v2.onnx";
    
    builder.Services.AddSingleton<IEmbeddingProvider>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<OnnxEmbeddingProvider>>();
        return new OnnxEmbeddingProvider(logger, modelPath);
    });
    
    var logger = builder.Services.BuildServiceProvider().GetRequiredService<ILogger<Program>>();
    logger.LogInformation("✅ Using ONNX embedding provider with model: {ModelPath}", modelPath);
}
else
{
    // Use TF-IDF ML.NET embedding provider (default)
    builder.Services.AddSingleton<IEmbeddingProvider, AdvancedLocalEmbeddingProvider>();
    
    var logger = builder.Services.BuildServiceProvider().GetRequiredService<ILogger<Program>>();
    logger.LogInformation("✅ Using ML.NET TF-IDF embedding provider (fast, local)");
}

var app = builder.Build();

// Serve frontend static files from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// Apply migrations + seed
using (var scope = app.Services.CreateScope())
{
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var embeddingProviderInstance = scope.ServiceProvider.GetRequiredService<IEmbeddingProvider>();
        var seederLogger = scope.ServiceProvider.GetRequiredService<ILogger<DataSeeder>>();

        db.Database.Migrate();
        await DataSeeder.SeedAsync(db, embeddingProviderInstance, seederLogger);

        log.LogInformation("Database migrations applied and seeding completed.");
    }
    catch (Exception ex)
    {
        log.LogError(ex, "An error occurred while migrating or seeding the database.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
