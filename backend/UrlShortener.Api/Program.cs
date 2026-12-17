using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Middleware;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Services ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "URL Shortener API", Version = "v1" });
});

// SQLite persistence; database file lives in /data for Docker volume mounting
var dbPath = builder.Configuration["DatabasePath"] ?? "urlshortener.db";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped<IAliasGenerator, RandomAliasGenerator>();
builder.Services.AddScoped<IUrlShortenerService, UrlShortenerService>();

// CORS – allow the React dev server and any configured frontend origin
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3000", "http://localhost:5173", "*"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader());
});

var app = builder.Build();

// --- Ensure DB is created / migrated on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // Notes - The readme says that it's preseeded, but I can't find the code anywhere.
    // Adding some demo seed data for testing pagination and ordering
    /* Tech Review - 
        - The README mentioned pre-seeded data, but I didn't notice any so I created some so that testing 
        the pagination is easier
    */
    if (!db.ShortenedUrls.Any())
    {
        db.ShortenedUrls.AddRange(
            new ShortenedUrl { Alias = "github", FullUrl = "https://github.com" },
            new ShortenedUrl { Alias = "dotnet", FullUrl = "https://dotnet.microsoft.com" },
            new ShortenedUrl { Alias = "google", FullUrl = "https://google.com" },
            new ShortenedUrl { Alias = "fruugo", FullUrl = "https://fruugo.com" },
            new ShortenedUrl { Alias = "bing", FullUrl = "https://bing.com" },
            new ShortenedUrl { Alias = "amazon", FullUrl = "https://amazon.com" },
            new ShortenedUrl { Alias = "yt", FullUrl = "https://youtube.com" },
            new ShortenedUrl { Alias = "ufc", FullUrl = "https://ufc.com" },
            new ShortenedUrl { Alias = "f1", FullUrl = "https://www.formula1.com/" },
            new ShortenedUrl { Alias = "ddg", FullUrl = "https://duckduckgo.com/" },
            new ShortenedUrl { Alias = "yc", FullUrl = "https://news.ycombinator.com/" }
        );
        db.SaveChanges();
    }
}

// --- Middleware pipeline ---
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("FrontendPolicy");
app.MapControllers();

app.Run();

// Needed for WebApplicationFactory in integration tests
public partial class Program { }
