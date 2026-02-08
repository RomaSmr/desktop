using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers; // ← Добавлено: для AuthenticationHeaderValue
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using AuditDesktop.Models;
using AuditDesktop.Services;
using Avalonia.VisualTree;
using System.Text;
using Avalonia.Platform.Storage;


namespace AuditDesktop.Views.Main;

public partial class OrdersView : UserControl
{
    // x:Name автоматически создаёт это поле
    private readonly ItemsControl _ordersList;


    public OrdersView()
    {
        InitializeComponent();
        _ordersList = this.FindControl<ItemsControl>("OrdersList")
            ?? throw new InvalidOperationException("Не найден элемент OrdersList в XAML.");
        _ = LoadOrdersAsync();
    }


    private async void OnRefreshClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        try
        {
            if (string.IsNullOrEmpty(TokenStorage.AccessToken))
            {
                Console.WriteLine("Ошибка: токен отсутствует. Пользователь не авторизован.");
                return;
            }

            Console.WriteLine($"Используем токен: {TokenStorage.AccessToken.Substring(0, 20)}..."); // Проверка

            using var client = new HttpClient();

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", TokenStorage.AccessToken);

            // Логируем заголовки — теперь будет читаемо
            Console.WriteLine($"Заголовки: {string.Join(", ", client.DefaultRequestHeaders)}");

            var response = await client.GetAsync("http://127.0.0.1:8000/audit/orders");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                var orders = JsonSerializer.Deserialize<List<Order>>(json, options) ?? new List<Order>();

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    _ordersList.ItemsSource = orders;
                });

                Console.WriteLine($"Загружено заказов: {orders.Count}");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Ошибка API: {response.StatusCode}, {errorContent}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Исключение при загрузке заказов: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private async void OnAddOrderClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var dialog = new AddOrderDialog();
        var mainWindow = this.FindAncestorOfType<Window>();

        if (mainWindow == null)
        {
            Console.WriteLine("Ошибка: не удалось найти главное окно.");
            return;
        }

        var result = await dialog.ShowDialog<bool?>(mainWindow);

        if (result == true &&
            !string.IsNullOrWhiteSpace(dialog.Number) &&
            !string.IsNullOrWhiteSpace(dialog.ClientId))
        {
            var newOrderDto = new
            {
                number = dialog.Number,
                client_id = dialog.ClientId,
                priority = "Medium",     // по умолчанию
                deadline = DateTime.Now.AddDays(7).ToString("yyyy-MM-dd"), // например
                items = new object[0]    // пустой массив
            };

            try
            {
                using var client = new HttpClient();

                var json = JsonSerializer.Serialize(newOrderDto, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("http://127.0.0.1:8000/audit/orders/create/", content);

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Заказ №{dialog.Number} успешно создан.");
                    await LoadOrdersAsync();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Ошибка создания заказа: {response.StatusCode}, {error}");
                    Console.WriteLine($"Ошибка: {response.StatusCode}\n{error}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Исключение при создании заказа: {ex.Message}");
                Console.WriteLine($"Ошибка подключения: {ex.Message}");
            }
        }
    }

    private async void OnExportToPdfClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            using var client = new HttpClient();
            var url = "http://127.0.0.1:8000/audit/orders/export-pdf/";
            var response = await client.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var pdfBytes = await response.Content.ReadAsByteArrayAsync();

                // Получаем StorageProvider из текущего окна
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel?.StorageProvider == null)
                {
                    Console.WriteLine("Ошибка: StorageProvider недоступен.");
                    return;
                }

                // Настройка фильтра для PDF
                var fileType = new FilePickerFileType("PDF-файлы")
                {
                    Patterns = new[] { "*.pdf" },
                    MimeTypes = new[] { "application/pdf" }
                };

                var options = new FilePickerSaveOptions
                {
                    Title = "Сохранить PDF-файл",
                    DefaultExtension = "pdf",
                    SuggestedFileName = $"orders_export_{DateTime.Now:yyyy-MM-dd_HH-mm}.pdf",
                    FileTypeChoices = new[] { fileType }
                };

                // Показываем диалог сохранения
                var result = await topLevel.StorageProvider.SaveFilePickerAsync(options);

                if (result != null)
                {
                    // Сохраняем файл (IStorageFile)
                    await using var stream = await result.OpenWriteAsync();
                    await stream.WriteAsync(pdfBytes, 0, pdfBytes.Length);
                    Console.WriteLine($"PDF успешно сохранён: {result.Path}");
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Ошибка экспорта в PDF: {response.StatusCode}\n{error}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Исключение при экспорте в PDF: {ex.Message}\n{ex.StackTrace}");
        }
    }


    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
