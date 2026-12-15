using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class VnValidation
    {
        public const string PhonePattern = @"^(0(3[2-9]|5[25689]|7[06-9]|8[1-9]|9[0-46-9])\d{7}|02\d{8,9})$";
        public const string CccdPattern = @"^((00[12468]|01[0124579]|02[024567]|03[01345678]|04[0245689]|05[12468]|06[024678]|07[024579]|08[0234679]|09[1-6])[0-3]\d{2}(?!000000)\d{6}|(?!000000000)\d{9})$";
        public const string EmailPattern = @"^(?!.*\.\.)[a-zA-Z0-9._%+\-]{1,64}@(?!-)[a-zA-Z0-9\-]+(?:\.[a-zA-Z0-9\-]+)*\.[a-zA-Z]{2,}$";

        public const string HtmlPhonePattern = "(0(3[2-9]|5[25689]|7[06-9]|8[1-9]|9[0-46-9])[0-9]{7}|02[0-9]{8,9})";
        public const string HtmlCccdPattern = "((00[12468]|01[0124579]|02[024567]|03[01345678]|04[0245689]|05[12468]|06[024678]|07[024579]|08[0234679]|09[1-6])[0-3][0-9]{2}(?!000000)[0-9]{6}|(?!000000000)[0-9]{9})";

        public static bool IsValidPhone(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            return Regex.IsMatch(value.Trim(), PhonePattern);
        }

        public static bool IsValidCccd(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            return Regex.IsMatch(value.Trim(), CccdPattern);
        }

        public static bool IsValidEmail(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string s = value.Trim();
            return s.Length <= 100 && Regex.IsMatch(s, EmailPattern);
        }

        public static bool TryNormalizeFutureDate(string value, out string normalized)
        {
            normalized = DateTime.Today.ToString("yyyy-MM-dd");
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }
            DateTime parsed;
            if (!DateTime.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return false;
            }
            if (parsed.Date < DateTime.Today || parsed.Date > DateTime.Today.AddYears(2))
            {
                return false;
            }
            normalized = parsed.ToString("yyyy-MM-dd");
            return true;
        }

        public static string MaskPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return "";
            string s = phone.Trim();
            if (s.Length <= 6) return new string('*', s.Length);
            return s.Substring(0, 3) + new string('*', s.Length - 6) + s.Substring(s.Length - 3);
        }

        public static string MaskCccd(string cccd)
        {
            if (string.IsNullOrWhiteSpace(cccd)) return "";
            string s = cccd.Trim();
            if (s.Length <= 4) return new string('*', s.Length);
            return new string('*', s.Length - 4) + s.Substring(s.Length - 4);
        }

        public static string MaskEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return "";
            string s = email.Trim();
            int at = s.IndexOf('@');
            if (at <= 1) return "***" + (at >= 0 ? s.Substring(at) : "");
            int keep = Math.Min(2, at - 1);
            return s.Substring(0, keep) + new string('*', at - keep) + s.Substring(at);
        }

        public static string MaskName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            string[] parts = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                if (p.Length <= 1)
                {
                    parts[i] = "*";
                }
                else
                {
                    parts[i] = p.Substring(0, 1) + new string('*', p.Length - 1);
                }
            }
            return string.Join(" ", parts);
        }
    }
}

