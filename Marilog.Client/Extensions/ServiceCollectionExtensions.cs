using Marilog.Client.Interfaces;
using Marilog.Client.Services.Audit;
using Marilog.Client.Services.Claude;
using Marilog.Client.Services.DataManagment;
using Marilog.Client.Services.EmailNotification;
using Marilog.Client.Services.FunctionaltyServices;
using Marilog.Client.Services.LaytimeServices;
using Marilog.Client.Services.License;
using Marilog.Client.Services.Logging;
using Marilog.Client.Services.NotifiServices;
using Marilog.Client.Services.SystemServices;
using Marilog.Client.Services.UiServices;
using Marilog.Client.Services.UserIdenty;
using Marilog.Client.Services.VesselPosition;
using Marilog.Contracts.Interfaces.DataManagment;
using Marilog.Contracts.Interfaces.FrontendServices;
using Marilog.Contracts.Interfaces.LogService;
using Marilog.Contracts.Interfaces.NotifiServices;
using Marilog.Contracts.Interfaces.Services.AuditLog;
using Marilog.Contracts.Interfaces.Services.CharterLaytimeServices;
using Marilog.Contracts.Interfaces.Services.Claude;
using Marilog.Contracts.Interfaces.Services.EmailNotificationConfig;
using Marilog.Contracts.Interfaces.Services.FunctionaltyServices;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Contracts.Interfaces.Services.UserIdenty;
using Marilog.Contracts.Interfaces.Services.VesselPositions;
using Microsoft.Extensions.DependencyInjection;

namespace Marilog.Client.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddMarilogClientService(this IServiceCollection services)
        {
           
            //===system============================================================
            services.AddScoped<ICompanyService, CompanyService>();
            services.AddScoped<IShareholdingService, ShareholdingService>();
            services.AddScoped<IManagementAgreementService, ManagementAgreementService>();
            services.AddScoped<ICompanyResultService, CompanyResultService>();
            services.AddScoped<IDistributionService, DistributionService>();
            services.AddScoped<IContractService, ContractService>();
            services.AddScoped<IContractTypeService, ContractTypeService>();
            services.AddScoped<IDocumentGroupService, DocumentGroupService>();
            services.AddScoped<ICalendarService, CalendarService>();
            services.AddScoped<IReminderService, ReminderService>();
            services.AddScoped<IContractRoleService, ContractRoleService>();
            services.AddScoped<ICountryService, CountryService>();
            services.AddScoped<ICrewContractService, CrewContractService>();
            services.AddScoped<ICrewPayrollService, CrewPayrollService>();
            services.AddScoped<ICurrencyService, CurrencyService>();
            services.AddScoped<IDocumentService, DocumentService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IDocumentTypeService, DocumentTypeService>();
            services.AddScoped<IOfficeService, OfficeService>();
            services.AddScoped<IOperationsDashboardService, OperationsDashboardService>();
            services.AddScoped<IOwnerDashboardService, OwnerDashboardService>();
            services.AddScoped<IPersonService, PersonService>();
            services.AddScoped<IPortService, PortService>();
            services.AddScoped<IRankService, RankService>();
            services.AddScoped<IReportsService, ReportsService>();
            services.AddScoped<ISwiftTransferService, SwiftTransferService>();
            services.AddScoped<IVesselService, VesselService>();
            services.AddScoped<IVoyageService, VoyageService>();
            services.AddScoped<IStoredFileService, StoredFileService>();
            services.AddScoped<IBillOfLadingService, BillOfLadingService>();
            services.AddScoped<IBankService, BankService>();
            services.AddScoped<ICargoTypeService, CargoTypeService>();
            services.AddScoped<IVesselTypeService, VesselTypeService>();
            services.AddScoped<IShipUnlockService, ShipUnlockService>();
            services.AddScoped<ILicenseService, LicenseService>();
            services.AddScoped<ICommentService, CommentService>();
            services.AddScoped<IDocumentTemplateService, DocumentTemplateService>();
            services.AddScoped<IRecordLinkService, RecordLinkService>();
            //=====frontend================================================================
            //---Notifi------------------------------------
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<INavigationService, NavigationService>();
            services.AddScoped<IAppThemeService, AppThemeService>();
            //=====functionalty services===================================================
            services.AddScoped<IPdfFileGeneratorService, PdfFileGeneratorService>();

            //===Logging=========
            services.AddScoped<ILogReaderService, LogReaderService>();


            //==Backup====================
            services.AddScoped<IFullBackupService, FullBackupService>();
            services.AddScoped<IBackupJobService, BackupJobService>();

            //==EmailNotificationConfigServices==================
            services.AddScoped<INotificationSenderEmailSettingsStore, JsonNotificationSenderEmailSettingsStore>();
            services.AddScoped<INotificationSchedule, NotificationSchedule>();


            //==Laytime=======================================
            services.AddScoped<ICharterTermsService, CharterTermsService>();
            services.AddScoped<ILaytimeCalculationService, LaytimeCalculationService>();
            services.AddScoped<ISofEventService, SofEventService>();
            services.AddScoped<ILaytimeExceptionService, LaytimeExceptionService>();
            services.AddScoped<ILaytimeQueryService, LaytimeQueryService>();
            services.AddScoped<ILaytimeReportService, LaytimeReportService>();

            //==vesselFinder=================================
            services.AddScoped<IVesselPositionService, VesselPositionService>();

            //=== Certificate==========================
            services.AddScoped<IVesselCertificateService, VesselCertificateService>();
            services.AddScoped<IPersonCertificateService, PersonCertificateService>();
            //===Weather ====================================
            services.AddScoped<IWeatherService, WeatherService>();

            //===Audit=======================================
            services.AddScoped<IAuditLogService, AuditLogService>();


            //===Auth========================================
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserManagementService, UserManagementService>();
            services.AddScoped<IRoleManagementService, RoleManagementService>();
            services.AddScoped<IClaudeConnectionService, ClaudeConnectionService>();

            //---Inbox Entry----------------------------------
            services.AddScoped<IInboxService, InboxService>();



            return services;
        }
    }
}
