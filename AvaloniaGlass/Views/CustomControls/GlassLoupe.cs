using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 제목 위를 떠다니는 렌즈. 혼자서 천천히 오가다가, 잡으면 손을 따라오며 끌리는 방향으로 늘어난다.
    /// </summary>
    public sealed class GlassLoupe : Control, ICustomHitTest
    {
        public static readonly StyledProperty<Size> LensSizeProperty =
            AvaloniaProperty.Register<GlassLoupe, Size>(nameof(LensSize), new Size(196, 112));

        private const double DesignHeight = 120;
        private const double DriftSeconds = 13;
        private const double RestSeconds = 2.5;
        private const double StretchPerSpeed = 1.1e-4;
        private const double StretchLimit = 0.16;

        private static readonly SpringSpec DriftSpring = new(2.6, 1);
        private static readonly SpringSpec HandSpring = new(22, 0.72);

        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _x = new();
        private readonly Spring _y = new();
        private readonly Spring _press = new();
        private Point _hand;
        private Vector _grabOffset;
        private double _driftTime;
        private double _rest;
        private bool _isHeld;
        private bool _isPlaced;

        public GlassLoupe()
        {
            _painter = new GlassPainter(this);
            _loop = new FrameLoop(this, Step);
            Cursor = new Cursor(StandardCursorType.SizeAll);
        }

        public Size LensSize
        {
            get { return GetValue(LensSizeProperty); }
            set { SetValue(LensSizeProperty, value); }
        }

        private Point Center
        {
            get { return new Point(_x.Value, _y.Value); }
        }

        public bool HitTest(Point point)
        {
            return _isPlaced && new Rect(Center.X - LensSize.Width / 2, Center.Y - LensSize.Height / 2, LensSize.Width, LensSize.Height).Contains(point);
        }

        public override void Render(DrawingContext context)
        {
            if (!_isPlaced)
            {
                return;
            }

            double pressed = Curve.Saturate(_press.Value);
            double wide = Math.Min(StretchLimit, Math.Abs(_x.Velocity) * StretchPerSpeed);
            double tall = Math.Min(StretchLimit, Math.Abs(_y.Velocity) * StretchPerSpeed);
            double scale = 1 + 0.08 * _press.Value;
            double halfWidth = LensSize.Width / 2 * scale * (1 + wide) / Math.Sqrt(1 + tall);
            double halfHeight = LensSize.Height / 2 * scale * (1 + tall) / Math.Sqrt(1 + wide);
            double unit = LensSize.Height / DesignHeight;
            var body = new Rect(Center.X - halfWidth, Center.Y - halfHeight, halfWidth * 2, halfHeight * 2);
            double shadow = Curve.Lerp(0.09, 0.15, pressed);

            _painter.Draw(context, new GlassLens
            {
                Bounds = GlassLens.ExpandForShadow(body, unit, shadow, 34, 22),
                Unit = unit,
                Center = Center,
                HalfWidth = halfWidth,
                HalfHeight = halfHeight,
                Bevel = 60,
                Refraction = 46,
                Magnify = 0.12,
                Dispersion = 0.16,
                SoftEdge = 0.15,
                Mirror = 0.6,
                Shadow = shadow,
                ShadowSoftness = 34,
                ShadowOffset = 22,
                Surface = GlassScene.GetSurface(this)
            });
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            _hand = e.GetPosition(this);
            _grabOffset = _hand - Center;
            _isHeld = true;
            e.Pointer.Capture(this);
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            _hand = e.GetPosition(this);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            Release();
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            Release();
        }

        private void Release()
        {
            if (_isHeld)
            {
                _isHeld = false;
                _rest = RestSeconds;
                _loop.Wake();
            }
        }

        /// <summary>제목 폭을 8자로 천천히 오가는 길.</summary>
        private Point DriftAt(double time)
        {
            double angle = time / DriftSeconds * 2 * Math.PI;
            double reachX = Math.Max(0, Bounds.Width / 2 - LensSize.Width * 0.55);
            double reachY = Math.Max(0, Bounds.Height / 2 - LensSize.Height * 0.5);
            return new Point(Bounds.Width / 2 - Math.Cos(angle) * reachX, Bounds.Height / 2 + Math.Sin(angle * 2) * reachY);
        }

        private bool Step(double deltaSeconds)
        {
            if (Bounds.Width <= 0)
            {
                return true;
            }

            if (!_isPlaced)
            {
                // 왼쪽 바깥에서 미끄러져 들어온다.
                _isPlaced = true;
                _x.SnapTo(-LensSize.Width * 0.2);
                _y.SnapTo(Bounds.Height / 2);
            }

            Point goal = Center;
            SpringSpec spec = DriftSpring;
            if (_isHeld)
            {
                goal = new Point(
                    Math.Clamp(_hand.X - _grabOffset.X, 0, Bounds.Width),
                    Math.Clamp(_hand.Y - _grabOffset.Y, 0, Bounds.Height));
                spec = HandSpring;
            }
            else if (_rest > 0)
            {
                _rest -= deltaSeconds;
                spec = HandSpring;
            }
            else
            {
                _driftTime += deltaSeconds;
                goal = DriftAt(_driftTime);
            }

            _x.Step(goal.X, spec, deltaSeconds);
            _y.Step(goal.Y, spec, deltaSeconds);
            _press.Step(_isHeld ? 1 : 0, Springs.Press, deltaSeconds);
            return true;
        }
    }
}
