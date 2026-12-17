using Marilog.Application.Interfaces.Licensing;
using Marilog.Contracts.DTOs.LicenseDTOs;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Licensing;

namespace Marilog.Application.Services.ApplicationServices.Licensing
{
    public sealed class LicenseService : ILicenseService
    {
        private static readonly TimeSpan RefreshEvery = TimeSpan.FromMinutes(55);

        private readonly IProductLicenseRepository _repo;
        private readonly ILicenseServerClient _server;
        private readonly LicenseGate _gate;

        public LicenseService(IProductLicenseRepository repo, ILicenseServerClient server, LicenseGate gate)
        {
            _repo = repo;
            _server = server;
            _gate = gate;
        }

        public async Task<LicenseStatusResponse> GetStatusAsync(CancellationToken ct = default)
        {
            var row = await _repo.GetAsync(ct);
            var check = _gate.Check(DateTime.UtcNow);
            var license = _gate.License;

            return new LicenseStatusResponse(
                !LicenseSwitch.RunWithoutLicense,
                license is not null,
                check.State,
                check.CanWrite,
                license?.CompanyName,
                license?.ExpiresAtUtc,
                license?.GraceDays,
                row.LastRefreshUtc,
                check.Message,
                license?.Edition,
                PrintStamp.Text);
        }

        public async Task<LicenseStatusResponse> ActivateAsync(ActivateLicenseRequest request, CancellationToken ct = default)
        {
            EnsureProtectionEnabled();
            ArgumentException.ThrowIfNullOrWhiteSpace(request.ActivationCode);

            var answer = await _server.ActivateAsync(request.ActivationCode.Trim(), ct);
            EnsureGenuine(answer.License);

            var row = await _repo.GetAsync(ct);
            row.SetActivation(answer.CompanyKey, answer.License, DateTime.UtcNow);
            await SaveAndLoadAsync(row, ct);

            return await GetStatusAsync(ct);
        }

        public async Task<LicenseStatusResponse> RefreshAsync(CancellationToken ct = default)
        {
            EnsureProtectionEnabled();

            var row = await _repo.GetAsync(ct);
            await RefreshAsync(row, ct);

            return await GetStatusAsync(ct);
        }

        // ── Used by Program.cs and LicenseRefreshJob only ────────────────────────

        /// <summary>At startup: puts the saved license into the gate.</summary>
        public async Task LoadAsync(CancellationToken ct = default)
        {
            var row = await _repo.GetAsync(ct);
            _gate.Load(row.LicenseText, row.LastSeenUtc);
        }

        /// <summary>Every hour: records that Marilog ran, and renews the license (new key each time).</summary>
        public async Task TickAsync(CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var row = await _repo.GetAsync(ct);

            row.Seen(now);
            await SaveAndLoadAsync(row, ct);   // also picks up a license that came back with a restored backup

            var due = row.LastRefreshUtc is null || now - row.LastRefreshUtc.Value >= RefreshEvery;
            if (!LicenseSwitch.RunWithoutLicense && row.CompanyKey is not null && due)
                await RefreshAsync(row, ct);
        }

        // ── Private ──────────────────────────────────────────────────────────────

        private async Task RefreshAsync(ProductLicense row, CancellationToken ct)
        {
            if (row.CompanyKey is null)
                throw new InvalidOperationException("Marilog is not activated yet. Enter the activation code first.");

            ActivateResponse answer;
            try
            {
                answer = await _server.GetLicenseAsync(row.CompanyKey, ct);
            }
            catch (LicenseKeyReplacedException)
            {
                // Another computer renewed with this key, or a new code was issued: read only from now.
                row.Deactivate();
                await SaveAndLoadAsync(row, ct);
                throw;
            }

            EnsureGenuine(answer.License);

            row.SetActivation(answer.CompanyKey, answer.License, DateTime.UtcNow);
            await SaveAndLoadAsync(row, ct);
        }

        private async Task SaveAndLoadAsync(ProductLicense row, CancellationToken ct)
        {
            await _repo.SaveChangesAsync(ct);
            _gate.Load(row.LicenseText, row.LastSeenUtc);
        }

        private static void EnsureGenuine(string licenseText)
        {
            if (LicenseCodec.ReadCompany(licenseText) is null)
                throw new InvalidOperationException(
                    "The license from the server could not be verified. This Marilog version may not match the license server.");
        }

        private static void EnsureProtectionEnabled()
        {
            if (LicenseSwitch.RunWithoutLicense)
                throw new InvalidOperationException("This Marilog build runs without a license. Nothing needs to be activated.");
        }
    }
}