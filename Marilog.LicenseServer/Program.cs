using Marilog.LicenseServer.Cli;
using Marilog.LicenseServer.Components;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Endpoints;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;
using System.ComponentModel;

// ── Command-line jobs (run on the server, never from the web) ────────────────
if (args is ["generate-keys", ..])
{
    AdminCommands.GenerateKeys(args);
    return;
}
var isCreateAdmin = args is ["create-admin", ..];

var builder = WebApplication.CreateBuilder(isCreateAdmin ? [] : args);

// ── Database ─────────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("LicenseDb")
    ?? throw new InvalidOperationException("ConnectionStrings:LicenseDb is not set.");
var dbFolder = Path.GetDirectoryName(Path.GetFullPath(new SqliteConnectionStringBuilder(connectionString).DataSource));
if (!string.IsNullOrEmpty(dbFolder)) Directory.CreateDirectory(dbFolder);

builder.Services.AddDbContextFactory<LicenseDbContext>(options => options.UseSqlite(connectionString));

// ── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<LicenseSigner>();
builder.Services.AddScoped<ClientApiService>();
builder.Services.AddScoped<AdminService>();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "MarilogLicense";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
    });
builder.Services.AddAuthorization();
builder.Services.AddLicenseRateLimits();

// Behind a reverse proxy (nginx/Caddy) the real client IP comes in X-Forwarded-For.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

var app = builder.Build();

await using (var db = await app.Services.GetRequiredService<IDbContextFactory<LicenseDbContext>>().CreateDbContextAsync())
    await db.Database.MigrateAsync();

if (isCreateAdmin)
{
    await AdminCommands.CreateAdminAsync(app.Services, args);
    return;
}

// Stop now, not at the first customer, if the signing key is missing or wrong.
_ = app.Services.GetRequiredService<LicenseSigner>();

// ── Pipeline ─────────────────────────────────────────────────────────────────
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccountEndpoints();
app.MapClientApi();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();