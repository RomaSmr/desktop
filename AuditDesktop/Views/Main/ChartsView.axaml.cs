using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia;
using Newtonsoft.Json;
using Point = Avalonia.Point;
using System.Linq;
using Avalonia.Interactivity;


namespace AuditDesktop.Views
{
    public partial class ChartsView : UserControl
    {
        private Canvas _canvas;
        private DatePicker _fromDatePicker;
        private DatePicker _toDatePicker;
        private readonly HttpClient _client = new HttpClient();
        private OrderStatsResponse _cachedStats; // Кэшируем данные

        public ChartsView()
        {
            InitializeComponent();

            // Инициализация элементов
            _canvas = this.FindControl<Canvas>("GanttCanvas");
            _fromDatePicker = this.FindControl<DatePicker>("FromDatePicker");
            _toDatePicker = this.FindControl<DatePicker>("ToDatePicker");

            // Устанавливаем значения по умолчанию: последние 5 дней
            _toDatePicker.SelectedDate = DateTime.Today;
            _fromDatePicker.SelectedDate = DateTime.Today.AddDays(-5);

            // Подписка на изменение размера холста
            _canvas.SizeChanged += OnCanvasSizeChanged;

            // Загрузка данных (последние 5 дней по умолчанию)
            _ = LoadChartData(); // Асинхронный вызов без блокировки
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }

        private async void OnApplyFilter(object sender, RoutedEventArgs e)
        {
            if (_fromDatePicker.SelectedDate.HasValue && _toDatePicker.SelectedDate.HasValue)
            {
                var from = _fromDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd");
                var to = _toDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd");
                await LoadChartData(from, to);
            }
        }

        private async void OnResetFilter(object sender, RoutedEventArgs e)
        {
            _fromDatePicker.SelectedDate = DateTime.Today.AddDays(-5);
            _toDatePicker.SelectedDate = DateTime.Today;
            await LoadChartData();
        }

        private async Task LoadChartData(string from = null, string to = null)
        {
            try
            {
                // Формируем URL: либо по диапазону, либо за N дней
                string query;
                if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to))
                {
                    query = $"?from={from}&to={to}";
                }
                else
                {
                    query = "?days=5"; // значение по умолчанию
                }

                var url = $"http://127.0.0.1:8000/audit/orders/stats/{query}";
                var response = await _client.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                _cachedStats = JsonConvert.DeserializeObject<OrderStatsResponse>(json);

