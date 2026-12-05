using Marilog.Application.EventHandlers;
using Marilog.Application.Interfaces.Ai;
using Marilog.Application.Interfaces.DataManagment;
using Marilog.Application.Interfaces.DocumentExtraction;
using Marilog.Application.Interfaces.DocumentTemplates;
using Marilog.Application.Interfaces.Encryption;
using Marilog.Application.Interfaces.Events;
using Marilog.Application.Interfaces.Licensing;
using Marilog.Application.Interfaces.MapTiles;
using Marilog.Application.Interfaces.OnlineCurrencyRate;
using Marilog.Application.Interfaces.UserIdentity;
using Marilog.Application.Interfaces.VesselPosition;
using Marilog.Application.Interfaces.Weather;
using Marilog.Application.Options;
using Marilog.Application.Services.ApplicationServices.Encryption;
using Marilog.Application.Services.ApplicationServices.VesselPositions;
using Marilog.Contracts.Interfaces.DataManagment;
using Marilog.Contracts.Interfaces.LogService;
using Marilog.Contracts.Interfaces.Services.AuditLog;
using Marilog.Contracts.Interfaces.Services.EmailNotificationConfig;
using Marilog.Contracts.Interfaces.Services.FunctionaltyServices;
using Marilog.Contracts.Interfaces.Services.Infrastructure;
using Marilog.Contracts.Interfaces.Services.UserIdenty;
using Marilog.Contracts.Interfaces.Services.VesselPositions;
using Marilog.Contracts.Options;
using Marilog.Domain.Events;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Infrastructure.BackgroundServices;
using Marilog.Infrastructure.DataAccess.ContextDb;
using Marilog.Infrastructure.DataAccess.Interceptors;
using Marilog.Infrastructure.Dispatchers;
using Marilog.Infrastructure.Interfaces.EmailNotification;
using Marilog.Infrastructure.Models.Weather;
using Marilog.Infrastructure.Persistence;
using Marilog.Infrastructure.Repositories;
using Marilog.Infrastructure.Services;
using Marilog.Infrastructure.Services.Ai;
using Marilog.Infrastructure.Services.Audit;
using Marilog.Infrastructure.Services.DataBackup;
using Marilog.Infrastructure.Services.DocumentExtraction;
using Marilog.Infrastructure.Services.EmailNotification;
using Marilog.Infrastructure.Services.Licensing;
using Marilog.Infrastructure.Services.MapTiles;
using Marilog.Infrastructure.Services.OnlineCurrencyProvider;
using Marilog.Infrastructure.Services.Qpdf;
using Marilog.Infrastructure.Services.UserIdenty;
using Marilog.Infrastructure.Services.VesselPositions;
using Marilog.Infrastructure.Services.Weather;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;


