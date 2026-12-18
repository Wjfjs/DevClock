using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>숫자나 점 하나를 같은 크기의 칸에 그리고, 바뀔 때 움직인다.</summary>
    internal sealed class DigitCell : Grid
    {
        private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(250);
        private const int FrameRate = 30; // 짧은 움직임이라 30이면 충분하고, 그리는 횟수를 줄일 수 있다.

        private readonly Func<char, UIElement> _draw;
        private char? _value;
        private UIElement? _current;

        public DigitCell(Size size, Func<char, UIElement> draw)
        {
            Width = size.Width;
            Height = size.Height;
            ClipToBounds = true;
            _draw = draw;
        }

        public void Show(char value, DigitAnimation animation)
        {
            if (value == _value) return;
            var old = _value;
            var previous = _current;
            var next = _draw(value);
            _value = value;
            _current = next;
            Children.Clear();

            if (old == null || previous == null || animation == DigitAnimation.None)
            {
                Children.Add(next);
                return;
            }

            switch (animation)
            {
                case DigitAnimation.Fade:
                    Children.Add(previous);
                    Children.Add(next);
                    previous.BeginAnimation(OpacityProperty, Move(1, 0));
                    Finish(next, OpacityProperty, Move(0, 1), next);
                    break;
                case DigitAnimation.Slide:
                    Children.Add(previous);
                    Children.Add(next);
                    var leaving = new TranslateTransform();
                    var entering = new TranslateTransform();
                    previous.RenderTransform = leaving;
                    next.RenderTransform = entering;
                    leaving.BeginAnimation(TranslateTransform.YProperty, Move(0, -Height));
                    Finish(entering, TranslateTransform.YProperty, Move(Height, 0), next);
                    break;
                case DigitAnimation.Flip:
                    Flip(old.Value, value, next);
                    break;
            }
        }

        // 위쪽 절반이 접힌 다음 아래쪽 절반이 펼쳐진다.
        private void Flip(char old, char value, UIElement next)
        {
            Children.Add(Half(value, top: true));
            Children.Add(Half(old, top: false));
            var folding = Half(old, top: true);
            var unfolding = Half(value, top: false);
            Children.Add(folding);
            Children.Add(unfolding);

            var half = TimeSpan.FromTicks(Duration.Ticks / 2);
            var fold = new ScaleTransform(1, 1, 0, Height / 2);
            var unfold = new ScaleTransform(1, 0, 0, Height / 2);
            folding.RenderTransform = fold;
            unfolding.RenderTransform = unfold;

            var down = Move(1, 0);
            down.Duration = half;
            var up = Move(0, 1);
            up.Duration = half;
            up.BeginTime = half;
            fold.BeginAnimation(ScaleTransform.ScaleYProperty, down);
            Finish(unfold, ScaleTransform.ScaleYProperty, up, next);
        }

        private UIElement Half(char value, bool top)
        {
            var element = _draw(value);
            element.Clip = new RectangleGeometry(new Rect(0, top ? 0 : Height / 2, Width, Height / 2));
            return element;
        }

        private static DoubleAnimation Move(double from, double to)
        {
            var animation = new DoubleAnimation(from, to, Duration) { EasingFunction = new QuadraticEase() };
            Timeline.SetDesiredFrameRate(animation, FrameRate);
            return animation;
        }

        // 끝나면 새 숫자만 남겨, 다음 변경까지 화면을 다시 그리지 않게 한다.
        private void Finish(IAnimatable target, DependencyProperty property, DoubleAnimation animation, UIElement next)
        {
            animation.Completed += (_, _) =>
            {
                if (_current != next) return;
                target.BeginAnimation(property, null);
                next.ClearValue(RenderTransformProperty);
                Children.Clear();
                Children.Add(next);
            };
            target.BeginAnimation(property, animation);
        }
    }
}
