namespace Marilog.Application.Interfaces.Services.Laytime
{
    /// <summary>Names printed at the top of a laytime report; the calculation itself holds only ids.</summary>
    public sealed record LaytimeReportHeader(string Vessel, string Voyage, string Port, string Contract);
}
