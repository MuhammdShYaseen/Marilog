using Marilog.Contracts.Interfaces.Services.Claude;
using Microsoft.AspNetCore.Authentication;

namespace Marilog.Presentation.Claude
{
    public static class ClaudeServiceCollectionExtensions
    {
        /// <summary>"Marilog for Claude": the same in every program (Visual Studio, Server, Personal).</summary>
        public static IServiceCollection AddClaude(this IServiceCollection services)
        {
            services.AddSingleton<ClaudeSettingsStore>();
            services.AddScoped<ClaudeKeys>();
            services.AddSingleton<ApiDocs>();
            services.AddScoped<IClaudeConnectionService, ClaudeConnectionService>();

            // An extra scheme next to the sign-in cookie, which stays the default.
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, ClaudeKeyHandler>(ClaudeKeyHandler.SchemeName, null);

            return services;
        }
    }
}
