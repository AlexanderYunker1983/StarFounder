using System;

namespace StarFounder
{
    /// <summary>
    /// Представляет обнаруженную звезду с полной информацией
    /// </summary>
    public class Star
    {
        /// <summary>
        /// Субпиксельная координата X центра звезды
        /// </summary>
        public double X { get; set; }

        /// <summary>
        /// Субпиксельная координата Y центра звезды
        /// </summary>
        public double Y { get; set; }

        /// <summary>
        /// Количество пикселей в звезде
        /// </summary>
        public int PointsCount { get; set; }

        /// <summary>
        /// Суммарный поток (сумма яркостей всех пикселей)
        /// </summary>
        public double Flux { get; set; }

        /// <summary>
        /// Пиковая яркость (максимальное значение пикселя)
        /// </summary>
        public double PeakIntensity { get; set; }

        /// <summary>
        /// Средняя яркость фона вокруг звезды
        /// </summary>
        public double BackgroundLevel { get; set; }

        /// <summary>
        /// Видимая звездная величина (вычисляется из потока)
        /// </summary>
        public double Magnitude { get; set; }

        /// <summary>
        /// Полуширина профиля звезды (FWHM - Full Width at Half Maximum)
        /// </summary>
        public double FWHM { get; set; }

        /// <summary>
        /// Добавляет пиксель с учетом его яркости для взвешенного центроида
        /// </summary>
        public void AddWeightedPoint(int x, int y, double intensity)
        {
            if (PointsCount == 0)
            {
                PointsCount = 1;
                X = x;
                Y = y;
                Flux = intensity;
                PeakIntensity = intensity;
                return;
            }

            PointsCount++;
            Flux += intensity;
            
            if (intensity > PeakIntensity)
            {
                PeakIntensity = intensity;
            }

            // Взвешенный центроид: учитываем яркость пикселя
            var weight = intensity;
            var totalWeight = Flux;
            
            X = (X * (totalWeight - weight) + x * weight) / totalWeight;
            Y = (Y * (totalWeight - weight) + y * weight) / totalWeight;
        }

        /// <summary>
        /// Вычисляет видимую звездную величину из потока
        /// </summary>
        public void CalculateMagnitude(double zeroPointFlux = 100000.0)
        {
            if (Flux <= 0)
            {
                Magnitude = double.MaxValue;
                return;
            }

            // Простая формула: m = m0 - 2.5 * log10(F/F0)
            // где m0 - нулевая точка, F0 - поток нулевой точки
            var fluxRatio = Flux / zeroPointFlux;
            if (fluxRatio > 0)
            {
                Magnitude = -2.5 * Math.Log10(fluxRatio);
            }
        }
    }
}

