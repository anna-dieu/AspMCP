using Microsoft.EntityFrameworkCore;
using ServerMCP.Data;
using ServerMCP.Models;

var builder = WebApplication.CreateBuilder(args);

// Add MCP Server
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Configure Database
var connStr = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(
    option => option.UseSqlite(connStr)
);

// Add CORS services with more permissive settings for Azure
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.SetIsOriginAllowed(origin => true) // Allow all origins for now
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Enable CORS middleware with the named policy
app.UseCors("CorsPolicy");

// Configure error handling for production
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Configure static files to serve the index.html
app.UseDefaultFiles();
app.UseStaticFiles();

// Add MCP middleware
app.MapMcp();

// Apply database migrations on startup with better error handling
try
{
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<ApplicationDbContext>();
        
        // Ensure database directory exists
        var dbPath = context.Database.GetConnectionString();
        if (!string.IsNullOrEmpty(dbPath) && dbPath.StartsWith("DataSource="))
        {
            var filePath = dbPath.Replace("DataSource=", "").Split(';')[0];
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }
        
        context.Database.Migrate();
    }
}
catch (Exception ex)
{
    // Log error but don't crash the app
    var loggerFactory = app.Services.GetService<ILoggerFactory>();
    var logger = loggerFactory?.CreateLogger<Program>();
    logger?.LogError(ex, "An error occurred while migrating the database. The app will continue without migration.");
}

app.Run();
