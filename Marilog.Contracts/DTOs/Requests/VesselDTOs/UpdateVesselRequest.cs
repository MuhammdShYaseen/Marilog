namespace Marilog.Contracts.DTOs.Requests.VesselDTOs
{
    public record UpdateVesselRequest(
    string VesselName,
    string? ImoNumber = null,
    decimal? GrossTonnage = null,
    int? FlagCountryId = null,
    string? Notes = null,
    int? VesselTypeId = null,
    int? CompanyId = null   // registered owner; null = leave as it is
);
}
