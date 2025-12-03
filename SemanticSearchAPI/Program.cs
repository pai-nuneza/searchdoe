using Microsoft.EntityFrameworkCore;
using SemanticSearchAPI.Data;
using SemanticSearchAPI.Embedding;
using SemanticSearchAPI.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// EF Core
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Embedding options
builder.Services.Configure<EmbeddingOptions>(
    builder.Configuration.GetSection("Embedding"));

// Always use remote embedding provider (external model)
builder.Services.AddHttpClient<IEmbeddingProvider, RemoteEmbeddingProvider>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<EmbeddingOptions>>().Value.Remote;
    if (!string.IsNullOrWhiteSpace(opts.ApiKey))
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", opts.ApiKey);
    }
    // Optionally set timeouts or BaseAddress here
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

// Serve frontend static files from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// Apply migrations + seed
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var embeddingProvider = scope.ServiceProvider.GetRequiredService<IEmbeddingProvider>();
        var seederLogger = scope.ServiceProvider.GetRequiredService<ILogger<SemanticSearchAPI.Data.DataSeeder>>();

        db.Database.Migrate();
        await DataSeeder.SeedAsync(db, embeddingProvider, seederLogger);

        logger.LogInformation("Database migrations applied and seeding completed.");
    }
    catch (Exception ex)
    {
        // Log and continue - do not prevent app from starting
        var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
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
