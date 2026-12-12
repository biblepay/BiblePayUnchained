using System.Security.Cryptography;
using System.Text;

namespace BBP.CORE.API.Internal
{
    // Password storage V2 (2026-11-21).
    //
    // The client (WIDGET.UI) never sends the password: it sends P = SHA256("BBPV2" + password) (BMSCommon GetSha256HashI,
    // 64 lower-case hex). P cannot be computed from the old public SHA256(password) values in the sidechain.
    //
    // The API stores only  "p2$" + hex( PBKDF2-HMAC-SHA256( P, salt = user.id, 200,000 rounds, 32 bytes ) )  in User.PasswordHash.
    // User records are replicated to every temple, so a temple can read this value; it can't log in with it (logging in
    // needs P, which is never stored), and each offline guess costs 200,000 SHA-256 rounds.
    //
    // Legacy values (a bare 64-hex SHA256(password), no "p2$") are never accepted again: those users must reset by email.
    public static class PasswordVerifier
    {
        public const string Prefix = "p2$";
        public const int Iterations = 200000;
        private const int KeyBytes = 32;

        // Is this a well-formed client value P (64 hex characters)?
        public static bool IsValidClientHash(string? p)
        {
            if (String.IsNullOrEmpty(p) || p.Length != 64) return false;
            foreach (char ch in p)
            {
                bool hex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        // Has this stored value been upgraded to V2?
        public static bool IsV2(string? stored)
        {
            return !String.IsNullOrEmpty(stored) && stored.StartsWith(Prefix, StringComparison.Ordinal);
        }

        // The value to store for client value P and this user's (permanent) id.
        public static string Make(string p, string userId)
        {
            if (!IsValidClientHash(p)) throw new ArgumentException("Invalid client password hash.");
            if (String.IsNullOrEmpty(userId)) throw new ArgumentException("User id required.");
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(p.ToLowerInvariant()),
                Encoding.UTF8.GetBytes(userId.ToLowerInvariant()),
                Iterations, HashAlgorithmName.SHA256, KeyBytes);
            return Prefix + Convert.ToHexString(key).ToLowerInvariant();
        }

        // True only if the stored value is V2 and matches P (fixed-time comparison).
        public static bool Verify(string? p, string userId, string? stored)
        {
            if (!IsV2(stored) || !IsValidClientHash(p) || String.IsNullOrEmpty(userId)) return false;
            string sExpected = Make(p!, userId);
            return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(sExpected), Encoding.ASCII.GetBytes(stored!));
        }
    }
}
