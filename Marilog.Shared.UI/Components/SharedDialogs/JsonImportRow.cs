namespace Marilog.Shared.UI.Components.SharedDialogs
{
    /// <summary>One validated item of a JSON import: what it is, and why it can't be imported (empty = ready).</summary>
    public sealed record JsonImportRow(string Label, IReadOnlyList<string> Errors);
}