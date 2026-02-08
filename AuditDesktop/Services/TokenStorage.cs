using System;
using System.IO;
using System.Text.Json;
using AuditDesktop.Models;

namespace AuditDesktop.Services
{
    public static class TokenStorage
    {
        private const string TokenFile = "user_token.json";
        private static readonly string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AuditDesktop");

        public static string AccessToken { get; set; } = string.Empty;
        public static string RefreshToken { get; set; } = string.Empty;
        public static AuthUser CurrentUser { get; set; } = new();

        static TokenStorage()
        {
            if (!Directory.Exists(ConfigPath))
                Directory.CreateDirectory(ConfigPath);
        }

        public static void SaveToDisk()
        {
            var tokenData = new
            {
                AccessToken,
                RefreshToken,
                User = CurrentUser
            };

            var json = JsonSerializer.Serialize(tokenData, new JsonSerializerOptions { WriteIndented = true });
            var path = Path.Combine(ConfigPath, TokenFile);
            File.WriteAllText(path, json);
        }

        public static bool LoadFromDisk()
        {
            var path = Path.Combine(ConfigPath, TokenFile);
            if (!File.Exists(path)) return false;

            try
            {
                var json = File.ReadAllText(path);
                var data = JsonSerializer.Deserialize<JsonElement>(json);

                AccessToken = data.GetProperty("AccessToken").GetString() ?? string.Empty;
                RefreshToken = data.GetProperty("RefreshToken").GetString() ?? string.Empty;

                if (data.TryGetProperty("User", out var userElement))
                {
                    CurrentUser = JsonSerializer.Deserialize<AuthUser>(
                        userElement.GetRawText(),
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
                }

                return !string.IsNullOrEmpty(AccessToken);
            }
            catch
            {
                return false;
            }
        }

        public static bool HasSavedToken() => File.Exists(Path.Combine(ConfigPath, TokenFile));

        public static void Clear()
        {
            AccessToken = string.Empty;
            RefreshToken = string.Empty;
            CurrentUser = new();
            var path = Path.Combine(ConfigPath, TokenFile);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
