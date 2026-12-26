using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using System.Threading.RateLimiting;
using Nafas.Data;
using Nafas.Authentication;
using Nafas.Filters;
using Nafas.Middleware;
using Nafas.Services.LocalAi;
using Nafas.Services.AiDevelopment;
using Nafas.Services.SafetyWorkflow;

var provisionAdmin = args.Contains("--provision-admin", StringComparer.OrdinalIgnoreCase);
var provisionAdminStaff = args.Contains("--provision-admin-staff", StringComparer.OrdinalIgnoreCase);
var seedDemo = args.Contains("--seed-demo", StringComparer.OrdinalIgnoreCase);
var recoverTherapistAdmin = args.Contains("--recover-therapist-demo-admin", StringComparer.OrdinalIgnoreCase);
if (recoverTherapistAdmin && (seedDemo || provisionAdmin || provisionAdminStaff))
{
    Console.Error.WriteLine("Recovery cannot be combined with provisioning.");
    Environment.ExitCode = 2;
    return;
}
if (provisionAdmin && provisionAdminStaff)
{
    Console.Error.WriteLine("Choose only one Admin provisioning command at a time.");
    Environment.ExitCode = 2;
    return;
}

var webArgs = args.Where(argument =>
    !string.Equals(argument, "--recover-therapist-demo-admin", StringComparison.OrdinalIgnoreCase) &&
    !string.Equals(argument, "--seed-demo", StringComparison.OrdinalIgnoreCase) &&
    !string.Equals(argument, "--provision-admin", StringComparison.OrdinalIgnoreCase) &&
    !string.Equals(argument, "--provision-admin-staff", StringComparison.OrdinalIgnoreCase)).ToArray();
var builder = WebApplication.CreateBuilder(webArgs);
if (recoverTherapistAdmin) builder.Logging.ClearProviders();
if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("NafasDemo"))
{
    builder.Configuration.AddJsonFile(Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", ".local", "livekit", "nafas.local.json")), optional: true, reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables();
}

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<SafetyWorkflowGate>();
builder.Services.AddSingleton<SafetyEventTokens>();

var nafasConnection = builder.Configuration.GetConnectionString("NafasConnection")
    ?? throw new InvalidOperationException("Connection string 'NafasConnection' was not found.");
var databaseName = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(nafasConnection).InitialCatalog;
var demoEnvironment = builder.Environment.IsEnvironment("NafasDemo");
var demoMode = builder.Configuration["Payment:Mode"] == "Demo";
var therapistSandbox = builder.Configuration.GetValue<bool>("NafasDemo:TherapistSandbox");
var legacyDemoName = databaseName.Equals(DemoPaymentOperations.DatabaseName, StringComparison.OrdinalIgnoreCase);
var therapistDemoName = databaseName.Equals(DemoDatabasePolicy.TherapistDatabase, StringComparison.OrdinalIgnoreCase);
if (recoverTherapistAdmin && (!demoEnvironment || !demoMode || !therapistSandbox || !therapistDemoName))
    throw new InvalidOperationException("Recovery is restricted to the isolated therapist demo.");
if (demoEnvironment != demoMode || demoEnvironment != (legacyDemoName || therapistDemoName) ||
    therapistSandbox != therapistDemoName ||
    (therapistSandbox && !DemoDatabasePolicy.IsTherapistConnection(nafasConnection)))
    throw new InvalidOperationException("Demo mode requires an explicitly approved demo database and environment.");
if (!demoMode && builder.Configuration["Payment:Mode"] is not (null or "Real" or "Disabled"))
    throw new InvalidOperationException("Unsupported payment mode.");
builder.Services.AddDbContext<NafasDbContext>(options =>
    options.UseSqlServer(nafasConnection));

builder.Services.AddScoped<NafasCookieEvents>();
builder.Services.AddSingleton<MediaAccessGate>();
builder.Services.AddHttpClient("LiveKit", client => client.Timeout = TimeSpan.FromSeconds(8));
builder.Services.AddOllamaFoundation(builder.Configuration);
var personalAiGate = new PersonalAiDevelopmentGate(builder.Environment, builder.Configuration, nafasConnection);
var journalAiGate = new JournalAiDevelopmentGate(builder.Environment, builder.Configuration, nafasConnection);
var demoAiGate = new DemoAiDevelopmentGate(builder.Environment, builder.Configuration, nafasConnection);
builder.Services.AddSingleton(personalAiGate);
builder.Services.AddSingleton(journalAiGate);
builder.Services.AddSingleton(demoAiGate);
var aiGuard = demoAiGate.Guard ?? personalAiGate.Guard ?? journalAiGate.Guard;
if (aiGuard is not null)
{
    builder.Services.AddSingleton(aiGuard);
    builder.Services.AddSingleton<AiInFlight>();
    builder.Services.AddScoped<AiDevelopmentCoordinator>();
}
builder.Services.AddScoped<MediaRoomOperations>();
// Opt in only for the verified therapist demo. Media operations retain their
// existing provider, authorization and database checks.
var demoMediaCoexistence = builder.Configuration.GetValue<bool>("DemoAiDevelopment:EnableLocalMediaCoexistence");
if (demoMediaCoexistence && (!demoAiGate.Enabled || !therapistSandbox || !demoEnvironment || !demoMode ||
    !builder.Configuration.GetValue<bool>("LiveKit:Enabled")))
    throw new InvalidOperationException("AI and media coexistence requires the isolated therapist demo.");
var safetyIsolated = builder.Configuration.GetValue<bool>("SafetyWorkflow:Enabled") && !therapistSandbox;
if (!safetyIsolated && (aiGuard is null || demoMediaCoexistence)) builder.Services.AddHostedService<MediaRecoveryWorker>();
if (safetyIsolated) builder.Services.AddDataProtection().SetApplicationName("Nafas.Safety.Synthetic");
builder.Services.AddScoped<AdminPermissionFilter>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = safetyIsolated ? "Nafas.Auth.SafetySynthetic" : therapistSandbox ? "Nafas.Auth.TherapistDemo" : "Nafas.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;
        options.EventsType = typeof(NafasCookieEvents);
    });
