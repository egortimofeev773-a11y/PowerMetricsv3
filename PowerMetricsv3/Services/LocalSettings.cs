using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

namespace PowerMetricsv3.Services
{
    public class LocalSettings
    {
        private static readonly string FilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "user.settings.json");

        public string? SavedLogin { get; set; }

        // Пароль в защищённом виде (DPAPI)
        public string? SavedPasswordProtected { get; set; }

        public bool RememberMe { get; set; }

        public void SetPassword(string? plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword))
            {
                SavedPasswordProtected = null;
                return;
            }

            var bytes = Encoding.UTF8.GetBytes(plainPassword);
            var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
            SavedPasswordProtected = Convert.ToBase64String(protectedBytes);
        }

        public string? GetPassword()
        {
            if (string.IsNullOrWhiteSpace(SavedPasswordProtected))
                return null;

            try
            {
                var protectedBytes = Convert.FromBase64String(SavedPasswordProtected);
                var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return null;
            }
        }

        public static LocalSettings Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return new LocalSettings();

                var json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<LocalSettings>(json) ?? new LocalSettings();
            }
            catch
            {
                return new LocalSettings();
            }
        }

        public void Save()
        {
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(FilePath, json);
        }
    }
}
