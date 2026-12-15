namespace Marilog.Kernel.Licensing
{
    /// <summary>
    /// The edition a license is for (in the signed license) and the program running (ProgramEdition).
    /// Server = 0: licenses signed before editions existed, and license-server rows made before, read as Server.
    /// </summary>
    public enum LicenseEdition
    {
        Server = 0,
        Personal = 1,
        Academic = 2   // free, not for commercial use; runs in the Personal program, with record limits
    }
}