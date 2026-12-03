namespace Marilog.LicenseServer.Data
{
    /// <summary>A user of this panel: password + authenticator code. Created from the command line only.</summary>
    public class AdminUser
    {
        public const int MaxFailedSignIns = 5;
        public const int LockMinutes = 15;

        public int Id { get; private set; }
        public string UserName { get; private set; } = null!;
        public string PasswordHash { get; private set; } = null!;
        public string TotpSecret { get; private set; } = null!;
        public long LastTotpStep { get; private set; }            // a code is never accepted twice
        public int FailedSignIns { get; private set; }
        public DateTime? LockedUntilUtc { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }

        private AdminUser() { }

        public static AdminUser Create(string userName, DateTime nowUtc)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userName);
            return new AdminUser { UserName = userName.Trim(), CreatedAtUtc = nowUtc };
        }

        /// <summary>New password and authenticator; clears any lock.</summary>
        public void Reset(string passwordHash, string totpSecret)
        {
            PasswordHash = passwordHash;
            TotpSecret = totpSecret;
            LastTotpStep = 0;
            FailedSignIns = 0;
            LockedUntilUtc = null;
        }

        public bool IsLocked(DateTime nowUtc) => LockedUntilUtc > nowUtc;

        public void SignInFailed(DateTime nowUtc)
        {
            FailedSignIns++;
            if (FailedSignIns < MaxFailedSignIns) return;

            LockedUntilUtc = nowUtc.AddMinutes(LockMinutes);
            FailedSignIns = 0;
        }

        public void SignedIn(long totpStep)
        {
            LastTotpStep = totpStep;
            FailedSignIns = 0;
            LockedUntilUtc = null;
        }
    }
}