using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StarFounder
{
    public partial class ZoomableImageViewer : UserControl
    {
        private const double MinZoom = 0.1;
        private const double MaxZoom = 10.0;
        private double _currentZoom = 1.0;
        private bool _isUpdating = false;

        public static readonly DependencyProperty SourceProperty =
            DependencyProperty.Register(
                nameof(Source),
                typeof(BitmapSource),
                typeof(ZoomableImageViewer),
                new PropertyMetadata(null, OnSourceChanged));

        public BitmapSource? Source
        {
            get => (BitmapSource?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        public event EventHandler? SourceChanged;
        public event EventHandler? ScrollChanged;

        public ZoomableImageViewer()
        {
            InitializeComponent();
        }

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ZoomableImageViewer viewer)
            {
                viewer.ImageView.Source = e.NewValue as BitmapSource;
                viewer.SourceChanged?.Invoke(viewer, EventArgs.Empty);
            }
        }

        public void ZoomIn()
        {
            var newZoom = Math.Min(MaxZoom, _currentZoom * 1.2);
            if (Math.Abs(newZoom - _currentZoom) > 0.01)
            {
                UpdateZoom(newZoom);
            }
        }

        public void ZoomOut()
        {
            var newZoom = Math.Max(MinZoom, _currentZoom / 1.2);
            if (Math.Abs(newZoom - _currentZoom) > 0.01)
            {
                UpdateZoom(newZoom);
            }
        }

        public void ResetZoom()
        {
            UpdateZoom(1.0);
        }

        private void ScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (!_isUpdating)
            {
                ScrollChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void UpdateZoom(double zoomFactor)
        {
            if (ScaleTransform == null) return;

            _currentZoom = zoomFactor;
            ScaleTransform.ScaleX = zoomFactor;
            ScaleTransform.ScaleY = zoomFactor;
        }

        public void SynchronizeZoom(double zoomFactor)
        {
            if (Math.Abs(_currentZoom - zoomFactor) > 0.01)
            {
                _isUpdating = true;
                UpdateZoom(zoomFactor);
                _isUpdating = false;
            }
        }

        public void SynchronizeScroll(Point offset)
        {
            _isUpdating = true;
            ScrollViewer.ScrollToHorizontalOffset(offset.X);
            ScrollViewer.ScrollToVerticalOffset(offset.Y);
            _isUpdating = false;
        }

        public Point GetScrollOffset()
        {
            return new Point(ScrollViewer.HorizontalOffset, ScrollViewer.VerticalOffset);
        }

        public double GetZoomFactor()
        {
            return _currentZoom;
        }
    }
}