                DrawGanttChart();
            }
            catch (Exception ex)
            {
                DrawError(ex.Message);
            }
        }

        private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_cachedStats != null)
            {
                DrawGanttChart();
            }
        }

        private void DrawGanttChart()
        {
            _canvas.Children.Clear();

            if (_cachedStats?.Dates == null || _cachedStats.OrderCounts == null || !_cachedStats.Dates.Any())
            {
                DrawError("Нет данных для отображения.");
                return;
            }

            // === ФИЛЬТРАЦИЯ: оставляем только даты с ненулевыми заказами ===
            var filteredData = _cachedStats.Dates
                .Select((date, index) => new { Date = date, Count = _cachedStats.OrderCounts[index] })
                .Where(x => x.Count > 0) // Показываем только даты с заказами
                .ToList();

            if (!filteredData.Any())
            {
                DrawError("Нет данных для отображения (все значения = 0).");
                return;
            }

            var width = _canvas.Bounds.Width > 0 ? _canvas.Bounds.Width : 800;
            var height = _canvas.Bounds.Height > 0 ? _canvas.Bounds.Height : 400;

            var maxCount = filteredData.Max(x => x.Count);
            var topMargin = 60;
            var bottomMargin = 50;
            var leftMargin = 120;
            var rightMargin = 60;
            var availableHeight = height - topMargin - bottomMargin;
            var availableWidth = Math.Max(width - leftMargin - rightMargin, 100);

            var barHeight = Math.Max(availableHeight / filteredData.Count, 20);
            var barSpacing = 8;

            var axisColor = new SolidColorBrush(Color.Parse("#555"));
            var labelColor = Brushes.Gray;
            var barBrush = new SolidColorBrush(Color.Parse("#4CAF50"));

            // === Ось X: размечаем значения количества ===
            var xTicks = new[] { 0.0, 0.25, 0.5, 0.75, 1.0 };
            foreach (var t in xTicks)
            {
                var value = (int)(maxCount * t);
                var x = leftMargin + t * availableWidth;

                var label = new TextBlock
                {
                    Text = value.ToString(),
                    Foreground = Brushes.White,
                    FontSize = 12,
                    TextAlignment = TextAlignment.Center
                };
                Canvas.SetLeft(label, x - 15);
                Canvas.SetTop(label, height - bottomMargin + 10);
                _canvas.Children.Add(label);

                if (t > 0)
                {
                    var line = new Line
                    {
                        StartPoint = new Point(x, topMargin),
                        EndPoint = new Point(x, topMargin + availableHeight),
                        Stroke = axisColor,
                        StrokeThickness = 1,
                        Opacity = 0.2
                    };
                    _canvas.Children.Add(line);
                }
            }

            // === Ось Y: рисуем только отфильтрованные даты ===
            for (int i = 0; i < filteredData.Count; i++)
            {
                var item = filteredData[i];
                var y = topMargin + i * (barHeight + barSpacing) + barHeight / 2;

                // Метка даты
                var dateLabel = new TextBlock
                {
                    Text = item.Date,
                    Foreground = Brushes.White,
                    FontSize = 12,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                    Width = leftMargin - 20
                };
                Canvas.SetLeft(dateLabel, 10);
                Canvas.SetTop(dateLabel, y - 10);
                _canvas.Children.Add(dateLabel);

                // Длина бара
                var barProgress = (double)item.Count / maxCount;
                var barWidth = barProgress * availableWidth;

                // Сам бар
                var rect = new Rectangle
                {
                    Width = barWidth,
                    Height = barHeight - barSpacing,
                    Fill = barBrush,
                    Opacity = 0.8,
                    RadiusX = 4,
                    RadiusY = 4
                };
                Canvas.SetLeft(rect, leftMargin);
                Canvas.SetTop(rect, y - (barHeight - barSpacing) / 2);
                _canvas.Children.Add(rect);

                // Подпись значения
                var countText = new TextBlock
                {
                    Text = item.Count.ToString(),
                    Foreground = Brushes.White,
                    FontSize = 12,
                    FontWeight = FontWeight.Bold,
                    Padding = new Thickness(4, 0)
                };
                Canvas.SetLeft(countText, leftMargin + barWidth + 2);
                Canvas.SetTop(countText, y - 10);
                _canvas.Children.Add(countText);
            }

            // Подписи осей
            var xAxisLabel = new TextBlock
            {
                Text = "Количество заказов",
                Foreground = labelColor,
                FontSize = 12
            };
            Canvas.SetLeft(xAxisLabel, width / 2 - 50);
            Canvas.SetTop(xAxisLabel, height - 30);
            _canvas.Children.Add(xAxisLabel);

            var yAxisLabel = new TextBlock
            {
                Text = "Периоды",
                Foreground = labelColor,
                FontSize = 12,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            Canvas.SetLeft(yAxisLabel, 10);
            Canvas.SetTop(yAxisLabel, 10);
            _canvas.Children.Add(yAxisLabel);
        }


        private void DrawError(string message)
        {
            _canvas.Children.Clear();

            var errorText = new TextBlock
            {
                Text = $"❌ {message}",
                Foreground = Brushes.Red,
                FontSize = 16,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 600
            };

            Canvas.SetLeft(errorText, 20);
            Canvas.SetTop(errorText, 20);
            _canvas.Children.Add(errorText);
        }
    }

    // Модель данных
    public class OrderStatsResponse
    {
        [JsonProperty("dates")]
        public List<string> Dates { get; set; }

        [JsonProperty("order_counts")]
        public List<int> OrderCounts { get; set; }

        [JsonProperty("period_days")]
        public int PeriodDays { get; set; }

        [JsonProperty("total_orders")]
        public int TotalOrders { get; set; }
    }
}
