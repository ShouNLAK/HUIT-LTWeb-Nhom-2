using System;
using System.Security.Cryptography;
using System.Text;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000;
        private const string Prefix = "PBKDF2";

        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("Mật khẩu không được để trống.", nameof(password));
            }

            byte[] salt = new byte[SaltSize];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }

            byte[] hash;
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                hash = pbkdf2.GetBytes(HashSize);
            }

            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string storedHash, string password, out bool needsRehash)
        {
            needsRehash = false;
            if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(password))
            {
                return false;
            }

            string[] parts = storedHash.Split('$');
            if (parts.Length == 4 && string.Equals(parts[0], Prefix, StringComparison.Ordinal))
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
                needsRehash = match && iterations < Iterations;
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

