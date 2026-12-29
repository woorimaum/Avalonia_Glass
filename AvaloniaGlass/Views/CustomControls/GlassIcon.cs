using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Models;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>획으로 그리는 아이콘. Play 를 부르면 아이콘마다 정해진 움직임을 한 번 재생한다.</summary>
    public sealed class GlassIcon : Control
    {
        public static readonly StyledProperty<string?> KindProperty =
            AvaloniaProperty.Register<GlassIcon, string?>(nameof(Kind));

        public static readonly StyledProperty<double> SizeProperty =
            AvaloniaProperty.Register<GlassIcon, double>(nameof(Size), 18);

        public static readonly StyledProperty<double> StrokeWidthProperty =
            AvaloniaProperty.Register<GlassIcon, double>(nameof(StrokeWidth), 1.8);

        public static readonly StyledProperty<bool> IsSolidProperty =
            AvaloniaProperty.Register<GlassIcon, bool>(nameof(IsSolid));

        public static readonly StyledProperty<bool> IsBusyProperty =
            AvaloniaProperty.Register<GlassIcon, bool>(nameof(IsBusy));

        public static readonly StyledProperty<IBrush?> ForegroundProperty =
            TextElement.ForegroundProperty.AddOwner<GlassIcon>();

        private const double GridSize = 24;
        private const double MotionSeconds = 0.75;
        private const double SpinnerSeconds = 0.8;

        // 가장 긴 획보다 길게 잡은 점선 한 마디. 시작점을 밀어 획이 그려지는 것처럼 보이게 한다.
        private const double DrawLength = 80;

        private static readonly Geometry SpinnerGeometry = Geometry.Parse("M21 12a9 9 0 1 1-6.22-8.56");

        private readonly FrameLoop _loop;
        private double _motionTime = MotionSeconds;
        private double _spinnerTurn;

        static GlassIcon()
        {
            AffectsRender<GlassIcon>(KindProperty, SizeProperty, StrokeWidthProperty, IsSolidProperty, IsBusyProperty, ForegroundProperty);
            AffectsMeasure<GlassIcon>(SizeProperty);
        }

        public GlassIcon()
        {
            _loop = new FrameLoop(this, Step);
        }

        public string? Kind
        {
            get { return GetValue(KindProperty); }
            set { SetValue(KindProperty, value); }
        }

        public double Size
        {
            get { return GetValue(SizeProperty); }
            set { SetValue(SizeProperty, value); }
        }

        public double StrokeWidth
        {
            get { return GetValue(StrokeWidthProperty); }
            set { SetValue(StrokeWidthProperty, value); }
        }

        /// <summary>면까지 채워 그린다.</summary>
        public bool IsSolid
        {
            get { return GetValue(IsSolidProperty); }
            set { SetValue(IsSolidProperty, value); }
        }

        /// <summary>아이콘 대신 회전하는 진행 표시를 그린다.</summary>
        public bool IsBusy
        {
            get { return GetValue(IsBusyProperty); }
            set { SetValue(IsBusyProperty, value); }
        }

        public IBrush? Foreground
        {
            get { return GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        /// <summary>움직임을 처음부터 한 번 재생한다.</summary>
        public void Play()
        {
            _motionTime = 0;
            _loop.Wake();
        }

        public override void Render(DrawingContext context)
        {
            IconInfo? icon = IconLibrary.Find(Kind);
            IBrush? brush = Foreground;
            if (brush == null || (icon == null && !IsBusy))
            {
                return;
            }

            double scale = Size / GridSize;
            var origin = new Vector((Bounds.Width - Size) / 2, (Bounds.Height - Size) / 2);
            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(origin)))
            {
                if (IsBusy)
                {
                    using (context.PushTransform(RotateAbout(12, 12, _spinnerTurn * 2 * Math.PI)))
                    {
                        context.DrawGeometry(null, CreatePen(brush, null), SpinnerGeometry);
                    }

                    return;
                }

                DrawIcon(context, icon!, brush);
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsBusyProperty && IsBusy)
            {
                _loop.Wake();
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(Size, Size);
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new NoneAutomationPeer(this);
        }

        private static Matrix RotateAbout(double x, double y, double angle)
        {
            return Matrix.CreateTranslation(-x, -y) * Matrix.CreateRotation(angle) * Matrix.CreateTranslation(x, y);
        }

        private static Matrix ScaleAbout(double x, double y, double scale)
        {
            return Matrix.CreateTranslation(-x, -y) * Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y);
        }

        /// <summary>앞부분은 빠져나가고 뒷부분은 반대편에서 들어온다.</summary>
        private static double SlideOffset(double time, out double opacity)
        {
            const double Distance = 12;
            const double LeaveUntil = 0.4;
            if (time < LeaveUntil)
            {
                double leaving = time / LeaveUntil;
                opacity = 1 - leaving;
                return Distance * leaving * leaving;
            }

            double entering = (time - LeaveUntil) / (1 - LeaveUntil);
            double eased = 1 - Math.Pow(1 - entering, 3);
            opacity = eased;
            return -Distance * (1 - eased);
        }

        private bool Step(double deltaSeconds)
        {
            if (IsBusy)
            {
                _spinnerTurn = (_spinnerTurn + deltaSeconds / SpinnerSeconds) % 1;
            }

            _motionTime = Math.Min(MotionSeconds, _motionTime + deltaSeconds);
            return IsBusy || _motionTime < MotionSeconds;
        }

        private Pen CreatePen(IBrush brush, DashStyle? dash)
        {
            return new Pen(brush, StrokeWidth, dash, PenLineCap.Round, PenLineJoin.Round);
        }

        private void DrawIcon(DrawingContext context, IconInfo icon, IBrush brush)
        {
            double time = _motionTime / MotionSeconds;
            Matrix matrix = Matrix.Identity;
            double opacity = 1;
            DashStyle? dash = null;

            if (time < 1)
            {
                switch (icon.Motion)
                {
                    case IconMotion.Spin:
                        matrix = RotateAbout(12, 12, Curve.Bezier(0.2, 0.8, 0.2, 1, time) * 2 * Math.PI);
                        break;
                    case IconMotion.Swing:
                        matrix = RotateAbout(12, 3, Math.Sin(time * 5 * Math.PI) * 0.34 * (1 - time));
                        break;
                    case IconMotion.Pop:
                        matrix = ScaleAbout(12, 12, 1 + 0.32 * Math.Sin(time * 3 * Math.PI) * (1 - time));
                        break;
                    case IconMotion.SlideRight:
                        matrix = Matrix.CreateTranslation(SlideOffset(time, out opacity), 0);
                        break;
                    case IconMotion.SlideLeft:
                        matrix = Matrix.CreateTranslation(-SlideOffset(time, out opacity), 0);
                        break;
                    case IconMotion.SlideDown:
                        matrix = Matrix.CreateTranslation(0, SlideOffset(time, out opacity));
                        break;
                    default:
                        // 점선 길이의 단위는 획 굵기다.
                        double length = DrawLength / StrokeWidth;
                        double drawn = Math.Max(Curve.Bezier(0.45, 0, 0.35, 1, time), 0.01);
                        dash = new DashStyle([length, length], length * (1 - drawn));
                        break;
                }
            }

            using (context.PushTransform(matrix))
            using (context.PushOpacity(opacity))
            {
                IBrush? fill = icon.IsFilled || IsSolid ? brush : null;
                context.DrawGeometry(fill, icon.IsFilled ? null : CreatePen(brush, dash), icon.Geometry);
            }
        }
    }
}
