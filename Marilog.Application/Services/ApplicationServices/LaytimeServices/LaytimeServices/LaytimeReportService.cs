using Marilog.Application.Interfaces.Services.Laytime;
using Marilog.Contracts.DTOs.Requests.LayTimeDTOs;
using Marilog.Contracts.Interfaces.Services.CharterLaytimeServices;
using Marilog.Domain.Entities.LaytimeEntities;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Application.Services.ApplicationServices.LaytimeServices.LaytimeServices
{
    public class LaytimeReportService : ILaytimeReportService
    {
        private readonly ILaytimeReportCreator _creator;
        private readonly ILaytimeHelpper _helpper;
        private readonly IRepository<LaytimeCalculation> _calculationRepo;
        private readonly IRepository<Voyage> _voyageRepo;
        private readonly IRepository<Port> _portRepo;
        private readonly IRepository<AContract> _contractRepo;
        public LaytimeReportService(ILaytimeReportCreator creator, ILaytimeHelpper helpper, IRepository<LaytimeCalculation> calculationRepo,
            IRepository<Voyage> voyageRepo, IRepository<Port> portRepo, IRepository<AContract> contractRepo)
        {
            _creator = creator;
            _helpper = helpper;
            _calculationRepo = calculationRepo;
            _voyageRepo = voyageRepo;
            _portRepo = portRepo;
            _contractRepo = contractRepo;
        }
        public async Task<byte[]> GenerateTimeSheetExcelAsync(
            int calculationId,
            CancellationToken cancellationToken = default)
        {
            var calculation = await _helpper.GetCalculationOrThrowAsync(
                calculationId, withIncludes: true, cancellationToken);

            var charterTerms = await _helpper.GetCharterTermsOrThrowAsync(
                calculation.ContractId, cancellationToken);

            return await _creator.GenerateTimeSheetExcelAsync(
                calculation, charterTerms, await GetHeaderAsync(calculation, cancellationToken), cancellationToken);
        }

        public async Task<byte[]> GenerateSummaryReportAsync(
            int calculationId,
            ReportFormat format,
            CancellationToken cancellationToken = default)
        {
            var calculation = await _helpper.GetCalculationOrThrowAsync(
                calculationId, withIncludes: true, cancellationToken);

            var charterTerms = await _helpper.GetCharterTermsOrThrowAsync(
                calculation.ContractId, cancellationToken);

            return await _creator.GenerateSummaryReportAsync(
                calculation, charterTerms, await GetHeaderAsync(calculation, cancellationToken), format, cancellationToken);
        }

        public async Task<byte[]> GenerateDetailedReportAsync(
            int calculationId,
            ReportFormat format,
            CancellationToken cancellationToken = default)
        {
            var calculation = await _helpper.GetCalculationOrThrowAsync(
                calculationId, withIncludes: true, cancellationToken);

            var charterTerms = await _helpper.GetCharterTermsOrThrowAsync(
                calculation.ContractId, cancellationToken);

            return await _creator.GenerateDetailedReportAsync(
                calculation, charterTerms, await GetHeaderAsync(calculation, cancellationToken), format, cancellationToken);
        }

        public async Task<byte[]> GenerateDelayReportAsync(
            int calculationId,
            ReportFormat format,
            CancellationToken cancellationToken = default)
        {
            var calculation = await _helpper.GetCalculationOrThrowAsync(
                calculationId, withIncludes: true, cancellationToken);

            var charterTerms = await _helpper.GetCharterTermsOrThrowAsync(
                calculation.ContractId, cancellationToken);

            return await _creator.GenerateDelayReportAsync(
                calculation, charterTerms, await GetHeaderAsync(calculation, cancellationToken), format, cancellationToken);
        }

        public async Task<byte[]> GenerateContractLaytimeReportAsync(
            int contractId,
            ReportFormat format,
            CancellationToken cancellationToken = default)
        {
            var calculations = await _calculationRepo
                .Query()
                .Include(x => x.SofEvents)
                .Include(x => x.Segments)
                .Include(x => x.Exceptions)
                .Where(x => x.ContractId == contractId)
                .ToListAsync(cancellationToken);

            if (calculations.Count == 0)
                throw new KeyNotFoundException(
                    $"No calculations found for ContractId {contractId}.");

            var charterTerms = await _helpper.GetCharterTermsOrThrowAsync(contractId, cancellationToken);

            return await _creator.GenerateContractLaytimeReportAsync(
                calculations, charterTerms, format, cancellationToken);
        }

        // The names behind the calculation's ids, for the top of the report.
        private async Task<LaytimeReportHeader> GetHeaderAsync(LaytimeCalculation calculation, CancellationToken cancellationToken)
        {
            var voyage = await _voyageRepo.Query()
                .Where(x => x.Id == calculation.VoyageId)
                .Select(x => new { x.VoyageNumber, x.Vessel.VesselName })
                .FirstOrDefaultAsync(cancellationToken);

            var port = await _portRepo.Query()
                .Where(x => x.Id == calculation.PortId)
                .Select(x => x.PortName)
                .FirstOrDefaultAsync(cancellationToken);

            var contract = await _contractRepo.Query()
                .Where(x => x.Id == calculation.ContractId)
                .Select(x => x.ContractNumber)
                .FirstOrDefaultAsync(cancellationToken);

            return new LaytimeReportHeader(voyage?.VesselName ?? "—", voyage?.VoyageNumber ?? "—", port ?? "—", contract ?? "—");
        }
    }
}
