// Views/Main/AddOrderDialog.axaml.cs
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AuditDesktop.Models;
using AuditDesktop.Services;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace AuditDesktop.Views.Main;

public partial class AddOrderDialog : Window
{
    private List<Client> _clients = new();

    public string? Number { get; private set; }
    public string? ClientId { get; private set; }

    public AddOrderDialog()
    {
        InitializeComponent();
        OkButton.Click += OnOkClicked;
        CancelButton.Click += OnCancelClicked;

        // Скрываем панель ошибки при вводе в поле "Номер"
        NumberInput.KeyUp += (s, e) => ErrorPanel.IsVisible = false;
        // Скрываем панель ошибки при выборе клиента
        ClientComboBox.SelectionChanged += (s, e) => ErrorPanel.IsVisible = false;

        _ = LoadClientsAsync();
    }

    private async Task LoadClientsAsync()
    {
        try
        {
            Console.WriteLine("Начало загрузки клиентов...");

            if (string.IsNullOrEmpty(TokenStorage.AccessToken))
            {
                ShowError("Токен доступа отсутствует.");
                Console.WriteLine("Токен пуст!");
                return;
            }

            using var client = new HttpClient();

            Console.WriteLine("Отправляется GET-запрос...");

            var response = await client.GetAsync("http://127.0.0.1:8000/audit/clients/");
            Console.WriteLine($"Статус ответа: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                Console.WriteLine("JSON получен: " + json);

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                _clients = JsonSerializer.Deserialize<List<Client>>(json, options) ?? new List<Client>();
                Console.WriteLine($"Загружено клиентов: {_clients.Count}");

                Dispatcher.UIThread.Post(() =>
                {
                    ClientComboBox.ItemsSource = _clients;
                });
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine("Ошибка ответа: " + error);
                ShowError("Ошибка сервера", $"Статус: {response.StatusCode}\n{error}");
            }
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine("Сетевая ошибка: " + httpEx.Message);
            ShowError("Ошибка подключения", "Не удалось подключиться к серверу. Проверьте, запущен ли сервер.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Общая ошибка: " + ex.Message);
            Console.WriteLine(ex.StackTrace);
            ShowError("Неизвестная ошибка", ex.Message);
        }
    }

    private void OnOkClicked(object? sender, RoutedEventArgs e)
    {
        Number = NumberInput.Text?.Trim();
        var selectedClient = ClientComboBox.SelectedItem as Client;

        if (string.IsNullOrWhiteSpace(Number))
        {
            ShowError("Ошибка", "Введите номер заказа!");
            return;
        }

        if (selectedClient == null)
        {
            ShowError("Ошибка", "Выберите клиента!");
            return;
        }

        ClientId = selectedClient.Id;
        Close(true);
    }

    private void OnCancelClicked(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }

    // Перегрузка: ShowError(string message) → использует "Ошибка" как заголовок
    private void ShowError(string message)
    {
        ShowError("Ошибка", message);
    }

    // Основной метод: показывает панель с заголовком и сообщением
    private void ShowError(string title, string message)
    {
        ErrorTitle.Text = title;
        ErrorMessage.Text = message;
        ErrorPanel.IsVisible = true;
    }
}