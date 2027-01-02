using Marilog.Application;
using Marilog.Application.Services.ApplicationServices.Licensing;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Contracts.Options;
using Marilog.Infrastructure;
using Marilog.Infrastructure.DataAccess.ContextDb;
using Marilog.Infrastructure.Helpers.Seeding;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Infrastructure.Models.Identity;
using Marilog.Presentation.Claude;
using Marilog.Presentation.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

namespace Marilog.Presentation
{
    /// <summary>
    /// Everything Program.cs did, as one method, so the same API runs in two places:
    /// the server (Program.Main) and Marilog Personal (inside the desktop program).
    /// Nothing here differs between them; only the builder's settings do.
    /// </summary>
    public static class MarilogApiHost
    {
        /// <param name="frontend">Optional: serves the web pages from the same address (Personal).
        /// Runs before authentication, so the pages load before sign-in.</param>
        public static WebApplication Build(WebApplicationBuilder builder, Action<WebApplication>? frontend = null)
        {
            builder.Host.ConfigureSerilog();
            builder.Services
                .AddInfrastructure(builder.Configuration)
                .AddApplication()
                .AddApiServices();
            // A failing background job (map tiles, OCR, notifications) must never stop the whole API.
            builder.Services.Configure<HostOptions>(o =>
                o.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);
            builder.Services
                .AddAuthentication(IdentityConstants.ApplicationScheme)
                .AddIdentityCookies();
            // The personal keys of "Marilog for Claude" (off until a super admin turns it on).
            builder.Services.AddClaude();

            builder.Services
                .AddIdentityCore<User>(options =>
                {
                    options.Password.RequiredLength = 4;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                })
                .AddEntityFrameworkStores<MarilogContext>()
                .AddSignInManager();
            builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(10));
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "Marilog.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                // A request with a Claude key signs in with the key; every other request with the cookie.
                options.ForwardDefaultSelector = ctx =>
                    ctx.Request.Headers.Authorization.ToString().StartsWith("Bearer mlg_")
                        ? ClaudeKeyHandler.SchemeName
                        : null;
                // Marilog Personal: the sign-in survives closing the program (a persistent cookie, same
                // 8-hour sliding life). The server keeps a browser-session cookie.
                if (builder.Configuration["Auth:StaySignedIn"] == "true")
                {
                    options.Events.OnSigningIn = ctx =>
                    {
                        ctx.Properties.IsPersistent = true;
                        return Task.CompletedTask;
                    };
                }

                options.Events.OnRedirectToLogin = ctx =>
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = ctx =>
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

            builder.Services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build())
                .AddPolicy(AuthPolicies.SuperAdmin, p => p
                .RequireAuthenticatedUser()
                .AddRequirements(new SuperAdminRequirement()));

            builder.Services.AddScoped<IAuthorizationHandler, SuperAdminHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
            builder.Services.AddScoped<UserPermissionReader>();
            var dataProtection = builder.Services.AddDataProtection()
                    .SetApplicationName("Marilog");

            var keysPath = builder.Configuration["DataProtection:KeysPath"];
            if (!string.IsNullOrWhiteSpace(keysPath))
                dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
            builder.Services.AddControllers(options =>
            {
                options.Conventions.Add(new PermissionConvention());
                options.Filters.Add<ApiErrorResultFilter>();
            });
            builder.Services.AddModelStateValidationHandler();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowClient", policy =>
                {
                    if (builder.Environment.IsDevelopment())
                    {
                        // Development: اقبل أي origin
                        policy
                            .SetIsOriginAllowed(_ => true)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .AllowCredentials();
                    }
                    else
                    {
                        // Production: محدد
                        var urls = builder.Configuration
                            .GetSection("Urls")
                            .Get<UrlsOptions>()
                            ?? throw new InvalidOperationException("Urls configuration is missing.");

                        policy
                            .WithOrigins(urls.Frontend.TrimEnd('/'))
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .AllowCredentials();
                    }
                });
            });

            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<MarilogContext>();
                AuditEntityTypes.ValidateAll(db);
                db.Database.Migrate();
                // Fresh install = no users yet (checked before the admin is created).
                var isFreshDatabase = !db.Users.Any();
                IdentitySeeder.SeedAdminAsync(scope.ServiceProvider, builder.Configuration).GetAwaiter().GetResult();
                if (isFreshDatabase)
                    DataSeeder.SeedAsync(scope.ServiceProvider, DataSeeder.Folder(app.Environment.ContentRootPath)).GetAwaiter().GetResult();
                scope.ServiceProvider.GetRequiredService<LicenseService>().LoadAsync().GetAwaiter().GetResult();
            }
            using (var scope = app.Services.CreateScope())
            {
                var currencyService = scope.ServiceProvider.GetRequiredService<ICurrencyService>();
                currencyService.EnsureBaseCurrencyAsync().GetAwaiter().GetResult();
            }
            app.UseCors("AllowClient");
            app.UseErrorHandler();
            app.UseSerilogRequestLogging(opts =>
            {
                opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.000}ms | User: {UserName}";
                opts.EnrichDiagnosticContext = (diag, ctx) =>
                    diag.Set("UserName", ctx.User?.Identity?.Name ?? "Anonymous");
                // Map tiles load in hundreds per screen: keep them out of the log files.
                opts.GetLevel = (ctx, _, ex) =>
                    Middlewares.ErrorHandler.ErrorHandlerMiddleware.IsClientCancel(ctx, ex) ? LogEventLevel.Debug
                        : ex is not null || ctx.Response.StatusCode >= 500 ? LogEventLevel.Error
                        : ctx.Request.Path.StartsWithSegments("/api/map-tiles") ? LogEventLevel.Verbose
                        : LogEventLevel.Information;
            });
            // In every program (Visual Studio, Server, Personal): the API page at /swagger.
            app.UseSwagger();
            app.UseSwaggerUI();

            // Development only: Marilog Server sends HTTP to its own HTTPS name (Marilog.Server/Program.cs).
            if (app.Environment.IsDevelopment())
                app.UseHttpsRedirection();

            frontend?.Invoke(app);

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseLicenseGuard();

            app.MapControllers();

            return app;
        }
    }
}