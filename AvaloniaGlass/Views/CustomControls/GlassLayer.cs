using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 아무 컨트롤이나 유리로 바꾸는 바탕. 컨트롤 템플릿의 맨 아래에 깔고 내용은 그 위에 얹는다.
    /// 커서가 올라오면 출렁이며 부풀고, 누르면 커지며 누른 자리에서 빛이 번지고, 잡아끌면 젤리처럼 늘어난다.
    /// </summary>
    public sealed class GlassLayer : Control
    {
        public static readonly StyledProperty<GlassMaterial> MaterialProperty =
            AvaloniaProperty.Register<GlassLayer, GlassMaterial>(nameof(Material));

        public static readonly StyledProperty<Color> FillProperty =
            AvaloniaProperty.Register<GlassLayer, Color>(nameof(Fill), Colors.Transparent);

        public static readonly StyledProperty<double> TintProperty =
            AvaloniaProperty.Register<GlassLayer, double>(nameof(Tint), 0.6);

        public static readonly StyledProperty<double> BlurRadiusProperty =
            AvaloniaProperty.Register<GlassLayer, double>(nameof(BlurRadius));

        public static readonly StyledProperty<double> RadiusProperty =
            AvaloniaProperty.Register<GlassLayer, double>(nameof(Radius), 999);

        public static readonly StyledProperty<bool> IsSwellingProperty =
            AvaloniaProperty.Register<GlassLayer, bool>(nameof(IsSwelling), true);

        public static readonly StyledProperty<bool> IsCardProperty =
            AvaloniaProperty.Register<GlassLayer, bool>(nameof(IsCard));

        public static readonly StyledProperty<bool> IsLiveProperty =
            AvaloniaProperty.Register<GlassLayer, bool>(nameof(IsLive));

        public static readonly StyledProperty<DropletMode> DropletProperty =
            AvaloniaProperty.Register<GlassLayer, DropletMode>(nameof(Droplet));

        // 설계 높이. 빛과 굴절의 숫자는 이 높이의 렌즈를 기준으로 정해졌다.
        private const double DesignHeight = 120;

        private const double PressScale = 1.08;
        private const double HoverGrow = 0.08;
        private const double MaxGrow = 6;
        private const double DropletGap = 0.25;
        private const double PulseSeconds = 0.32;
        private const double GlowStrength = 3.55;
        private const double GlowHoldSeconds = 0.2;

        // 잡아끌 때의 고무줄. 긴 변이 SmallUntil 이하면 누른 자리부터, 크면 테두리를 벗어난 만큼만 따라간다.
        private const double SmallUntil = 72;
        private const double PullResistance = 0.55;

        private static readonly SpringSpec PullRelease = new(12.6, 0.58);

        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _press = new();
        private readonly Spring _growX = new();
        private readonly Spring _growY = new();
        private readonly Spring _drop = new();
        private readonly Spring _pullX = new();
        private readonly Spring _pullY = new();
        private InputElement? _host;
        private Point _pressedAt;
        private Point _pointer;
        private Point _glowCenter;
        private bool _isHovered;
        private bool _isPressed;
        private double _pulseLeft;
        private double _closing = 1;
        private double _cursorMix;
        private double _glow;
        private double _glowHold;
        private double _glowSpread;
        private double _light;

        static GlassLayer()
        {
            AffectsRender<GlassLayer>(
                MaterialProperty,
                FillProperty,
                TintProperty,
                BlurRadiusProperty,
                RadiusProperty,
                IsCardProperty,
                GlassScene.SurfaceProperty);
        }

        public GlassLayer()
        {
            IsHitTestVisible = false;
            _painter = new GlassPainter(this);
            _loop = new FrameLoop(this, Step);
        }

        public GlassMaterial Material
        {
            get { return GetValue(MaterialProperty); }
            set { SetValue(MaterialProperty, value); }
        }

        /// <summary>색유리의 색. 투명 유리에서는 덮는 색이며 비워 두면 바닥에 맞춰 흰색이나 검정을 쓴다.</summary>
        public Color Fill
        {
            get { return GetValue(FillProperty); }
            set { SetValue(FillProperty, value); }
        }

        /// <summary>투명 유리를 덮는 색의 양 (0–1).</summary>
        public double Tint
        {
            get { return GetValue(TintProperty); }
            set { SetValue(TintProperty, value); }
        }

        /// <summary>비치는 배경을 흐리는 정도 (DIP). 0 이면 또렷하다.</summary>
        public double BlurRadius
        {
            get { return GetValue(BlurRadiusProperty); }
            set { SetValue(BlurRadiusProperty, value); }
        }

        public double Radius
        {
            get { return GetValue(RadiusProperty); }
            set { SetValue(RadiusProperty, value); }
        }

        public bool IsSwelling
        {
            get { return GetValue(IsSwellingProperty); }
            set { SetValue(IsSwellingProperty, value); }
        }

        /// <summary>카드용 질감: 서리 낀 면이고 테두리만 중심 쪽으로 강하게 휜다.</summary>
        public bool IsCard
        {
            get { return GetValue(IsCardProperty); }
            set { SetValue(IsCardProperty, value); }
        }

        /// <summary>뒤의 화면이 계속 움직이면 켠다. 매 프레임 다시 굴절시킨다.</summary>
        public bool IsLive
        {
            get { return GetValue(IsLiveProperty); }
            set { SetValue(IsLiveProperty, value); }
        }

        public DropletMode Droplet
        {
            get { return GetValue(DropletProperty); }
            set { SetValue(DropletProperty, value); }
        }

        /// <summary>유리와 함께 움직이고 늘어날 내용물.</summary>
        public Control? ContentTarget { get; set; }

        /// <summary>물방울이 떨어져 나간 정도 (0 = 한 몸, 1 = 완전히 분리).</summary>
        public double DropletProgress
        {
            get { return _drop.Value; }
        }

        /// <summary>스프링이 한 프레임 나아갈 때마다 불린다.</summary>
        public event EventHandler? OnStepped;

        public override void Render(DrawingContext context)
        {
            if (Bounds.Width >= 2 && Bounds.Height >= 2)
            {
                _painter.Draw(context, CreateLens());
            }
        }

        /// <summary>스스로 한 번 부풀고 빛난다. 작업이 끝났음을 알릴 때 쓴다.</summary>
        public void Pulse()
        {
            _pulseLeft = PulseSeconds;
            StartGlow(default);
            _loop.Wake();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _drop.SnapTo(Droplet == DropletMode.Apart ? 1 : 0);
            _host = TemplatedParent as InputElement ?? Parent as InputElement;
            if (_host == null)
            {
                return;
            }

            _host.PointerEntered += HandlePointerEntered;
            _host.PointerExited += HandlePointerExited;
            _host.AddHandler(PointerMovedEvent, HandlePointerMoved, RoutingStrategies.Bubble, true);
            _host.AddHandler(PointerPressedEvent, HandlePointerPressed, RoutingStrategies.Bubble, true);
            _host.AddHandler(PointerReleasedEvent, HandlePointerReleased, RoutingStrategies.Bubble, true);
            _host.AddHandler(PointerCaptureLostEvent, HandlePointerCaptureLost, RoutingStrategies.Direct | RoutingStrategies.Bubble, true);
            _host.AddHandler(KeyDownEvent, HandleKeyDown, RoutingStrategies.Bubble, true);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (_host != null)
            {
                _host.PointerEntered -= HandlePointerEntered;
                _host.PointerExited -= HandlePointerExited;
                _host.RemoveHandler(PointerMovedEvent, HandlePointerMoved);
                _host.RemoveHandler(PointerPressedEvent, HandlePointerPressed);
                _host.RemoveHandler(PointerReleasedEvent, HandlePointerReleased);
                _host.RemoveHandler(PointerCaptureLostEvent, HandlePointerCaptureLost);
                _host.RemoveHandler(KeyDownEvent, HandleKeyDown);
                _host = null;
            }

            _isHovered = false;
            _isPressed = false;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == DropletProperty || change.Property == IsLiveProperty)
            {
                _loop.Wake();
            }
        }

        private static double RubberBand(double distance, double reach)
        {
            double size = Math.Abs(distance);
            return Math.Sign(distance) * reach * (1 - 1 / (size * PullResistance / reach + 1));
        }

        private void HandlePointerEntered(object? sender, PointerEventArgs e)
        {
            _isHovered = e.Pointer.Type == PointerType.Mouse && IsSwelling;
            _pointer = e.GetPosition(this);
            _loop.Wake();
        }

        private void HandlePointerExited(object? sender, PointerEventArgs e)
        {
            _isHovered = false;
            _loop.Wake();
        }

        private void HandlePointerMoved(object? sender, PointerEventArgs e)
        {
            _pointer = e.GetPosition(this);
            if (IsSwelling)
            {
                _loop.Wake();
            }
        }

        private void HandlePointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_host is not { IsEffectivelyEnabled: true })
            {
                return;
            }

            _isPressed = true;
            _pressedAt = e.GetPosition(this);
            _pointer = _pressedAt;
            StartGlow(_pressedAt - new Rect(Bounds.Size).Center);
            _loop.Wake();
        }

        private void HandlePointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            Release();
        }

        private void HandlePointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            Release();
        }

        private void HandleKeyDown(object? sender, KeyEventArgs e)
        {
            if (IsSwelling && e.Key is Key.Enter or Key.Space)
            {
                Pulse();
            }
        }

        private void Release()
        {
            _isPressed = false;
            _loop.Wake();
        }

        private void StartGlow(Point center)
        {
            _glowCenter = center;
            _glowHold = GlowHoldSeconds;
            _glowSpread = 0;
        }

        private bool Step(double deltaSeconds)
        {
            bool isPulsing = _pulseLeft > 0;
            _pulseLeft = Math.Max(0, _pulseLeft - deltaSeconds);
            double hover = IsSwelling && (_isHovered || isPulsing) ? 1 : 0;
            double press = IsSwelling && (_isPressed || isPulsing) ? 1 : 0;
            bool isApart = Droplet == DropletMode.Apart && !_isPressed;

            bool isMoving = _press.Step(press, Springs.Press, deltaSeconds);
            isMoving |= _growX.Step(hover, Springs.HoverX, deltaSeconds);
            isMoving |= _growY.Step(hover, Springs.HoverY, deltaSeconds);
            isMoving |= _drop.Step(isApart ? 1 : 0, isApart ? Springs.DropletOut : Springs.DropletIn, deltaSeconds);
            isMoving |= StepPull(deltaSeconds);
            isMoving |= StepLight(deltaSeconds);
            _closing = Curve.Saturate(_closing + (isApart ? -1 : 1) * deltaSeconds * 12);

            ApplyContentTransform();
            OnStepped?.Invoke(this, EventArgs.Empty);
            return isMoving || isPulsing || IsLive;
        }

        private bool StepPull(double deltaSeconds)
        {
            double longest = Math.Max(Bounds.Width, Bounds.Height);
            double goalX = 0;
            double goalY = 0;
            if (_isPressed && IsSwelling)
            {
                Vector pull = _pointer - _pressedAt;
                double reach = 4 + 0.15 * longest;
                if (longest > SmallUntil)
                {
                    pull = new Vector(
                        _pointer.X - Math.Clamp(_pointer.X, 0, Bounds.Width),
                        _pointer.Y - Math.Clamp(_pointer.Y, 0, Bounds.Height));
                    reach = Math.Min(10, 3 + 0.04 * longest);
                }

                goalX = RubberBand(pull.X, reach);
                goalY = RubberBand(pull.Y, reach);
            }

            var follow = new SpringSpec(2 * Math.PI / (0.18 + 5e-4 * longest), 1);
            SpringSpec spec = _isPressed ? follow : PullRelease;
            bool isMoving = _pullX.Step(goalX, spec, deltaSeconds);
            isMoving |= _pullY.Step(goalY, spec, deltaSeconds);
            return isMoving;
        }

        private bool StepLight(double deltaSeconds)
        {
            _glowHold = Math.Max(0, _glowHold - deltaSeconds);
            bool isGlowing = IsSwelling && _glowHold > 0;
            double hover = _isHovered ? 1 : 0;
            double hold = _isPressed ? 1 : 0;
            _glow = Curve.Approach(_glow, isGlowing ? 1 : 0, isGlowing ? 60 : 5.5, deltaSeconds);
            _glowSpread = Curve.Approach(_glowSpread, 1, 5, deltaSeconds);
            _light = Curve.Approach(_light, hold, _isPressed ? 16 : 9, deltaSeconds);
            _cursorMix = Curve.Approach(_cursorMix, hover, 10, deltaSeconds);

            if (_glow < 0.004 && !isGlowing)
            {
                _glow = 0;
            }

            bool isLightSettled = Math.Abs(_light - hold) < 0.004;
            if (isLightSettled)
            {
                _light = hold;
            }

            bool isCursorSettled = Math.Abs(_cursorMix - hover) < 0.01;
            if (isCursorSettled)
            {
                _cursorMix = hover;
            }

            return _glow > 0 || isGlowing || !isLightSettled || !isCursorSettled;
        }

        private double CurrentScale()
        {
            double largest = Math.Min(PressScale, 1 + 2 * MaxGrow / Math.Max(Bounds.Width, 1));
            return Curve.Lerp(1, largest, Math.Clamp(_press.Value, -0.12, 1.15));
        }

        /// <summary>끌린 방향으로 늘어나고 그만큼 옆으로 가늘어진다.</summary>
        private (double X, double Y) CurrentStretch()
        {
            double limit = Math.Max(Bounds.Width, Bounds.Height) <= SmallUntil ? 0.2 : 0.12;
            double alongX = 0.5 * Math.Abs(_pullX.Value) / Math.Max(Bounds.Width, 1) + 7e-5 * Math.Abs(_pullX.Velocity);
            double alongY = 0.5 * Math.Abs(_pullY.Value) / Math.Max(Bounds.Height, 1) + 7e-5 * Math.Abs(_pullY.Velocity);
            alongX = Math.Min(limit, alongX);
            alongY = Math.Min(limit, alongY);
            return ((1 + alongX) / Math.Sqrt(1 + alongY), (1 + alongY) / Math.Sqrt(1 + alongX));
        }

        private void ApplyContentTransform()
        {
            if (ContentTarget == null)
            {
                return;
            }

            double scale = CurrentScale();
            (double stretchX, double stretchY) = CurrentStretch();
            Matrix matrix = Matrix.CreateScale(scale * stretchX, scale * stretchY) * Matrix.CreateTranslation(_pullX.Value, _pullY.Value);
            ContentTarget.RenderTransform = matrix.IsIdentity ? null : new MatrixTransform(matrix);
        }

        private GlassLens CreateLens()
        {
            double width = Bounds.Width;
            double height = Bounds.Height;
            double unit = Math.Min(height, DesignHeight * 1.5) / DesignHeight;
            double press = Curve.Saturate(_press.Value);
            double scale = CurrentScale();
            double grow = height * HoverGrow;
            (double stretchX, double stretchY) = CurrentStretch();
            Color surface = GlassScene.GetSurface(this);
            bool isDark = GlassScene.IsDark(surface);

            // 떨어져 나가는 물방울. 다리는 떨어질 때 생겼다가 끊어지면 사라진다.
            double apart = Droplet == DropletMode.None ? 0 : Math.Clamp(_drop.Value, 0, 1.06);
            double pull = height * (1 + DropletGap) * apart;
            double halfHeight = ((height / 2) * scale + grow * _growY.Value) * stretchY;
            double halfWidth = ((width / 2 - pull / 2) * scale + grow * _growX.Value) * stretchX;
            double tail = Curve.Lerp(_growX.Value - _growY.Value, _growX.Value * 0.5, Curve.SmoothStep(0, 0.15, apart));
            double dropletX = ((width / 2 - height / 2) * scale + grow * tail) * stretchX;
            double bridge = height * 0.34 * Curve.SmoothStep(0, 0.15, apart) * (1 - Curve.SmoothStep(0.8, 1, apart));
            double dip = Math.Sqrt(halfHeight * halfHeight + pull * pull / 4) - halfHeight;
            double bodyOffset = -pull / 2 * scale * stretchX;

            bool isPill = Radius >= Math.Min(width, height) / 2 - 0.5;
            double radius = isPill ? 999 : Radius * (halfHeight / (height / 2));
            double bevel = Curve.Lerp(DesignHeight * 0.42, 62, press);
            bool isClear = Material == GlassMaterial.Clear;
            double shadow = IsCard ? 0 : 0.12 * Curve.Lerp(0.55, 1, press);
            double shadowSoftness = 34 * Curve.Lerp(0.6, 1, press);
            double shadowOffset = 22 * Curve.Lerp(0.5, 1, press);

            var center = new Point(width / 2 + _pullX.Value, height / 2 + _pullY.Value);
            double reach = Math.Max(halfWidth - bodyOffset, dropletX + halfHeight);
            var body = new Rect(center.X - reach, center.Y - halfHeight, reach * 2, halfHeight * 2);
            Vector toCursor = _pointer - center;
            bool isBlurred = BlurRadius > 0;

            var lens = new GlassLens
            {
                Bounds = GlassLens.ExpandForShadow(body, unit, shadow, shadowSoftness, shadowOffset),
                Unit = unit,
                Center = center,
                HalfWidth = halfWidth,
                HalfHeight = halfHeight,
                Radius = radius,
                BodyOffset = bodyOffset,
                DropletX = dropletX,
                DropletRadius = apart > 0.001 ? halfHeight : 0,
                DropletSoftness = Curve.Lerp(bridge, Math.Min(bridge, 4 * dip), _closing),
                Bevel = isPill ? bevel : Math.Min(bevel, radius / unit * 1.2),
                Band = isPill || Droplet != DropletMode.None ? 0 : bevel * 0.35,
                Shadow = shadow,
                ShadowSoftness = shadowSoftness,
                ShadowOffset = shadowOffset,
                Surface = surface,
                Color = ResolveColor(isClear, isDark),
                EdgeClear = isClear ? 0 : 0.2,
                IsClear = isClear,
                Refraction = Curve.Lerp(44, 37, press),
                Frost = Tint,
                Mirror = isClear ? 1 : 0,
                SoftCenter = isBlurred ? 1 : 0,
                SoftEdge = isBlurred ? 1 : 0.35,
                BlurRadius = isBlurred ? BlurRadius : 1.2,
                CursorAngle = Math.Atan2(toCursor.Y, toCursor.X),
                CursorMix = _cursorMix,
                GlowCenter = _glowCenter,
                GlowAmount = GlowStrength * _glow,
                GlowRadius = height * (1.1 + 2 * _glowSpread),
                LightRadius = Math.Clamp(0.9 * Math.Max(width, height), 36, 180),
                LightAmount = _light * (isDark ? 0.16 : 0.3)
            };

            return IsCard ? ToCard(lens, isDark) : lens;
        }

        private Color ResolveColor(bool isClear, bool isDark)
        {
            if (!isClear || Fill.A > 0)
            {
                return Fill;
            }

            if (IsCard)
            {
                return isDark ? Color.FromRgb(40, 40, 40) : Colors.White;
            }

            return isDark ? Colors.Black : Colors.White;
        }

        private GlassLens ToCard(GlassLens lens, bool isDark)
        {
            // 작은 카드에서 너무 멀리 당기면 반대편이 비치므로 카드 크기로 제한한다.
            double bend = Math.Min(83, Math.Min(Bounds.Width, Bounds.Height) * 0.45);
            return lens with
            {
                Strength = 0,
                Dispersion = 0,
                Saturation = 1.5,
                RadialBend = bend,
                BendCurve = 12,
                BendDepth = 0.7,
                Mirror = 0,
                BorderColor = Colors.White,
                BorderAlpha = isDark ? 0.3 : 0.7,
                BorderWidth = 0.95
            };
        }
    }
}
