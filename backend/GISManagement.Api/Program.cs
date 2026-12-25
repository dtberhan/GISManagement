
using GISManagement.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularFrontend", policy =>
    {
        policy
        .WithOrigins(
            "http://localhost:4200",
            "https://localhost:4200"
            )
        .AllowAnyMethod()
        .AllowAnyHeader();
    });
});

// Register controllers
builder.Services.AddControllers();

// Register Swagger and define the API document
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GIS Management API",
        Version = "v1",
        Description = "Nationwide GIS Asset Management API"
    });
});

// Register SQL Server database with spatial support
builder.Services.AddDbContext<GISDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("GISDatabase"),
        sqlOptions => sqlOptions.UseNetTopologySuite()
    )
);

var app = builder.Build();

// Configure Swagger in Development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AngularFrontend");
app.UseAuthorization();

app.MapControllers();

// Temporary database diagnostic endpoint
app.MapGet("/api/diagnostics/database", async (
    GISDbContext db,
    ILogger<Program> logger) =>
{
    try
    {
        bool connected = await db.Database.CanConnectAsync();

        if (connected)
        {
            return Results.Ok(new
            {
                status = "Connected",
                database = "GISManagementDB",
                message = "SQL Server connection successful."
            });
        }

        return Results.Problem(
            title: "Database connection failed",
            detail: "The API could not connect to the configured database.",
            statusCode: 503);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database connection test failed.");

        return Results.Problem(
            title: "Database connection failed",
            detail: "Check the API logs and SQL Server connection settings.",
            statusCode: 503);
    }
});

app.Run();
