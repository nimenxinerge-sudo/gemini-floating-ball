using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GeminiFloatingBall
{
    internal static class NativeMethods
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const int SW_RESTORE = 9;

        public const int VK_LBUTTON = 0x01;
        public const int VK_RBUTTON = 0x02;
        public const int VK_MBUTTON = 0x04;
        public const byte VK_SHIFT = 0x10;
        public const byte VK_CONTROL = 0x11;
        public const byte VK_MENU = 0x12;
        public const int VK_ESCAPE = 0x1B;
        public const byte VK_LWIN = 0x5B;
        public const byte VK_C = 0x43;
        public const byte VK_G = 0x47;
        public const byte VK_S = 0x53;
        public const byte VK_V = 0x56;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern uint GetClipboardSequenceNumber();

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        public const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

        [StructLayout(LayoutKind.Sequential)]
        public struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetInformationJobObject(IntPtr hJob, int infoType, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION lpJobObjectInfo, uint cbJobObjectInfoLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        public static void SendCombo(byte mod1, byte mod2, byte key)
        {
            if (mod1 != 0)
            {
                keybd_event(mod1, 0, 0, UIntPtr.Zero);
                Thread.Sleep(20);
            }
            if (mod2 != 0)
            {
                keybd_event(mod2, 0, 0, UIntPtr.Zero);
                Thread.Sleep(20);
            }
            keybd_event(key, 0, 0, UIntPtr.Zero);
            Thread.Sleep(30);
            keybd_event(key, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            Thread.Sleep(20);
            if (mod2 != 0)
            {
                keybd_event(mod2, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                Thread.Sleep(20);
            }
            if (mod1 != 0)
            {
                keybd_event(mod1, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
        }
    }

    internal sealed class Gemini3DOrbitView : Grid
    {
        private const double TiltDeg = -24.0;
        private const double OrbitDurationMs = 800.0;
        private const double DockDurationMs = 380.0;
        private const double VoiceAnimDurationMs = 360.0;
        private const double StartAngleDeg = 150.0;

        private readonly Grid _scaleRoot;
        private readonly ScaleTransform _scaleTransform;
        private readonly RotateTransform _wobbleRotateTransform;
        private readonly TranslateTransform _wobbleTranslateTransform;
        private readonly TranslateTransform _starLiftTransform;
        private readonly ScaleTransform _starJellyScale;
        private readonly SkewTransform _starJellySkew;
        private readonly RotateTransform _starWobbleRotate;
        private readonly TranslateTransform _starParallaxTranslate;
        private readonly RotateTransform _backRingRotate;
        private readonly TranslateTransform _backRingTranslate;
        private readonly RotateTransform _frontRingRotate;
        private readonly TranslateTransform _frontRingTranslate;
        private readonly Canvas _layer1Back;
        private readonly Grid _layer2StarHost;
        private readonly Image _starImage;
        private readonly DropShadowEffect _starShadowEffect;
        private readonly Image _starGlowImage;
        private readonly Canvas _layer3Front;
        private readonly Canvas _layer4Effects;

        private readonly double _size;
        private readonly double _cx;
        private readonly double _cy;

        private bool _renderHooked = false;
        private bool _orbitActive = false;
        private long _orbitStartTicks = 0;

        private double _dockProgress = 0.0;
        private double _dockTarget = 0.0;
        private double _dockFrom = 0.0;
        private bool _dockAnimActive = false;
        private long _dockStartTicks = 0;
        private bool _dockPulseActive = false;
        private long _dockPulseStartTicks = 0;
        private bool _dockPulsePlayed = false;
        private double _renderedDockEased = -1.0;
        private double _renderedDockPulse = -1.0;
        private double _voiceProgress = 0.0;
        private double _voiceTarget = 0.0;
        private double _voiceFrom = 0.0;
        private bool _voiceAnimActive = false;
        private long _voiceStartTicks = 0;
        private bool _voiceActive = false;
        private long _voiceBreatheStartTicks = 0;
        private long _lastVoiceRedrawTicks = 0;
        private double _renderedVoiceEased = -1.0;
        private double _renderedVoiceBreathe = -1.0;

        private double _currentScale = 1.0;
        private double _targetScale = 1.0;
        private double _currentHover = 0.0;
        private double _targetHover = 0.0;
        private long _lastFrameTicks = 0;
        private bool _isPressed = false;

        // 3D layered parallax + Q-elastic jelly wobble spring state
        private double _wobbleAngle = 0.0;
        private double _wobbleAngularVel = 0.0;
        private double _wobbleOffsetX = 0.0;
        private double _wobbleOffsetY = 0.0;
        private double _wobbleVelX = 0.0;
        private double _wobbleVelY = 0.0;
        private double _jellySqX = 0.0;
        private double _jellySqVelX = 0.0;
        private double _jellySqY = 0.0;
        private double _jellySqVelY = 0.0;
        private double _jellySkewX = 0.0;
        private double _jellySkewVelX = 0.0;
        private double _jellySkewY = 0.0;
        private double _jellySkewVelY = 0.0;

        private readonly List<UIElement> _staticBackElems = new List<UIElement>();
        private readonly List<UIElement> _staticFrontElems = new List<UIElement>();
        private readonly List<UIElement> _dynamicElems = new List<UIElement>();

        public Gemini3DOrbitView(double size, BitmapSource starBitmap)
        {
            _size = size;
            _cx = size / 2.0;
            _cy = size / 2.0;

            Width = size;
            Height = size;
            Background = Brushes.Transparent;
            ClipToBounds = false;

            _scaleTransform = new ScaleTransform(1.0, 1.0);
            _wobbleRotateTransform = new RotateTransform(0.0);
            _wobbleTranslateTransform = new TranslateTransform(0.0, 0.0);
            var rootTransforms = new TransformGroup();
            rootTransforms.Children.Add(_scaleTransform);
            rootTransforms.Children.Add(_wobbleRotateTransform);
            rootTransforms.Children.Add(_wobbleTranslateTransform);

            _scaleRoot = new Grid
            {
                Width = size,
                Height = size,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = rootTransforms,
                Background = Brushes.Transparent,
                ClipToBounds = false
            };

            _backRingRotate = new RotateTransform(0.0);
            _backRingTranslate = new TranslateTransform(0.0, 0.0);
            var backTransforms = new TransformGroup();
            backTransforms.Children.Add(_backRingRotate);
            backTransforms.Children.Add(_backRingTranslate);
            _layer1Back = new Canvas
            {
                Width = size,
                Height = size,
                IsHitTestVisible = false,
                ClipToBounds = false,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = backTransforms
            };

            _starJellyScale = new ScaleTransform(1.0, 1.0);
            _starJellySkew = new SkewTransform(0.0, 0.0);
            _starWobbleRotate = new RotateTransform(0.0);
            _starLiftTransform = new TranslateTransform(0.0, 0.0);
            _starParallaxTranslate = new TranslateTransform(0.0, 0.0);
            var starTransforms = new TransformGroup();
            starTransforms.Children.Add(_starJellyScale);
            starTransforms.Children.Add(_starJellySkew);
            starTransforms.Children.Add(_starWobbleRotate);
            starTransforms.Children.Add(_starLiftTransform);
            starTransforms.Children.Add(_starParallaxTranslate);

            _layer2StarHost = new Grid
            {
                Width = size,
                Height = size,
                IsHitTestVisible = false,
                ClipToBounds = false,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = starTransforms
            };
            double starRenderSize = size * 0.88;
            _starImage = new Image
            {
                Source = starBitmap,
                Width = starRenderSize,
                Height = starRenderSize,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            RenderOptions.SetBitmapScalingMode(_starImage, BitmapScalingMode.HighQuality);
            _starShadowEffect = new DropShadowEffect
            {
                Color = Color.FromArgb(110, 12, 18, 32),
                BlurRadius = Math.Max(5.0, size * 0.09),
                ShadowDepth = Math.Max(1.5, size * 0.022),
                Direction = 290,
                Opacity = 0.32
            };
            _starImage.Effect = _starShadowEffect;

            _starGlowImage = new Image
            {
                Source = starBitmap,
                Width = starRenderSize,
                Height = starRenderSize,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.0
            };
            RenderOptions.SetBitmapScalingMode(_starGlowImage, BitmapScalingMode.HighQuality);
            _starGlowImage.Effect = new BlurEffect { Radius = Math.Max(3.0, size * 0.06) };

            _layer2StarHost.Children.Add(_starGlowImage);
            _layer2StarHost.Children.Add(_starImage);

            _frontRingRotate = new RotateTransform(0.0);
            _frontRingTranslate = new TranslateTransform(0.0, 0.0);
            var frontTransforms = new TransformGroup();
            frontTransforms.Children.Add(_frontRingRotate);
            frontTransforms.Children.Add(_frontRingTranslate);
            _layer3Front = new Canvas
            {
                Width = size,
                Height = size,
                IsHitTestVisible = false,
                ClipToBounds = false,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = frontTransforms
            };
            _layer4Effects = new Canvas { Width = size, Height = size, IsHitTestVisible = false, ClipToBounds = false };

            _scaleRoot.Children.Add(_layer1Back);
            _scaleRoot.Children.Add(_layer2StarHost);
            _scaleRoot.Children.Add(_layer3Front);
            _scaleRoot.Children.Add(_layer4Effects);
            Children.Add(_scaleRoot);

            RenderStaticOrbitGeometry(0.0, 0.0, 0.0, 0.0);
        }

        private void GetDockGeometry(double d, double v, out double tiltRad, out double ringCy, out double rx, out double ry, out double secAlpha, out double starOffsetY)
        {
            if (d > 0.001)
            {
                tiltRad = TiltDeg * (1.0 - d) * Math.PI / 180.0;
                ringCy = _cy + _size * 0.43 * d;
                rx = _size * (0.44 - 0.04 * d);
                ry = _size * (0.145 - 0.030 * d);
                secAlpha = Math.Max(0.0, 1.0 - d * 1.45);
                starOffsetY = -_size * 0.065 * d;
                return;
            }
            tiltRad = TiltDeg * (1.0 - v) * Math.PI / 180.0;
            ringCy = _cy - _size * 0.42 * v;
            rx = _size * (0.44 - 0.08 * v);
            ry = _size * (0.145 - 0.030 * v);
            secAlpha = Math.Max(0.0, 1.0 - v * 1.45);
            starOffsetY = _size * 0.055 * v;
        }

        private Point OrbitPointAt(double deg, double rx, double ry, double ringCy, double tiltRad)
        {
            double rad = deg * Math.PI / 180.0;
            double x0 = rx * Math.Cos(rad);
            double y0 = ry * Math.Sin(rad);
            double cosT = Math.Cos(tiltRad);
            double sinT = Math.Sin(tiltRad);
            return new Point(
                _cx + x0 * cosT - y0 * sinT,
                ringCy + x0 * sinT + y0 * cosT
            );
        }

        private Point OrbitPoint(double deg, double rxScale, double ryScale)
        {
            double d = SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0);
            double v = SolveCubicBezier(_voiceProgress, 0.22, 1.0, 0.36, 1.0);
            double tiltRad, ringCy, rx, ry, secAlpha, starOffsetY;
            GetDockGeometry(d, v, out tiltRad, out ringCy, out rx, out ry, out secAlpha, out starOffsetY);
            return OrbitPointAt(deg, rx * rxScale, ry * ryScale, ringCy, tiltRad);
        }

        private static Color LerpColor(Color a, Color b, double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return Color.FromArgb(
                (byte)Math.Round(a.A + (b.A - a.A) * t),
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t)
            );
        }

        private static Color OrbitPalette(double deg)
        {
            double norm = ((deg % 360.0) + 360.0) % 360.0 / 360.0;
            Color pureWhite = Color.FromRgb(0xFF, 0xFF, 0xFF);
            Color mistWhite = Color.FromRgb(0xEA, 0xF2, 0xFF);
            double wave = 0.5 - 0.5 * Math.Cos(norm * 2.0 * Math.PI);
            return LerpColor(pureWhite, mistWhite, wave);
        }

        private static System.Windows.Shapes.Path MakeArcSegment(Point p0, Point p1, Color strokeColor, double thickness, double opacity)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(p0, false, false);
                ctx.LineTo(p1, true, true);
            }
            geo.Freeze();
            var brush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(opacity * 255), strokeColor.R, strokeColor.G, strokeColor.B));
            brush.Freeze();
            return new System.Windows.Shapes.Path
            {
                Data = geo,
                Stroke = brush,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
        }

        private static System.Windows.Shapes.Path MakeContinuousArc(double startDeg, double endDeg, double yShift, Func<double, Point> ptFn, Brush stroke, double thickness)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                double step = 1.5;
                Point first = ptFn(startDeg);
                first.Y += yShift;
                ctx.BeginFigure(first, false, false);
                var pts = new List<Point>();
                for (double a = startDeg + step; a < endDeg; a += step)
                {
                    Point p = ptFn(a);
                    p.Y += yShift;
                    pts.Add(p);
                }
                Point last = ptFn(endDeg);
                last.Y += yShift;
                pts.Add(last);
                ctx.PolyLineTo(pts, true, true);
            }
            geo.Freeze();
            return new System.Windows.Shapes.Path
            {
                Data = geo,
                Stroke = stroke,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
        }

        private void ClearStaticOrbitGeometry()
        {
            foreach (var el in _staticBackElems) _layer1Back.Children.Remove(el);
            foreach (var el in _staticFrontElems) _layer3Front.Children.Remove(el);
            _staticBackElems.Clear();
            _staticFrontElems.Clear();
        }

        private void AddStaticBack(UIElement el)
        {
            int idx = _staticBackElems.Count;
            if (idx > _layer1Back.Children.Count) idx = _layer1Back.Children.Count;
            _layer1Back.Children.Insert(idx, el);
            _staticBackElems.Add(el);
        }

        private void AddStaticFront(UIElement el)
        {
            int idx = _staticFrontElems.Count;
            if (idx > _layer3Front.Children.Count) idx = _layer3Front.Children.Count;
            _layer3Front.Children.Insert(idx, el);
            _staticFrontElems.Add(el);
        }

        private void RenderStaticOrbitGeometry(double d, double pulse, double v, double breathe)
        {
            if (Math.Abs(_renderedDockEased - d) < 0.0005 && Math.Abs(_renderedDockPulse - pulse) < 0.0005
                && Math.Abs(_renderedVoiceEased - v) < 0.0005 && Math.Abs(_renderedVoiceBreathe - breathe) < 0.008) return;
            _renderedDockEased = d;
            _renderedDockPulse = pulse;
            _renderedVoiceEased = v;
            _renderedVoiceBreathe = breathe;

            ClearStaticOrbitGeometry();

            double tiltRad, ringCy, rx, ry, secAlpha, starOffsetY;
            GetDockGeometry(d, v, out tiltRad, out ringCy, out rx, out ry, out secAlpha, out starOffsetY);
            _starLiftTransform.Y = starOffsetY;

            double voiceHi = (d > 0.05) ? 0.0 : v;
            double baseThickness = Math.Max(1.0, _size * 0.015);
            double ringBoost = 1.0 + 0.32 * pulse + voiceHi * (0.95 + 0.35 * breathe);
            double backMul = 1.0 + 0.22 * d + 0.65 * voiceHi;
            Color cPureWhite = Color.FromRgb(0xFF, 0xFF, 0xFF);
            Color cMistWhite = Color.FromRgb(0xF4, 0xF8, 0xFF);
            Color cCoolMist = Color.FromRgb(0xE8, 0xF0, 0xFF);

            if (d > 0.05 || pulse > 0.01 || voiceHi > 0.05)
            {
                double glowW = rx * 2.4;
                double glowH = ry * 2.4;
                byte coreA = (byte)Math.Min(255, Math.Round((0.26 * d + 0.28 * pulse + (0.28 + 0.16 * breathe) * voiceHi) * 255));
                byte midA = (byte)Math.Min(255, Math.Round((0.15 * d + 0.20 * pulse + (0.16 + 0.10 * breathe) * voiceHi) * 255));
                var dockGlow = new Ellipse
                {
                    Width = glowW,
                    Height = glowH,
                    Fill = new RadialGradientBrush
                    {
                        GradientStops = new GradientStopCollection
                        {
                            new GradientStop(Color.FromArgb(coreA, cPureWhite.R, cPureWhite.G, cPureWhite.B), 0.0),
                            new GradientStop(Color.FromArgb(midA, cCoolMist.R, cCoolMist.G, cCoolMist.B), 0.55),
                            new GradientStop(Color.FromArgb(0, cCoolMist.R, cCoolMist.G, cCoolMist.B), 1.0)
                        }
                    }
                };
                Canvas.SetLeft(dockGlow, _cx - glowW / 2.0);
                Canvas.SetTop(dockGlow, ringCy - glowH / 2.0);
                AddStaticBack(dockGlow);
            }

            // Back half-ring (180..360 deg): hazy translucent white mist
            var backHazeBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(68 * backMul * ringBoost)), cPureWhite.R, cPureWhite.G, cPureWhite.B), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(84 * backMul * ringBoost)), cCoolMist.R, cCoolMist.G, cCoolMist.B), 0.5),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(68 * backMul * ringBoost)), cPureWhite.R, cPureWhite.G, cPureWhite.B), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            backHazeBrush.Freeze();

            var backSoftBrush = new SolidColorBrush(Color.FromArgb((byte)Math.Min(255, Math.Round((76 + 18 * d + 115 * voiceHi) * (1.0 + 0.32 * pulse))), cMistWhite.R, cMistWhite.G, cMistWhite.B));
            backSoftBrush.Freeze();

            var backCoreBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((26 * backMul + 165 * voiceHi) * (1.0 + 0.32 * pulse))), 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((96 + 24 * d + 159 * voiceHi) * (1.0 + 0.32 * pulse))), 255, 255, 255), 0.5),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((26 * backMul + 165 * voiceHi) * (1.0 + 0.32 * pulse))), 255, 255, 255), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            backCoreBrush.Freeze();

            var backGlow = MakeContinuousArc(180.0, 360.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), backHazeBrush, baseThickness * (4.5 + 1.1 * voiceHi));
            backGlow.Effect = new BlurEffect { Radius = Math.Max(4.6, _size * 0.060) };
            AddStaticBack(backGlow);
            var backSoft = MakeContinuousArc(180.0, 360.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), backSoftBrush, baseThickness * (1.9 + 0.7 * voiceHi));
            backSoft.Effect = new BlurEffect { Radius = Math.Max(2.2, _size * 0.028) };
            AddStaticBack(backSoft);
            AddStaticBack(MakeContinuousArc(180.0, 360.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), backCoreBrush, baseThickness * (0.55 + 0.65 * voiceHi)));

            if (secAlpha > 0.02)
            {
                var secBrush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(42 * secAlpha), cPureWhite.R, cPureWhite.G, cPureWhite.B));
                secBrush.Freeze();
                var secCore = new SolidColorBrush(Color.FromArgb((byte)Math.Round(56 * secAlpha), 255, 255, 255));
                secCore.Freeze();
                double secShift = -_size * 0.062;
                var secGlow = MakeContinuousArc(235.0, 348.0, secShift, a => OrbitPointAt(a, rx * 0.85, ry * 0.78, ringCy, tiltRad), secBrush, baseThickness * 2.8);
                secGlow.Effect = new BlurEffect { Radius = Math.Max(3.2, _size * 0.042) };
                AddStaticBack(secGlow);
                var secThin = MakeContinuousArc(235.0, 348.0, secShift, a => OrbitPointAt(a, rx * 0.85, ry * 0.78, ringCy, tiltRad), secCore, baseThickness * 0.55);
                secThin.Effect = new BlurEffect { Radius = Math.Max(1.0, _size * 0.012) };
                AddStaticBack(secThin);
            }

            // Front half-ring (0..180 deg): hazy translucent frosted white halo (high-brightness white crown when voice active)
            var frontHazeBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((72 + 125 * voiceHi) * (1.0 + 0.32 * pulse + 0.15 * breathe * voiceHi))), cPureWhite.R, cPureWhite.G, cPureWhite.B), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((114 + 135 * voiceHi) * (1.0 + 0.32 * pulse + 0.15 * breathe * voiceHi))), cPureWhite.R, cPureWhite.G, cPureWhite.B), 0.5),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((72 + 125 * voiceHi) * (1.0 + 0.32 * pulse + 0.15 * breathe * voiceHi))), cPureWhite.R, cPureWhite.G, cPureWhite.B), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            frontHazeBrush.Freeze();

            var frontSoftBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((82 + 140 * voiceHi) * (1.0 + 0.32 * pulse))), 0xF8, 0xFB, 0xFF), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((130 + 125 * voiceHi) * (1.0 + 0.32 * pulse))), 0xF8, 0xFB, 0xFF), 0.5),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((82 + 140 * voiceHi) * (1.0 + 0.32 * pulse))), 0xF8, 0xFB, 0xFF), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            frontSoftBrush.Freeze();

            var frontCoreBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((56 + 160 * voiceHi) * (1.0 + 0.32 * pulse))), 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((158 + 97 * voiceHi) * (1.0 + 0.32 * pulse))), 255, 255, 255), 0.5),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round((56 + 160 * voiceHi) * (1.0 + 0.32 * pulse))), 255, 255, 255), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            frontCoreBrush.Freeze();

            var frontBlur = MakeContinuousArc(0.0, 180.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), frontHazeBrush, baseThickness * (4.8 + 0.7 * pulse + 1.4 * voiceHi));
            frontBlur.Effect = new BlurEffect { Radius = Math.Max(5.2, _size * 0.068) };
            AddStaticFront(frontBlur);
            var frontMid = MakeContinuousArc(0.0, 180.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), frontSoftBrush, baseThickness * (2.0 + 0.8 * voiceHi));
            frontMid.Effect = new BlurEffect { Radius = Math.Max(2.4, _size * 0.032) };
            AddStaticFront(frontMid);
            AddStaticFront(MakeContinuousArc(0.0, 180.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), frontCoreBrush, baseThickness * (0.58 + 0.15 * pulse + 0.70 * voiceHi)));
        }

        private static double SolveCubicBezier(double t, double x1, double y1, double x2, double y2)
        {
            if (t <= 0.0) return 0.0;
            if (t >= 1.0) return 1.0;
            double u = t;
            for (int i = 0; i < 6; i++)
            {
                double inv = 1.0 - u;
                double x = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
                double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
                if (Math.Abs(dx) < 1e-6) break;
                u = Math.Max(0.0, Math.Min(1.0, u - (x - t) / dx));
            }
            double iu = 1.0 - u;
            return 3.0 * iu * iu * u * y1 + 3.0 * iu * u * u * y2 + u * u * u;
        }

        public void SetHoverState(bool hovered)
        {
            _targetHover = hovered ? 1.0 : 0.0;
            if (!_isPressed) _targetScale = hovered ? 1.05 : 1.0;
            EnsureRenderLoop();
        }

        public void SetPressedState(bool pressed)
        {
            _isPressed = pressed;
            _targetScale = pressed ? 0.95 : (_targetHover > 0.5 ? 1.05 : 1.0);
            EnsureRenderLoop();
        }

        public void TriggerOrbit()
        {
            _orbitActive = true;
            _orbitStartTicks = Stopwatch.GetTimestamp();
            EnsureRenderLoop();
        }

        public void SetDockedBase(bool docked)
        {
            double next = docked ? 1.0 : 0.0;
            if (Math.Abs(_dockTarget - next) > 0.001 || Math.Abs(_dockProgress - next) > 0.005)
            {
                _dockTarget = next;
                _dockFrom = _dockProgress;
                _dockAnimActive = true;
                _dockStartTicks = Stopwatch.GetTimestamp();
                if (docked) _dockPulsePlayed = false;
                else _dockPulseActive = false;
                EnsureRenderLoop();
            }
        }

        public void SetVoiceActive(bool active)
        {
            double next = active ? 1.0 : 0.0;
            _voiceActive = active;
            if (Math.Abs(_voiceTarget - next) > 0.001 || Math.Abs(_voiceProgress - next) > 0.005)
            {
                _voiceTarget = next;
                _voiceFrom = _voiceProgress;
                _voiceAnimActive = true;
                _voiceStartTicks = Stopwatch.GetTimestamp();
                if (active)
                {
                    _voiceBreatheStartTicks = _voiceStartTicks;
                    _lastVoiceRedrawTicks = 0;
                }
                EnsureRenderLoop();
            }
            else if (active && !_renderHooked)
            {
                EnsureRenderLoop();
            }
        }

        public void RenderAtNormalizedProgress(double rawT)
        {
            _orbitActive = false;
            ApplyOrbitFrame(rawT);
        }

        public void RenderAtDockProgress(double rawDock, double pulse)
        {
            _orbitActive = false;
            _dockAnimActive = false;
            _dockPulseActive = false;
            _dockProgress = Math.Max(0.0, Math.Min(1.0, rawDock));
            double d = SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0);
            double v = SolveCubicBezier(_voiceProgress, 0.22, 1.0, 0.36, 1.0);
            RenderStaticOrbitGeometry(d, pulse, v, 0.0);
        }

        public void RenderAtVoiceProgress(double rawVoice, double breathe)
        {
            _orbitActive = false;
            _dockAnimActive = false;
            _dockProgress = 0.0;
            _voiceAnimActive = false;
            _voiceProgress = Math.Max(0.0, Math.Min(1.0, rawVoice));
            _voiceActive = _voiceProgress > 0.5;
            double v = SolveCubicBezier(_voiceProgress, 0.22, 1.0, 0.36, 1.0);
            RenderStaticOrbitGeometry(0.0, 0.0, v, Math.Max(0.0, Math.Min(1.0, breathe)));
        }

        public void DetachRenderLoop()
        {
            if (_renderHooked)
            {
                CompositionTarget.Rendering -= OnRenderFrame;
                _renderHooked = false;
            }
        }

        private void EnsureRenderLoop()
        {
            if (!_renderHooked)
            {
                _renderHooked = true;
                _lastFrameTicks = Stopwatch.GetTimestamp();
                CompositionTarget.Rendering += OnRenderFrame;
            }
        }

        public void ApplyDragImpulse(double dx, double dy)
        {
            dx = ClampRange(dx, -42.0, 42.0);
            dy = ClampRange(dy, -42.0, 42.0);

            _wobbleAngularVel = ClampRange(_wobbleAngularVel - dx * 5.0 + dy * 1.2, -280.0, 280.0);
            _wobbleVelX = ClampRange(_wobbleVelX - dx * 1.8, -72.0, 72.0);
            _wobbleVelY = ClampRange(_wobbleVelY - dy * 1.6, -72.0, 72.0);
            _jellySqVelX = ClampRange(_jellySqVelX + Math.Abs(dx) * 0.055 - Math.Abs(dy) * 0.032, -2.6, 2.6);
            _jellySqVelY = ClampRange(_jellySqVelY + Math.Abs(dy) * 0.055 - Math.Abs(dx) * 0.032, -2.6, 2.6);
            _jellySkewVelX = ClampRange(_jellySkewVelX - dx * 2.4, -170.0, 170.0);
            _jellySkewVelY = ClampRange(_jellySkewVelY - dy * 1.2, -110.0, 110.0);
            EnsureRenderLoop();
        }

        private static double ClampRange(double v, double min, double max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private static void StepSpring(ref double pos, ref double vel, double stiffness, double damping, double maxAbs, double dtSec)
        {
            double acc = -stiffness * pos - damping * vel;
            vel += acc * dtSec;
            pos = ClampRange(pos + vel * dtSec, -maxAbs, maxAbs);
        }

        private void ApplyWobbleTransforms()
        {
            double sx = ClampRange(1.0 + _jellySqX - _jellySqY * 0.55, 0.87, 1.15);
            double sy = ClampRange(1.0 / sx, 0.87, 1.15);
            _starJellyScale.ScaleX = sx;
            _starJellyScale.ScaleY = sy;
            _starJellySkew.AngleX = _jellySkewX;
            _starJellySkew.AngleY = _jellySkewY * 0.55;
            _starWobbleRotate.Angle = _wobbleAngle * 0.45;
            _starParallaxTranslate.X = _wobbleOffsetX * 0.35;
            _starParallaxTranslate.Y = _wobbleOffsetY * 0.35;

            _wobbleRotateTransform.Angle = _wobbleAngle * 0.55;
            _wobbleTranslateTransform.X = _wobbleOffsetX * 0.50;
            _wobbleTranslateTransform.Y = _wobbleOffsetY * 0.50;

            _backRingTranslate.X = -_wobbleOffsetX * 0.48;
            _backRingTranslate.Y = -_wobbleOffsetY * 0.35;
            _backRingRotate.Angle = -_wobbleAngle * 0.20;

            _frontRingTranslate.X = _wobbleOffsetX * 0.65;
            _frontRingTranslate.Y = _wobbleOffsetY * 0.45;
            _frontRingRotate.Angle = _wobbleAngle * 0.26;

            double motion = Math.Min(1.0, (Math.Abs(_wobbleOffsetX) + Math.Abs(_wobbleOffsetY)) / 4.5 + Math.Abs(_wobbleAngle) / 16.0);
            _starShadowEffect.ShadowDepth = Math.Max(1.5, _size * 0.022) + motion * (_size * 0.045);
            _starShadowEffect.BlurRadius = Math.Max(5.0, _size * 0.09) + motion * (_size * 0.055);
            _starShadowEffect.Direction = 290.0 - _wobbleOffsetX * 7.5;
        }

        private void ResetWobbleState()
        {
            _wobbleAngle = 0.0;
            _wobbleAngularVel = 0.0;
            _wobbleOffsetX = 0.0;
            _wobbleOffsetY = 0.0;
            _wobbleVelX = 0.0;
            _wobbleVelY = 0.0;
            _jellySqX = 0.0;
            _jellySqVelX = 0.0;
            _jellySqY = 0.0;
            _jellySqVelY = 0.0;
            _jellySkewX = 0.0;
            _jellySkewVelX = 0.0;
            _jellySkewY = 0.0;
            _jellySkewVelY = 0.0;
            ApplyWobbleTransforms();
        }

        private void StepWobblePhysics(double dtSec)
        {
            dtSec = ClampRange(dtSec, 0.001, 0.033);
            StepSpring(ref _wobbleAngle, ref _wobbleAngularVel, 175.0, 9.5, 18.0, dtSec);
            StepSpring(ref _wobbleOffsetX, ref _wobbleVelX, 210.0, 11.5, 4.8, dtSec);
            StepSpring(ref _wobbleOffsetY, ref _wobbleVelY, 210.0, 11.5, 4.8, dtSec);
            StepSpring(ref _jellySqX, ref _jellySqVelX, 265.0, 10.2, 0.12, dtSec);
            StepSpring(ref _jellySqY, ref _jellySqVelY, 265.0, 10.2, 0.12, dtSec);
            StepSpring(ref _jellySkewX, ref _jellySkewVelX, 230.0, 10.8, 9.0, dtSec);
            StepSpring(ref _jellySkewY, ref _jellySkewVelY, 230.0, 10.8, 9.0, dtSec);
            ApplyWobbleTransforms();
        }

        private bool IsWobbleIdle()
        {
            return Math.Abs(_wobbleAngle) < 0.08 && Math.Abs(_wobbleAngularVel) < 0.8
                && Math.Abs(_wobbleOffsetX) < 0.05 && Math.Abs(_wobbleOffsetY) < 0.05
                && Math.Abs(_wobbleVelX) < 0.5 && Math.Abs(_wobbleVelY) < 0.5
                && Math.Abs(_jellySqX) < 0.003 && Math.Abs(_jellySqVelX) < 0.04
                && Math.Abs(_jellySqY) < 0.003 && Math.Abs(_jellySqVelY) < 0.04
                && Math.Abs(_jellySkewX) < 0.08 && Math.Abs(_jellySkewVelX) < 0.8
                && Math.Abs(_jellySkewY) < 0.08 && Math.Abs(_jellySkewVelY) < 0.8;
        }

        private void StopRenderLoopIfIdle()
        {
            bool scaleDone = Math.Abs(_currentScale - _targetScale) < 0.001;
            bool hoverDone = Math.Abs(_currentHover - _targetHover) < 0.005;
            bool wobbleDone = IsWobbleIdle();
            if (!_orbitActive && !_dockAnimActive && !_dockPulseActive && !_voiceAnimActive && !_voiceActive && scaleDone && hoverDone && wobbleDone && _renderHooked)
            {
                _currentScale = _targetScale;
                _currentHover = _targetHover;
                _scaleTransform.ScaleX = _currentScale;
                _scaleTransform.ScaleY = _currentScale;
                _starGlowImage.Opacity = _currentHover * 0.42;
                ResetWobbleState();
                double d = SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0);
                double v = SolveCubicBezier(_voiceProgress, 0.22, 1.0, 0.36, 1.0);
                RenderStaticOrbitGeometry(d, 0.0, v, 0.0);
                CompositionTarget.Rendering -= OnRenderFrame;
                _renderHooked = false;
            }
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            double dtMs = (now - _lastFrameTicks) * 1000.0 / Stopwatch.Frequency;
            _lastFrameTicks = now;
            if (dtMs <= 0 || dtMs > 100) dtMs = 16.6;

            double smooth = 1.0 - Math.Exp(-dtMs / 42.0);
            _currentScale += (_targetScale - _currentScale) * smooth;
            _currentHover += (_targetHover - _currentHover) * smooth;
            _scaleTransform.ScaleX = _currentScale;
            _scaleTransform.ScaleY = _currentScale;
            _starGlowImage.Opacity = _currentHover * 0.42;
            StepWobblePhysics(dtMs / 1000.0);

            if (_dockAnimActive)
            {
                double elapsedDockMs = (now - _dockStartTicks) * 1000.0 / Stopwatch.Frequency;
                double tDock = elapsedDockMs / DockDurationMs;
                if (tDock >= 1.0)
                {
                    _dockProgress = _dockTarget;
                    _dockAnimActive = false;
                }
                else
                {
                    _dockProgress = _dockFrom + (_dockTarget - _dockFrom) * tDock;
                }
                if (_dockTarget > 0.5 && !_dockPulsePlayed && _dockProgress >= 0.55)
                {
                    _dockPulsePlayed = true;
                    _dockPulseActive = true;
                    _dockPulseStartTicks = now;
                }
            }

            if (_voiceAnimActive)
            {
                double elapsedVoiceMs = (now - _voiceStartTicks) * 1000.0 / Stopwatch.Frequency;
                double tVoice = elapsedVoiceMs / VoiceAnimDurationMs;
                if (tVoice >= 1.0)
                {
                    _voiceProgress = _voiceTarget;
                    _voiceAnimActive = false;
                }
                else
                {
                    _voiceProgress = _voiceFrom + (_voiceTarget - _voiceFrom) * tVoice;
                }
            }

            double pulseEnv = 0.0;
            if (_dockPulseActive)
            {
                double elapsedPulseMs = (now - _dockPulseStartTicks) * 1000.0 / Stopwatch.Frequency;
                double pt = elapsedPulseMs / (DockDurationMs * 0.85);
                if (pt >= 1.0) _dockPulseActive = false;
                else pulseEnv = Math.Sin(Math.PI * pt);
            }

            double breatheEnv = 0.0;
            bool shouldUpdateStatic = true;
            if (_voiceActive && _dockProgress < 0.05)
            {
                double breatheElapsedMs = (now - _voiceBreatheStartTicks) * 1000.0 / Stopwatch.Frequency;
                breatheEnv = 0.5 + 0.5 * Math.Sin(breatheElapsedMs * 0.0036);
                if (!_voiceAnimActive && !_dockAnimActive)
                {
                    double sinceRedrawMs = (now - _lastVoiceRedrawTicks) * 1000.0 / Stopwatch.Frequency;
                    if (_lastVoiceRedrawTicks > 0 && sinceRedrawMs < 32.0) shouldUpdateStatic = false;
                    else _lastVoiceRedrawTicks = now;
                }
            }

            if (shouldUpdateStatic)
            {
                double d = SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0);
                double v = SolveCubicBezier(_voiceProgress, 0.22, 1.0, 0.36, 1.0);
                RenderStaticOrbitGeometry(d, pulseEnv, v, breatheEnv);
            }

            if (_orbitActive)
            {
                double elapsedMs = (now - _orbitStartTicks) * 1000.0 / Stopwatch.Frequency;
                double rawT = elapsedMs / OrbitDurationMs;
                if (rawT >= 1.0)
                {
                    _orbitActive = false;
                    ClearDynamicVisuals();
                }
                else
                {
                    ApplyOrbitFrame(rawT);
                }
            }

            StopRenderLoopIfIdle();
        }

        public bool VerifyNoResidualAfterFullCycle()
        {
            for (int i = 1; i <= 60; i++)
            {
                ApplyOrbitFrame(i / 61.0);
            }
            ClearDynamicVisuals();

            for (int i = 1; i <= 30; i++)
            {
                RenderAtDockProgress(i / 30.0, i > 18 ? 0.4 : 0.0);
            }
            for (int i = 29; i >= 0; i--)
            {
                RenderAtDockProgress(i / 30.0, 0.0);
            }

            for (int i = 1; i <= 20; i++)
            {
                RenderAtVoiceProgress(i / 20.0, 0.8);
            }
            for (int i = 19; i >= 0; i--)
            {
                RenderAtVoiceProgress(i / 20.0, 0.0);
            }
            _voiceActive = false;

            for (int i = 1; i <= 60; i++)
            {
                ApplyOrbitFrame(i / 61.0);
            }
            ClearDynamicVisuals();

            ApplyDragImpulse(28.0, -10.0);
            ApplyDragImpulse(-18.0, 12.0);
            for (int i = 0; i < 180; i++)
            {
                StepWobblePhysics(1.0 / 60.0);
            }
            bool wobbleConverged = Math.Abs(_wobbleAngle) < 0.1
                && Math.Abs(_wobbleOffsetX) < 0.1
                && Math.Abs(_wobbleOffsetY) < 0.1
                && Math.Abs(_jellySqX) < 0.01
                && Math.Abs(_jellySkewX) < 0.1;
            ResetWobbleState();
            _renderHooked = false;

            return wobbleConverged
                && _dynamicElems.Count == 0
                && _layer4Effects.Children.Count == 0
                && _layer1Back.Children.Count == _staticBackElems.Count
                && _layer3Front.Children.Count == _staticFrontElems.Count;
        }

        private void AddDynamic(Canvas layer, UIElement elem)
        {
            layer.Children.Add(elem);
            _dynamicElems.Add(elem);
        }

        private void ClearDynamicVisuals()
        {
            foreach (var elem in _dynamicElems)
            {
                _layer1Back.Children.Remove(elem);
                _layer3Front.Children.Remove(elem);
                _layer4Effects.Children.Remove(elem);
            }
            _dynamicElems.Clear();
            _layer4Effects.Children.Clear();
        }

        private void ApplyOrbitFrame(double rawT)
        {
            ClearDynamicVisuals();
            if (rawT <= 0.0 || rawT >= 1.0) return;

            double eased = SolveCubicBezier(rawT, 0.35, 0.0, 0.25, 1.0);
            double envelope = Math.Sin(Math.PI * Math.Pow(rawT, 0.85));
            double headDeg = StartAngleDeg + 360.0 * eased;
            double trailSpan = 108.0;
            double step = 3.0;
            double baseThickness = Math.Max(1.3, _size * 0.019);

            for (double offset = trailSpan; offset >= 0.0; offset -= step)
            {
                double a0 = headDeg - offset;
                double a1 = headDeg - Math.Max(0.0, offset - step);
                double mid = (a0 + a1) * 0.5;
                double frac = 1.0 - (offset / trailSpan);
                double intensity = Math.Pow(frac, 1.85) * envelope;
                if (intensity < 0.02) continue;

                Point p0 = OrbitPoint(a0, 1.0, 1.0);
                Point p1 = OrbitPoint(a1, 1.0, 1.0);
                Color col = OrbitPalette(mid);

                double sinMid = Math.Sin(mid * Math.PI / 180.0);
                Canvas targetLayer = (sinMid > 0.0) ? _layer3Front : _layer1Back;

                var glowSeg = MakeArcSegment(p0, p1, col, baseThickness * (2.2 + 2.4 * frac), Math.Min(1.0, intensity * 0.42));
                var coreSeg = MakeArcSegment(p0, p1, Colors.White, baseThickness * (0.55 + 1.0 * frac), Math.Min(1.0, intensity * 0.78));
                AddDynamic(targetLayer, glowSeg);
                AddDynamic(targetLayer, coreSeg);
            }

            // Compact smooth orbital head glow tightly following the ring (no outer star spikes)
            Point headPt = OrbitPoint(headDeg, 1.0, 1.0);
            Color headColor = OrbitPalette(headDeg);
            bool headInFront = Math.Sin(headDeg * Math.PI / 180.0) > 0.0;
            double headDiameter = _size * (0.065 + 0.02 * envelope);
            double headRadius = headDiameter * 0.5;
            double headAlpha = headInFront ? envelope : (envelope * 0.65);

            var halo = new Ellipse
            {
                Width = headDiameter,
                Height = headDiameter,
                Fill = new RadialGradientBrush
                {
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb((byte)Math.Round(Math.Min(1.0, 0.80 * headAlpha) * 255), 255, 255, 255), 0.0),
                        new GradientStop(Color.FromArgb((byte)Math.Round(Math.Min(1.0, 0.32 * headAlpha) * 255), headColor.R, headColor.G, headColor.B), 0.35),
                        new GradientStop(Color.FromArgb((byte)Math.Round(Math.Min(1.0, 0.08 * headAlpha) * 255), headColor.R, headColor.G, headColor.B), 0.75),
                        new GradientStop(Color.FromArgb(0, headColor.R, headColor.G, headColor.B), 1.0)
                    }
                }
            };
            Canvas.SetLeft(halo, headPt.X - headRadius);
            Canvas.SetTop(halo, headPt.Y - headRadius);

            if (headInFront)
            {
                AddDynamic(_layer4Effects, halo);

                double shimmerOpacity = Math.Sin(Math.Sin(headDeg * Math.PI / 180.0) * Math.PI * 0.5) * 0.22 * envelope;
                if (shimmerOpacity > 0.01)
                {
                    var shimmer = new Ellipse
                    {
                        Width = _size * 0.36,
                        Height = _size * 0.36,
                        Fill = new RadialGradientBrush
                        {
                            GradientStops = new GradientStopCollection
                            {
                                new GradientStop(Color.FromArgb((byte)Math.Round(shimmerOpacity * 255), 255, 255, 255), 0.0),
                                new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0)
                            }
                        }
                    };
                    Canvas.SetLeft(shimmer, headPt.X - _size * 0.18);
                    Canvas.SetTop(shimmer, headPt.Y - _size * 0.18);
                    AddDynamic(_layer4Effects, shimmer);
                }
            }
            else
            {
                AddDynamic(_layer1Back, halo);
            }
        }
    }

    internal static class Program
    {
        private const double IconBaseSize = 76.0;
        private const double WindowBoxSize = 132.0;

        private static Window _window;
        private static Grid _outerHost;
        private static Grid _rootGrid;
        private static Gemini3DOrbitView _orbitView;
        private static MenuItem _smallModeMenuItem;
        private static MenuItem _quickChatModeMenuItem;
        private static IntPtr _lastExternalHwnd = IntPtr.Zero;
        private static bool _isMouseDown = false;
        private static bool _hasDragged = false;
        private static bool _smallTopmostMode = true;
        private static bool _quickChatMode = true;
        private static int _lastQuickChatTick = 0;
        private static NativeMethods.POINT _startCursorPoint;
        private static NativeMethods.POINT _lastDragCursorPoint;
        private static double _startWinLeft = 0.0;
        private static double _startWinTop = 0.0;
        private static string _configPath;
        private static DispatcherTimer _activeTimer;
        private static DispatcherTimer _arrangeTimer;
        private static DispatcherTimer _menuDismissTimer;
        private static int _menuClosedAtTick = 0;
        private static bool _suppressNextLeftToggle = false;

        private const int SelectionStateMagic = 0x4753454C;
        private static Process _selectionProc;
        private static int _selectionPid = 0;
        private static IntPtr _selectionJob = IntPtr.Zero;
        private static bool _ownsInstance = false;
        private static bool _selectionStopping = false;
        private static EventWaitHandle _ballExitSignal;
        private static DispatcherTimer _exitWatchTimer;

        private static void EnsureSelectionJob()
        {
            if (_selectionJob != IntPtr.Zero)
            {
                return;
            }
            IntPtr job = NativeMethods.CreateJobObject(IntPtr.Zero, null);
            if (job == IntPtr.Zero)
            {
                return;
            }
            var info = new NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
            info.BasicLimitInformation.LimitFlags = NativeMethods.JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
            if (!NativeMethods.SetInformationJobObject(
                job,
                9,
                ref info,
                (uint)Marshal.SizeOf(typeof(NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION))))
            {
                NativeMethods.CloseHandle(job);
                return;
            }
            _selectionJob = job;
        }

        private static bool IsSelectionServiceAlive()
        {
            if (_selectionProc != null)
            {
                try
                {
                    if (!_selectionProc.HasExited)
                    {
                        return true;
                    }
                }
                catch
                {
                }
                try { _selectionProc.Dispose(); } catch { }
                _selectionProc = null;
                _selectionPid = 0;
            }

            try
            {
                EventWaitHandle paused;
                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiSelectionPaused", out paused))
                {
                    paused.Dispose();
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private static bool TryAdoptExistingSelection()
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int servicePid = 0;
                int magic = 0;
                try
                {
                    using (var mmf = MemoryMappedFile.OpenExisting(@"Local\GeminiSelectStateV1", MemoryMappedFileRights.ReadWrite))
                    using (var acc = mmf.CreateViewAccessor(0, 24, MemoryMappedFileAccess.ReadWrite))
                    {
                        magic = acc.ReadInt32(0);
                        servicePid = acc.ReadInt32(4);
                        if (magic == SelectionStateMagic && servicePid > 0)
                        {
                            bool exiting = false;
                            try
                            {
                                EventWaitHandle exitEv;
                                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiSelectExit", out exitEv))
                                {
                                    using (exitEv)
                                    {
                                        exiting = exitEv.WaitOne(0);
                                    }
                                }
                            }
                            catch
                            {
                            }

                            if (exiting)
                            {
                                try
                                {
                                    using (var oldProc = Process.GetProcessById(servicePid))
                                    {
                                        oldProc.WaitForExit(2000);
                                    }
                                }
                                catch
                                {
                                }
                                return false;
                            }

                            Process proc = Process.GetProcessById(servicePid);
                            if (proc.HasExited)
                            {
                                proc.Dispose();
                                return false;
                            }

                            acc.Write(8, Process.GetCurrentProcess().Id);
                            _selectionProc = proc;
                            _selectionPid = servicePid;
                            if (_selectionJob != IntPtr.Zero)
                            {
                                try { NativeMethods.AssignProcessToJobObject(_selectionJob, proc.Handle); } catch { }
                            }

                            EventWaitHandle adoptEv;
                            if (EventWaitHandle.TryOpenExisting(@"Local\GeminiSelectAdopt", out adoptEv))
                            {
                                using (adoptEv)
                                {
                                    adoptEv.Set();
                                }
                            }
                            return true;
                        }
                    }
                }
                catch
                {
                }
                Thread.Sleep(50);
            }
            return false;
        }

        private static bool EnsureSelectionService()
        {
            try
            {
                EnsureSelectionJob();

                if (_selectionProc != null)
                {
                    try
                    {
                        if (!_selectionProc.HasExited)
                        {
                            return true;
                        }
                    }
                    catch
                    {
                    }
                    try { _selectionProc.Dispose(); } catch { }
                    _selectionProc = null;
                    _selectionPid = 0;
                }

                bool existingMutex = false;
                try
                {
                    Mutex existing;
                    if (Mutex.TryOpenExisting(@"Local\GeminiSelectPreviewV1", out existing))
                    {
                        existing.Dispose();
                        existingMutex = true;
                    }
                }
                catch
                {
                }

                if (existingMutex && TryAdoptExistingSelection())
                {
                    return true;
                }

                try
                {
                    EventWaitHandle exitEv;
                    if (EventWaitHandle.TryOpenExisting(@"Local\GeminiSelectExit", out exitEv))
                    {
                        using (exitEv)
                        {
                            exitEv.Reset();
                        }
                    }
                }
                catch
                {
                }

                string dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "划词翻译体验版");
                string exe = System.IO.Path.Combine(dir, "Gemini划词翻译体验版.exe");
                ProcessStartInfo psi = new ProcessStartInfo(
                    exe,
                    "--background --owner-pid " + Process.GetCurrentProcess().Id)
                {
                    WorkingDirectory = dir,
                    UseShellExecute = false
                };
                Process started = Process.Start(psi);
                if (started != null)
                {
                    _selectionProc = started;
                    _selectionPid = started.Id;
                    if (_selectionJob != IntPtr.Zero)
                    {
                        try { NativeMethods.AssignProcessToJobObject(_selectionJob, started.Handle); } catch { }
                    }
                    return true;
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "无法启动划词翻译");
            }
            return false;
        }

        private static void ToggleOrStartSelectionService()
        {
            try
            {
                if (!IsSelectionServiceAlive())
                {
                    EnsureSelectionService();
                    return;
                }

                EventWaitHandle signal;
                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiSelectResume", out signal))
                {
                    using (signal)
                    {
                        signal.Set();
                    }
                    return;
                }

                EnsureSelectionService();
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "无法切换划词翻译");
            }
        }

        private static void StopSelectionService()
        {
            if (!_ownsInstance || _selectionStopping)
            {
                return;
            }
            _selectionStopping = true;

            try
            {
                EventWaitHandle exitEv;
                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiSelectExit", out exitEv))
                {
                    using (exitEv)
                    {
                        exitEv.Set();
                    }
                }
            }
            catch
            {
            }

            if (_selectionProc != null)
            {
                try
                {
                    if (!_selectionProc.HasExited)
                    {
                        _selectionProc.WaitForExit(2500);
                    }
                }
                catch
                {
                }
                try { _selectionProc.Dispose(); } catch { }
                _selectionProc = null;
                _selectionPid = 0;
            }

            if (_selectionJob != IntPtr.Zero)
            {
                try { NativeMethods.CloseHandle(_selectionJob); } catch { }
                _selectionJob = IntPtr.Zero;
            }
        }

        private const string DefaultFollowTarget = "GeminiAppLauncher,Gemini";

        private static bool IsTargetProcessRunning(string targetSpec)
        {
            if (string.IsNullOrWhiteSpace(targetSpec))
            {
                return false;
            }
            string[] names = targetSpec.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int n = 0; n < names.Length; n++)
            {
                string processName = names[n].Trim();
                if (string.IsNullOrEmpty(processName))
                {
                    continue;
                }
                Process[] procs = null;
                try
                {
                    procs = Process.GetProcessesByName(processName);
                    if (procs != null && procs.Length > 0)
                    {
                        return true;
                    }
                }
                catch
                {
                }
                finally
                {
                    if (procs != null)
                    {
                        for (int i = 0; i < procs.Length; i++)
                        {
                            try { procs[i].Dispose(); } catch { }
                        }
                    }
                }
            }
            return false;
        }

        private static bool IsBallMutexPresent()
        {
            try
            {
                Mutex m;
                if (Mutex.TryOpenExisting("Local\\GeminiFloatingBall_Exe_V2", out m))
                {
                    m.Dispose();
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private static void LaunchBallFromWatcher()
        {
            try
            {
                EventWaitHandle exitSig;
                if (EventWaitHandle.TryOpenExisting("Local\\GeminiFloatingBallExit", out exitSig))
                {
                    using (exitSig)
                    {
                        exitSig.Reset();
                    }
                }
            }
            catch
            {
            }

            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                ProcessStartInfo psi = new ProcessStartInfo(exePath, "")
                {
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                    UseShellExecute = false
                };
                using (Process p = Process.Start(psi))
                {
                }
            }
            catch
            {
            }
        }

        private static void SignalBallExitFromWatcher()
        {
            try
            {
                EventWaitHandle exitSig;
                if (EventWaitHandle.TryOpenExisting("Local\\GeminiFloatingBallExit", out exitSig))
                {
                    using (exitSig)
                    {
                        exitSig.Set();
                    }
                }
            }
            catch
            {
            }
        }

        private static int RunFollowGeminiLoop(string targetName)
        {
            if (string.IsNullOrWhiteSpace(targetName))
            {
                targetName = DefaultFollowTarget;
            }
            bool isDefault = string.Equals(targetName, DefaultFollowTarget, StringComparison.OrdinalIgnoreCase);
            string mutexName = isDefault
                ? "Local\\GeminiFloatingBall_Watcher_V1"
                : ("Local\\GeminiFloatingBall_Watcher_" + targetName);
            string stopEventName = isDefault
                ? "Local\\GeminiFloatingBallWatcherStop"
                : ("Local\\GeminiFloatingBallWatcherStop_" + targetName);

            bool created = false;
            Mutex watcherMutex = new Mutex(true, mutexName, out created);
            if (!created)
            {
                watcherMutex.Dispose();
                return 0;
            }

            EventWaitHandle stopEvent = null;
            try
            {
                stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, stopEventName);
                stopEvent.Reset();

                bool wasRunning = false;
                int absentCount = 0;

                do
                {
                    bool running = IsTargetProcessRunning(targetName);
                    if (running)
                    {
                        absentCount = 0;
                        if (!wasRunning)
                        {
                            wasRunning = true;
                            if (!IsBallMutexPresent())
                            {
                                LaunchBallFromWatcher();
                            }
                        }
                    }
                    else if (wasRunning)
                    {
                        absentCount++;
                        if (absentCount >= 2)
                        {
                            wasRunning = false;
                            absentCount = 0;
                            SignalBallExitFromWatcher();
                        }
                    }
                }
                while (!stopEvent.WaitOne(1000));

                return 0;
            }
            catch
            {
                return 1;
            }
            finally
            {
                if (stopEvent != null)
                {
                    try { stopEvent.Dispose(); } catch { }
                }
                if (created)
                {
                    try { watcherMutex.ReleaseMutex(); } catch { }
                }
                watcherMutex.Dispose();
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Any(a => string.Equals(a, "--follow-gemini", StringComparison.OrdinalIgnoreCase)))
            {
                string target = DefaultFollowTarget;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].StartsWith("--follow-target=", StringComparison.OrdinalIgnoreCase))
                    {
                        target = args[i].Substring(16);
                    }
                    else if (string.Equals(args[i], "--follow-target", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        target = args[i + 1];
                    }
                }
                return RunFollowGeminiLoop(target);
            }
            if (args != null && (args.Contains("--captions") || args.Contains("--captions-settings")))
            {
                LiveCaptions.RunStandalone(args.Contains("--captions-settings"));
                return 0;
            }
            if (args != null && (args.Contains("--voice") || args.Contains("--voice-settings")))
            {
                LiveVoice.RunStandalone(args.Contains("--voice-settings"));
                return 0;
            }
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--voice-selftest", StringComparison.OrdinalIgnoreCase))
                    {
                        return LiveVoice.RunSelfTest();
                    }
                    if (args[i].StartsWith("--voice-smoke-video", StringComparison.OrdinalIgnoreCase))
                    {
                        string logPath = args[i].Length > 20 && args[i][19] == '=' ? args[i].Substring(20) : null;
                        return LiveVoice.RunSmokeVideo(logPath);
                    }
                    if (args[i].StartsWith("--render-voice-preview=", StringComparison.OrdinalIgnoreCase))
                    {
                        return LiveVoice.RenderUiPreview(args[i].Substring(23));
                    }
                    if (args[i].StartsWith("--render-preview=", StringComparison.OrdinalIgnoreCase))
                    {
                        return RenderPreviewStripAndExit(args[i].Substring(17));
                    }
                    if (args[i].StartsWith("--render-ui-preview=", StringComparison.OrdinalIgnoreCase))
                    {
                        return RenderMenuUiPreviewAndExit(args[i].Substring(20));
                    }
                    if (args[i].StartsWith("--render-captions-preview=", StringComparison.OrdinalIgnoreCase))
                    {
                        return LiveCaptions.RenderUiPreview(args[i].Substring(26));
                    }
                }
            }
            bool selfTest = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--selftest", StringComparison.OrdinalIgnoreCase))
                    {
                        selfTest = true;
                        break;
                    }
                }
            }

            bool mutexCreated = false;
            Mutex mutex = null;
            if (!selfTest)
            {
                mutex = new Mutex(true, "Local\\GeminiFloatingBall_Exe_V2", out mutexCreated);
                if (!mutexCreated)
                {
                    mutex.Dispose();
                    return 0;
                }
                _ownsInstance = true;
            }

            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                _configPath = System.IO.Path.Combine(exeDir, "position.cfg");

                string resolvedExe = ResolveGeminiExe();
                if (selfTest && string.IsNullOrEmpty(resolvedExe))
                {
                    return 2;
                }

                BuildUi();
                LoadPosition();
                if (_smallModeMenuItem != null)
                {
                    _smallModeMenuItem.IsChecked = _smallTopmostMode;
                }
                if (_quickChatModeMenuItem != null)
                {
                    _quickChatModeMenuItem.IsChecked = _quickChatMode;
                }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                if (!selfTest)
                {
                    _ballExitSignal = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\GeminiFloatingBallExit");
                    _ballExitSignal.Reset();
                    _exitWatchTimer = new DispatcherTimer();
                    _exitWatchTimer.Interval = TimeSpan.FromMilliseconds(500);
                    _exitWatchTimer.Tick += delegate
                    {
                        if (_ballExitSignal != null && _ballExitSignal.WaitOne(0))
                        {
                            _exitWatchTimer.Stop();
                            _window.Close();
                            return;
                        }
                        if (_orbitView != null)
                        {
                            _orbitView.SetVoiceActive(LiveVoice.IsRunning());
                        }
                    };
                    _exitWatchTimer.Start();
                    _window.Closed += delegate { StopSelectionService(); StopLiveVoiceService(); };
                    app.SessionEnding += delegate { StopSelectionService(); StopLiveVoiceService(); };
                }

                if (selfTest)
                {
                    bool sourceReady = false;
                    _window.SourceInitialized += delegate
                    {
                        sourceReady = true;
                    };

                    DispatcherTimer testTimer = new DispatcherTimer();
                    testTimer.Interval = TimeSpan.FromMilliseconds(400);
                    testTimer.Tick += delegate
                    {
                        testTimer.Stop();
                        bool menuWatchOk = false;
                        if (_rootGrid != null && _rootGrid.ContextMenu != null && !_rootGrid.ContextMenu.StaysOpen)
                        {
                            StartMenuDismissWatch(_rootGrid.ContextMenu);
                            StopMenuDismissWatch();
                            menuWatchOk = (_menuDismissTimer == null);
                        }
                        if (!sourceReady || string.IsNullOrEmpty(ResolveGeminiExe()) || _orbitView == null || !_orbitView.VerifyNoResidualAfterFullCycle() || !menuWatchOk)
                        {
                            Environment.ExitCode = 2;
                        }
                        else
                        {
                            Environment.ExitCode = 0;
                        }
                        _window.Close();
                    };
                    testTimer.Start();
                }

                if (!selfTest)
                {
                    EnsureSelectionService();
                }
                app.Run(_window);
                return Environment.ExitCode;
            }
            catch
            {
                return 1;
            }
            finally
            {
                if (_exitWatchTimer != null)
                {
                    try { _exitWatchTimer.Stop(); } catch { }
                    _exitWatchTimer = null;
                }
                if (_ballExitSignal != null)
                {
                    try { _ballExitSignal.Dispose(); } catch { }
                    _ballExitSignal = null;
                }
                StopSelectionService();
                StopLiveVoiceService();
                if (mutex != null)
                {
                    if (mutexCreated)
                    {
                        try
                        {
                            mutex.ReleaseMutex();
                        }
                        catch
                        {
                        }
                    }
                    mutex.Dispose();
                }
            }
        }

        private static Color ParseColor(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        private static BitmapSource BuildFallbackStarBitmap()
        {
            const int sz = 256;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var brush = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(ParseColor("#FF2E54"), 0.0),
                        new GradientStop(ParseColor("#FFD426"), 0.35),
                        new GradientStop(ParseColor("#22E56B"), 0.68),
                        new GradientStop(ParseColor("#2294FF"), 1.0)
                    }
                };
                double c = sz / 2.0, r = sz * 0.44;
                var geo = Geometry.Parse(string.Format(
                    CultureInfo.InvariantCulture,
                    "M {0},{1} C {0},{2} {3},{4} {5},{4} C {3},{4} {0},{6} {0},{7} C {0},{6} {8},{4} {9},{4} C {8},{4} {0},{2} {0},{1} Z",
                    c, c - r, c - r * 0.22, c + r * 0.22, c, c + r, c + r * 0.22, c + r, c - r * 0.22, c - r));
                dc.DrawGeometry(brush, null, geo);
            }
            var rtb = new RenderTargetBitmap(sz, sz, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            return rtb;
        }

        private static BitmapSource LoadEmbeddedStarBitmap()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("gemini_star_body.png"))
                {
                    if (s != null)
                    {
                        var bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.StreamSource = s;
                        bi.EndInit();
                        bi.Freeze();
                        return bi;
                    }
                }
            }
            catch
            {
            }

            string[] candidates = new[]
            {
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gemini_star_body.png"),
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "动效预览", "gemini_star_body.png")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    if (File.Exists(candidates[i]))
                    {
                        var bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.UriSource = new Uri(candidates[i]);
                        bi.EndInit();
                        bi.Freeze();
                        return bi;
                    }
                }
                catch
                {
                }
            }
            return BuildFallbackStarBitmap();
        }

        private static int RenderPreviewStripAndExit(string outPath)
        {
            BitmapSource star = LoadEmbeddedStarBitmap();
            string[] labels = new[]
            {
                "左键流光中段 160ms（朦胧白流光）",
                "静止与果冻收敛校验（零残影）",
                "右键菜单 380ms（朦胧白磁浮底座）",
                "实时语音通话中（白环上拉高亮）"
            };

            var root = new Border
            {
                Background = new SolidColorBrush(ParseColor("#131314")),
                Padding = new Thickness(18)
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = "新版官方 3D 四芒星 + 朦胧半透明白色光环 实机验收（浅色 / 深色背景）",
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(ParseColor("#E3E3E3")),
                Margin = new Thickness(4, 0, 4, 12)
            });

            foreach (bool dark in new[] { false, true })
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
                for (int i = 0; i < 4; i++)
                {
                    var card = new Border
                    {
                        Width = 224,
                        Height = 200,
                        CornerRadius = new CornerRadius(12),
                        Margin = new Thickness(0, 0, 12, 0),
                        BorderThickness = new Thickness(1),
                        ClipToBounds = true,
                        Background = dark
                            ? (Brush)new SolidColorBrush(ParseColor("#1E1F20"))
                            : new LinearGradientBrush(ParseColor("#DFCEBD"), ParseColor("#CBB6A0"), 30),
                        BorderBrush = new SolidColorBrush(dark ? ParseColor("#3C4043") : ParseColor("#B59E88"))
                    };
                    var sp = new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        ClipToBounds = false
                    };
                    var viewBox = new Grid
                    {
                        Width = 148,
                        Height = 148,
                        ClipToBounds = false,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };
                    var v = new Gemini3DOrbitView(104.0, star)
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    if (i == 0) v.RenderAtNormalizedProgress(160.0 / 800.0);
                    else if (i == 1)
                    {
                        if (!v.VerifyNoResidualAfterFullCycle()) return 3;
                    }
                    else if (i == 2) v.RenderAtDockProgress(1.0, 0.55);
                    else if (i == 3) v.RenderAtVoiceProgress(1.0, 0.90);
                    viewBox.Children.Add(v);
                    sp.Children.Add(viewBox);
                    sp.Children.Add(new TextBlock
                    {
                        Text = labels[i],
                        FontFamily = new FontFamily("Microsoft YaHei UI"),
                        FontSize = 11.5,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 4, 0, 0),
                        Foreground = new SolidColorBrush(dark ? ParseColor("#C4C7C5") : ParseColor("#1F2328"))
                    });
                    card.Child = sp;
                    row.Children.Add(card);
                }
                stack.Children.Add(row);
            }

            root.Child = stack;
            root.Measure(new Size(1200, 900));
            int w = (int)Math.Ceiling(root.DesiredSize.Width);
            int h = (int)Math.Ceiling(root.DesiredSize.Height);
            root.Arrange(new Rect(0, 0, w, h));
            root.UpdateLayout();

            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(root);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Open(outPath, FileMode.Create)) enc.Save(fs);
            return 0;
        }

        private static void BuildUi()
        {
            _window = new Window();
            _window.Title = "Gemini悬浮球";
            _window.Width = WindowBoxSize;
            _window.Height = WindowBoxSize;
            _window.WindowStyle = WindowStyle.None;
            _window.AllowsTransparency = true;
            _window.Background = Brushes.Transparent;
            _window.Topmost = true;
            _window.ShowInTaskbar = false;
            _window.ResizeMode = ResizeMode.NoResize;

            _window.SourceInitialized += delegate
            {
                WindowInteropHelper helper = new WindowInteropHelper(_window);
                IntPtr hwnd = helper.Handle;
                int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
                int newStyle = exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
                NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, newStyle);
            };
            _window.Closed += delegate
            {
                StopMenuDismissWatch();
                if (_orbitView != null) _orbitView.DetachRenderLoop();
            };

            _outerHost = new Grid { Background = null, ClipToBounds = false };

            _rootGrid = new Grid();
            _rootGrid.Width = IconBaseSize;
            _rootGrid.Height = IconBaseSize;
            _rootGrid.HorizontalAlignment = HorizontalAlignment.Center;
            _rootGrid.VerticalAlignment = VerticalAlignment.Center;
            _rootGrid.Background = Brushes.Transparent;
            _rootGrid.ClipToBounds = false;
            _rootGrid.Opacity = 1.0;
            _rootGrid.Cursor = Cursors.Hand;
            _rootGrid.ToolTip = "左键单击：呼出 / 收起 Gemini 官方快捷对话窗（可在右键菜单切回主窗口模式）\n右键菜单：圆环化为磁浮底座，打开实时语音、快捷窗、主窗口、截图、划词与字幕工具\n按住拖动：调整位置";

            _orbitView = new Gemini3DOrbitView(IconBaseSize, LoadEmbeddedStarBitmap());
            _rootGrid.Children.Add(_orbitView);

            ImageSource geminiIcon = ReadGeminiIcon();
            if (geminiIcon != null)
            {
                _window.Icon = geminiIcon;
            }

            _rootGrid.MouseEnter += delegate { if (_orbitView != null) _orbitView.SetHoverState(true); };
            _rootGrid.MouseLeave += delegate
            {
                if (_orbitView != null)
                {
                    _orbitView.SetPressedState(false);
                    _orbitView.SetHoverState(false);
                }
            };

            _rootGrid.MouseLeftButtonDown += OnMouseLeftButtonDown;
            _rootGrid.MouseMove += OnMouseMove;
            _rootGrid.MouseLeftButtonUp += OnMouseLeftButtonUp;
            _rootGrid.PreviewMouseRightButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (_rootGrid.ContextMenu != null && _rootGrid.ContextMenu.IsOpen)
                {
                    _rootGrid.ContextMenu.IsOpen = false;
                    e.Handled = true;
                    return;
                }
                _lastExternalHwnd = NativeMethods.GetForegroundWindow();
            };

            _rootGrid.ContextMenu = BuildContextMenu();
            _outerHost.Children.Add(_rootGrid);
            _window.Content = _outerHost;
        }

        private static ImageSource ReadGeminiIcon()
        {
            try
            {
                string path = ResolveGeminiExe();
                if (string.IsNullOrEmpty(path)) return null;
                using (var icon = System.Drawing.Icon.ExtractAssociatedIcon(path))
                {
                    if (icon == null) return null;
                    var image = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,
                        Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                    image.Freeze();
                    return image;
                }
            }
            catch { return null; }
        }

        private static void LaunchCaptions(string arguments)
        {
            try
            {
                using (var child = Process.Start(new ProcessStartInfo
                {
                    FileName = Process.GetCurrentProcess().MainModule.FileName,
                    Arguments = arguments,
                    UseShellExecute = false
                })) { }
            }
            catch (Exception exception) { MessageBox.Show(exception.Message, "无法打开实时双语字幕"); }
        }

        private static void LaunchVoice(string arguments)
        {
            try
            {
                using (var child = Process.Start(new ProcessStartInfo
                {
                    FileName = Process.GetCurrentProcess().MainModule.FileName,
                    Arguments = arguments,
                    UseShellExecute = false
                })) { }
            }
            catch (Exception exception) { MessageBox.Show(exception.Message, "无法打开实时语音对话"); }
        }

        private static void StopLiveVoiceService()
        {
            if (!_ownsInstance)
            {
                return;
            }
            try
            {
                LiveVoice.SignalStop();
            }
            catch
            {
            }
        }

        private static UIElement BuildMenuStarIcon()
        {
            var canvas = new Canvas { Width = 24, Height = 24 };
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(ParseColor("#FF4B6E"), 0.0),
                    new GradientStop(ParseColor("#FFD426"), 0.32),
                    new GradientStop(ParseColor("#22E56B"), 0.65),
                    new GradientStop(ParseColor("#38BDF8"), 1.0)
                }
            };
            brush.Freeze();
            var star = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 12,1 C 12,7.4 16.6,12 23,12 C 16.6,12 12,16.6 12,23 C 12,16.6 7.4,12 1,12 C 7.4,12 12,7.4 12,1 Z"),
                Fill = brush
            };
            canvas.Children.Add(star);
            return new Viewbox { Width = 17, Height = 17, Child = canvas };
        }

        private static UIElement BuildMenuStrokeIcon(string pathData, string strokeHex)
        {
            var brush = new SolidColorBrush(ParseColor(strokeHex));
            brush.Freeze();
            var canvas = new Canvas { Width = 24, Height = 24 };
            var path = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData),
                Stroke = brush,
                StrokeThickness = 1.85,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            canvas.Children.Add(path);
            return new Viewbox { Width = 16, Height = 16, Child = canvas };
        }

        private static Brush BuildRainbowStrokeBrush()
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(ParseColor("#FF4D6D"), 0.00),
                    new GradientStop(ParseColor("#FFB830"), 0.22),
                    new GradientStop(ParseColor("#34D399"), 0.44),
                    new GradientStop(ParseColor("#38BDF8"), 0.68),
                    new GradientStop(ParseColor("#A855F7"), 0.86),
                    new GradientStop(ParseColor("#EC4899"), 1.00)
                }
            };
            brush.Freeze();
            return brush;
        }

        private static bool IsPointInsideMenuVisibleArea(ContextMenu menu, NativeMethods.POINT pt)
        {
            if (menu == null) return false;
            HwndSource src = PresentationSource.FromVisual(menu) as HwndSource;
            if (src == null || src.Handle == IntPtr.Zero) return true;
            NativeMethods.RECT rc;
            if (!NativeMethods.GetWindowRect(src.Handle, out rc)) return true;
            return pt.X >= rc.Left + 8 && pt.X <= rc.Right - 8 && pt.Y >= rc.Top + 8 && pt.Y <= rc.Bottom - 8;
        }

        private static void StopMenuDismissWatch()
        {
            if (_menuDismissTimer != null)
            {
                try { _menuDismissTimer.Stop(); } catch { }
                _menuDismissTimer = null;
            }
        }

        private static void StartMenuDismissWatch(ContextMenu menu)
        {
            StopMenuDismissWatch();
            if (menu == null) return;

            int openedTick = Environment.TickCount;
            IntPtr initFg = NativeMethods.GetForegroundWindow();
            IntPtr ballHwnd = (_window != null) ? new WindowInteropHelper(_window).Handle : IntPtr.Zero;

            bool prevL = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
            bool prevR = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;
            bool prevM = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON) & 0x8000) != 0;
            bool prevEsc = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0;

            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(15);
            timer.Tick += delegate
            {
                if (!menu.IsOpen)
                {
                    StopMenuDismissWatch();
                    return;
                }

                short lState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON);
                short rState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON);
                short mState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON);
                short escState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE);

                bool lDown = (lState & 0x8000) != 0;
                bool rDown = (rState & 0x8000) != 0;
                bool mDown = (mState & 0x8000) != 0;
                bool escDown = (escState & 0x8000) != 0;

                int elapsed = unchecked(Environment.TickCount - openedTick);
                if (elapsed >= 80)
                {
                    if ((escDown && !prevEsc) || (!prevEsc && (escState & 0x0001) != 0))
                    {
                        menu.IsOpen = false;
                        return;
                    }

                    IntPtr curFg = NativeMethods.GetForegroundWindow();
                    HwndSource src = PresentationSource.FromVisual(menu) as HwndSource;
                    IntPtr menuHwnd = (src != null) ? src.Handle : IntPtr.Zero;
                    if (curFg != IntPtr.Zero && curFg != initFg && curFg != menuHwnd && curFg != ballHwnd)
                    {
                        menu.IsOpen = false;
                        return;
                    }

                    bool anyNewClick = (lDown && !prevL) || (rDown && !prevR) || (mDown && !prevM)
                        || (!prevL && (lState & 0x0001) != 0)
                        || (!prevM && (mState & 0x0001) != 0);
                    NativeMethods.POINT pt;
                    if (anyNewClick && NativeMethods.GetCursorPos(out pt) && !IsPointInsideMenuVisibleArea(menu, pt))
                    {
                        menu.IsOpen = false;
                        return;
                    }

                    if (elapsed >= 180 && ((!lDown && prevL) || (!rDown && prevR))
                        && NativeMethods.GetCursorPos(out pt) && !IsPointInsideMenuVisibleArea(menu, pt))
                    {
                        menu.IsOpen = false;
                        return;
                    }
                }

                prevL = lDown;
                prevR = rDown;
                prevM = mDown;
                prevEsc = escDown;
            };
            _menuDismissTimer = timer;
            timer.Start();
        }

        private static ContextMenu BuildContextMenu()
        {
            ContextMenu menu = new ContextMenu();
            menu.StaysOpen = false;
            menu.Background = Brushes.Transparent;
            menu.BorderThickness = new Thickness(0);
            menu.Padding = new Thickness(0);
            menu.HasDropShadow = false;
            menu.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
                <ControlTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""ContextMenu"">
                    <Grid Margin=""14"" SnapsToDevicePixels=""True"">
                        <Border CornerRadius=""15"" BorderThickness=""2.4"" Background=""Transparent"" Opacity=""0.78"">
                            <Border.BorderBrush>
                                <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,1"">
                                    <GradientStop Color=""#FF4D6D"" Offset=""0.00""/>
                                    <GradientStop Color=""#FFB830"" Offset=""0.22""/>
                                    <GradientStop Color=""#34D399"" Offset=""0.44""/>
                                    <GradientStop Color=""#38BDF8"" Offset=""0.68""/>
                                    <GradientStop Color=""#A855F7"" Offset=""0.86""/>
                                    <GradientStop Color=""#EC4899"" Offset=""1.00""/>
                                </LinearGradientBrush>
                            </Border.BorderBrush>
                            <Border.Effect>
                                <BlurEffect Radius=""9""/>
                            </Border.Effect>
                        </Border>
                        <Border CornerRadius=""14"" BorderThickness=""1.5"" Padding=""7"" SnapsToDevicePixels=""True"">
                            <Border.Background>
                                <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,1"">
                                    <GradientStop Color=""#F00E1422"" Offset=""0.0""/>
                                    <GradientStop Color=""#F4121B2D"" Offset=""0.55""/>
                                    <GradientStop Color=""#F20F1524"" Offset=""1.0""/>
                                </LinearGradientBrush>
                            </Border.Background>
                            <Border.BorderBrush>
                                <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,1"">
                                    <GradientStop Color=""#FF5B79"" Offset=""0.00""/>
                                    <GradientStop Color=""#FFC145"" Offset=""0.22""/>
                                    <GradientStop Color=""#34D399"" Offset=""0.45""/>
                                    <GradientStop Color=""#38BDF8"" Offset=""0.70""/>
                                    <GradientStop Color=""#A855F7"" Offset=""0.88""/>
                                    <GradientStop Color=""#F472B6"" Offset=""1.00""/>
                                </LinearGradientBrush>
                            </Border.BorderBrush>
                            <Border.Effect>
                                <DropShadowEffect Color=""#000000"" BlurRadius=""18"" ShadowDepth=""4"" Opacity=""0.55""/>
                            </Border.Effect>
                            <Grid>
                                <Border CornerRadius=""12"" IsHitTestVisible=""False"" Opacity=""0.22"">
                                    <Border.Background>
                                        <RadialGradientBrush Center=""0.82,0.88"" GradientOrigin=""0.82,0.88"" RadiusX=""0.75"" RadiusY=""0.65"">
                                            <GradientStop Color=""#38BDF8"" Offset=""0.0""/>
                                            <GradientStop Color=""#00121B2D"" Offset=""1.0""/>
                                        </RadialGradientBrush>
                                    </Border.Background>
                                </Border>
                                <StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Cycle""/>
                            </Grid>
                        </Border>
                    </Grid>
                </ControlTemplate>");

            Style menuStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
                <Style xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""MenuItem"">
                    <Setter Property=""Foreground"" Value=""#E6EEF8""/>
                    <Setter Property=""FontFamily"" Value=""Microsoft YaHei UI""/>
                    <Setter Property=""FontSize"" Value=""13""/>
                    <Setter Property=""MinWidth"" Value=""216""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""MenuItem"">
                                <Border x:Name=""Row"" Padding=""11,8,11,8"" Margin=""0,1.5"" Background=""Transparent"" BorderBrush=""Transparent"" BorderThickness=""1"" CornerRadius=""9"" SnapsToDevicePixels=""True"">
                                    <DockPanel LastChildFill=""True"">
                                        <ContentPresenter ContentSource=""Icon"" DockPanel.Dock=""Left"" Width=""18"" Height=""18"" Margin=""0,0,10,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Center""/>
                                        <TextBlock x:Name=""Check"" DockPanel.Dock=""Right"" Text=""✓"" Foreground=""#38BDF8"" FontSize=""13.5"" FontWeight=""Bold"" Margin=""12,0,2,0"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
                                        <ContentPresenter ContentSource=""Header"" RecognizesAccessKey=""True"" VerticalAlignment=""Center""/>
                                    </DockPanel>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsChecked"" Value=""True"">
                                        <Setter TargetName=""Check"" Property=""Visibility"" Value=""Visible""/>
                                        <Setter TargetName=""Row"" Property=""Background"" Value=""#342563EB""/>
                                        <Setter TargetName=""Row"" Property=""BorderBrush"" Value=""#8838BDF8""/>
                                        <Setter Property=""Foreground"" Value=""#F8FAFC""/>
                                    </Trigger>
                                    <Trigger Property=""IsHighlighted"" Value=""True"">
                                        <Setter TargetName=""Row"" Property=""Background"" Value=""#482563EB""/>
                                        <Setter TargetName=""Row"" Property=""BorderBrush"" Value=""#CC38BDF8""/>
                                        <Setter Property=""Foreground"" Value=""#FFFFFF""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>");

            Style exitMenuStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
                <Style xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""MenuItem"">
                    <Setter Property=""Foreground"" Value=""#CBD5E1""/>
                    <Setter Property=""FontFamily"" Value=""Microsoft YaHei UI""/>
                    <Setter Property=""FontSize"" Value=""13""/>
                    <Setter Property=""MinWidth"" Value=""216""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""MenuItem"">
                                <Border x:Name=""Row"" Padding=""11,8,11,8"" Margin=""0,1.5"" Background=""Transparent"" BorderBrush=""Transparent"" BorderThickness=""1"" CornerRadius=""9"" SnapsToDevicePixels=""True"">
                                    <DockPanel LastChildFill=""True"">
                                        <ContentPresenter ContentSource=""Icon"" DockPanel.Dock=""Left"" Width=""18"" Height=""18"" Margin=""0,0,10,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Center""/>
                                        <ContentPresenter ContentSource=""Header"" RecognizesAccessKey=""True"" VerticalAlignment=""Center""/>
                                    </DockPanel>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsHighlighted"" Value=""True"">
                                        <Setter TargetName=""Row"" Property=""Background"" Value=""#457F1D1D""/>
                                        <Setter TargetName=""Row"" Property=""BorderBrush"" Value=""#99F87171""/>
                                        <Setter Property=""Foreground"" Value=""#FCA5A5""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>");

            Style sepStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
                <Style xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""Separator"">
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""Separator"">
                                <Border Height=""1"" Margin=""8,5,8,5"">
                                    <Border.Background>
                                        <LinearGradientBrush StartPoint=""0,0.5"" EndPoint=""1,0.5"">
                                            <GradientStop Color=""#0094A3B8"" Offset=""0.0""/>
                                            <GradientStop Color=""#3A94A3B8"" Offset=""0.25""/>
                                            <GradientStop Color=""#3A94A3B8"" Offset=""0.75""/>
                                            <GradientStop Color=""#0094A3B8"" Offset=""1.0""/>
                                        </LinearGradientBrush>
                                    </Border.Background>
                                </Border>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>");

            MenuItem itemQuickChat = new MenuItem();
            itemQuickChat.Header = "快捷对话窗口 (Alt+G)";
            itemQuickChat.Icon = BuildMenuStarIcon();
            itemQuickChat.Click += delegate { TriggerGeminiQuickChat(); };

            _quickChatModeMenuItem = new MenuItem();
            _quickChatModeMenuItem.Header = "左键优先打开快捷对话窗";
            _quickChatModeMenuItem.Icon = BuildMenuStrokeIcon("M 4,6 C 4,4.9 4.9,4 6,4 L 18,4 C 19.1,4 20,4.9 20,6 L 20,14 C 20,15.1 19.1,16 18,16 L 10,16 L 6,20 L 6,16 C 4.9,16 4,15.1 4,14 Z", "#7DD3FC");
            _quickChatModeMenuItem.IsCheckable = true;
            _quickChatModeMenuItem.IsChecked = _quickChatMode;
            _quickChatModeMenuItem.Click += delegate
            {
                _quickChatMode = _quickChatModeMenuItem.IsChecked;
                SavePosition();
            };

            MenuItem itemToggle = new MenuItem();
            itemToggle.Header = "显示 / 隐藏 Gemini 主窗口";
            itemToggle.Icon = BuildMenuStrokeIcon("M 4,5 L 20,5 L 20,19 L 4,19 Z M 4,9 L 20,9", "#93C5FD");
            itemToggle.Click += delegate { ToggleGeminiWindow(); };

            _smallModeMenuItem = new MenuItem();
            _smallModeMenuItem.Header = "主窗置顶悬浮小窗模式";
            _smallModeMenuItem.Icon = BuildMenuStrokeIcon("M 15,3 L 21,9 L 17,13 L 16,18 L 12,14 L 5,21 L 10,12 L 6,8 L 11,7 Z", "#7DD3FC");
            _smallModeMenuItem.IsCheckable = true;
            _smallModeMenuItem.IsChecked = _smallTopmostMode;
            _smallModeMenuItem.Click += delegate
            {
                _smallTopmostMode = _smallModeMenuItem.IsChecked;
                SavePosition();
                IntPtr visibleHwnd = FindVisibleGeminiMainWindow();
                if (visibleHwnd != IntPtr.Zero)
                {
                    ApplyWindowMode(visibleHwnd, true);
                    NativeMethods.SetForegroundWindow(visibleHwnd);
                }
            };

            MenuItem itemShot = new MenuItem();
            itemShot.Header = "截图并贴入 Gemini";
            itemShot.Icon = BuildMenuStrokeIcon("M 4,7 L 8,7 L 10,4.5 L 14,4.5 L 16,7 L 20,7 C 21.1,7 22,7.9 22,9 L 22,18 C 22,19.1 21.1,20 20,20 L 4,20 C 2.9,20 2,19.1 2,18 L 2,9 C 2,7.9 2.9,7 4,7 Z M 12,10 A 3.5,3.5 0 1 0 12.01,10 Z", "#93C5FD");
            itemShot.Click += delegate { StartScreenshotAsk(); };

            MenuItem itemTranslate = new MenuItem();
            itemTranslate.Header = "翻译选中或剪贴板文字";
            itemTranslate.Icon = BuildMenuStrokeIcon("M 3,6 L 13,6 M 8,3 L 8,6 M 11,6 C 10,11 7,14.5 3.5,16.5 M 5.5,9.5 C 7,12 9.5,14 12,15.5 M 13.5,20 L 17,11 L 20.5,20 M 14.8,17 L 19.2,17", "#93C5FD");
            itemTranslate.Click += delegate { StartTextAsk("请将以下内容翻译成自然流畅的简体中文：\r\n"); };

            MenuItem itemSummarize = new MenuItem();
            itemSummarize.Header = "总结选中或剪贴板文字";
            itemSummarize.Icon = BuildMenuStrokeIcon("M 6,3 L 15,3 L 19,7 L 19,21 L 6,21 Z M 14.5,3 L 14.5,7.5 L 19,7.5 M 9,12 L 16,12 M 9,15.5 L 16,15.5 M 9,19 L 13,19", "#93C5FD");
            itemSummarize.Click += delegate { StartTextAsk("请提炼以下内容的核心要点：\r\n"); };

            MenuItem itemVoice = new MenuItem();
            itemVoice.Header = "开启实时语音 (Duplex 1)";
            itemVoice.Icon = BuildMenuStrokeIcon("M 12,3 A 3,3 0 0 1 15,6 L 15,11 A 3,3 0 0 1 9,11 L 9,6 A 3,3 0 0 1 12,3 Z M 6,11 A 6,6 0 0 0 18,11 M 12,17 L 12,21 M 8.5,21 L 15.5,21", "#34D399");
            itemVoice.IsCheckable = true;
            itemVoice.IsChecked = false;
            itemVoice.Click += delegate { LaunchVoice("--voice"); };

            MenuItem itemVoiceSettings = new MenuItem();
            itemVoiceSettings.Header = "语音密钥与设置";
            itemVoiceSettings.Icon = BuildMenuStrokeIcon("M 8.5,14.5 A 4,4 0 1 1 11.8,9.8 L 21,9.8 L 21,12.8 L 18.5,12.8 L 18.5,15 L 15.8,15 L 15.8,12.8 L 12.2,12.8 A 4,4 0 0 1 8.5,14.5 Z M 7.8,11 A 1,1 0 1 0 7.81,11 Z", "#93C5FD");
            itemVoiceSettings.Click += delegate { LaunchVoice("--voice-settings"); };

            MenuItem itemCaptions = new MenuItem();
            itemCaptions.Header = "实时双语字幕";
            itemCaptions.Icon = BuildMenuStrokeIcon("M 4,10 L 4,14 M 8,6 L 8,18 M 12,3 L 12,21 M 16,7 L 16,17 M 20,10 L 20,14", "#38BDF8");
            itemCaptions.Click += delegate { LaunchCaptions("--captions"); };

            MenuItem itemCaptionSettings = new MenuItem();
            itemCaptionSettings.Header = "字幕密钥与语言";
            itemCaptionSettings.Icon = BuildMenuStrokeIcon("M 12,8.5 A 3.5,3.5 0 1 0 12.01,8.5 Z M 12,2.5 L 12,5 M 12,19 L 12,21.5 M 2.5,12 L 5,12 M 19,12 L 21.5,12 M 5.3,5.3 L 7.1,7.1 M 16.9,16.9 L 18.7,18.7 M 18.7,5.3 L 16.9,7.1 M 7.1,16.9 L 5.3,18.7", "#93C5FD");
            itemCaptionSettings.Click += delegate { LaunchCaptions("--captions-settings"); };

            MenuItem itemReset = new MenuItem();
            itemReset.Header = "重置位置到右下角";
            itemReset.Icon = BuildMenuStrokeIcon("M 12,6 A 6,6 0 1 0 12.01,6 Z M 12,2 L 12,5 M 12,19 L 12,22 M 2,12 L 5,12 M 19,12 L 22,12 M 12,10.8 A 1.2,1.2 0 1 0 12.01,10.8 Z", "#7DD3FC");
            itemReset.Click += delegate
            {
                Rect wa = SystemParameters.WorkArea;
                _window.Left = Math.Max(20, wa.Right - _window.Width - 10);
                _window.Top = Math.Max(20, wa.Bottom - _window.Height - 100);
                SavePosition();
            };

            MenuItem itemExit = new MenuItem();
            itemExit.Header = "退出悬浮球";
            itemExit.Icon = BuildMenuStrokeIcon("M 13,4 L 6,4 C 4.9,4 4,4.9 4,6 L 4,18 C 4,19.1 4.9,20 6,20 L 13,20 M 10,12 L 20,12 M 16.5,8.5 L 20,12 L 16.5,15.5", "#93C5FD");
            itemExit.Click += delegate { _window.Close(); };

            menu.Items.Add(itemQuickChat);
            menu.Items.Add(itemVoice);
            menu.Items.Add(_quickChatModeMenuItem);
            menu.Items.Add(itemToggle);
            menu.Items.Add(_smallModeMenuItem);
            menu.Items.Add(itemShot);
            var selection = new MenuItem
            {
                Header = "暂停划词翻译",
                Icon = BuildMenuStrokeIcon("M 9,5 L 9,19 M 15,5 L 15,19", "#93C5FD")
            };
            menu.Opened += delegate
            {
                if (_orbitView != null) _orbitView.SetDockedBase(true);
                bool voiceActive = LiveVoice.IsRunning();
                itemVoice.IsChecked = voiceActive;
                itemVoice.Header = voiceActive ? "结束实时语音 (通话中)" : "开启实时语音 (Duplex 1)";
                selection.Header = "开启划词翻译";
                if (IsSelectionServiceAlive())
                {
                    EventWaitHandle paused;
                    if (EventWaitHandle.TryOpenExisting(@"Local\GeminiSelectionPaused", out paused))
                    {
                        using (paused) selection.Header = paused.WaitOne(0) ? "恢复划词翻译" : "暂停划词翻译";
                    }
                }
                StartMenuDismissWatch(menu);
            };
            menu.Closed += delegate
            {
                StopMenuDismissWatch();
                _menuClosedAtTick = Environment.TickCount;
                if (_orbitView != null) _orbitView.SetDockedBase(false);
            };
            selection.Click += delegate { ToggleOrStartSelectionService(); };
            menu.Items.Add(selection);
            menu.Items.Add(itemTranslate);
            menu.Items.Add(itemSummarize);
            menu.Items.Add(new Separator());
            menu.Items.Add(itemVoiceSettings);
            menu.Items.Add(itemCaptions);
            menu.Items.Add(itemCaptionSettings);
            menu.Items.Add(new Separator());
            menu.Items.Add(itemReset);
            menu.Items.Add(itemExit);
            foreach (MenuItem item in menu.Items.OfType<MenuItem>())
            {
                item.Style = (item == itemExit) ? exitMenuStyle : menuStyle;
            }
            foreach (Separator sep in menu.Items.OfType<Separator>())
            {
                sep.Style = sepStyle;
            }

            return menu;
        }

        private static int RenderMenuUiPreviewAndExit(string outPath)
        {
            var menu = BuildContextMenu();
            var items = new List<object>();
            foreach (var it in menu.Items) items.Add(it);
            menu.Items.Clear();

            var bg = new Grid
            {
                Width = 340,
                Height = 665,
                Background = new LinearGradientBrush(ParseColor("#090D18"), ParseColor("#111A2E"), 35)
            };

            var shell = new Grid { Margin = new Thickness(34, 24, 34, 24), VerticalAlignment = VerticalAlignment.Center };
            var glowBorder = new Border
            {
                CornerRadius = new CornerRadius(15),
                BorderThickness = new Thickness(2.4),
                BorderBrush = BuildRainbowStrokeBrush(),
                Opacity = 0.78,
                Effect = new BlurEffect { Radius = 9 }
            };
            var card = new Border
            {
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(7),
                BorderBrush = BuildRainbowStrokeBrush(),
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(ParseColor("#F00E1422"), 0.0),
                        new GradientStop(ParseColor("#F4121B2D"), 0.55),
                        new GradientStop(ParseColor("#F20F1524"), 1.0)
                    }
                },
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 4, Opacity = 0.55 }
            };
            var sp = new StackPanel();
            foreach (var it in items)
            {
                var mi = it as MenuItem;
                if (mi != null) sp.Children.Add(mi);
                else if (it is Separator) sp.Children.Add((Separator)it);
            }
            card.Child = sp;
            shell.Children.Add(glowBorder);
            shell.Children.Add(card);
            bg.Children.Add(shell);

            bg.Measure(new Size(340, 665));
            bg.Arrange(new Rect(0, 0, 340, 665));
            bg.UpdateLayout();

            var rtb = new RenderTargetBitmap(340, 665, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(bg);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Open(outPath, FileMode.Create)) enc.Save(fs);
            return 0;
        }

        private static void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_rootGrid.ContextMenu != null && _rootGrid.ContextMenu.IsOpen)
            {
                _rootGrid.ContextMenu.IsOpen = false;
                _suppressNextLeftToggle = true;
            }
            else if (unchecked(Environment.TickCount - _menuClosedAtTick) < 220)
            {
                _suppressNextLeftToggle = true;
            }
            else
            {
                _suppressNextLeftToggle = false;
            }

            _isMouseDown = true;
            _hasDragged = false;
            NativeMethods.GetCursorPos(out _startCursorPoint);
            _lastDragCursorPoint = _startCursorPoint;
            _startWinLeft = _window.Left;
            _startWinTop = _window.Top;
            _rootGrid.CaptureMouse();
            if (_orbitView != null) _orbitView.SetPressedState(true);
            e.Handled = true;
        }

        private static void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isMouseDown)
            {
                return;
            }

            NativeMethods.POINT current;
            NativeMethods.GetCursorPos(out current);
            int dx = current.X - _startCursorPoint.X;
            int dy = current.Y - _startCursorPoint.Y;

            if (_hasDragged || Math.Abs(dx) > 5 || Math.Abs(dy) > 5)
            {
                _hasDragged = true;
                int stepDx = current.X - _lastDragCursorPoint.X;
                int stepDy = current.Y - _lastDragCursorPoint.Y;
                _lastDragCursorPoint = current;
                if (_orbitView != null && (stepDx != 0 || stepDy != 0))
                {
                    _orbitView.ApplyDragImpulse(stepDx, stepDy);
                }
                Vector dipOffset = new Vector(dx, dy);
                PresentationSource source = PresentationSource.FromVisual(_window);
                if (source != null && source.CompositionTarget != null)
                {
                    dipOffset = source.CompositionTarget.TransformFromDevice.Transform(dipOffset);
                }

                double targetLeft = _startWinLeft + dipOffset.X;
                double targetTop = _startWinTop + dipOffset.Y;

                double minLeft = SystemParameters.VirtualScreenLeft;
                double minTop = SystemParameters.VirtualScreenTop;
                double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - _window.Width;
                double maxTop = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - _window.Height;

                if (targetLeft < minLeft) targetLeft = minLeft;
                if (targetTop < minTop) targetTop = minTop;
                if (targetLeft > maxLeft) targetLeft = maxLeft;
                if (targetTop > maxTop) targetTop = maxTop;

                _window.Left = targetLeft;
                _window.Top = targetTop;
            }
        }

        private static void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isMouseDown)
            {
                return;
            }

            _isMouseDown = false;
            _rootGrid.ReleaseMouseCapture();
            if (_orbitView != null)
            {
                _orbitView.SetPressedState(false);
            }

            if (_hasDragged)
            {
                _suppressNextLeftToggle = false;
                SavePosition();
            }
            else if (_suppressNextLeftToggle)
            {
                _suppressNextLeftToggle = false;
            }
            else
            {
                if (_orbitView != null)
                {
                    _orbitView.TriggerOrbit();
                }
                if (_quickChatMode)
                {
                    TriggerGeminiQuickChat();
                }
                else
                {
                    ToggleGeminiWindow();
                }
            }

            e.Handled = true;
        }

        private static string ResolveGeminiExe()
        {
            string[] localRoots = new string[]
            {
                Environment.GetEnvironmentVariable("LOCALAPPDATA"),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local")
            };

            for (int r = 0; r < localRoots.Length; r++)
            {
                string localAppData = localRoots[r];
                if (string.IsNullOrEmpty(localAppData))
                {
                    continue;
                }

                string baseDir = System.IO.Path.Combine(localAppData, "Google", "Gemini");
                if (!Directory.Exists(baseDir))
                {
                    continue;
                }

                try
                {
                    DirectoryInfo dirInfo = new DirectoryInfo(baseDir);
                    DirectoryInfo[] appDirs = dirInfo.GetDirectories("app-*");
                    DirectoryInfo[] sorted = appDirs.OrderByDescending(delegate(DirectoryInfo d) { return d.LastWriteTimeUtc; }).ToArray();
                    for (int i = 0; i < sorted.Length; i++)
                    {
                        string candidate = System.IO.Path.Combine(sorted[i].FullName, "Gemini.exe");
                        if (File.Exists(candidate))
                        {
                            return candidate;
                        }
                    }
                }
                catch
                {
                }

                string fallback = System.IO.Path.Combine(baseDir, "Gemini.exe");
                if (File.Exists(fallback))
                {
                    return fallback;
                }
            }
            return null;
        }

        private static bool IsGeminiProcessId(uint pid)
        {
            if (pid == 0)
            {
                return false;
            }
            try
            {
                Process proc = Process.GetProcessById((int)pid);
                return string.Equals(proc.ProcessName, "Gemini", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static IntPtr FindVisibleGeminiMainWindow()
        {
            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd))
                {
                    return true;
                }

                NativeMethods.RECT rect;
                if (!NativeMethods.GetWindowRect(hWnd, out rect))
                {
                    return true;
                }
                int width = rect.Right - rect.Left;
                int height = rect.Bottom - rect.Top;
                if (width < 300 || height < 350)
                {
                    return true;
                }

                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (IsGeminiProcessId(pid))
                {
                    found = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private static bool IsGeminiForegroundActive()
        {
            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero)
            {
                return false;
            }
            if (!NativeMethods.IsWindowVisible(fg) || NativeMethods.IsIconic(fg))
            {
                return false;
            }

            uint pid;
            NativeMethods.GetWindowThreadProcessId(fg, out pid);
            return IsGeminiProcessId(pid);
        }

        private static void StartGemini(string arguments)
        {
            string exePath = ResolveGeminiExe();
            if (string.IsNullOrEmpty(exePath))
            {
                MessageBox.Show("未找到本机 Gemini 客户端，请确认已安装官方 Gemini 桌面端。", "Gemini悬浮球", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exePath;
            psi.Arguments = arguments ?? "";
            psi.UseShellExecute = false;

            try
            {
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动 Gemini 失败：" + ex.Message, "Gemini悬浮球", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static bool IsGeminiOrLauncherRunning()
        {
            string[] names = new string[] { "GeminiAppLauncher", "Gemini" };
            for (int n = 0; n < names.Length; n++)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(names[n]);
                    bool hasAny = procs != null && procs.Length > 0;
                    if (procs != null)
                    {
                        for (int i = 0; i < procs.Length; i++)
                        {
                            try { procs[i].Dispose(); } catch { }
                        }
                    }
                    if (hasAny) return true;
                }
                catch
                {
                }
            }
            return false;
        }

        private static void TriggerGeminiQuickChat()
        {
            int now = Environment.TickCount;
            if (unchecked(now - _lastQuickChatTick) < 250)
            {
                return;
            }
            _lastQuickChatTick = now;
            StopArrangeTimer();

            if (IsGeminiOrLauncherRunning())
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        Thread.Sleep(40);
                        NativeMethods.SendCombo(NativeMethods.VK_MENU, 0, NativeMethods.VK_G);
                    }
                    catch
                    {
                    }
                });
            }
            else
            {
                StartGemini("");
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        for (int i = 0; i < 20; i++)
                        {
                            Thread.Sleep(300);
                            if (IsGeminiOrLauncherRunning())
                            {
                                Thread.Sleep(800);
                                NativeMethods.SendCombo(NativeMethods.VK_MENU, 0, NativeMethods.VK_G);
                                break;
                            }
                        }
                    }
                    catch
                    {
                    }
                });
            }
        }

        private static void ToggleGeminiWindow()
        {
            if (_smallTopmostMode)
            {
                if (FindVisibleGeminiMainWindow() != IntPtr.Zero)
                {
                    StopArrangeTimer();
                    StartGemini("--hide");
                }
                else
                {
                    ShowAndArrangeGemini(null);
                }
            }
            else
            {
                if (IsGeminiForegroundActive())
                {
                    StopArrangeTimer();
                    StartGemini("--hide");
                }
                else
                {
                    ShowAndArrangeGemini(null);
                }
            }
        }

        private static void StopArrangeTimer()
        {
            if (_arrangeTimer != null)
            {
                _arrangeTimer.Stop();
                _arrangeTimer = null;
            }
        }

        private static void ApplyWindowMode(IntPtr geminiHwnd, bool forceResizeToDefault)
        {
            if (geminiHwnd == IntPtr.Zero)
            {
                return;
            }

            if (NativeMethods.IsIconic(geminiHwnd))
            {
                NativeMethods.ShowWindow(geminiHwnd, NativeMethods.SW_RESTORE);
            }

            double scaleX = 1.0;
            double scaleY = 1.0;
            PresentationSource source = PresentationSource.FromVisual(_window);
            if (source != null && source.CompositionTarget != null)
            {
                scaleX = source.CompositionTarget.TransformToDevice.M11;
                scaleY = source.CompositionTarget.TransformToDevice.M22;
                if (scaleX <= 0.1) scaleX = 1.0;
                if (scaleY <= 0.1) scaleY = 1.0;
            }

            IntPtr ballHwnd = new WindowInteropHelper(_window).Handle;
            NativeMethods.RECT ballRect;
            if (!NativeMethods.GetWindowRect(ballHwnd, out ballRect))
            {
                ballRect.Left = (int)Math.Round(_window.Left * scaleX);
                ballRect.Top = (int)Math.Round(_window.Top * scaleY);
                ballRect.Right = ballRect.Left + (int)Math.Round(_window.Width * scaleX);
                ballRect.Bottom = ballRect.Top + (int)Math.Round(_window.Height * scaleY);
            }

            System.Drawing.Rectangle workArea = System.Windows.Forms.Screen.FromPoint(
                new System.Drawing.Point(ballRect.Left, ballRect.Top)).WorkingArea;

            if (_smallTopmostMode)
            {
                int targetW = (int)Math.Round(420 * scaleX);
                int targetH = (int)Math.Round(620 * scaleY);
                if (targetW > workArea.Width) targetW = workArea.Width;
                if (targetH > workArea.Height) targetH = workArea.Height;

                NativeMethods.RECT gRect;
                int curW = targetW + 999;
                if (NativeMethods.GetWindowRect(geminiHwnd, out gRect))
                {
                    curW = gRect.Right - gRect.Left;
                }

                int largeThreshold = (int)Math.Round(620 * scaleX);
                if (forceResizeToDefault || curW > largeThreshold)
                {
                    int ballCenterX = (ballRect.Left + ballRect.Right) / 2;
                    int workCenterX = workArea.Left + workArea.Width / 2;
                    int x = (ballCenterX > workCenterX)
                        ? (ballRect.Left - targetW - 10)
                        : (ballRect.Right + 10);
                    int y = ballRect.Bottom - targetH;

                    if (x < workArea.Left) x = workArea.Left;
                    if (x + targetW > workArea.Right) x = Math.Max(workArea.Left, workArea.Right - targetW);
                    if (y < workArea.Top) y = workArea.Top;
                    if (y + targetH > workArea.Bottom) y = Math.Max(workArea.Top, workArea.Bottom - targetH);

                    NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_TOPMOST, x, y, targetW, targetH, NativeMethods.SWP_SHOWWINDOW);
                }
                else
                {
                    NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
                }
            }
            else
            {
                if (forceResizeToDefault)
                {
                    int bigW = (int)Math.Round(1050 * scaleX);
                    int bigH = (int)Math.Round(760 * scaleY);
                    if (bigW > workArea.Width) bigW = workArea.Width;
                    if (bigH > workArea.Height) bigH = workArea.Height;
                    int cx = workArea.Left + Math.Max(0, (workArea.Width - bigW) / 2);
                    int cy = workArea.Top + Math.Max(0, (workArea.Height - bigH) / 2);
                    NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_NOTOPMOST, cx, cy, bigW, bigH, NativeMethods.SWP_SHOWWINDOW);
                }
                else
                {
                    NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_NOTOPMOST, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
                }
            }
        }

        private static void ShowAndArrangeGemini(Action onReadyAfterFocus)
        {
            StopArrangeTimer();
            StartGemini("");

            int attempts = 0;
            DispatcherTimer pollTimer = new DispatcherTimer();
            pollTimer.Interval = TimeSpan.FromMilliseconds(150);
            pollTimer.Tick += delegate
            {
                attempts++;
                IntPtr geminiHwnd = FindVisibleGeminiMainWindow();
                if (geminiHwnd != IntPtr.Zero)
                {
                    pollTimer.Stop();
                    if (_arrangeTimer == pollTimer)
                    {
                        _arrangeTimer = null;
                    }
                    ApplyWindowMode(geminiHwnd, false);
                    NativeMethods.SetForegroundWindow(geminiHwnd);
                    if (onReadyAfterFocus != null)
                    {
                        RunAfterDelay(550, onReadyAfterFocus);
                    }
                }
                else if (attempts >= 20)
                {
                    pollTimer.Stop();
                    if (_arrangeTimer == pollTimer)
                    {
                        _arrangeTimer = null;
                    }
                }
            };
            _arrangeTimer = pollTimer;
            pollTimer.Start();
        }

        private static void StopActiveTimer()
        {
            if (_activeTimer != null)
            {
                _activeTimer.Stop();
                _activeTimer = null;
            }
        }

        private static void RunAfterDelay(int ms, Action action)
        {
            StopActiveTimer();
            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(ms);
            timer.Tick += delegate
            {
                timer.Stop();
                if (_activeTimer == timer)
                {
                    _activeTimer = null;
                }
                action();
            };
            _activeTimer = timer;
            timer.Start();
        }

        private static void StartScreenshotAsk()
        {
            StopActiveTimer();
            uint seqBefore = NativeMethods.GetClipboardSequenceNumber();
            NativeMethods.SendCombo(NativeMethods.VK_LWIN, NativeMethods.VK_SHIFT, NativeMethods.VK_S);

            int ticks = 0;
            DispatcherTimer pollTimer = new DispatcherTimer();
            pollTimer.Interval = TimeSpan.FromMilliseconds(300);
            pollTimer.Tick += delegate
            {
                ticks++;
                if (ticks > 67)
                {
                    pollTimer.Stop();
                    if (_activeTimer == pollTimer) _activeTimer = null;
                    return;
                }

                try
                {
                    uint seqNow = NativeMethods.GetClipboardSequenceNumber();
                    if (seqNow != seqBefore && Clipboard.ContainsImage())
                    {
                        pollTimer.Stop();
                        if (_activeTimer == pollTimer) _activeTimer = null;
                        ShowAndArrangeGemini(delegate
                        {
                            NativeMethods.SendCombo(NativeMethods.VK_CONTROL, 0, NativeMethods.VK_V);
                        });
                    }
                }
                catch
                {
                }
            };
            _activeTimer = pollTimer;
            pollTimer.Start();
        }

        private static void StartTextAsk(string prefix)
        {
            StopActiveTimer();
            if (_lastExternalHwnd != IntPtr.Zero)
            {
                NativeMethods.SetForegroundWindow(_lastExternalHwnd);
            }

            RunAfterDelay(120, delegate
            {
                NativeMethods.SendCombo(NativeMethods.VK_CONTROL, 0, NativeMethods.VK_C);
                RunAfterDelay(180, delegate
                {
                    string clipText = "";
                    try
                    {
                        if (Clipboard.ContainsText())
                        {
                            clipText = Clipboard.GetText();
                        }
                    }
                    catch
                    {
                    }

                    if (!string.IsNullOrWhiteSpace(clipText))
                    {
                        try
                        {
                            Clipboard.SetText(prefix + clipText);
                        }
                        catch
                        {
                        }
                        ShowAndArrangeGemini(delegate
                        {
                            NativeMethods.SendCombo(NativeMethods.VK_CONTROL, 0, NativeMethods.VK_V);
                        });
                    }
                    else
                    {
                        ShowAndArrangeGemini(null);
                    }
                });
            });
        }

        private static void LoadPosition()
        {
            Rect wa = SystemParameters.WorkArea;
            double left = Math.Max(20, wa.Right - _window.Width - 10);
            double top = Math.Max(20, wa.Bottom - _window.Height - 100);
            _smallTopmostMode = true;
            _quickChatMode = true;

            if (File.Exists(_configPath))
            {
                try
                {
                    string[] lines = File.ReadAllLines(_configPath, Encoding.UTF8);
                    double parsedLeft = left;
                    double parsedTop = top;
                    bool hasLeft = false;
                    bool hasTop = false;

                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.StartsWith("Left=", StringComparison.OrdinalIgnoreCase))
                        {
                            if (double.TryParse(line.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out parsedLeft))
                            {
                                hasLeft = true;
                            }
                        }
                        else if (line.StartsWith("Top=", StringComparison.OrdinalIgnoreCase))
                        {
                            if (double.TryParse(line.Substring(4), NumberStyles.Float, CultureInfo.InvariantCulture, out parsedTop))
                            {
                                hasTop = true;
                            }
                        }
                        else if (line.StartsWith("SmallTopmost=", StringComparison.OrdinalIgnoreCase))
                        {
                            string val = line.Substring(13).Trim();
                            _smallTopmostMode = !string.Equals(val, "0", StringComparison.OrdinalIgnoreCase);
                        }
                        else if (line.StartsWith("QuickChatMode=", StringComparison.OrdinalIgnoreCase))
                        {
                            string val = line.Substring(14).Trim();
                            _quickChatMode = !string.Equals(val, "0", StringComparison.OrdinalIgnoreCase);
                        }
                    }

                    if (hasLeft && hasTop)
                    {
                        double minLeft = SystemParameters.VirtualScreenLeft;
                        double minTop = SystemParameters.VirtualScreenTop;
                        double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - _window.Width;
                        double maxTop = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - _window.Height;

                        if (parsedLeft < minLeft) parsedLeft = minLeft;
                        if (parsedTop < minTop) parsedTop = minTop;
                        if (parsedLeft > maxLeft) parsedLeft = maxLeft;
                        if (parsedTop > maxTop) parsedTop = maxTop;

                        left = parsedLeft;
                        top = parsedTop;
                    }
                }
                catch
                {
                }
            }

            _window.Left = left;
            _window.Top = top;
        }

        private static void SavePosition()
        {
            try
            {
                string content = string.Format(
                    CultureInfo.InvariantCulture,
                    "Left={0}\r\nTop={1}\r\nSmallTopmost={2}\r\nQuickChatMode={3}\r\n",
                    Math.Round(_window.Left, 0),
                    Math.Round(_window.Top, 0),
                    _smallTopmostMode ? "1" : "0",
                    _quickChatMode ? "1" : "0");
                File.WriteAllText(_configPath, content, new UTF8Encoding(true));
            }
            catch
            {
            }
        }
    }
}


