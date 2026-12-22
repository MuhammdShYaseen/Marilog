namespace Marilog.Contracts.DTOs.ClaudeDTOs
{
    /// <summary>What the Connect Claude page shows to the signed-in user.</summary>
    /// <param name="Enabled">The super admin's switch. Off in a new installation.</param>
    /// <param name="Address">This Marilog's address, for "Marilog for Claude".</param>
    /// <param name="KeyCreatedAtUtc">Null when the user has no working key.</param>
    public sealed record ClaudeConnectionResponse(bool Enabled, string Address, DateTime? KeyCreatedAtUtc);

    /// <summary>A new key. Returned once: only its hash is stored.</summary>
    public sealed record ClaudeKeyResponse(string Key);

    public sealed record SetClaudeEnabledRequest(bool Enabled);
}
