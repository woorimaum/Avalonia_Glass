using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Support.Helpers;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 북처럼 도는 바퀴로 날짜와 시각을 고른다. 튕기면 미끄러지다 한 칸에 정확히 내려앉고, 끝을 넘겨 끌면 늘어났다 돌아온다.
    /// 월, 일, 시, 분은 돌고 돌며 해는 끝이 있다. 값은 바퀴가 멈춘 다음에 바뀐다.
    /// </summary>
    public sealed class GlassDateReel : Control, ICustomHitTest
    {
        public static readonly StyledProperty<DateTime> ValueProperty =
            AvaloniaProperty.Register<GlassDateReel, DateTime>(nameof(Value), DateTime.Today.AddHours(9), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<int> MinuteStepProperty =
            AvaloniaProperty.Register<GlassDateReel, int>(nameof(MinuteStep), 5);

        public static readonly StyledProperty<double> FontSizeProperty =
            AvaloniaProperty.Register<GlassDateReel, double>(nameof(FontSize), 18);

        private const double RowHeight = 36;
        private const double RowDegrees = 20;
        private const double WheelGap = 4;
        private const double GroupGap = 18;
        private const double Friction = 5.5;
        private const double DragThreshold = 3;
        private const double PullResistance = 0.5;

        private static readonly double Radius = RowHeight / (RowDegrees * Math.PI / 180);
        private static readonly SpringSpec LandSpring = new(11, 1);
        private static readonly SpringSpec IntroSpring = new(9, 1);
        private static readonly IBrush FadeMask = CreateFadeMask();

        private readonly FrameLoop _loop;
        private readonly Wheel[] _wheels;
        private Wheel? _held;
        private int _focused;
        private double _pressedY;
        private double _pressedOffset;
        private double _lastY;
        private TimeSpan _lastTime;
        private double _flick;
        private bool _isDragging;
        private bool _isApplying;
        private bool _hasIntro;

        static GlassDateReel()
        {
            FocusableProperty.OverrideDefaultValue<GlassDateReel>(true);
            AffectsRender<GlassDateReel>(FontSizeProperty);
        }

        public GlassDateReel()
        {
            _loop = new FrameLoop(this, Step);
            Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
            int year = DateTime.Today.Year;
            _wheels =
            [
                new Wheel(74, false, () => 121, index => $"{year - 100 + index}년"),
                new Wheel(56, true, () => 12, index => $"{index + 1}월"),
                new Wheel(56, true, DaysInMonth, index => $"{index + 1}일"),
                new Wheel(48, true, () => 24, index => $"{index:00}") { StartsGroup = true },
                new Wheel(48, true, () => 60 / MinuteStep, index => $"{index * MinuteStep:00}")
            ];
            SetWheels(Value, false);
        }

        public DateTime Value
        {
            get { return GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>분 바퀴의 칸 사이 (분). 60 을 나누어떨어지게 하는 값.</summary>
        public int MinuteStep
        {
            get { return GetValue(MinuteStepProperty); }
            set { SetValue(MinuteStepProperty, value); }
        }

        public double FontSize
        {
            get { return GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        private int FirstYear
        {
            get { return DateTime.Today.Year - 100; }
        }

        public bool HitTest(Point point)
        {
            return new Rect(Bounds.Size).Contains(point);
        }

        public override void Render(DrawingContext context)
        {
            Layout();
            double center = Bounds.Height / 2;
            var band = new Rect(0, center - RowHeight / 2, Bounds.Width, RowHeight);
            context.DrawRectangle(ThemeResource.GetBrush(this, "TrackColor"), null, new RoundedRect(band, 12));
            if (IsFocused && _focused >= 0)
            {
                Wheel wheel = _wheels[_focused];
                var focus = new Rect(wheel.X - 2, band.Top + 3, wheel.Width + 4, band.Height - 6);
                context.DrawRectangle(ThemeResource.GetBrush(this, "LineColor"), null, new RoundedRect(focus, 9));
            }

            IBrush muted = ThemeResource.GetBrush(this, "MutedColor");
            IBrush strong = ThemeResource.GetBrush(this, "ForegroundColor");
            using (context.PushOpacityMask(FadeMask, new Rect(Bounds.Size)))
            {
                foreach (Wheel wheel in _wheels)
                {
                    DrawWheel(context, wheel, muted, 1);
                }
            }

            // 띠 안의 글은 진하게 다시 쓴다.
            using (context.PushClip(new RoundedRect(band, 12)))
            {
                foreach (Wheel wheel in _wheels)
                {
                    DrawWheel(context, wheel, strong, 1.04);
                }

                Wheel hour = _wheels[3];
                FormattedText colon = ThemeResource.CreateText(this, ":", FontSize, FontWeight.SemiBold, strong);
                context.DrawText(colon, new Point(hour.X + hour.Width + WheelGap / 2 - colon.Width / 2, center - colon.Height / 2 - 1));
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = _wheels.Sum(wheel => wheel.Width) + WheelGap * (_wheels.Length - 1) + GroupGap;
            return new Size(width, Radius * 2 + 12);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (_hasIntro)
            {
                return;
            }

            // 처음 보일 때 바퀴들이 차례로 돌아 들어온다.
            _hasIntro = true;
            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel wheel = _wheels[i];
                wheel.Offset.SnapTo(wheel.Target - (wheel.IsCyclic ? 4 + i : Math.Min(4 + i, wheel.Target)));
                wheel.Delay = 0.08 * i;
                wheel.IsIntro = true;
            }

            _loop.Wake();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ValueProperty && !_isApplying)
            {
                SetWheels(Value, true);
            }
            else if (change.Property == MinuteStepProperty)
            {
                SetWheels(Value, false);
                InvalidateVisual();
            }
            else if (change.Property == IsFocusedProperty)
            {
                InvalidateVisual();
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            Point at = e.GetPosition(this);
            int index = WheelAt(at.X);
            if (index < 0)
            {
                return;
            }

            _focused = index;
            _held = _wheels[index];
            _held.IsHeld = true;
            _held.IsIntro = false;
            _pressedY = at.Y;
            _lastY = at.Y;
            _lastTime = TimeSpan.FromTicks(DateTime.UtcNow.Ticks);
            _pressedOffset = _held.Offset.Value;
            _flick = 0;
            _isDragging = false;
            e.Pointer.Capture(this);
            Focus();
            e.Handled = true;
            _loop.Wake();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_held == null)
            {
                return;
            }

            double y = e.GetPosition(this).Y;
            _isDragging |= Math.Abs(y - _pressedY) > DragThreshold;
            TimeSpan now = TimeSpan.FromTicks(DateTime.UtcNow.Ticks);
            double seconds = Math.Max((now - _lastTime).TotalSeconds, 1e-3);
            double speed = -(y - _lastY) / RowHeight / seconds;
            _flick = Curve.Lerp(_flick, speed, 0.6);
            _lastY = y;
            _lastTime = now;

            double offset = _pressedOffset - (y - _pressedY) / RowHeight;
            _held.Offset.SnapTo(_held.IsCyclic ? offset : RubberBand(offset, _held.Count - 1));
            _held.Offset.Velocity = _flick;
            InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (_held == null)
            {
                return;
            }

            Wheel wheel = _held;
            if (_isDragging)
            {
                // 마찰로 느려져 멈출 자리를 미리 구하고, 그 자리가 한 칸에 맞도록 조금 고친다.
                bool isStale = (TimeSpan.FromTicks(DateTime.UtcNow.Ticks) - _lastTime).TotalSeconds > 0.08;
                double flick = isStale ? 0 : _flick;
                double rest = wheel.Offset.Value + flick / Friction;
                wheel.Target = Math.Round(rest);
                wheel.Offset.Velocity = flick;
            }
            else
            {
                // 눌렀다 뗀 줄로 돌린다.
                double rows = Math.Round((e.GetPosition(this).Y - Bounds.Height / 2) / RowHeight);
                wheel.Target = Math.Round(wheel.Offset.Value) + rows;
            }

            wheel.Target = Clamp(wheel, wheel.Target);
            wheel.IsHeld = false;
            _held = null;
            _loop.Wake();
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            if (_held != null)
            {
                _held.Target = Clamp(_held, Math.Round(_held.Offset.Value));
                _held.IsHeld = false;
                _held = null;
                _loop.Wake();
            }
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            int index = WheelAt(e.GetPosition(this).X);
            if (index < 0)
            {
                return;
            }

            Wheel wheel = _wheels[index];
            wheel.IsIntro = false;
            wheel.Target = Clamp(wheel, wheel.Target - Math.Sign(e.Delta.Y));
            e.Handled = true;
            _loop.Wake();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Wheel wheel = _wheels[_focused];
            double? goal = e.Key switch
            {
                Key.Up => wheel.Target - 1,
                Key.Down => wheel.Target + 1,
                Key.PageUp => wheel.Target - 5,
                Key.PageDown => wheel.Target + 5,
                Key.Home => wheel.IsCyclic ? wheel.Target - Mod(wheel.Target, wheel.Count) : 0,
                Key.End => wheel.IsCyclic ? wheel.Target - Mod(wheel.Target, wheel.Count) + wheel.Count - 1 : wheel.Count - 1,
                _ => null
            };

            if (goal != null)
            {
                wheel.IsIntro = false;
                wheel.Target = Clamp(wheel, goal.Value);
                _loop.Wake();
                e.Handled = true;
            }
            else if (e.Key is Key.Left or Key.Right)
            {
                _focused = Math.Clamp(_focused + (e.Key == Key.Right ? 1 : -1), 0, _wheels.Length - 1);
                InvalidateVisual();
                e.Handled = true;
            }
        }

        private static IBrush CreateFadeMask()
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
            };
            brush.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
            brush.GradientStops.Add(new GradientStop(Colors.Black, 0.3));
            brush.GradientStops.Add(new GradientStop(Colors.Black, 0.7));
            brush.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
            return brush.ToImmutable();
        }

        private static int Mod(double value, int count)
        {
            int index = (int)Math.Round(value) % count;
            return index < 0 ? index + count : index;
        }

        private static double RubberBand(double offset, double last)
        {
            double past = offset < 0 ? offset : offset > last ? offset - last : 0;
            if (past == 0)
            {
                return offset;
            }

            double pulled = Math.Sign(past) * (1 - 1 / (Math.Abs(past) * PullResistance + 1)) / PullResistance;
            return (offset < 0 ? 0 : last) + pulled;
        }

        private static double Clamp(Wheel wheel, double target)
        {
            return wheel.IsCyclic ? target : Math.Clamp(target, 0, wheel.Count - 1);
        }

        private int DaysInMonth()
        {
            int year = FirstYear + Mod(_wheels[0].Target, _wheels[0].Count);
            int month = Mod(_wheels[1].Target, 12) + 1;
            return DateTime.DaysInMonth(year, month);
        }

        private void Layout()
        {
            double x = (Bounds.Width - DesiredSize.Width + Margin.Left + Margin.Right) / 2;
            x = Math.Max(0, x);
            foreach (Wheel wheel in _wheels)
            {
                if (wheel.StartsGroup)
                {
                    x += GroupGap;
                }

                wheel.X = x;
                x += wheel.Width + WheelGap;
            }
        }

        private int WheelAt(double x)
        {
            Layout();
            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel wheel = _wheels[i];
                if (x >= wheel.X - WheelGap && x < wheel.X + wheel.Width + WheelGap)
                {
                    return i;
                }
            }

            return -1;
        }

        private void DrawWheel(DrawingContext context, Wheel wheel, IBrush brush, double emphasis)
        {
            double center = Bounds.Height / 2;
            double offset = wheel.Offset.Value;
            int count = wheel.Count;
            for (int row = (int)Math.Floor(offset) - 4; row <= (int)Math.Ceiling(offset) + 4; row++)
            {
                if (!wheel.IsCyclic && (row < 0 || row >= count))
                {
                    continue;
                }

                // 한 줄이 북을 20° 돌린다. 멀어질수록 납작해진다.
                double angle = (row - offset) * RowDegrees * Math.PI / 180;
                if (Math.Abs(angle) >= Math.PI * 0.47)
                {
                    continue;
                }

                double y = center + Radius * Math.Sin(angle);
                double squash = Math.Cos(angle);
                FormattedText label = ThemeResource.CreateText(this, wheel.Label(Mod(row, count)), FontSize, FontWeight.Medium, brush);
                Matrix place = Matrix.CreateTranslation(-label.Width / 2, -label.Height / 2)
                    * Matrix.CreateScale(emphasis, squash * emphasis)
                    * Matrix.CreateTranslation(wheel.X + wheel.Width / 2, y);
                using (context.PushTransform(place))
                {
                    context.DrawText(label, default);
                }
            }
        }

        private void SetWheels(DateTime value, bool isAnimated)
        {
            int minute = Math.Clamp((int)Math.Round(value.Minute / (double)MinuteStep), 0, 60 / MinuteStep - 1);
            double[] goals =
            [
                Math.Clamp(value.Year - FirstYear, 0, _wheels[0].Count - 1),
                value.Month - 1,
                value.Day - 1,
                value.Hour,
                minute
            ];

            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel wheel = _wheels[i];

                // 도는 바퀴는 가까운 쪽으로 돈다.
                double goal = goals[i];
                if (wheel.IsCyclic)
                {
                    double current = Mod(wheel.Target, wheel.Count);
                    double shift = goal - current;
                    shift -= Math.Round(shift / wheel.Count) * wheel.Count;
                    goal = wheel.Target + shift;
                }

                wheel.Target = goal;
                if (!isAnimated)
                {
                    wheel.Offset.SnapTo(goal);
                }
            }

            _loop.Wake();
            InvalidateVisual();
        }

        private bool Step(double deltaSeconds)
        {
            bool isMoving = false;
            bool hasLanded = false;
            foreach (Wheel wheel in _wheels)
            {
                if (wheel.IsHeld)
                {
                    isMoving = true;
                    continue;
                }

                if (wheel.Delay > 0)
                {
                    wheel.Delay -= deltaSeconds;
                    isMoving = true;
                    continue;
                }

                bool wasMoving = wheel.IsMoving;
                wheel.IsMoving = wheel.Offset.Step(wheel.Target, wheel.IsIntro ? IntroSpring : LandSpring, deltaSeconds);
                hasLanded |= wasMoving && !wheel.IsMoving;
                isMoving |= wheel.IsMoving;
            }

            if (hasLanded)
            {
                Commit();
            }

            return isMoving;
        }

        /// <summary>멈춘 바퀴들이 가리키는 값을 내보낸다. 날짜가 그 달에 없으면 마지막 날로 바퀴를 돌린다.</summary>
        private void Commit()
        {
            Wheel dayWheel = _wheels[2];
            int days = DaysInMonth();
            int day = Mod(dayWheel.Target, dayWheel.Count);
            if (day >= days)
            {
                dayWheel.Target -= day - (days - 1);
                _loop.Wake();
                return;
            }

            if (_wheels.Any(wheel => wheel.IsMoving || wheel.IsHeld))
            {
                return;
            }

            // 멈춘 바퀴는 한 바퀴 안으로 되돌려 둔다. 일 바퀴의 칸 수가 달마다 바뀌어도 같은 날을 가리키게 한다.
            foreach (Wheel wheel in _wheels.Where(wheel => wheel.IsCyclic))
            {
                double turns = Math.Floor(wheel.Target / wheel.Count) * wheel.Count;
                wheel.Target -= turns;
                wheel.Offset.SnapTo(wheel.Offset.Value - turns);
            }

            var value = new DateTime(
                FirstYear + Mod(_wheels[0].Target, _wheels[0].Count),
                Mod(_wheels[1].Target, 12) + 1,
                day + 1,
                Mod(_wheels[3].Target, 24),
                Mod(_wheels[4].Target, _wheels[4].Count) * MinuteStep,
                0);
            _isApplying = true;
            SetCurrentValue(ValueProperty, value);
            _isApplying = false;
        }

        private sealed class Wheel
        {
            private readonly Func<int> _count;

            public Wheel(double width, bool isCyclic, Func<int> count, Func<int, string> label)
            {
                Width = width;
                IsCyclic = isCyclic;
                _count = count;
                Label = label;
            }

            public double Width { get; }

            public bool IsCyclic { get; }

            public Func<int, string> Label { get; }

            public int Count
            {
                get { return Math.Max(1, _count()); }
            }

            public Spring Offset { get; } = new();

            public double Target { get; set; }

            public double X { get; set; }

            public double Delay { get; set; }

            public bool StartsGroup { get; init; }

            public bool IsHeld { get; set; }

            public bool IsMoving { get; set; }

            public bool IsIntro { get; set; }
        }
    }
}
