namespace Marilog.Contracts.DTOs.ClaudeDTOs
{
    /// <summary>What the Connect Claude page shows to the signed-in user.</summary>
    /// <param name="Enabled">The super admin's switch. Off in a new installation.</param>
    /// <param name="DownloadUrl">The installation file for Claude. Null when this build does not have it.</param>
    /// <param name="KeyCreatedAtUtc">Null when the user has no working key.</param>
    /// <param name="LastUsedAtUtc">When Claude last used the key. Null when it has not since Marilog started.</param>
    public sealed record ClaudeConnectionResponse(
        bool Enabled, string? DownloadUrl, DateTime? KeyCreatedAtUtc, DateTime? LastUsedAtUtc);

    /// <summary>A new key. Returned once: only its hash is stored.</summary>
    public sealed record ClaudeKeyResponse(string Key);

    public sealed record SetClaudeEnabledRequest(bool Enabled);
}
