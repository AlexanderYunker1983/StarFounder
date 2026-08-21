using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace StarFounder
{
    public partial class MainWindow : Window
    {
        private string? _selectedFilePath;
        private StarDetectionService _starDetectionService;
        private DetectionSettings _settings;
        private bool _isSynchronizing = false;

        public MainWindow()
        {
            InitializeComponent();
            _settings = new DetectionSettings();
            _starDetectionService = new StarDetectionService(_settings);
            this.Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Инициализируем настройки из UI после полной загрузки окна
            UpdateSettingsFromUI();
        }

        private void SelectFileButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.tiff|Все файлы|*.*",
                Title = "Выберите изображение для обработки"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _selectedFilePath = openFileDialog.FileName;
                LoadSourceImage(_selectedFilePath);
                ProcessButton.IsEnabled = true;
                StatusTextBlock.Text = $"Загружено: {Path.GetFileName(_selectedFilePath)}";
            }
        }

        private void LoadSourceImage(string filePath)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(filePath);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                SourceImageViewer.Source = bitmap;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ProcessButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFilePath) || !File.Exists(_selectedFilePath))
            {
                MessageBox.Show("Файл не выбран или не существует", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            UpdateSettingsFromUI();
            _starDetectionService = new StarDetectionService(_settings);

            // Очищаем старый результат и принудительно обновляем UI
            ResultImageViewer.Source = null;
            ResultImageViewer.UpdateLayout();
            Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);

            ProcessButton.IsEnabled = false;
            StatusTextBlock.Text = "Обработка...";

            var progress = new Progress<int>(percent =>
            {
                StatusTextBlock.Text = $"Обработка... {percent}%";
            });

            try
            {
                var result = await _starDetectionService.ProcessImageAsync(_selectedFilePath, progress);
                
                if (result != null && !string.IsNullOrEmpty(result.ResultImagePath) && File.Exists(result.ResultImagePath))
                {
                    LoadResultImage(result.ResultImagePath);
                    StatusTextBlock.Text = $"Обработка завершена. Найдено звезд: {result.DetectedStars.Count}";
                }
                else
                {
                    StatusTextBlock.Text = "Ошибка обработки";
                    MessageBox.Show("Не удалось обработать изображение", "Ошибка", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Ошибка: {ex.Message}";
                MessageBox.Show($"Ошибка обработки: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ProcessButton.IsEnabled = true;
            }
        }

        private void LoadResultImage(string filePath)
        {
            try
            {
                // Очищаем источник перед загрузкой нового изображения
                ResultImageViewer.Source = null;
                
                // Принудительно обновляем UI
                Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
                
                // Загружаем данные в MemoryStream чтобы обойти кэш WPF
                byte[] imageData;
                using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    imageData = new byte[fileStream.Length];
                    fileStream.Read(imageData, 0, (int)fileStream.Length);
                }
                
                // Создаем MemoryStream без using - BitmapImage загружает данные при EndInit()
                var memoryStream = new MemoryStream(imageData);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = memoryStream;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                
                ResultImageViewer.Source = bitmap;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки результата: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsExpander.IsExpanded = !SettingsExpander.IsExpanded;
        }

        private void SettingsChanged(object sender, RoutedEventArgs e)
        {
            UpdateSettingsFromUI();
        }

        private void UpdateSettingsFromUI()
        {
            if (_settings == null)
            {
                _settings = new DetectionSettings();
            }

            try
            {
                // Получаем элементы UI через FindName (поля могут не генерироваться для элементов внутри Expander)
                var useAdaptiveThreshold = this.FindName("UseAdaptiveThresholdCheckBox") as System.Windows.Controls.CheckBox;
                var fixedThreshold = this.FindName("FixedThresholdSlider") as System.Windows.Controls.Slider;
                var adaptiveThresholdFactor = this.FindName("AdaptiveThresholdFactorSlider") as System.Windows.Controls.Slider;
                var minStarSizePixels = this.FindName("MinStarSizePixelsSlider") as System.Windows.Controls.Slider;
                var useGaussianBlur = this.FindName("UseGaussianBlurCheckBox") as System.Windows.Controls.CheckBox;
                var gaussianBlurSize = this.FindName("GaussianBlurSizeSlider") as System.Windows.Controls.Slider;
                var useMedianFilter = this.FindName("UseMedianFilterCheckBox") as System.Windows.Controls.CheckBox;
                var medianFilterSize = this.FindName("MedianFilterSizeSlider") as System.Windows.Controls.Slider;
                var useBackgroundSubtraction = this.FindName("UseBackgroundSubtractionCheckBox") as System.Windows.Controls.CheckBox;
                var minPointsCount = this.FindName("MinPointsCountSlider") as System.Windows.Controls.Slider;
                var minBorderMargin = this.FindName("MinBorderMarginSlider") as System.Windows.Controls.Slider;
                var minContrast = this.FindName("MinContrastSlider") as System.Windows.Controls.Slider;
                var markerRadius = this.FindName("MarkerRadiusSlider") as System.Windows.Controls.Slider;
                var markerThickness = this.FindName("MarkerThicknessSlider") as System.Windows.Controls.Slider;

                // Если элементы не найдены, используем значения по умолчанию из DetectionSettings
                if (useAdaptiveThreshold == null || fixedThreshold == null)
                {
                    // UI еще не готов - используем текущие значения _settings или значения по умолчанию
                    return;
                }

                _settings.UseAdaptiveThreshold = useAdaptiveThreshold.IsChecked ?? true;
                _settings.FixedThreshold = (int)fixedThreshold.Value;
                _settings.AdaptiveThresholdFactor = adaptiveThresholdFactor?.Value ?? 2.5;
                _settings.MinStarSizePixels = minStarSizePixels != null ? (int)minStarSizePixels.Value : 5;
                _settings.UseGaussianBlur = useGaussianBlur?.IsChecked ?? true;
                _settings.GaussianBlurSize = gaussianBlurSize != null ? (int)gaussianBlurSize.Value : 3;
                _settings.UseMedianFilter = useMedianFilter?.IsChecked ?? false;
                _settings.MedianFilterSize = medianFilterSize != null ? (int)medianFilterSize.Value : 3;
                _settings.UseBackgroundSubtraction = useBackgroundSubtraction?.IsChecked ?? true;
                _settings.MinPointsCount = minPointsCount != null ? (int)minPointsCount.Value : 3;
                _settings.MinBorderMargin = minBorderMargin != null ? (int)minBorderMargin.Value : 10;
                _settings.MinContrast = minContrast != null ? (int)minContrast.Value : 30;
                _settings.MarkerRadius = markerRadius != null ? (int)markerRadius.Value : 10;
                _settings.MarkerThickness = markerThickness != null ? (int)markerThickness.Value : 3;
            }
            catch (Exception)
            {
                // Если произошла ошибка при доступе к UI элементам, используем значения по умолчанию
                // Это может произойти, если UI еще не полностью инициализирован
            }
        }

        private void SourceImageViewer_SourceChanged(object sender, EventArgs e)
        {
            SynchronizeViewers();
        }

        private void ResultImageViewer_SourceChanged(object sender, EventArgs e)
        {
            SynchronizeViewers();
        }

        private void SourceImageViewer_ScrollChanged(object sender, EventArgs e)
        {
            if (!_isSynchronizing)
            {
                _isSynchronizing = true;
                var zoom = SourceImageViewer.GetZoomFactor();
                var offset = SourceImageViewer.GetScrollOffset();
                ResultImageViewer.SynchronizeZoom(zoom);
                ResultImageViewer.SynchronizeScroll(offset);
                _isSynchronizing = false;
            }
        }

        private void ResultImageViewer_ScrollChanged(object sender, EventArgs e)
        {
            if (!_isSynchronizing)
            {
                _isSynchronizing = true;
                var zoom = ResultImageViewer.GetZoomFactor();
                var offset = ResultImageViewer.GetScrollOffset();
                SourceImageViewer.SynchronizeZoom(zoom);
                SourceImageViewer.SynchronizeScroll(offset);
                _isSynchronizing = false;
            }
        }

        private void SynchronizeViewers()
        {
            if (SourceImageViewer.Source != null && ResultImageViewer.Source != null)
            {
                _isSynchronizing = true;
                var zoom = SourceImageViewer.GetZoomFactor();
                var offset = SourceImageViewer.GetScrollOffset();
                ResultImageViewer.SynchronizeZoom(zoom);
                ResultImageViewer.SynchronizeScroll(offset);
                _isSynchronizing = false;
            }
        }

        private void ZoomInButton_Click(object sender, RoutedEventArgs e)
        {
            // Увеличиваем зум на исходном изображении
            SourceImageViewer.ZoomIn();
            
            // Синхронизируем зум и скролл с исходного на результат
            var zoom = SourceImageViewer.GetZoomFactor();
            var offset = SourceImageViewer.GetScrollOffset();
            ResultImageViewer.SynchronizeZoom(zoom);
            ResultImageViewer.SynchronizeScroll(offset);
        }

        private void ZoomOutButton_Click(object sender, RoutedEventArgs e)
        {
            // Уменьшаем зум на исходном изображении
            SourceImageViewer.ZoomOut();
            
            // Синхронизируем зум и скролл с исходного на результат
            var zoom = SourceImageViewer.GetZoomFactor();
            var offset = SourceImageViewer.GetScrollOffset();
            ResultImageViewer.SynchronizeZoom(zoom);
            ResultImageViewer.SynchronizeScroll(offset);
        }
    }
}
