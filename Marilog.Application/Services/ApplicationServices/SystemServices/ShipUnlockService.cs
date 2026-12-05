using Marilog.Application.Interfaces.Licensing;
using Marilog.Contracts.DTOs.LicenseDTOs;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Licensing;
using Marilog.Kernel.Rules;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    public class ShipUnlockService : IShipUnlockService
    {
        private readonly IProductLicenseRepository _licenseRepo;
        private readonly IRepository<Vessel> _vesselRepo;
        private readonly ILicenseServerClient _server;

        public ShipUnlockService(IProductLicenseRepository licenseRepo, IRepository<Vessel> vesselRepo,
            ILicenseServerClient server)
        {
            _licenseRepo = licenseRepo;
            _vesselRepo = vesselRepo;
            _server = server;
        }

        public async Task<ShipLicenseFileResponse> IssueShipLicenseAsync(int vesselId, CancellationToken ct = default)
        {
            var vessel = await _vesselRepo.Query().AsNoTracking()
                .Where(x => x.Id == vesselId)
                .Select(x => new { x.VesselName, x.IMONumber, OwnerName = x.Company.CompanyName })
                .FirstOrDefaultAsync(ct)
                ?? throw new KeyNotFoundException($"Vessel {vesselId} not found.");

            if (!LicenseRules.IsValidImo(vessel.IMONumber))
                throw new InvalidOperationException(
                    $"The IMO number of {vessel.VesselName} is missing or not valid. Correct it in the vessel details first.");

            var imo = LicenseRules.NormalizeImo(vessel.IMONumber);
            var row = await _licenseRepo.GetAsync(ct);
            var shipKey = ShipUnlockRules.ShipKey(row.UnlockSecret, imo);

            string license;
            if (LicenseSwitch.RunWithoutLicense)
            {
                // No license server: the office makes the ship license itself (accepted only by unprotected ship builds).
                license = LicenseCodec.Unsigned(new ShipLicense(0, vessel.OwnerName, vessel.OwnerName, imo,
                    vessel.VesselName, shipKey, DateTime.UtcNow, DateTime.MaxValue, 0));
            }
            else
            {
                if (row.CompanyKey is null)
                    throw new InvalidOperationException("Marilog is not activated. Activate it on the License page first.");

                var answer = await _server.IssueShipAsync(row.CompanyKey,
                    new IssueShipLicenseRequest(imo, vessel.VesselName, vessel.OwnerName, shipKey), ct);
                license = answer.License;
            }

            return new ShipLicenseFileResponse(vessel.VesselName, imo, license, $"ship-license-{imo}.lic");
        }

        public async Task<IReadOnlyList<IssuedShipLicenseResponse>> GetShipLicensesAsync(CancellationToken ct = default)
        {
            if (LicenseSwitch.RunWithoutLicense) return [];

            var row = await _licenseRepo.GetAsync(ct);
            if (row.CompanyKey is null) return [];

            var ships = await _server.GetShipsAsync(row.CompanyKey, ct);
            return ships
                .Select(x => new IssuedShipLicenseResponse(x.ImoNumber, x.VesselName, x.LastIssuedAtUtc))
                .ToList();
        }

        public async Task<string> GetUnlockCodeAsync(string imoNumber, string requestCode, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(imoNumber);
            if (!ShipUnlockRules.IsValidCode(requestCode))
                throw new InvalidOperationException("The request code must be 6 digits.");

            var row = await _licenseRepo.GetAsync(ct);
            var shipKey = ShipUnlockRules.ShipKey(row.UnlockSecret, imoNumber);
            return ShipUnlockRules.UnlockCode(shipKey, requestCode);
        }
    }
}