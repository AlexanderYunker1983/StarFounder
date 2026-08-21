using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenCvSharp;

namespace StarFounder
{
    public class StarDetectionService
    {
        private DetectionSettings _settings;

        public StarDetectionService(DetectionSettings? settings = null)
        {
            _settings = settings ?? new DetectionSettings();
        }

        public async Task<StarDetectionResult> ProcessImageAsync(string inputFilePath, IProgress<int>? progress = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    progress?.Report(10);

                    var inputImageOriginal = Cv2.ImRead(inputFilePath, ImreadModes.Unchanged);
                    var workCopy = Cv2.ImRead(inputFilePath, ImreadModes.Grayscale);

                    if (workCopy.Empty() || inputImageOriginal.Empty())
                    {
                        throw new Exception("Не удалось загрузить изображение");
                    }

                    progress?.Report(20);

                    // Предобработка изображения
                    var processedImage = PreprocessImage(workCopy);
                    
                    // Улучшенная обработка для светлых изображений
                    if (_settings.UseBackgroundSubtraction)
                    {
                        processedImage = SubtractBackground(processedImage);
                    }
                    
                    progress?.Report(40);

                    // Вычисляем адаптивный порог
                    var threshold = CalculateThreshold(processedImage);
                    progress?.Report(50);

                    // Находим звезды
                    var stars = DetectStars(processedImage, threshold);
                    progress?.Report(80);

                    // Рисуем найденные звезды на исходном изображении
                    DrawStars(inputImageOriginal, stars);
                    progress?.Report(90);

                    // Сохраняем результат с сохранением DPI исходного изображения
                    var outputDirectory = Path.GetDirectoryName(inputFilePath) ?? string.Empty;
                    var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(inputFilePath);
                    var resultPath = Path.Combine(outputDirectory, fileNameWithoutExtension + "_result.jpg");

                    // Получаем DPI исходного изображения
                    double dpiX = 96.0, dpiY = 96.0;
                    try
                    {
                        var sourceBitmap = new BitmapImage();
                        sourceBitmap.BeginInit();
                        sourceBitmap.UriSource = new Uri(inputFilePath);
                        sourceBitmap.CacheOption = BitmapCacheOption.OnLoad;
                        sourceBitmap.EndInit();
                        sourceBitmap.Freeze();
                        
                        dpiX = sourceBitmap.DpiX;
                        dpiY = sourceBitmap.DpiY;
                    }
                    catch
                    {
                        // Если не удалось получить DPI, используем значения по умолчанию
                    }

                    // Сохраняем через OpenCV во временный файл
                    var tempPath = Path.Combine(outputDirectory, fileNameWithoutExtension + "_temp.jpg");
                    Cv2.ImWrite(tempPath, inputImageOriginal, new ImageEncodingParam(ImwriteFlags.JpegQuality, 100));

                    // Пересохраняем с правильным DPI через WPF
                    SaveImageWithDpi(tempPath, resultPath, dpiX, dpiY);
                    
                    // Удаляем временный файл
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch { }

                    progress?.Report(100);

                    // Освобождаем ресурсы
                    inputImageOriginal.Dispose();
                    workCopy.Dispose();
                    processedImage.Dispose();

                    return new StarDetectionResult
                    {
                        DetectedStars = stars,
                        ResultImagePath = resultPath,
                        ProcessingTime = DateTime.Now
                    };
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка обработки изображения: {ex.Message}", ex);
                }
            });
        }

        private Mat PreprocessImage(Mat source)
        {
            var result = source.Clone();

            // Median filter для удаления горячих пикселей
            if (_settings.UseMedianFilter)
            {
                Cv2.MedianBlur(result, result, _settings.MedianFilterSize);
            }

            // Gaussian blur для сглаживания
            if (_settings.UseGaussianBlur)
            {
                Cv2.GaussianBlur(result, result, 
                    new OpenCvSharp.Size(_settings.GaussianBlurSize, _settings.GaussianBlurSize), 0);
            }

            return result;
        }

        private Mat SubtractBackground(Mat source)
        {
            // Вычитание локального фона для улучшения детектирования на светлых изображениях
            // Используем морфологическое открытие для оценки фона
            var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(21, 21));
            var background = new Mat();
            Cv2.MorphologyEx(source, background, MorphTypes.Open, kernel);
            
            // Вычитаем фон из исходного изображения
            var result = new Mat();
            Cv2.Subtract(source, background, result);
            
            // Нормализуем результат
            Cv2.Normalize(result, result, 0, 255, NormTypes.MinMax);
            
            kernel.Dispose();
            background.Dispose();
            
            return result;
        }

        private int CalculateThreshold(Mat image)
        {
            if (!_settings.UseAdaptiveThreshold)
            {
                return _settings.FixedThreshold;
            }

            // Вычисляем среднее и стандартное отклонение
            Scalar mean, stddev;
            Cv2.MeanStdDev(image, out mean, out stddev);

            var meanValue = mean.Val0;
            var stddevValue = stddev.Val0;

            // Адаптивный порог: mean + k * stddev
            var threshold = (int)(meanValue + _settings.AdaptiveThresholdFactor * stddevValue);
            
            // Ограничиваем диапазон
            return Math.Max(0, Math.Min(255, threshold));
        }

        private List<Star> DetectStars(Mat image, int threshold)
        {
            var widthOfImage = image.Cols;
            var heightOfImage = image.Rows;
            var minMargin = _settings.MinBorderMargin;

            // Транспонируем изображение для работы с данными (как в оригинале)
            var work = new Mat(new OpenCvSharp.Size(image.Height, image.Width), MatType.CV_8UC1);
            Cv2.Transpose(image, work);

            // Копируем данные в массив с учетом яркости
            var data = new byte[work.Total() * work.Channels()];
            unsafe
            {
                var pointer = work.DataPointer;
                for (var index = 0; index < work.Total() * work.Channels(); index++)
                {
                    data[index] = *(pointer + index);
                }
            }

            var stars = new List<Star>();

            // Находим звезды
            for (var xIndex = 0; xIndex < widthOfImage; xIndex++)
            {
                for (var yIndex = 0; yIndex < heightOfImage; yIndex++)
                {
                    var intensity = data[xIndex * heightOfImage + yIndex];
                    if (intensity > threshold)
                    {
                        var star = new Star();
                        ProceedPixel(xIndex, yIndex, star, data, widthOfImage, heightOfImage, threshold);
                        
                        // Фильтруем по размеру и отступу от границ
                        if (star.PointsCount >= _settings.MinPointsCount && 
                            star.PointsCount <= _settings.MaxPointsCount &&
                            star.PointsCount >= _settings.MinStarSizePixels)
                        {
                            // Проверяем отступ от границ изображения
                            if (star.X >= minMargin && 
                                star.X < widthOfImage - minMargin &&
                                star.Y >= minMargin && 
                                star.Y < heightOfImage - minMargin)
                            {
                                // Вычисляем яркость фона (простое приближение)
                                star.BackgroundLevel = threshold;
                                
                                // Проверяем минимальный контраст звезды относительно фона
                                var contrast = star.PeakIntensity - star.BackgroundLevel;
                                if (contrast >= _settings.MinContrast)
                                {
                                    star.CalculateMagnitude();
                                    stars.Add(star);
                                }
                            }
                        }
                    }
                    else
                    {
                        data[xIndex * heightOfImage + yIndex] = 0;
                    }
                }
            }

            work.Dispose();
            return stars;
        }

        private static void ProceedPixel(int x, int y, Star star, byte[] data, int widthOfImage, int heightOfImage, int threshold)
        {
            var intensity = (double)data[x * heightOfImage + y];
            star.AddWeightedPoint(x, y, intensity);
            data[x * heightOfImage + y] = 0;

            // Проверяем соседние пиксели (4-связность)
            var canCheckPixelDown = y + 1 < heightOfImage;
            if (canCheckPixelDown)
            {
                if (data[x * heightOfImage + y + 1] > threshold)
                {
                    ProceedPixel(x, y + 1, star, data, widthOfImage, heightOfImage, threshold);
                }
            }

            var canCheckPixelRight = x + 1 < widthOfImage;
            if (canCheckPixelRight)
            {
                if (data[(x + 1) * heightOfImage + y] > threshold)
                {
                    ProceedPixel(x + 1, y, star, data, widthOfImage, heightOfImage, threshold);
                }
            }

            var canCheckPixelUp = y - 1 >= 0;
            if (canCheckPixelUp)
            {
                if (data[x * heightOfImage + y - 1] > threshold)
                {
                    ProceedPixel(x, y - 1, star, data, widthOfImage, heightOfImage, threshold);
                }
            }

            var canCheckPixelLeft = x - 1 >= 0;
            if (canCheckPixelLeft)
            {
                if (data[(x - 1) * heightOfImage + y] > threshold)
                {
                    ProceedPixel(x - 1, y, star, data, widthOfImage, heightOfImage, threshold);
                }
            }
        }

        private void DrawStars(Mat image, List<Star> stars)
        {
            foreach (var star in stars)
            {
                image.Circle(
                    center: new OpenCvSharp.Point(
                        x: (int)star.X,
                        y: (int)star.Y),
                    radius: _settings.MarkerRadius,
                    color: Scalar.Red,
                    thickness: _settings.MarkerThickness,
                    lineType: LineTypes.AntiAlias);
            }
        }

        private void SaveImageWithDpi(string sourcePath, string targetPath, double dpiX, double dpiY)
        {
            // Загружаем изображение из временного файла
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(sourcePath);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();

            // Копируем пиксели
            var stride = bitmap.PixelWidth * ((bitmap.Format.BitsPerPixel + 7) / 8);
            var pixels = new byte[stride * bitmap.PixelHeight];
            bitmap.CopyPixels(pixels, stride, 0);

            // Создаем новый BitmapSource с правильным DPI
            var dpiBitmap = BitmapSource.Create(
                bitmap.PixelWidth,
                bitmap.PixelHeight,
                dpiX,
                dpiY,
                bitmap.Format,
                bitmap.Palette,
                pixels,
                stride);

            // Сохраняем через JpegBitmapEncoder
            var encoder = new JpegBitmapEncoder();
            encoder.QualityLevel = 100;
            encoder.Frames.Add(BitmapFrame.Create(dpiBitmap));

            using (var fileStream = new FileStream(targetPath, FileMode.Create))
            {
                encoder.Save(fileStream);
            }
        }
    }

    public class StarDetectionResult
    {
        public List<Star> DetectedStars { get; set; } = new List<Star>();
        public string ResultImagePath { get; set; } = string.Empty;
        public DateTime ProcessingTime { get; set; }
    }
}
