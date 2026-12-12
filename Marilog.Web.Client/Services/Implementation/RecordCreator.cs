using Marilog.Contracts.DTOs.Requests.ContractDTOs;
using Marilog.Contracts.DTOs.Requests.DocumentAdjustmentDTOs;
using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
using Marilog.Contracts.DTOs.Requests.SwiftTransferDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Kernel.Enums;
using Marilog.Shared.UI.Pages.Contracts;
using Marilog.Shared.UI.Pages.Documents;
using Marilog.Shared.UI.Pages.SwiftTransfer;
using Marilog.Web.Client.Services.Interfaces;
using MudBlazor;

namespace Marilog.Web.Client.Services.Implementation
{
    public class RecordCreator(
    IDialogService dialogService,
    ISnackbar snackbar,
    IDocumentService documentService,
    IVoyageService voyageService,
    IVesselService vesselService,
    ICompanyService companyService,
    IDocumentTypeService docTypeService,
    ICurrencyService currencyService,
    IPortService portService,
    ISwiftTransferService swiftTransferService,
    IBankService bankService,
    IPaymentService paymentService,
    IContractService contractService,
    IContractTypeService contractTypeService) : IRecordCreator
    {
        public async Task<int?> CreateAdjustmentAsync(int documentId, CancellationToken ct = default)
        {
            try
            {
                var doc = await documentService.GetByIdAsync(documentId, ct: ct);
                if (doc is null)
                {
                    snackbar.Add($"Document {documentId} not found.", Severity.Error);
                    return null;
                }

                var parameters = new DialogParameters { ["Document"] = doc };
                var dialog = await dialogService.ShowAsync<AdjustmentDialog>("Add Price Adjustment", parameters);
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var (amount, date, reason) = ((decimal, DateOnly, string?))result.Data;
                var adjustment = await documentService.AddAdjustmentAsync(new CreateAdjustmentRequest
                {
                    DocumentId = doc.Id,
                    Amount = amount,
                    AdjustmentDate = date,
                    Reason = reason
                }, ct);

                return adjustment.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreateDocumentAsync(CreateDocumentRequest? prefill = null, CancellationToken ct = default)
        {
            try
            {
                var vessels = vesselService.GetAllAsLookUpAsync();
                var companies = companyService.GetActiveAsync();
                var docTypes = docTypeService.GetActiveAsync();
                var currencies = currencyService.GetActiveAsync();
                var ports = portService.GetActiveAsync();

                await Task.WhenAll(vessels, companies, docTypes, currencies, ports);

                var parameters = new DialogParameters
                {
                    ["DocTypes"] = docTypes.Result,
                    ["Companies"] = companies.Result,
                    ["Currencies"] = currencies.Result,
                    ["Vessels"] = vessels.Result,
                    ["Ports"] = ports.Result,
                    ["GetDocsByVessel"] = async (int vesselId) => await documentService.GetByVesselAsync(vesselId),
                    ["GetVoyagesByVessel"] = async (int vesselId) => await voyageService.GetByVesselAsync(vesselId),
                    ["GetDocByNumber"] = async (string docNumber) => await documentService.GetByNumberAsync(docNumber)
                };

                if (prefill is not null)
                    parameters["Prefill"] = prefill;

                var dialog = await dialogService.ShowAsync<DocumentCreateWizard>("New Document", parameters, new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true });
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var created = await documentService.CreateAsync((CreateDocumentRequest)result.Data, ct);
                return created.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreatePaymentAsync(int documentId, CancellationToken ct = default)
        {
            try
            {
                var doc = await documentService.GetByIdAsync(documentId, ct: ct);
                if (doc is null)
                {
                    snackbar.Add($"Document {documentId} not found.", Severity.Error);
                    return null;
                }

                if (doc.Side == FinancialSide.None || doc.IsFullyPaid)
                {
                    snackbar.Add($"{doc.DocNumber} can't take a payment — it has no financial side or is already paid.", Severity.Warning);
                    return null;
                }

                // Same SWIFT list as the Documents page: transfers from the buyer to the supplier.
                IReadOnlyList<SwiftTransferResponse> swifts = [];
                if (doc.BuyerId is int buyerId && doc.SupplierId is int supplierId)
                    swifts = await swiftTransferService.GetBySenderAndReceverAsync(buyerId, supplierId, ct);

                var currencies = await currencyService.GetAllAsync(ct);

                var parameters = new DialogParameters
                {
                    ["Document"] = doc,
                    ["SwiftTransfers"] = swifts,
                    ["Currencies"] = currencies
                };
                var dialog = await dialogService.ShowAsync<PaymentDialog>("Add Payment", parameters);
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var (swiftId, amount, date, method, discreption, swiftAmount) = ((int?, decimal, DateOnly, PaymentMethod, string?, decimal?))result.Data;
                var payment = await paymentService.AddPaymentAsync(doc.Id, new AddPaymentRequest
                {
                    SwiftTransferId = swiftId,
                    PaidAmount = amount,
                    SwiftAmount = swiftAmount,
                    PaymentDate = date,
                    Method = method,
                    Discreption = discreption
                }, ct);

                return payment.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreateSwiftTransferAsync(CreateSwiftTransferRequest? prefill = null, CancellationToken ct = default)
        {
            try
            {
                var companies = companyService.GetActiveAsync();
                var banks = bankService.GetAllActiveAsync();
                var currencies = currencyService.GetActiveAsync();

                await Task.WhenAll(companies, banks, currencies);

                var parameters = new DialogParameters
                {
                    ["Companies"] = companies.Result,
                    ["Banks"] = banks.Result,
                    ["Currencies"] = currencies.Result,
                    ["GetByReference"] = async (string reference) => await swiftTransferService.GetByReferenceAsync(reference)
                };

                if (prefill is not null)
                    parameters["Prefill"] = prefill;

                var dialog = await dialogService.ShowAsync<SwiftCreateWizard>("New SWIFT Transfer", parameters,
                    new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true });
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var r = (CreateSwiftTransferRequest)result.Data;
                var created = await swiftTransferService.CreateAsync(
                    r.SwiftReference, r.TransactionDate, r.CurrencyId, r.Amount,
                    r.SenderCompanyId, r.ReceiverCompanyId, r.SenderBankId, r.ReceiverBankId,
                    r.PaymentReference, r.RawMessage, ct);

                snackbar.Add($"SWIFT transfer {created.SwiftReference} created.", Severity.Success);
                return created.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreateContractAsync(CancellationToken ct = default)
        {
            try
            {
                var types = await contractTypeService.GetAllAsync(ct);

                var parameters = new DialogParameters<ContractFormDialog> { { x => x.ContractTypes, types } };
                var dialog = await dialogService.ShowAsync<ContractFormDialog>("New contract", parameters,
                    new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true, CloseButton = true });
                var result = await dialog.Result;
                if (result is not { Canceled: false, Data: CreateContractRequest r }) return null;

                var created = await contractService.CreateAsync(r.ContractNumber, r.ContractTypeId, r.EffectiveDate, r.ExpiryDate, r.Notes, ct);
                if (!created.IsSuccess)
                {
                    snackbar.Add(created.Error ?? "The contract could not be created.", Severity.Error);
                    return null;
                }

                // CreateAsync returns no id; the contract number is unique, so read the contract back by it.
                var contract = await contractService.GetByNumberAsync(r.ContractNumber.Trim(), ct);
                return contract?.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }
    }
}