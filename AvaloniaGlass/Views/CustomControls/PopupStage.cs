using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Rendering;
using Avalonia.Threading;
using Avalonia.VisualTree;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 컨트롤에서 열리는 유리 면을 띄우는 무대. 창의 오버레이 층 전체를 덮고, 열려 있는 동안 컨트롤을 숨긴 채
    /// 그 자리부터 면까지를 한 몸의 유리로 그린다. 바깥을 누르거나 Esc 를 누르면 왔던 길로 되돌아가 닫힌다.
    /// </summary>
    public sealed class PopupStage : Panel, ICustomHitTest
    {
        private const double ScreenMargin = 12;

        private static readonly SpringSpec NeckSpring = new(11, 0.8);
        private static readonly SpringSpec MorphSpring = new(13, 0.74);
        private static readonly SpringSpec LeadSpring = new(17, 0.62);
        private static readonly SpringSpec SizeSpring = new(12, 0.82);
        private static readonly SpringSpec JoltSpring = new(22, 0.3);

        private readonly Control _anchor;
        private readonly Control? _face;
        private readonly Border _surface;
        private readonly DrawLayer _canvas;
        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _open = new();
        private readonly Spring _lead = new();
        private readonly Spring _jolt = new();
        private Rect _anchorRect;
        private Rect _target;
        private Rect _body;
        private PopupSide _placedSide;
        private double _anchorOpacity = 1;
        private bool _isOpen;
        private bool _hasSnapped;
        private bool _isFinished;

        /// <param name="anchor">면이 나오는 컨트롤. 열려 있는 동안 숨는다.</param>
        /// <param name="content">면에 얹을 내용.</param>
        /// <param name="face">숨은 컨트롤 대신 그 자리에 그릴 얼굴. 목으로 열 때만 남아 있다.</param>
        public PopupStage(Control anchor, Control content, Control? face)
        {
            _anchor = anchor;
            _face = face;
            _surface = new Border { Background = Brushes.Transparent, Child = content };
            _canvas = new DrawLayer(Draw);
            _painter = new GlassPainter(_canvas);
            _loop = new FrameLoop(_canvas, Step);
            Children.Add(_canvas);
            if (_face != null)
            {
                _face.IsHitTestVisible = false;
                Children.Add(_face);
            }

            Children.Add(_surface);
            Focusable = true;
            AddHandler(GlassMenuItem.InvokedEvent, (_, _) => Close());
        }

        public PopupMotion Motion { get; init; }

        public PopupSide Side { get; init; }

        public PopupAlign Align { get; init; } = PopupAlign.Center;

        /// <summary>컨트롤과 면 사이의 틈 (DIP). 목으로 열 때는 이 틈에서 목이 늘어난다.</summary>
        public double Gap { get; init; } = 12;

        public double SurfaceRadius { get; init; } = 22;

        /// <summary>면을 컨트롤과 같은 폭으로 둔다.</summary>
        public bool MatchWidth { get; init; }

        /// <summary>색유리로 칠할 색. 비워 두면 서리 낀 투명 유리다.</summary>
        public Color Fill { get; init; } = Colors.Transparent;

        public double Tint { get; init; } = SurfaceLens.DefaultTint;

        public bool IsOpen
        {
            get { return _isOpen; }
        }

        public Control Content
        {
            get { return _surface.Child ?? _surface; }
        }

        /// <summary>닫히는 중이어도 아직 무대 위에 있어 다시 열 수 있다.</summary>
        public bool IsAlive
        {
            get { return !_isFinished && Parent != null; }
        }

        /// <summary>닫히는 움직임까지 끝나 무대에서 내려왔다.</summary>
        public event EventHandler? Closed;

        public bool HitTest(Point point)
        {
            return true;
        }

        public void Open()
        {
            if (Parent == null)
            {
                OverlayLayer? layer = OverlayLayer.GetOverlayLayer(_anchor);
                if (layer == null)
                {
                    return;
                }

                if (_isFinished)
                {
                    return;
                }

                DataContext = _anchor.DataContext;
                GlassScene.SetSurface(this, GlassScene.GetSurface(_anchor));
                TextElement.SetForeground(this, _anchor.GetValue(TextElement.ForegroundProperty));
                layer.Children.Add(this);
                _anchorOpacity = _anchor.Opacity;
                _anchor.Opacity = 0;
            }

            _isOpen = true;
            _loop.Wake();
            Dispatcher.UIThread.Post(FocusInitial, DispatcherPriority.Loaded);
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _loop.Wake();
            _anchor.Focus();
        }

        private void Draw(DrawingContext context)
        {
            if (_body.Width < 1 || _body.Height < 1)
            {
                return;
            }

            Color surface = GlassScene.GetSurface(this);
            double radius = CurrentRadius();
            GlassLens lens = SurfaceLens.Create(_body, radius, surface, Fill, Tint);
            if (Motion == PopupMotion.Neck)
            {
                lens = SurfaceLens.Join(lens, JoltedAnchor(), AnchorRadius(), NeckSoftness());
            }

            _painter.Draw(context, lens);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            _face?.Measure(_anchor.Bounds.Size);
            double width = MatchWidth ? _anchor.Bounds.Width : double.PositiveInfinity;
            _surface.Measure(new Size(width, double.PositiveInfinity));
            return new Size(
                double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _anchorRect = FindAnchor() ?? _anchorRect;
            _target = PlaceSurface(finalSize);
            _canvas.Arrange(new Rect(finalSize));
            _face?.Arrange(_anchorRect);
            _surface.Arrange(_target);
            if (_body.Width < 1)
            {
                _body = _anchorRect;
            }

            return finalSize;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (e.Source == this)
            {
                Close();
                e.Handled = true;
            }
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            if (e.Source == this)
            {
                Close();
            }

            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled)
            {
                return;
            }

            switch (e.Key)
            {
                case Key.Escape:
                    Close();
                    e.Handled = true;
                    break;
                case Key.Down:
                    MoveFocus(1);
                    e.Handled = true;
                    break;
                case Key.Up:
                    MoveFocus(-1);
                    e.Handled = true;
                    break;
                case Key.Home:
                    MoveFocus(int.MinValue);
                    e.Handled = true;
                    break;
                case Key.End:
                    MoveFocus(int.MaxValue);
                    e.Handled = true;
                    break;
            }
        }

        private static Rect Lerp(Rect from, Rect to, double amount)
        {
            return new Rect(
                new Point(Curve.Lerp(from.Left, to.Left, amount), Curve.Lerp(from.Top, to.Top, amount)),
                new Point(Curve.Lerp(from.Right, to.Right, amount), Curve.Lerp(from.Bottom, to.Bottom, amount)));
        }

        private List<GlassMenuItem> FocusableItems()
        {
            return Content.GetVisualDescendants().OfType<GlassMenuItem>().Where(item => item.IsEffectivelyEnabled && item.IsVisible).ToList();
        }

        private void FocusInitial()
        {
            if (!_isOpen)
            {
                return;
            }

            List<GlassMenuItem> items = FocusableItems();
            Control? first = items.FirstOrDefault(item => item.IsChecked) ?? items.FirstOrDefault();
            if (first != null)
            {
                first.Focus();
            }
            else
            {
                Focus();
            }
        }

        private void MoveFocus(int step)
        {
            List<GlassMenuItem> items = FocusableItems();
            if (items.Count == 0)
            {
                return;
            }

            int current = items.FindIndex(item => item.IsFocused);
            int next = step switch
            {
                int.MinValue => 0,
                int.MaxValue => items.Count - 1,
                _ => current < 0 ? (step > 0 ? 0 : items.Count - 1) : (current + step + items.Count) % items.Count
            };
            items[next].Focus(NavigationMethod.Directional);
        }

        private Rect? FindAnchor()
        {
            Point? origin = _anchor.TranslatePoint(default, this);
            return origin == null ? null : new Rect(origin.Value, _anchor.Bounds.Size);
        }

        private double AnchorRadius()
        {
            double radius = 999;
            if (_anchor.GetVisualDescendants().OfType<GlassLayer>().FirstOrDefault() is { } layer)
            {
                radius = layer.Radius;
            }

            return Math.Min(radius, Math.Min(_anchorRect.Width, _anchorRect.Height) / 2);
        }

        private Rect PlaceSurface(Size area)
        {
            Size size = _surface.DesiredSize;
            if (MatchWidth)
            {
                size = size.WithWidth(_anchorRect.Width);
            }

            Rect anchor = _anchorRect;
            Point at;
            if (Motion == PopupMotion.Morph)
            {
                at = new Point(anchor.Center.X - size.Width / 2, anchor.Center.Y - size.Height / 2);
                _placedSide = PopupSide.Bottom;
            }
            else
            {
                _placedSide = FlipIfNeeded(Side, anchor, size, area);
                bool isVertical = _placedSide is PopupSide.Bottom or PopupSide.Top;
                double along = isVertical
                    ? AlignAlong(anchor.Left, anchor.Width, size.Width)
                    : AlignAlong(anchor.Top, anchor.Height, size.Height);
                at = _placedSide switch
                {
                    PopupSide.Top => new Point(along, anchor.Top - Gap - size.Height),
                    PopupSide.Left => new Point(anchor.Left - Gap - size.Width, along),
                    PopupSide.Right => new Point(anchor.Right + Gap, along),
                    _ => new Point(along, anchor.Bottom + Gap)
                };
            }

            double x = Math.Clamp(at.X, ScreenMargin, Math.Max(ScreenMargin, area.Width - ScreenMargin - size.Width));
            double y = Math.Clamp(at.Y, ScreenMargin, Math.Max(ScreenMargin, area.Height - ScreenMargin - size.Height));
            return new Rect(new Point(x, y), size);
        }

        private double AlignAlong(double start, double length, double size)
        {
            return Align switch
            {
                PopupAlign.Start => start,
                PopupAlign.End => start + length - size,
                _ => start + (length - size) / 2
            };
        }

        private PopupSide FlipIfNeeded(PopupSide side, Rect anchor, Size size, Size area)
        {
            return side switch
            {
                PopupSide.Bottom when anchor.Bottom + Gap + size.Height > area.Height - ScreenMargin && anchor.Top - Gap - size.Height >= ScreenMargin => PopupSide.Top,
                PopupSide.Top when anchor.Top - Gap - size.Height < ScreenMargin && anchor.Bottom + Gap + size.Height <= area.Height - ScreenMargin => PopupSide.Bottom,
                PopupSide.Right when anchor.Right + Gap + size.Width > area.Width - ScreenMargin && anchor.Left - Gap - size.Width >= ScreenMargin => PopupSide.Left,
                PopupSide.Left when anchor.Left - Gap - size.Width < ScreenMargin && anchor.Right + Gap + size.Width <= area.Width - ScreenMargin => PopupSide.Right,
                _ => side
            };
        }

        /// <summary>면이 컨트롤에서 멀어지는 방향의 단위 벡터.</summary>
        private Vector AwayFromAnchor()
        {
            return _placedSide switch
            {
                PopupSide.Top => new Vector(0, -1),
                PopupSide.Left => new Vector(-1, 0),
                PopupSide.Right => new Vector(1, 0),
                _ => new Vector(0, 1)
            };
        }

        private double GapBetween()
        {
            return _placedSide switch
            {
                PopupSide.Top => _anchorRect.Top - _body.Bottom,
                PopupSide.Left => _anchorRect.Left - _body.Right,
                PopupSide.Right => _body.Left - _anchorRect.Right,
                _ => _body.Top - _anchorRect.Bottom
            };
        }

        private double NeckSoftness()
        {
            return Gap * 2.2 * (1 - Curve.SmoothStep(0.62, 0.92, _open.Value));
        }

        private Rect JoltedAnchor()
        {
            return _anchorRect.Translate(AwayFromAnchor() * (-0.35 * _jolt.Value));
        }

        private double CurrentRadius()
        {
            double pill = Math.Min(_body.Width, _body.Height) / 2;
            return Motion switch
            {
                PopupMotion.Grow => Curve.Lerp(pill, SurfaceRadius, Curve.SmoothStep(0.85, 1, Math.Min(_open.Value, _lead.Value))),
                _ => Curve.Lerp(AnchorRadius(), SurfaceRadius, Curve.Saturate(_open.Value))
            };
        }

        private Rect GrowBody(double size, double lead)
        {
            Rect from = _anchorRect;
            Rect to = _target;
            double left = Curve.Lerp(from.Left, to.Left, _placedSide == PopupSide.Left ? lead : size);
            double top = Curve.Lerp(from.Top, to.Top, _placedSide == PopupSide.Top ? lead : size);
            double right = Curve.Lerp(from.Right, to.Right, _placedSide == PopupSide.Right ? lead : size);
            double bottom = Curve.Lerp(from.Bottom, to.Bottom, _placedSide == PopupSide.Bottom ? lead : size);
            return new Rect(new Point(Math.Min(left, right), Math.Min(top, bottom)), new Point(Math.Max(left, right), Math.Max(top, bottom)));
        }

        private bool Step(double deltaSeconds)
        {
            if (FindAnchor() is not { } anchor)
            {
                Finish();
                return false;
            }

            _anchorRect = anchor;
            if (_target.Width <= 0)
            {
                // 아직 자리를 잡지 못했다. 첫 배치가 끝나면 움직이기 시작한다.
                return true;
            }

            double goal = _isOpen ? 1 : 0;
            bool isMoving = Motion switch
            {
                PopupMotion.Neck => _open.Step(goal, NeckSpring, deltaSeconds),
                PopupMotion.Morph => _open.Step(goal, MorphSpring, deltaSeconds),
                _ => _open.Step(goal, SizeSpring, deltaSeconds) | _lead.Step(goal, LeadSpring, deltaSeconds)
            };
            isMoving |= _jolt.Step(0, JoltSpring, deltaSeconds);

            double open = _open.Value;
            _body = Motion switch
            {
                PopupMotion.Grow => GrowBody(open, _lead.Value),
                _ => Lerp(_anchorRect, _target, open)
            };

            if (Motion == PopupMotion.Neck)
            {
                StepNeck();
            }

            ApplyContent(open);
            if (!_isOpen && !isMoving)
            {
                Finish();
                return false;
            }

            return true;
        }

        private void StepNeck()
        {
            bool isJoined = NeckSoftness() > GapBetween();
            if (_isOpen && !isJoined && !_hasSnapped)
            {
                // 목이 끊어지는 순간 두 몸이 반동을 받는다.
                _hasSnapped = true;
                _jolt.Velocity = 70;
            }
            else if (isJoined)
            {
                _hasSnapped = false;
            }

            _body = _body.Translate(AwayFromAnchor() * _jolt.Value);
            if (_face != null)
            {
                Vector back = AwayFromAnchor() * (-0.35 * _jolt.Value);
                _face.RenderTransform = new TranslateTransform(back.X, back.Y);
            }
        }

        private void ApplyContent(double open)
        {
            Control content = Content;
            Rect clip = _body.Translate(-(Vector)_target.Position);
            _surface.Clip = new RectangleGeometry(clip);

            switch (Motion)
            {
                case PopupMotion.Neck:
                    content.Opacity = 1;
                    StaggerItems(content, open);
                    break;
                case PopupMotion.Morph:
                    content.Opacity = Curve.SmoothStep(0.5, 0.95, open);
                    content.RenderTransform = new ScaleTransform(1.04 - 0.04 * open, 1.04 - 0.04 * open);
                    if (_face != null)
                    {
                        _face.Opacity = 1 - Curve.Saturate(open * 5);
                    }

                    break;
                default:
                    double size = Math.Min(open, _lead.Value);
                    content.Opacity = Curve.SmoothStep(0.55, 0.95, size);
                    content.RenderTransform = new ScaleTransform(1.06 - 0.06 * size, 1.06 - 0.06 * size);
                    if (_face != null)
                    {
                        _face.Opacity = 1 - Curve.Saturate(size * 6);
                    }

                    break;
            }
        }

        /// <summary>목록의 줄이 하나씩 차례로 들어온다.</summary>
        private void StaggerItems(Control content, double open)
        {
            if (content is not Panel panel)
            {
                return;
            }

            Vector from = AwayFromAnchor() * -6;
            for (int i = 0; i < panel.Children.Count; i++)
            {
                Control child = panel.Children[i];
                double arrived = Curve.Saturate((open - 0.42 - i * 0.05) / 0.28);
                child.Opacity = arrived;
                child.RenderTransform = arrived >= 1 ? null : new TranslateTransform(from.X * (1 - arrived), from.Y * (1 - arrived));
            }
        }

        private void Finish()
        {
            if (_isFinished)
            {
                return;
            }

            // 내용은 다음에 열 무대가 다시 쓴다.
            _isFinished = true;
            _surface.Child = null;
            _anchor.Opacity = _anchorOpacity;
            if (Parent is Panel layer)
            {
                layer.Children.Remove(this);
            }

            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
