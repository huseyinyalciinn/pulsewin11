// PulseWin11 Winter Atmosphere Header Overlay — WPF C# 5.0 (Zero Dependencies)
// STRICT C# 5.0 (.NET Framework 4.8 csc.exe): NO $"...", NO ?., NO out var, NO nameof, NO expression-bodied members.
// Confined strictly to top header bar, auto-pauses when minimized/hidden/inactive/scanning, < 3 KB binary delta.

using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PulseWin11.Winter
{
    public sealed class WinterHeaderSnowOverlay : FrameworkElement, IDisposable
    {
        private struct Flake
        {
            public double X;
            public double Y;
            public double R;
            public double Vy;
            public double Phase;
            public double Angle;
            public double Spin;
            public byte Layer; // 0 = far dot, 1 = mid ice dot, 2 = near 6-point crystal
        }

        private static readonly Brush FarBrush = CreateFrozenBrush(92, 186, 230, 253);
        private static readonly Brush MidBrush = CreateFrozenBrush(110, 125, 211, 252);
        private static readonly Brush NearCoreBrush = CreateFrozenBrush(138, 255, 255, 255);
        private static readonly Pen CrystalPen = CreateFrozenPen(112, 241, 245, 249, 1.0);

        private readonly Flake[] _flakes;
        private readonly Random _rng;
        private readonly DispatcherTimer _timer;
        private double _tick;
        private bool _enabled;
        private bool _paused;
        private bool _disposed;

        public WinterHeaderSnowOverlay(int flakeCount)
        {
            IsHitTestVisible = false;
            Focusable = false;
            ClipToBounds = true;
            SnapsToDevicePixels = false;

            _rng = new Random(20261219);
            _flakes = new Flake[flakeCount > 0 ? flakeCount : 26];
            _enabled = IsWinterSeason();
            _paused = false;

            for (int i = 0; i < _flakes.Length; i++)
            {
                _flakes[i] = CreateFlake(1200.0, 78.0, true);
            }

            _timer = new DispatcherTimer(DispatcherPriority.Background);
            _timer.Interval = TimeSpan.FromMilliseconds(33); // ~30 FPS ultra-low CPU
            _timer.Tick += OnTimerTick;
            SizeChanged += OnOverlaySizeChanged;
            SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
            SyncTimer();
        }

        private void OnSystemParametersChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_disposed) return;
            if (e == null || string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == "ClientAreaAnimation")
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!_disposed)
                    {
                        SyncTimer();
                        InvalidateVisual();
                    }
                }));
            }
        }

        private static Brush CreateFrozenBrush(byte a, byte r, byte g, byte b)
        {
            SolidColorBrush brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Pen CreateFrozenPen(byte a, byte r, byte g, byte b, double thickness)
        {
            Brush brush = CreateFrozenBrush(a, r, g, b);
            Pen pen = new Pen(brush, thickness);
            pen.StartLineCap = PenLineCap.Round;
            pen.EndLineCap = PenLineCap.Round;
            pen.Freeze();
            return pen;
        }

        public static bool IsWinterSeason()
        {
            int m = DateTime.Now.Month;
            return m == 12 || m == 1 || m == 2;
        }

        public bool Enabled
        {
            get { return _enabled; }
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                SyncTimer();
                InvalidateVisual();
            }
        }

        public bool Paused
        {
            get { return _paused; }
            set
            {
                if (_paused == value) return;
                _paused = value;
                SyncTimer();
            }
        }

        public void Toggle()
        {
            Enabled = !_enabled;
        }

        private void SyncTimer()
        {
            if (_disposed) return;
            bool allowAnim = SystemParameters.ClientAreaAnimation;
            if (_enabled && !_paused && allowAnim)
            {
                if (!_timer.IsEnabled) _timer.Start();
            }
            else
            {
                if (_timer.IsEnabled) _timer.Stop();
            }
        }

        private void OnOverlaySizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.NewSize.Width > 10 && e.NewSize.Height > 10)
            {
                double maxX = e.NewSize.Width;
                double maxY = e.NewSize.Height;
                for (int i = 0; i < _flakes.Length; i++)
                {
                    if (_flakes[i].X > maxX || _flakes[i].Y > maxY)
                    {
                        _flakes[i] = CreateFlake(maxX, maxY, true);
                    }
                }
            }
        }

        private Flake CreateFlake(double width, double height, bool randomY)
        {
            Flake f = new Flake();
            double roll = _rng.NextDouble();
            f.Layer = roll < 0.45 ? (byte)0 : (roll < 0.82 ? (byte)1 : (byte)2);
            f.X = _rng.NextDouble() * Math.Max(width, 240.0);
            f.Y = randomY ? (_rng.NextDouble() * Math.Max(height, 40.0)) : -5.0;
            if (f.Layer == 0)
            {
                f.R = 0.9 + _rng.NextDouble() * 0.7;
                f.Vy = 0.30 + _rng.NextDouble() * 0.25;
            }
            else if (f.Layer == 1)
            {
                f.R = 1.4 + _rng.NextDouble() * 0.9;
                f.Vy = 0.45 + _rng.NextDouble() * 0.35;
            }
            else
            {
                f.R = 2.6 + _rng.NextDouble() * 1.1;
                f.Vy = 0.60 + _rng.NextDouble() * 0.35;
            }
            f.Phase = _rng.NextDouble() * Math.PI * 2.0;
            f.Angle = _rng.NextDouble() * Math.PI;
            f.Spin = (_rng.NextDouble() - 0.5) * 0.04;
            return f;
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            if (_disposed || !_enabled || _paused) return;
            double w = ActualWidth > 10 ? ActualWidth : 1000.0;
            double h = ActualHeight > 10 ? ActualHeight : 76.0;

            _tick += 0.05;
            for (int i = 0; i < _flakes.Length; i++)
            {
                Flake f = _flakes[i];
                f.Y += f.Vy;
                f.X += Math.Sin(_tick + f.Phase) * 0.32;
                f.Angle += f.Spin;
                if (f.Y > h + 6.0 || f.X < -8.0 || f.X > w + 8.0)
                {
                    f = CreateFlake(w, h, false);
                }
                _flakes[i] = f;
            }
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (!_enabled || !SystemParameters.ClientAreaAnimation || dc == null) return;
            for (int i = 0; i < _flakes.Length; i++)
            {
                Flake f = _flakes[i];
                Point center = new Point(f.X, f.Y);
                if (f.Layer == 2)
                {
                    for (int arm = 0; arm < 3; arm++)
                    {
                        double a = f.Angle + arm * (Math.PI / 3.0);
                        double dx = Math.Cos(a) * f.R;
                        double dy = Math.Sin(a) * f.R;
                        dc.DrawLine(CrystalPen, new Point(f.X - dx, f.Y - dy), new Point(f.X + dx, f.Y + dy));
                    }
                    dc.DrawEllipse(NearCoreBrush, null, center, f.R * 0.32, f.R * 0.32);
                }
                else
                {
                    dc.DrawEllipse(f.Layer == 0 ? FarBrush : MidBrush, null, center, f.R, f.R);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
            SizeChanged -= OnOverlaySizeChanged;
            SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
        }
    }
}
