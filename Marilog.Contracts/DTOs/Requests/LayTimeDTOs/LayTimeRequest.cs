using Marilog.Kernel.Enums;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Marilog.Contracts.DTOs.Requests.LayTimeDTOs
{
    public enum ReportFormat
    {
        Pdf = 1,
        Excel = 2
    }
    // ═══════════════════════════════════════════════════════════════════════
    // Charter Terms — Requests
    // JsonRequired: leaving out a field that changes the amount is refused, never read as "no"
    // ═══════════════════════════════════════════════════════════════════════

    public record UpdateCharterCargoQuantityRequest(
        decimal CargoQuantityMt);

    public record InitializeCharterTermsRequest(
        int ContractId,
        decimal CargoQuantityMt,
        CargoOperationTermsRequest? Loading,
        CargoOperationTermsRequest? Discharging,
        DemurrageTermsRequest Demurrage,
        DespatchTermsRequest? Despatch,
        LaytimeRuleOptionsRequest RuleOptions);

    public record CargoOperationTermsRequest(
        [property: JsonRequired] OperationType OperationType,
        [property: JsonRequired] decimal RateMtPerDay,
        [property: JsonRequired] LaytimeCalendarType CalendarType,
        [property: JsonRequired] int NoticeHours,
        bool IsReversible = false,
        bool UnlessSoonerCommenced = false,
        decimal? FixedLaytimeHours = null);

    public record DemurrageTermsRequest(
        [property: JsonRequired] decimal RateUsdPerDay,
        [property: JsonRequired] bool OnceOnDemurrageAlwaysOnDemurrage);

    public record DespatchTermsRequest(
        [property: JsonRequired] decimal RateUsdPerDay,
        [property: JsonRequired] DespatchBasis Basis);

    public record LaytimeRuleOptionsRequest(
        [property: JsonRequired] bool DraftSurveyCounts,
        [property: JsonRequired] bool HolidaysIncluded,
        [property: JsonRequired] bool WeekendIncluded,
        [property: JsonRequired] DayOfWeek WeekendDay1,
        DayOfWeek? WeekendDay2,
        [property: JsonRequired] bool TimeReversible,
        [property: JsonRequired] bool AllowShiftingTime,
        TimeSpan? WeekendStartTime = null,
        TimeSpan? WeekendEndTime = null);

    // ═══════════════════════════════════════════════════════════════════════
    // Laytime Calculation — Requests
    // ═══════════════════════════════════════════════════════════════════════

    public record CreateLaytimeCalculationRequest(
        int VoyageId,
        int ContractId,
        int PortId,
        OperationType OperationType,
        decimal CargoQuantityMt);

    public record UpdateLaytimeCalculationRequest(
        int ContractId,
        int PortId,
        OperationType OperationType,
        decimal CargoQuantityMt);


    // ═══════════════════════════════════════════════════════════════════════
    // SOF Events — Requests 
    // ═══════════════════════════════════════════════════════════════════════

    public record AddSofEventRequest(
        DateTime EventTime,
        SofEventType EventType,
        LaytimeImpactType ImpactType,
        decimal Factor = 1.0m,
        string? Description = null);

    public record UpdateSofEventImpactRequest(
        [property: JsonRequired] LaytimeImpactType ImpactType,
        [property: JsonRequired] decimal Factor);


    // ═══════════════════════════════════════════════════════════════════════
    // Exceptions — Requests 
    // ═══════════════════════════════════════════════════════════════════════

    public record AddLaytimeExceptionRequest(
        [property: JsonRequired] DateTime From,
        [property: JsonRequired] DateTime To,
        [property: JsonRequired] LaytimeExceptionType ExceptionType,
        [property: JsonRequired] decimal Factor,
        string? Notes = null,
        int? LinkedSofEventId = null,
        [property: JsonRequired] bool AppliesOnDemurrage = false);

    public record UpdateLaytimeExceptionRequest(
        [property: JsonRequired] decimal Factor,
        string? Notes,
        bool? AppliesOnDemurrage = null);
}
