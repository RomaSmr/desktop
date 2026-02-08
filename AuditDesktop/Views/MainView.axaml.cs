using AuditDesktop.Views.Main;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace AuditDesktop.Views
{
    public partial class MainView : Window
    {
        private ContentControl? _mainContent;

        public MainView()
        {
            InitializeComponent();
            this.AttachDevTools();

            // Устанавливаем HomeView по умолчанию после инициализации
            if (_mainContent != null)
            {
                _mainContent.Content = new HomeView();
            }
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            _mainContent = this.FindControl<ContentControl>("MainContent");
        }

        private void OnHomeClick(object sender, RoutedEventArgs e)
        {
            _mainContent!.Content = new HomeView();
        }

        private void OnOrdersClick(object sender, RoutedEventArgs e)
        {
            _mainContent!.Content = new OrdersView();
        }

        private void OnHardwareClick(object sender, RoutedEventArgs e)
        {
            _mainContent!.Content = new HardwareView();
        }

        private void OnChartsClick(object sender, RoutedEventArgs e)
        {
            _mainContent!.Content = new ChartsView();
        }

        private void OnExitClick(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
