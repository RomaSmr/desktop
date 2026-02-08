using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using AuditDesktop.Models;
using AuditDesktop.Services;

namespace AuditDesktop.Views
{
    public partial class LoginView : Window
    {
        private const string LoginUrl = "http://127.0.0.1:8000/audit/login/";

        public LoginView()
        {
            InitializeComponent();
        }

        private async void LoginButton_Click(object? sender, RoutedEventArgs e)
        {
            var username = UsernameInput.Text?.Trim();
            var password = PasswordInput.Text;

            if (string.IsNullOrWhiteSpace(username))
            {
                ShowError("Ошибка", "Введите логин.");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Ошибка", "Введите пароль.");
                return;
            }

            try
            {
                LoginButton.Content = "ВХОД...";
                LoginButton.IsEnabled = false;

                var success = await AuthenticateAsync(username, password);
                if (success)
                {
                    Hide();
                    OpenMainWindow();
                    Close();
                }
            }
            catch (Exception ex)
            {
                ShowError("Ошибка", $"Не удалось подключиться: {ex.Message}");
            }
            finally
            {
                LoginButton.Content = "ВОЙТИ";
                LoginButton.IsEnabled = true;
            }
        }

        private async Task<bool> AuthenticateAsync(string login, string password)
        {
            var payload = new { login, password };
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var client = new HttpClient();

            try
            {
                var response = await client.PostAsync(LoginUrl, content);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    string error = response.StatusCode switch
                    {
                        HttpStatusCode.BadRequest => "Некорректные данные.",
                        HttpStatusCode.Unauthorized => "Неверный логин или пароль.",
                        _ => $"Ошибка: {response.ReasonPhrase}"
                    };
                    ShowError("Ошибка входа", error);
                    return false;
                }

                var authResponse = JsonSerializer.Deserialize<AuthResponse>(
                    responseJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (authResponse == null)
                {
                    ShowError("Ошибка", "Не удалось обработать ответ сервера.");
                    return false;
                }

                TokenStorage.AccessToken = authResponse.AccessToken;
                TokenStorage.RefreshToken = authResponse.RefreshToken;
                TokenStorage.CurrentUser = authResponse.User;

                if (RememberMeCheckBox.IsChecked == true)
                {
                    TokenStorage.SaveToDisk();
                }

                return true;
            }
            catch (TaskCanceledException)
            {
                ShowError("Ошибка", "Таймаут подключения. Проверьте, запущен ли сервер.");
                return false;
            }
            catch (Exception)
            {
                ShowError("Ошибка", "Не удалось подключиться к серверу.");
                return false;
            }
        }

        private void ShowError(string title, string message)
        {
            ErrorTitle.Text = title;
            ErrorMessage.Text = message;
            ErrorPanel.IsVisible = true;
        }

        private void OpenMainWindow()
        {
            var mainWindow = new MainView();
            mainWindow.Show();
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            LoginButton.Click += LoginButton_Click;

            if (TokenStorage.HasSavedToken())
            {
            
            }
        }
    }
}
