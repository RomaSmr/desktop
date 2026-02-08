// Models/Order.cs
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AuditDesktop.Models
{
    public class Order
    {
        public string Id { get; set; } = string.Empty;
        public string Number { get; set; } = string.Empty;

        [JsonPropertyName("client")]
        public Client Client { get; set; } = new();

        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;

        [JsonPropertyName("deadline")]
        public DateTime? Deadline { get; set; }

        [JsonPropertyName("foreman")]
        public User Foreman { get; set; } = new();

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }

        [JsonPropertyName("completed_at")]
        public DateTime? CompletedAt { get; set; }

        public List<OrderItem> Items { get; set; } = new();
    }

    public class Client
    {
        public string Id { get; set; } = string.Empty; // ← string, не int
        public string Name { get; set; } = string.Empty;
        public string ContactPerson { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class OrderItem
    {
        public string PartName { get; set; } = string.Empty;
        public string? Material { get; set; }
        public int Quantity { get; set; }
        public FileItem? BlueprintFile { get; set; }
        public string? Notes { get; set; }
    }

    public class FileItem
    {
        public string Id { get; set; } = string.Empty;
        public string Filename { get; set; } = string.Empty;
    }

    public class User
    {
        public string Id { get; set; } = string.Empty;
        public string Full_name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}