namespace Marilog.Infrastructure
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // ── DbContext ─────────────────────────────────────────────────────────
            services.AddScoped<AuditSaveChangesInterceptor>();

            services.AddDbContext<MarilogContext>((sp, options) =>
                options.UseSqlServer(
                        configuration.GetConnectionString("DefaultConnection"),
                        sql => sql
                            .MigrationsAssembly("Marilog.Infrastructure")
                            .EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null))
                    .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));

            // ──Repository — covers all Aggregate Roots ───────────────────
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IAuditLogRepository, AuditLogRepository>();
            services.AddScoped<IProductLicenseRepository, ProductLicenseRepository>();
            services.AddScoped<ILogReaderService, LogReaderService>();
            services.AddScoped<INotificationRepository, NotificationRepository>();

            //-------encrption------------------
            services.AddScoped<ISecretEncryptionService>(_ =>
            {
                var key = configuration["Encryption:Key"]
                    ?? throw new InvalidOperationException(
                        "Encryption:Key is missing.");

                return new SecretEncryptionService(key);
            });
            //Event Dispatcher
            services.AddSingleton<InMemoryEventDispatcher>();

            services.AddSingleton<IEventDispatcher>(sp => sp.GetRequiredService<InMemoryEventDispatcher>());

            //Background
            services.AddHostedService<DomainEventProcessor>();

            //Event Handlers
            services.AddScoped<IEventHandler<StoredFileOcrRequestedEvent>, StoredFileOcrRequestedEventHandler>();

            //Local Storg
            services.AddSingleton<IFileStorageProvider, LocalFileStorageProvider>();

            //options
            services.Configure<UrlsOptions>(configuration.GetSection("Urls"));

            //backup
            services.AddScoped<IDatabaseBackupService>(sp =>
            {
                var provider = configuration["Database:Provider"];
                return provider switch
                {
                    "SqlServer" => ActivatorUtilities.CreateInstance<SqlServerBackupService>(sp),
                    //"PostgreSql" => ActivatorUtilities.CreateInstance<PostgreSqlBackupService>(sp),
                    _ => throw new NotSupportedException($"Provider not supported: {provider}")
                };
            });

            services.AddSingleton<IFileStorageBackupService, FileStorageBackupService>();
            services.AddScoped<ISchemaVersionProvider, EfCoreSchemaVersionProvider>();
            services.AddScoped<IFullBackupService, FullBackupService>();

            //=====Email=====================================================================
            


            //=====OCR========================================================================
            services.AddOcr(configuration);

            //=====EmailNotificationConfig====================================================
            services.AddScoped<INotificationSenderEmailSettingsStore, JsonNotificationSenderEmailSettingsStore>();
            services.AddScoped<INotificationEmailSender, NotificationEmailSender>();
            services.AddScoped<INotificationSchedule, NotificationSchedule>();
            services.AddSingleton<INotificationScheduleChangeNotifier, NotificationScheduleChangeNotifier>();
            services.AddHostedService<NotificationDigestJob>();
            services.AddHostedService<AuditNotificationJob>();

            //===VesselFinder===================================================================
            services.AddMemoryCache();

            services.AddHttpClient<IVesselPositionProvider, VesselFinderPositionProvider>(c =>
            {
                c.BaseAddress = new Uri("https://www.vesselfinder.com/");
                c.Timeout = TimeSpan.FromSeconds(15);
                c.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36");
            });

            services.AddScoped<IVesselPositionService, VesselPositionService>();



            //====Weather=========================================================================
            services.Configure<OpenMeteoOptions>(configuration.GetSection(OpenMeteoOptions.SectionName));
            services.AddHttpClient<IWeatherProvider, OpenMeteoWeatherProvider>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Marilog/1.0");
            });

            

            //=======Map=============================================================================
            services.Configure<MapTileOptions>(configuration.GetSection(MapTileOptions.SectionName));
            services.AddSingleton<IMapTileStore, FileSystemMapTileStore>();
            services.AddSingleton<IMapTileSource, HttpMapTileSource>();
            services.AddHttpClient(HttpMapTileSource.HttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Marilog/1.0");
            });
            services.AddHostedService<MapTileSeeder>();


            //======Licensing=========================================================================
            services.AddHttpClient<ILicenseServerClient, LicenseServerClient>(client =>
            {
                var url = configuration["Licensing:ServerUrl"];
                if (!string.IsNullOrWhiteSpace(url))
                    client.BaseAddress = new Uri(url.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(20);
            });
            services.AddHostedService<LicenseRefreshJob>();

            //======UserIdenty=======================================================================
            services.AddHttpContextAccessor();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserManagementService, UserManagementService>();
            services.AddScoped<IRoleManagementService, RoleManagementService>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddSingleton<IAuditSettingsStore, JsonAuditSettingsStore>();


            //=====Qpdf==============================================================================
            services.AddScoped<IPdfFileGeneratorService, PdfFileGeneratorService>();
            services.AddSingleton<IDocumentTemplateRenderer, DocumentTemplateRenderer>();


            //====ExchangeOnlineService==============================================================
            services.Configure<ExchangeRatesOptions>(configuration.GetSection(ExchangeRatesOptions.SectionName));
            services.AddHttpClient<IExchangeRateProvider, OpenExchangeRatesProvider>((sp, http) =>
            {
                var options = sp.GetRequiredService<IOptions<ExchangeRatesOptions>>().Value;

                if (!string.IsNullOrWhiteSpace(options.BaseUrl))
                    http.BaseAddress = new Uri(options.BaseUrl);

                if (!string.IsNullOrWhiteSpace(options.AppId))
                    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Token", options.AppId);

                http.Timeout = TimeSpan.FromSeconds(30);
            });


            //====Document Extraction=============================================================
            services.AddSingleton<IPdfWordReader, PdfPigWordReader>();


            //========Ai==========================================================================
            //====AI Providers======================================================================
            services.AddHttpClient<IAiProviderClient, AiProviderClient>(c => c.Timeout = TimeSpan.FromSeconds(120));

            return services;


        }
    }
}
