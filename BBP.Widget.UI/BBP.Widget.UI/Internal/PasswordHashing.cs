using BMSCommon;

namespace BBP.WIDGET.UI.Internal
{
    // Password V2 (2026-11-21): the only thing ever sent to the API for a password is
    //   P = SHA256("BBPV2" + password)   (BMSCommon GetSha256HashI: UTF-8, Bitcoin-style reversed hex, 64 chars).
    // The API stores PBKDF2-HMAC-SHA256(P, user.id, 200,000 rounds). P can't be computed from the old public
    // SHA256(password) values in the sidechain, so those old values can never log anyone in.
    // Every screen that handles a password (login, register, profile, debug auto-login) must use this helper.
    public static class PasswordHashing
    {
        public const string Version = "BBPV2";

        // Shown by the API (Permissions.SessionID, LoggedIn = false) for accounts that still have a legacy hash.
        public const string ResetRequired = "PASSWORD_RESET_REQUIRED";

        public static string ClientHash(string password)
        {
            return Encryption.GetSha256HashI(Version + (password ?? string.Empty));
        }
    }
}
