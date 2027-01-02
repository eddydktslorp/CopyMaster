using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CopyMaster
{
    /// <summary>Rueda de matiz y saturación con punto arrastrable para el acento de la interfaz.</summary>
    public sealed class ColorWheel : FrameworkElement
    {
        private const int BitmapSize = 160;
        private readonly BitmapSource _wheel;
        private Color _selected = Color.FromRgb(0x63, 0x66, 0xF1);
        private double _hue;
        private double _saturation;
        private bool _dragging;

        public event Action<Color> ColorChanged;

        public Color SelectedColor { get { return _selected; } }

        public ColorWheel()
        {
            Width = 160;
            Height = 160;
            Cursor = Cursors.Cross;
            Focusable = true;
            AutomationProperties.SetName(this, "Rueda cromática; arrastra el punto para elegir el color");
            _wheel = BuildWheel();
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            SetColor(_selected);
        }

        public void SetColor(Color color)
        {
            _selected = color;
            double value;
            ToHsv(color, out _hue, out _saturation, out value);
            InvalidateVisual();
        }

        private Geometry WheelGeometry()
        {
            double size = Math.Min(ActualWidth, ActualHeight);
            return new EllipseGeometry(new Point(ActualWidth / 2, ActualHeight / 2), size / 2 - 5, size / 2 - 5);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            if (ActualWidth <= 0 || ActualHeight <= 0) return;
            Geometry geometry = WheelGeometry();
            drawingContext.DrawGeometry(Brushes.Transparent, null, geometry);
            drawingContext.PushClip(geometry);
            drawingContext.DrawImage(_wheel, new Rect(0, 0, ActualWidth, ActualHeight));
            drawingContext.Pop();
            drawingContext.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), 1), geometry);
            Point center = new Point(ActualWidth / 2, ActualHeight / 2);
            double radius = Math.Max(1, Math.Min(ActualWidth, ActualHeight) / 2 - 5);
            Point marker = new Point(
                center.X + Math.Cos(_hue * 2 * Math.PI) * _saturation * radius,
                center.Y + Math.Sin(_hue * 2 * Math.PI) * _saturation * radius
            );
            drawingContext.DrawEllipse(Brushes.Black, new Pen(Brushes.Black, 3), marker, 6, 6);
            drawingContext.DrawEllipse(new SolidColorBrush(_selected), new Pen(Brushes.White, 2), marker, 5, 5);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            CaptureMouse();
            Focus();
            _dragging = true;
            Pick(e.GetPosition(this));
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging && e.LeftButton == MouseButtonState.Pressed) Pick(e.GetPosition(this));
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (_dragging)
            {
                _dragging = false;
                ReleaseMouseCapture();
                e.Handled = true;
            }
        }

        private void Pick(Point point)
        {
            double radius = Math.Max(1, Math.Min(ActualWidth, ActualHeight) / 2 - 5);
            double dx = point.X - ActualWidth / 2;
            double dy = point.Y - ActualHeight / 2;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            _saturation = Math.Min(1, distance / radius);
            _hue = (Math.Atan2(dy, dx) / (2 * Math.PI) + 1) % 1;
            _selected = ColorFromHsv(_hue, _saturation, 1);
            InvalidateVisual();
            Action<Color> handler = ColorChanged;
            if (handler != null) handler(_selected);
        }

        private static BitmapSource BuildWheel()
        {
            int stride = BitmapSize * 4;
            byte[] pixels = new byte[stride * BitmapSize];
            double center = (BitmapSize - 1) / 2.0;
            double radius = center - 2;
            for (int y = 0; y < BitmapSize; y++)
            {
                for (int x = 0; x < BitmapSize; x++)
                {
                    double dx = x - center;
                    double dy = y - center;
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    int offset = y * stride + x * 4;
                    if (distance > radius + 1) continue;
                    double alpha = distance > radius ? radius + 1 - distance : 1;
                    double hue = (Math.Atan2(dy, dx) / (2 * Math.PI) + 1) % 1;
                    Color color = ColorFromHsv(hue, Math.Min(1, distance / radius), 1);
                    pixels[offset] = color.B;
                    pixels[offset + 1] = color.G;
                    pixels[offset + 2] = color.R;
                    pixels[offset + 3] = (byte)Math.Round(alpha * 255);
                }
            }
            BitmapSource source = BitmapSource.Create(BitmapSize, BitmapSize, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            source.Freeze();
            return source;
        }

        public static Color ColorFromHsv(double hue, double saturation, double value)
        {
            hue = (hue % 1 + 1) % 1;
            saturation = Math.Max(0, Math.Min(1, saturation));
            value = Math.Max(0, Math.Min(1, value));
            int sector = (int)(hue * 6);
            double fraction = hue * 6 - sector;
            double p = value * (1 - saturation);
            double q = value * (1 - fraction * saturation);
            double t = value * (1 - (1 - fraction) * saturation);
            double r, g, b;
            switch (sector % 6)
            {
                case 0: r = value; g = t; b = p; break;
                case 1: r = q; g = value; b = p; break;
                case 2: r = p; g = value; b = t; break;
                case 3: r = p; g = q; b = value; break;
                case 4: r = t; g = p; b = value; break;
                default: r = value; g = p; b = q; break;
            }
            return Color.FromRgb((byte)Math.Round(r * 255), (byte)Math.Round(g * 255), (byte)Math.Round(b * 255));
        }

        private static void ToHsv(Color color, out double hue, out double saturation, out double value)
        {
            double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;
            value = max;
            saturation = max <= 0 ? 0 : delta / max;
            if (delta <= 0) { hue = 0; return; }
            if (max == r) hue = ((g - b) / delta + 6) % 6;
            else if (max == g) hue = (b - r) / delta + 2;
            else hue = (r - g) / delta + 4;
            hue /= 6;
        }
    }
}
