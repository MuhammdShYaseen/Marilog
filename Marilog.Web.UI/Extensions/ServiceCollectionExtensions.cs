using Marilog.Web.UI.Auth;
using Marilog.Web.UI.Services.Implementation;
using Marilog.Web.UI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Marilog.Web.UI.Extensions
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// What the pages need, the same in every host.
        /// The host adds: the Contracts services (HTTP or in-process), the HttpClient, and the sign-in session.
        /// </summary>
        public static IServiceCollection AddMarilogWebUI(this IServiceCollection services)
        {
            // Page permissions: the same rule in every host.
            services.AddAuthorizationCore();
            services.AddSingleton<IAuthorizationPolicyProvider, PagePermissionPolicyProvider>();
            services.AddSingleton<IAuthorizationHandler, PagePermissionHandler>();
            services.AddCascadingAuthenticationState();

            services.AddScoped<IManageStoredFiles, ManageStoredFiles>();
            services.AddScoped<IManageComments, ManageComments>();
            services.AddScoped<UnreadCommentsState>();
            services.AddScoped<NotificationsState>();
            services.AddScoped<IRecordCreator, RecordCreator>();

            return services;
        }
    }
}