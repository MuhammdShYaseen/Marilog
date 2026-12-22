using Marilog.Contracts.DTOs.ClaudeDTOs;

namespace Marilog.Contracts.Interfaces.Services.Claude
{
    /// <summary>The personal key that lets Claude work in Marilog as the signed-in user.</summary>
    public interface IClaudeConnectionService
    {
        Task<ClaudeConnectionResponse> GetAsync(CancellationToken ct = default);

        /// <summary>Super admin only.</summary>
        Task SetEnabledAsync(bool enabled, CancellationToken ct = default);

        /// <summary>Creates the user's key. An earlier key stops working.</summary>
        Task<ClaudeKeyResponse> CreateKeyAsync(CancellationToken ct = default);

        Task RevokeKeyAsync(CancellationToken ct = default);
    }
}
