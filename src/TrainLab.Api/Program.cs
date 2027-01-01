using System.Security.Claims;
using System.Text.Json.Serialization;

using FluentValidation;

using Microsoft.AspNetCore.Identity;

using Scalar.AspNetCore;

using Serilog;

using TrainLab.Api.Errors;
using TrainLab.Api.Persistence;
using TrainLab.Infrastructure;
using TrainLab.Infrastructure.Persistence;
using TrainLab.Infrastructure.Storage;
using TrainLab.Modules.Activities.Browsing;
using TrainLab.Modules.Activities.Persistence;
using TrainLab.Modules.Activities.Storing;
using TrainLab.Modules.Analytics.Loads;
using TrainLab.Modules.Analytics.Persistence;
using TrainLab.Modules.Analytics.Recalculation;
using TrainLab.Modules.Import;
using TrainLab.Modules.Import.Parsing;
using TrainLab.Modules.Import.Persistence;
using TrainLab.Modules.Import.Processing;
using TrainLab.Modules.Import.Uploads;
using TrainLab.Modules.Maps.Persistence;
using TrainLab.Modules.Maps.Routes;
using TrainLab.Modules.Planning.Completion;
using TrainLab.Modules.Planning.Persistence;
using TrainLab.Modules.Planning.Workouts;
using TrainLab.Modules.Profile.Athletes;
using TrainLab.Modules.Profile.Persistence;
using TrainLab.Modules.Profile.Users;
using TrainLab.Modules.Profile.Zones;
using TrainLab.Modules.Strava;
using TrainLab.Modules.Strava.Client;
using TrainLab.Modules.Strava.Connections;
using TrainLab.Modules.Strava.Persistence;
using TrainLab.Modules.Strava.Sync;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Contracts.Athletes;
using TrainLab.SharedKernel.Contracts.Imports;
using TrainLab.SharedKernel.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<StorageOptions>()
    .Bind(builder.Configuration.GetSection(StorageOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<UploadOptions>()
    .Bind(builder.Configuration.GetSection(UploadOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database");

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<ActivitiesDbContext>(o => o.UseTrainLabPostgres(connectionString, ActivitiesDbContext.Schema));
builder.Services.AddDbContext<ProfileDbContext>(o => o.UseTrainLabPostgres(connectionString, ProfileDbContext.Schema));
builder.Services.AddDbContext<ImportDbContext>(o => o.UseTrainLabPostgres(connectionString, ImportDbContext.Schema));
builder.Services.AddDbContext<AnalyticsDbContext>(o => o.UseTrainLabPostgres(connectionString, AnalyticsDbContext.Schema));
builder.Services.AddDbContext<MapsDbContext>(o => o.UseTrainLabPostgres(connectionString, MapsDbContext.Schema));
builder.Services.AddDbContext<StravaDbContext>(o => o.UseTrainLabPostgres(connectionString, StravaDbContext.Schema));
builder.Services.AddDbContext<PlanningDbContext>(o => o.UseTrainLabPostgres(connectionString, PlanningDbContext.Schema));
builder.Services
    .AddValidatorsFromAssemblyContaining<UpdateAthleteProfileValidator>()
    .AddValidatorsFromAssemblyContaining<PlannedWorkoutRequestValidator>();

builder.Services.AddIdentityApiEndpoints<User>()
    .AddEntityFrameworkStores<ProfileDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services.AddAuthorization();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IEventPublisher, InProcessEventPublisher>();
builder.Services.AddScoped<ZoneSetLookup>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddSingleton<IFitParser, FitParser>();
builder.Services.AddHostedService<ImportWorker>();
builder.Services.AddScoped<IEventHandler<ActivityParsed>, ActivityParsedHandler>();
builder.Services.AddScoped<IAthleteMetricsProvider, AthleteMetricsProvider>();
builder.Services.AddScoped<IActivityHistory, ActivityHistory>();
builder.Services.AddScoped<ActivityLoadCalculator>();
builder.Services.AddScoped<IEventHandler<ActivityStored>, ActivityStoredHandler>();
builder.Services.AddSingleton<RecalculationQueue>();
builder.Services.AddScoped<IEventHandler<AthleteMetricsChanged>, AthleteMetricsChangedHandler>();
builder.Services.AddHostedService<LoadRecalculationWorker>();
builder.Services.AddScoped<IEventHandler<ActivityStored>, ActivityStoredRouteHandler>();
builder.Services.AddScoped<IActivityLookup, ActivityLookup>();

// Training plan (Phase 3a).
builder.Services.AddScoped<AthleteDays>();
builder.Services.AddScoped<IEventHandler<ActivityStored>, ActivityStoredPlanHandler>();

// Strava sync (Phase 2). Without Strava:ClientId/ClientSecret the endpoints say "not configured".
builder.Services.Configure<StravaOptions>(builder.Configuration.GetSection(StravaOptions.SectionName));
builder.Services.AddSingleton<StravaRateLimit>();
builder.Services.AddHttpClient<StravaClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<OAuthState>();
builder.Services.AddScoped<StravaTokenService>();
builder.Services.AddScoped<StravaSyncService>();
builder.Services.AddSingleton<StravaSyncQueue>();
builder.Services.AddHostedService<StravaSyncWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DatabaseMigrator.MigrateAllAsync(app.Services);

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

app.MapGroup("/api/auth").MapIdentityApi<User>();

var api = app.MapGroup("/api").RequireAuthorization();

api.MapPost("/auth/logout", async (SignInManager<User> signInManager) =>
{
    await signInManager.SignOutAsync();
    return TypedResults.NoContent();
});

api.MapGet("/me", (ClaimsPrincipal user) => TypedResults.Ok(new
{
    Id = user.FindFirstValue(ClaimTypes.NameIdentifier),
    Email = user.FindFirstValue(ClaimTypes.Email),
}));
api.MapProfileEndpoints();
api.MapZoneEndpoints();
api.MapImportEndpoints();
api.MapActivityEndpoints();
api.MapAnalyticsEndpoints();
api.MapMapEndpoints();
api.MapStravaEndpoints();
api.MapPlanningEndpoints();
app.Map("/api/{**rest}", () => TypedResults.NotFound());

app.MapFallbackToFile("index.html");

app.Logger.LogInformation("Starting TrainLab in {Environment}", app.Environment.EnvironmentName);
app.Run();