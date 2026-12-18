using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>시각을 한 줄, 여러 줄, 점 중 하나의 모양으로 그린다.</summary>
    internal sealed class ClockFaceView : StackPanel
    {
        // 아래 비율은 모두 글자 크기를 기준으로 한다.
        private const double LabelRatio = 0.4;
        private const double SpaceRatio = 0.27;
        private const double DotRatio = 0.5;
        private const double DotGapRatio = 0.1;
        private const double CardGapRatio = 0.04;
        private const double OffDotOpacity = 0.25;

        private readonly List<DigitCell> _cells = new List<DigitCell>();
        private ClockFace? _face;
        private ClockLayout _layout;
        private DigitAnimation _animation;
        private double _fontSize;
        private Brush _ink = Brushes.White;
        private Brush _card = Brushes.Black;
        private Size _cellSize;

        /// <summary>모양을 바꾼다. 다음 Show에서 전부 다시 그린다.</summary>
        public void Configure(AppSettings settings, Brush ink, Brush card)
        {
            _layout = settings.EffectiveLayout;
            _animation = settings.Look.Animation;
            _fontSize = settings.Look.FontSize;
            _ink = ink;
            _card = card;
            _cellSize = _layout == ClockLayout.Dots
                ? new Size(_fontSize * (DotRatio + 2 * DotGapRatio), _fontSize * (DotRatio + 2 * DotGapRatio))
                : MeasureDigits(Radix.DigitsOf(settings.Time.Radix));
            _face = null;
        }

        public void Show(ClockFace face, bool animate)
        {
            if (!face.HasSameShape(_face))
            {
                Build(face);
                animate = false;
            }
            _face = face;

            var animation = animate && SystemParameters.ClientAreaAnimation ? _animation : DigitAnimation.None;
            var digits = string.Concat(face.Parts);
            for (var i = 0; i < digits.Length; i++) _cells[i].Show(digits[i], animation);
        }

        private void Build(ClockFace face)
        {
            Children.Clear();
            _cells.Clear();
            var isLine = _layout == ClockLayout.Line;
            Orientation = isLine ? Orientation.Horizontal : Orientation.Vertical;

            if (face.Before != null) Children.Add(Label(face.Before, isLine, new Thickness(0, 0, _fontSize * SpaceRatio, 0)));
            for (var i = 0; i < face.Parts.Count; i++)
            {
                if (isLine && i > 0) Children.Add(Text(":", _fontSize));
                Children.Add(Row(face.Parts[i].Length));
            }
            if (face.After != null) Children.Add(Label(face.After, isLine, new Thickness(_fontSize * SpaceRatio, 0, 0, 0)));
        }

        // 자릿수가 달라도 같은 자리끼리 세로로 맞도록 오른쪽에 붙인다.
        private StackPanel Row(int length)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            for (var i = 0; i < length; i++)
            {
                var cell = new DigitCell(_cellSize, _layout == ClockLayout.Dots ? Dot : Digit);
                if (HasCards) cell.Margin = new Thickness(_fontSize * CardGapRatio);
                _cells.Add(cell);
                row.Children.Add(cell);
            }
            return row;
        }

        // 접히는 움직임에는 숫자판이 필요하다.
        private bool HasCards => _animation == DigitAnimation.Flip;

        private UIElement Digit(char value) => Carded(Text(value.ToString(), _fontSize));

        private UIElement Dot(char value)
        {
            var size = _fontSize * DotRatio;
            return Carded(new Ellipse
            {
                Width = size,
                Height = size,
                Fill = _ink,
                Opacity = value == '1' ? 1 : OffDotOpacity,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        // 움직이는 대상을 감싸는 판으로 두어, 흐린 점의 투명도와 애니메이션의 투명도가 섞이지 않게 한다.
        private UIElement Carded(UIElement content) => new Border
        {
            Background = HasCards ? _card : null,
            CornerRadius = new CornerRadius(_fontSize * 0.08),
            Child = content
        };

        private TextBlock Label(string text, bool isLine, Thickness lineMargin)
        {
            var label = Text(text, isLine ? _fontSize : _fontSize * LabelRatio);
            if (isLine) label.Margin = lineMargin;
            return label;
        }

        // 시각이 바뀌어도 시계가 흔들리지 않도록 숫자 폭이 모두 같은 Bold를 쓴다. SemiBold는 폭이 서로 다르다.
        private TextBlock Text(string text, double size) => new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = FontWeights.Bold,
            FontFamily = TextElementFont,
            Foreground = _ink,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        private FontFamily TextElementFont => System.Windows.Documents.TextElement.GetFontFamily(this);

        // A~F는 숫자와 폭이 다르므로 가장 넓은 글자에 맞춘다.
        private Size MeasureDigits(string digits)
        {
            var sizes = digits.Select(d =>
            {
                var text = Text(d.ToString(), _fontSize);
                text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                return text.DesiredSize;
            }).ToList();
            var padding = HasCards ? _fontSize * 0.16 : 0;
            return new Size(sizes.Max(s => s.Width) + padding, sizes.Max(s => s.Height));
        }
    }
}
