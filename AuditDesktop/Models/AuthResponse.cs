using System.Text.Json.Serialization;

namespace AuditDesktop.Models
{

    public class AuthResponse
    {
        [JsonPropertyName("access")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("refresh")]
        public string RefreshToken { get; set; } = string.Empty;

        [JsonPropertyName("user")]
        public AuthUser User { get; set; } = new();
    }
}
