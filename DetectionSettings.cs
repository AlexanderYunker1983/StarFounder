namespace StarFounder
{
    /// <summary>
    /// Настройки для детектирования звезд
    /// </summary>
    public class DetectionSettings
    {
        /// <summary>
        /// Использовать адаптивный порог вместо фиксированного
        /// </summary>
        public bool UseAdaptiveThreshold { get; set; } = true;

        /// <summary>
        /// Фиксированный порог яркости (используется если UseAdaptiveThreshold = false)
        /// </summary>
        public int FixedThreshold { get; set; } = 50;

        /// <summary>
        /// Коэффициент для адаптивного порога (mean + k * stddev)
        /// </summary>
        public double AdaptiveThresholdFactor { get; set; } = 2.5;

        /// <summary>
        /// Минимальное количество пикселей для признания объекта звездой
        /// </summary>
        public int MinPointsCount { get; set; } = 3;

        /// <summary>
        /// Максимальное количество пикселей для признания объекта звездой (для фильтрации больших объектов)
        /// </summary>
        public int MaxPointsCount { get; set; } = 10000;

        /// <summary>
        /// Минимальный размер звезды в пикселях (для фильтрации ложных срабатываний при адаптивном пороге)
        /// </summary>
        public int MinStarSizePixels { get; set; } = 5;

        /// <summary>
        /// Минимальный отступ от границ изображения в пикселях (для фильтрации ложных срабатываний на краях)
        /// </summary>
        public int MinBorderMargin { get; set; } = 10;

        /// <summary>
        /// Минимальный контраст звезды относительно фона (для фильтрации ложных срабатываний на светлом фоне)
        /// </summary>
        public int MinContrast { get; set; } = 30;

        /// <summary>
        /// Использовать улучшенную обработку для светлых изображений (вычитание локального фона)
        /// </summary>
        public bool UseBackgroundSubtraction { get; set; } = true;

        /// <summary>
        /// Применять Gaussian blur для сглаживания
        /// </summary>
        public bool UseGaussianBlur { get; set; } = true;

        /// <summary>
        /// Размер ядра для Gaussian blur
        /// </summary>
        public int GaussianBlurSize { get; set; } = 3;

        /// <summary>
        /// Применять median filter для удаления горячих пикселей
        /// </summary>
        public bool UseMedianFilter { get; set; } = false;

        /// <summary>
        /// Размер ядра для median filter
        /// </summary>
        public int MedianFilterSize { get; set; } = 3;

        /// <summary>
        /// Радиус круга для отображения звезд на результате
        /// </summary>
        public int MarkerRadius { get; set; } = 10;

        /// <summary>
        /// Толщина линии круга
        /// </summary>
        public int MarkerThickness { get; set; } = 3;
    }
}

