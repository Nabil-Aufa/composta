using System.Text.RegularExpressions;

namespace Composta.Services
{
    public static class UserValidator
    {
        public const int MaxNameLength = 100;
        public const int MaxEmailLength = 255;
        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 100;

        private static readonly Regex EmailPattern = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        public static string? Validate(string? name, string? email)
        {
            string trimmedName = name?.Trim() ?? string.Empty;
            string trimmedEmail = email?.Trim() ?? string.Empty;

            if (trimmedName.Length == 0)
            {
                return "Nama wajib diisi.";
            }

            if (trimmedName.Length > MaxNameLength)
            {
                return "Nama maksimal " + MaxNameLength + " karakter.";
            }

            if (trimmedEmail.Length == 0)
            {
                return "Email wajib diisi.";
            }

            if (trimmedEmail.Length > MaxEmailLength)
            {
                return "Email maksimal " + MaxEmailLength + " karakter.";
            }

            if (!EmailPattern.IsMatch(trimmedEmail))
            {
                return "Format email tidak valid, contoh: nama@email.com.";
            }

            return null;
        }

        public static string? ValidatePassword(string? password, string? confirmation)
        {
            string value = password ?? string.Empty;

            if (value.Length == 0)
            {
                return "Password wajib diisi.";
            }

            if (value.Length < MinPasswordLength)
            {
                return "Password minimal " + MinPasswordLength + " karakter.";
            }

            if (value.Length > MaxPasswordLength)
            {
                return "Password maksimal " + MaxPasswordLength + " karakter.";
            }

            if (value != confirmation)
            {
                return "Konfirmasi password tidak sama.";
            }

            return null;
        }

        public static string NormalizeEmail(string email)
        {
            return email.Trim().ToLowerInvariant();
        }
    }
}
