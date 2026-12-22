using Marilog.LicenseServer.Cli;
using Marilog.LicenseServer.Components;
using Marilog.LicenseServer.Controllers;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Interfaces;
using Marilog.LicenseServer.Services;
using Marilog.LicenseServer.Services.Email;
using Marilog.LicenseServer.Services.Https;
using Marilog.LicenseServer.Services.Site;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using MudBlazor.Services;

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
var dbFolder = Path.GetDirectoryName(Path.GetFullPath(new SqliteConnectionStringBuilder(connectionString).DataSource))
    ?? builder.Environment.ContentRootPath;
Directory.CreateDirectory(dbFolder);

builder.Services.AddDbContextFactory<LicenseDbContext>(options => options.UseSqlite(connectionString));

// Keys for the cookies and the encrypted email settings, kept next to the database:
// sign-ins and the email password survive a restart.
builder.Services.AddDataProtection()
    .SetApplicationName("Marilog.LicenseServer")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dbFolder, "keys")));

// ── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<LicenseSigner>();
builder.Services.AddScoped<IClientApiService, ClientApiService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddSingleton<EmailSettingsStore>();
builder.Services.AddSingleton<SiteSettingsStore>();
builder.Services.AddScoped<IEmailSender, EmailSender>();
builder.Services.AddScoped<IReleaseService, ReleaseService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

// HTTPS addresses for Marilog Server (wka-ocean.marilog.app): DNS in Cloudflare, certificates from Let's Encrypt.
// The Cloudflare token is a secret: User Secrets on this PC, the variable Https__CloudflareToken on the server.
var httpsSettings = builder.Configuration.GetSection("Https").Get<HttpsSettings>() ?? new HttpsSettings();
httpsSettings.AccountKeyFile = Path.Combine(dbFolder, "acme-account.pem");
builder.Services.AddSingleton(httpsSettings);
builder.Services.AddHttpClient<CloudflareDns>(client => client.BaseAddress = new Uri("https://api.cloudflare.com/client/v4/"));
builder.Services.AddScoped<AcmeCertificates>();
builder.Services.AddHostedService<CertificateJob>();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddControllers();

builder.Services.AddCascadingAuthenticationState();
var securePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    // The control panel (you).
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "MarilogLicense";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = securePolicy;
    })
    // The portal (customers): a separate cookie, never valid on the control panel.
    .AddCookie(CustomerAuth.Scheme, options =>
    {
        options.LoginPath = "/portal/login";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.Name = "MarilogCustomer";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;   // links from emails keep the customer signed in
        options.Cookie.SecurePolicy = securePolicy;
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

// A wrong address shows the "Page not found" page.
app.UseStatusCodePagesWithReExecute("/not-found");
app.Use((context, next) =>
{
    // Pages opened in a browser only: the programs (/api, /updates) and the forms keep the plain status code.
    if (!HttpMethods.IsGet(context.Request.Method)
        || context.Request.Path.StartsWithSegments("/api")
        || context.Request.Path.StartsWithSegments("/updates"))
        context.Features.Get<IStatusCodePagesFeature>()!.Enabled = false;
    return next(context);
});

// Public update feed for the Velopack programs: /updates/{Product}/releases.win.json + .nupkg files.
var releasesRoot = ReleaseService.RootFolder(app.Configuration, app.Environment);
Directory.CreateDirectory(releasesRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(releasesRoot),
    RequestPath = "/updates",
    ServeUnknownFileTypes = true   // .nupkg has no registered content type
});

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllers();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();