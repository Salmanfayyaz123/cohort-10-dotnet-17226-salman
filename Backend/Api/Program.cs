
using System.Security.Claims;
using System.Text.Json.Serialization;
using Api.Data;
using Api.Extensions;
using Api.Hubs;
using Api.Middleware;
using Api.Services;
using Serilog;

// Temporary logger so errors during startup are also logged
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting Task Manager API");

var builder = WebApplication.CreateBuilder(args);

  // Replace the built-in logger with Serilog (reads the "Serilog" section in appsettings.json)
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());
// Add services to the container.
builder.AddDatabase();
// Add Identity services (users + roles)

builder.AddIdentityServices();
builder.AddJwtAuthentication();

builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// Real-time updates and file export/import
builder.Services.AddSignalR();
builder.Services.AddScoped<ITaskNotifier, SignalRTaskNotifier>();
builder.Services.AddScoped<ITaskTransferService, TaskTransferService>();
// Let the React app (different port) call this API
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));   // needed by SignalR's connection handshake
// Global error handling
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
// Accept enums as text in JSON ("Admin") instead of numbers (0)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// Local dev runs on http; force https only in production
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.MapControllers();
app.MapHub<TaskHub>("/hubs/tasks");
// Migrate the database on application startup
await app.MigrateDatabaseAsync();
// Create roles + first Admin account
await app.SeedDatabaseAsync();
// Must be first, so it catches errors from everything after it
app.UseExceptionHandler();

// One log line per request, including WHO made it
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} by {UserId} responded {StatusCode} in {Elapsed:0.0} ms";

    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        diagnosticContext.Set("UserId", userId ?? "anonymous");
    };
});
app.UseCors("Frontend");
app.UseAuthentication();   // who are you? (reads the token)
app.UseAuthorization();    // are you allowed? (checks roles)
await app.RunAsync();

}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
      Environment.ExitCode = 1;   // add this line
}
finally
{
    await Log.CloseAndFlushAsync();
}