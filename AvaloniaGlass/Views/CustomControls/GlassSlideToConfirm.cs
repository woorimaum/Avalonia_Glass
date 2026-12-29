using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Support.Helpers;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 끝까지 밀어야 실행되는 단추. 손잡이가 지나가는 자리마다 트랙이 막처럼 부풀고,
    /// 끝에 닿으면 전체가 손잡이로 모여들며 화살표가 체크로 바뀐다.
    /// </summary>
    public sealed class GlassSlideToConfirm : Control, ICustomHitTest
    {
        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<GlassSlideToConfirm, string>(nameof(Text), string.Empty);

        public static readonly StyledProperty<ICommand?> CommandProperty =
            AvaloniaProperty.Register<GlassSlideToConfirm, ICommand?>(nameof(Command));

        public static readonly StyledProperty<double> FontSizeProperty =
            AvaloniaProperty.Register<GlassSlideToConfirm, double>(nameof(FontSize), 15);

        public static readonly StyledProperty<Color> AccentProperty =
            AvaloniaProperty.Register<GlassSlideToConfirm, Color>(nameof(Accent), Colors.White);

        public static readonly StyledProperty<TimeSpan> ResetAfterProperty =
            AvaloniaProperty.Register<GlassSlideToConfirm, TimeSpan>(nameof(ResetAfter), TimeSpan.FromSeconds(1.8));

        private const double ThumbMargin = 5;
        private const double ConfirmRatio = 0.9;
        private const double FlickFrom = 0.5;
        private const double FlickSpeed = 600;
        private const double ShimmerSeconds = 2;
        private const double ShimmerBand = 70;
        private const double BulgeHeight = 0.043;
        private const double BulgeReach = 0.68;
        private const double ConfirmDelay = 0.35;

        private static readonly SpringSpec BulgeSpring = new(24, 0.32);
        private static readonly SpringSpec CollapseSpring = new(13.4, 1);

        // 24 격자. 오른쪽 화살표의 세 점이 체크의 세 점으로 옮겨 간다.
        private static readonly Point[] Chevron = [new(9.5, 5.5), new(16, 12), new(9.5, 18.5)];
        private static readonly Point[] Check = [new(4.5, 12.75), new(10.5, 18.75), new(19.5, 5.25)];

        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _offset = new();
        private readonly Spring _press = new();
        private readonly Spring _bulge = new();
        private readonly Spring _collapse = new();
        private readonly Spring _morph = new();
        private double _time;
        private double _confirmedTime;
        private double _grabOffset;
        private double _goal;
        private bool _isHeld;
        private bool _isConfirmed;
        private bool _isReported;

        static GlassSlideToConfirm()
        {
            AffectsRender<GlassSlideToConfirm>(TextProperty, AccentProperty);
            FocusableProperty.OverrideDefaultValue<GlassSlideToConfirm>(true);
        }

        public GlassSlideToConfirm()
        {
            _painter = new GlassPainter(this);
            _loop = new FrameLoop(this, Step);
            Cursor = new Cursor(StandardCursorType.Hand);
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        }

        public string Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public ICommand? Command
        {
            get { return GetValue(CommandProperty); }
            set { SetValue(CommandProperty, value); }
        }

        public double FontSize
        {
            get { return GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        /// <summary>손잡이의 색.</summary>
        public Color Accent
        {
            get { return GetValue(AccentProperty); }
            set { SetValue(AccentProperty, value); }
        }

        /// <summary>실행한 뒤 처음 자리로 돌아가기까지의 시간.</summary>
        public TimeSpan ResetAfter
        {
            get { return GetValue(ResetAfterProperty); }
            set { SetValue(ResetAfterProperty, value); }
        }

        /// <summary>끝까지 밀었을 때. 명령과 함께 불린다.</summary>
        public event EventHandler? OnConfirmed;

        private double ThumbSize
        {
            get { return Bounds.Height - ThumbMargin * 2; }
        }

        private double TravelDistance
        {
            get { return Math.Max(1, Bounds.Width - Bounds.Height); }
        }

        public bool HitTest(Point point)
        {
            return new Rect(Bounds.Size).Contains(point);
        }

        public override void Render(DrawingContext context)
        {
            double height = Bounds.Height;
            double collapse = Curve.Saturate(_collapse.Value);
            double left = Curve.Lerp(0, (Bounds.Width - height) / 2, collapse);
            double right = Curve.Lerp(Bounds.Width, (Bounds.Width + height) / 2, collapse);
            double thumbX = Curve.Lerp(height / 2 + _offset.Value, Bounds.Width / 2, collapse);

            context.DrawGeometry(ThemeResource.GetBrush(this, "TrackColor"), null, CreateTrack(left, right, thumbX));
            DrawLabel(context, thumbX, 1 - Curve.Saturate(collapse * 2.5));

            double speed = Math.Abs(_offset.Velocity) / (22 * ThumbSize);
            double wide = Math.Min(0.2, speed);
            double thin = Math.Min(0.12, speed * 0.6);
            double swell = 1 + 0.12 * _press.Value;
            double halfWidth = ThumbSize / 2 * swell * (1 + wide);
            double halfHeight = ThumbSize / 2 * swell * (1 - thin);
            var center = new Point(thumbX, height / 2);
            double unit = ThumbSize / 120;
            var body = new Rect(center.X - halfWidth, center.Y - halfHeight, halfWidth * 2, halfHeight * 2);
            Color color = ThemeResource.Mix(Accent, Color.FromRgb(48, 209, 88), _morph.Value);

            _painter.Draw(context, new GlassLens
            {
                Bounds = GlassLens.ExpandForShadow(body, unit, 0.12, 24, 14),
                Unit = unit,
                Center = center,
                HalfWidth = halfWidth,
                HalfHeight = halfHeight,
                Bevel = 50,
                IsClear = false,
                EdgeClear = 0.2,
                Color = color,
                Surface = GlassScene.GetSurface(this),
                Shadow = 0.12,
                ShadowSoftness = 24,
                ShadowOffset = 14
            });
            DrawMark(context, center, GlassScene.IsDark(color) || _morph.Value > 0.5 ? Colors.White : Color.FromRgb(11, 11, 12));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? 300 : availableSize.Width;
            return new Size(width, 56);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            double pointerX = e.GetPosition(this).X;
            double distance = pointerX - Bounds.Height / 2 - _offset.Value;
            if (_isConfirmed || Math.Abs(distance) > Bounds.Height * 0.65)
            {
                return;
            }

            _grabOffset = pointerX - _offset.Value;
            _goal = _offset.Value;
            _isHeld = true;
            e.Pointer.Capture(this);
            e.Handled = true;
            _loop.Wake();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_isHeld)
            {
                _goal = Math.Clamp(e.GetPosition(this).X - _grabOffset, 0, TravelDistance);
                _loop.Wake();
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (!_isHeld)
            {
                return;
            }

            _isHeld = false;
            double ratio = _goal / TravelDistance;
            if (ratio >= ConfirmRatio || (ratio >= FlickFrom && _offset.Velocity > FlickSpeed))
            {
                Confirm();
            }

            _loop.Wake();
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            _isHeld = false;
            _loop.Wake();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!_isConfirmed && e.Key is Key.Enter or Key.Space)
            {
                Confirm();
                e.Handled = true;
            }
        }

        private void Confirm()
        {
            _isConfirmed = true;
            _isReported = false;
            _confirmedTime = 0;
            _loop.Wake();
        }

        private void Report()
        {
            _isReported = true;
            OnConfirmed?.Invoke(this, EventArgs.Empty);
            if (Command?.CanExecute(null) == true)
            {
                Command.Execute(null);
            }
        }

        private void DrawMark(DrawingContext context, Point center, Color color)
        {
            double scale = ThumbSize * 0.46 / 24;
            double morph = _morph.Value;
            var points = new Point[Chevron.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Point place = Chevron[i] + (Check[i] - Chevron[i]) * morph;
                points[i] = center + (place - new Point(12, 12)) * scale;
            }

            var pen = new Pen(new SolidColorBrush(color), 2.1 * scale, null, PenLineCap.Round, PenLineJoin.Round);
            context.DrawGeometry(null, pen, new PolylineGeometry(points, false));
        }

        /// <summary>빛줄기가 글자를 훑고 지나간다. 손잡이가 덮은 글자는 먼저 사라진다.</summary>
        private void DrawLabel(DrawingContext context, double thumbX, double opacity)
        {
            if (opacity <= 0 || Text.Length == 0)
            {
                return;
            }

            Color muted = ThemeResource.GetColor(this, "MutedColor");
            Color bright = ThemeResource.GetColor(this, "ForegroundColor");
            FormattedText text = ThemeResource.CreateText(this, Text, FontSize, FontWeight.Medium, Brushes.Black);
            double left = Bounds.Height + Math.Max(0, (Bounds.Width - Bounds.Height * 1.35 - text.Width) / 2);
            double band = Curve.Lerp(-ShimmerBand, text.Width + ShimmerBand, _time / ShimmerSeconds % 1);
            double covered = thumbX + ThumbSize / 2;

            for (int i = 0; i < Text.Length; i++)
            {
                double letterX = ThemeResource.CreateText(this, Text[..(i + 1)], FontSize, FontWeight.Medium, Brushes.Black).Width;
                double shine = 1 - Curve.SmoothStep(0, ShimmerBand, Math.Abs(letterX - band));
                double visible = Curve.SmoothStep(-4, 22, left + letterX - covered) * opacity;
                Color color = ThemeResource.Mix(muted, bright, shine);
                text.SetForegroundBrush(new SolidColorBrush(color, visible), i, 1);
            }

            context.DrawText(text, new Point(left, (Bounds.Height - text.Height) / 2));
        }

        /// <summary>손잡이 둘레에서 위아래로 부푼 알약 모양.</summary>
        private StreamGeometry CreateTrack(double left, double right, double thumbX)
        {
            const double StepLength = 4;
            double height = Bounds.Height;
            double radius = height / 2;
            double reach = ThumbSize * BulgeReach;
            double swell = height * BulgeHeight * _bulge.Value;
            var geometry = new StreamGeometry();

            using StreamGeometryContext path = geometry.Open();
            double from = left + radius;
            double to = Math.Max(from, right - radius);
            int count = Math.Max(1, (int)Math.Ceiling((to - from) / StepLength));
            path.BeginFigure(new Point(from, -BulgeAt(from)), true);
            for (int i = 1; i <= count; i++)
            {
                double x = Curve.Lerp(from, to, (double)i / count);
                path.LineTo(new Point(x, -BulgeAt(x)));
            }

            AddCap(to, 1);
            for (int i = count - 1; i >= 0; i--)
            {
                double x = Curve.Lerp(from, to, (double)i / count);
                path.LineTo(new Point(x, height + BulgeAt(x)));
            }

            AddCap(from, -1);
            path.EndFigure(true);
            return geometry;

            double BulgeAt(double x)
            {
                double away = (x - thumbX) / reach;
                return swell * Math.Exp(-away * away);
            }

            void AddCap(double centerX, int side)
            {
                const int Segments = 24;
                double size = radius + BulgeAt(centerX);
                for (int i = 1; i <= Segments; i++)
                {
                    double angle = Math.PI * i / Segments;
                    path.LineTo(new Point(centerX + side * Math.Sin(angle) * size, radius - side * Math.Cos(angle) * size));
                }
            }
        }

        private bool Step(double deltaSeconds)
        {
            _time += deltaSeconds;
            if (_isConfirmed)
            {
                StepConfirmed(deltaSeconds);
            }

            double goal = _isConfirmed ? TravelDistance : _isHeld ? _goal : 0;
            _offset.Step(goal, _isHeld ? Springs.Drag : Springs.Home, deltaSeconds);
            _press.Step(_isHeld ? 1 : 0, Springs.Press, deltaSeconds);
            _bulge.Step(_isHeld ? 1 : 0, BulgeSpring, deltaSeconds);

            // 손잡이가 끝에 닿은 다음에 모여든다.
            bool hasArrived = _isConfirmed && _offset.Value > TravelDistance * 0.97;
            _collapse.Step(hasArrived ? 1 : 0, CollapseSpring, deltaSeconds);
            _morph.Step(_isConfirmed ? 1 : 0, Springs.Smooth, deltaSeconds);

            // 글자를 훑는 빛이 계속 흐르므로 보이는 동안은 쉬지 않는다.
            return true;
        }

        private void StepConfirmed(double deltaSeconds)
        {
            _confirmedTime += deltaSeconds;
            if (!_isReported && _confirmedTime >= ConfirmDelay)
            {
                Report();
            }

            if (_confirmedTime >= ResetAfter.TotalSeconds)
            {
                _isConfirmed = false;
            }
        }
    }
}
