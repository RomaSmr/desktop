using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace AuditDesktop.Views.Main;

public partial class HardwareView : UserControl
{
    private ItemsControl _equipmentList = null!;

    public HardwareView()
    {
        InitializeComponent();
        LoadEquipmentData();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        _equipmentList = this.FindControl<ItemsControl>("EquipmentList")
            ?? throw new InvalidOperationException("Элемент 'EquipmentList' не найден в XAML.");
    }

    private async void LoadEquipmentData()
    {
        List<EquipmentItem> itemsToShow = new();

        try
        {
            using var httpClient = new HttpClient();
            var response = await httpClient.GetAsync("http://127.0.0.1:8000/audit/equipment/");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var equipmentList = JsonSerializer.Deserialize<List<EquipmentItem>>(json, options);

                if (equipmentList != null)
                {
                    itemsToShow.AddRange(equipmentList);
                }
            }
            else
            {
                itemsToShow.Add(new EquipmentItem
                {
                    Name = "Ошибка",
                    Type = $"HTTP {response.StatusCode}"
                });
            }
        }
        catch (Exception ex)
        {
            itemsToShow.Add(new EquipmentItem
            {
                Name = "Ошибка сети",
                Notes = ex.Message
            });
        }

        _equipmentList.ItemsSource = itemsToShow;
    }

    private void OnRefreshClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        LoadEquipmentData();
    }
}

// Модель для оборудования — находится в том же файле
public class EquipmentItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? LastMaintenance { get; set; }
    public string Notes { get; set; } = string.Empty;

    public string LastMaintenanceDisplay => LastMaintenance?.ToString("dd.MM.yyyy") ?? "–";
}