if (therapistSandbox)
{
    // Tickets issued for another database must never authenticate sandbox users.
    builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
        .Configure<IDataProtectionProvider>((options, provider) =>
            options.DataProtectionProvider = provider.CreateProtector("Nafas.TherapistDemo.Auth.v1"));
}
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    if (safetyIsolated) options.Cookie.Name = "Nafas.Antiforgery.SafetySynthetic";
    else if (therapistSandbox) options.Cookie.Name = "Nafas.Antiforgery.TherapistDemo";
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("safety", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("register", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10, Window = TimeSpan.FromMinutes(15), QueueLimit = 0, AutoReplenishment = true
            }));
    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
// Crisis guidance is returned before acquiring this limiter.
builder.Services.AddSingleton<PartitionedRateLimiter<HttpContext>>(_ =>
    PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
            })));

var app = builder.Build();
if (app.Services.GetRequiredService<SafetyWorkflowGate>().Enabled)
{
    await using var safetyScope = app.Services.CreateAsyncScope();
    await safetyScope.ServiceProvider.GetRequiredService<SafetyWorkflowGate>().VerifyAsync(safetyScope.ServiceProvider.GetRequiredService<NafasDbContext>());
}

if (therapistSandbox)
{
    await using var scope = app.Services.CreateAsyncScope();
    await DemoDatabasePolicy.VerifyTherapistTargetAsync(scope.ServiceProvider.GetRequiredService<NafasDbContext>());
}

if (aiGuard is not null)
{
    if (seedDemo || provisionAdmin || provisionAdminStaff || recoverTherapistAdmin)
        throw new InvalidOperationException("Provisioning is unavailable on the isolated AI host.");
    await using var scope = app.Services.CreateAsyncScope();
    await aiGuard.EnsureAsync(scope.ServiceProvider.GetRequiredService<NafasDbContext>());
}

if (recoverTherapistAdmin)
{
    try { Environment.ExitCode = await TherapistDemoAdminRecovery.RunAsync(app.Services); }
    finally { await app.DisposeAsync(); }
    return;
}

if (seedDemo)
{
    if (provisionAdmin || provisionAdminStaff) { Environment.ExitCode = 2; return; }
    Environment.ExitCode = await DemoSeedCommand.RunAsync(app.Services, app.Environment, app.Configuration);
    await app.DisposeAsync();
    return;
}

if (provisionAdmin || provisionAdminStaff)
{
    try
    {
        Environment.ExitCode = provisionAdmin
            ? await AdminProvisioningCommand.RunAsync(app.Services)
            : await AdminStaffProvisioningCommand.RunAsync(app.Services);
    }
    finally
    {
        await app.DisposeAsync();
    }
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<LegacyPortalPageMiddleware>();
app.UseStaticFiles();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


app.Run();
