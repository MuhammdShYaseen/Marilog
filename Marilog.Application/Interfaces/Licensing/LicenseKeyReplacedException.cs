namespace Marilog.Application.Interfaces.Licensing
{
    /// <summary>
    /// The license server no longer knows this installation's key (401): another computer renewed with it,
    /// or a new activation code was issued. This installation must be activated again.
    /// </summary>
    public sealed class LicenseKeyReplacedException : InvalidOperationException
    {
        public LicenseKeyReplacedException(string message) : base(message) { }
    }
}