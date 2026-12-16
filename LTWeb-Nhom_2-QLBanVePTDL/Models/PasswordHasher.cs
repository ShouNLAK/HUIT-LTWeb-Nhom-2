using System;
using System.Security.Cryptography;
using System.Text;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class PasswordHasher
    {
        public const int WorkFactor = 11;
        private const string LegacyPbkdf2Prefix = "PBKDF2";

        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("Mật khẩu không được để trống.", nameof(password));
            }

            return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
        }

        public static bool IsBcryptHash(string storedHash)
        {
            if (string.IsNullOrEmpty(storedHash) || storedHash.Length != 60)
            {
                return false;
            }

            return storedHash.StartsWith("$2a$", StringComparison.Ordinal)
                || storedHash.StartsWith("$2b$", StringComparison.Ordinal)
                || storedHash.StartsWith("$2y$", StringComparison.Ordinal);
        }

        public static bool VerifyPassword(string storedHash, string password, out bool needsRehash)
        {
            needsRehash = false;
            if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(password))
            {
                return false;
            }

            if (storedHash.StartsWith("$2a$", StringComparison.Ordinal)
                || storedHash.StartsWith("$2b$", StringComparison.Ordinal)
                || storedHash.StartsWith("$2y$", StringComparison.Ordinal))
            {
                string[] bcryptParts = storedHash.Split('$');
                if (bcryptParts.Length < 4 || !int.TryParse(bcryptParts[2], out int cost) || cost < 4 || cost > 31)
                {
                    return false;
                }

                try
                {
                    bool match = BCrypt.Net.BCrypt.Verify(password, storedHash);
                    needsRehash = match && cost < WorkFactor;
                    return match;
                }
                catch (BCrypt.Net.SaltParseException)
                {
                    return false;
                }
                catch (ArgumentException)
                {
                    return false;
                }
            }

            string[] parts = storedHash.Split('$');
            if (parts.Length == 4 && string.Equals(parts[0], LegacyPbkdf2Prefix, StringComparison.Ordinal))
            {
                if (!int.TryParse(parts[1], out int iterations) || iterations < 1000)
                {
                    return false;
                }

                byte[] salt;
                byte[] expectedHash;
                try
                {
                    salt = Convert.FromBase64String(parts[2]);
                    expectedHash = Convert.FromBase64String(parts[3]);
                }
                catch (FormatException)
                {
                    return false;
                }

                byte[] actualHash;
                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                {
                    actualHash = pbkdf2.GetBytes(expectedHash.Length);
                }

                bool match = SlowEquals(actualHash, expectedHash);
                needsRehash = match;
                return match;
            }

            bool legacyMatch = SlowEquals(Encoding.UTF8.GetBytes(storedHash), Encoding.UTF8.GetBytes(password));
            needsRehash = legacyMatch;
            return legacyMatch;
        }

        private static bool SlowEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            uint diff = (uint)a.Length ^ (uint)b.Length;
            int len = Math.Min(a.Length, b.Length);
            for (int i = 0; i < len; i++)
            {
                diff |= (uint)(a[i] ^ b[i]);
            }
            return diff == 0;
        }
    }
}

