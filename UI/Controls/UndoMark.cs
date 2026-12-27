using GuardianAngel.UI.Services;

namespace GuardianAngel.UI.Controls
{
    /// <summary>
    /// Unchecking a task or appointment: a box in the checkbox's colour whose check mark turns into an "x", then the box pops
    /// away, leaving the empty native box under it. Drawn over the checkbox only while it plays. It takes no input and isn't in
    /// the accessibility tree: the checkbox stays the only control. Not drawn at all with system animations off.
    /// </summary>
    public sealed class UndoMark : GraphicsView, IDrawable
    {
        private const string AnimationName = "UndoMark";
        private const uint Length = 420; //Morph, hold, then pop
        private const float MorphEnd = 140f / Length;
        private const float HoldEnd = MorphEnd + 80f / Length;
        private const float PopGrowth = 0.3f; //The box grows to 1.3 as it fades

        //The native glyph's size and corners, in device-independent units
#if WINDOWS
        private const float GlyphSide = 20;
        private const float CornerRadius = 4;
#else
        private const float GlyphSide = 18;
        private const float CornerRadius = 2;
#endif

        //The two strokes as fractions of the box's side: where they start as a check mark, and where they end as an "x"
        private static readonly (PointF From, PointF To)[] Check =
        [
            (new(0.20f, 0.52f), new(0.41f, 0.72f)),
            (new(0.41f, 0.72f), new(0.80f, 0.30f))
        ];

        private static readonly (PointF From, PointF To)[] Cross =
        [
            (new(0.28f, 0.28f), new(0.72f, 0.72f)),
            (new(0.28f, 0.72f), new(0.72f, 0.28f))
        ];

        private readonly Color _boxColor;
        private readonly PointF _glyphCenter;
        private float _progress;

        private UndoMark(Color boxColor, PointF glyphCenter)
        {
            _boxColor = boxColor;
            _glyphCenter = glyphCenter;
            Drawable = this;
            InputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(this, false);
        }

        //Android's save holds the UI thread long enough to eat the first frames, so there the mark only moves once it has returned
        public static bool WaitsForSave => OperatingSystem.IsAndroid();

        /// <summary>
        /// Covers <paramref name="checkBox"/>, in the same grid cell, with the mark still showing its check: <see cref="Play"/>
        /// sets it moving. Null when there is nothing to draw.
        /// </summary>
        public static UndoMark? Cover(CheckBox checkBox)
        {
            if (checkBox.Parent is not Grid cell || checkBox.Width <= 0 || !SystemAnimations.AreOn(checkBox))
            {
                return null;
            }

#if ANDROID
            //The native box has already changed underneath: its own uncheck animation is skipped, so only the mark moves
            (checkBox.Handler?.PlatformView as Android.Views.View)?.JumpDrawablesToCurrentState();
#endif

            var mark = new UndoMark(checkBox.Color, GlyphCenterIn(checkBox))
            {
                WidthRequest = checkBox.Width,
                HeightRequest = checkBox.Height,
                Margin = checkBox.Margin,
                HorizontalOptions = checkBox.HorizontalOptions,
                VerticalOptions = checkBox.VerticalOptions
            };

            Grid.SetRow(mark, Grid.GetRow(checkBox));
            Grid.SetColumn(mark, Grid.GetColumn(checkBox));
            Grid.SetColumnSpan(mark, Grid.GetColumnSpan(checkBox));
            cell.Children.Add(mark);
            return mark;
        }

        /// <summary>
        /// Plays the undo and removes the mark at the end. Does nothing once <see cref="Clear"/> has removed it.
        /// </summary>
        public void Play()
        {
            if (Parent is not Grid cell)
            {
                return;
            }

            new Animation(progress =>
            {
                _progress = (float)progress;
                Invalidate();
            }).Commit(this, AnimationName, length: Length, easing: Easing.Linear, finished: (_, _) =>
            {
                //With system animations off MAUI reports a finished motion as cancelled, so the progress reached decides
                if (_progress >= 1)
                {
                    cell.Children.Remove(this);
                }
            });
        }

        /// <summary>
        /// Stops and removes any mark still playing in <paramref name="cell"/>.
        /// </summary>
        public static void Clear(Grid cell)
        {
            foreach (UndoMark mark in cell.Children.OfType<UndoMark>().ToList())
            {
                mark.AbortAnimation(AnimationName);
                cell.Children.Remove(mark);
            }
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float morph = (float)Easing.CubicInOut.Ease(Math.Clamp(_progress / MorphEnd, 0, 1));
            float pop = (float)Easing.CubicOut.Ease(Math.Clamp((_progress - HoldEnd) / (1 - HoldEnd), 0, 1));
            float scale = 1 + PopGrowth * pop;

            canvas.SaveState();
            canvas.Alpha = 1 - pop;
            canvas.Translate(_glyphCenter.X, _glyphCenter.Y);
            canvas.Scale(scale, scale);

            canvas.FillColor = _boxColor;
            canvas.FillRoundedRectangle(-GlyphSide / 2, -GlyphSide / 2, GlyphSide, GlyphSide, CornerRadius);

            canvas.StrokeColor = Colors.White;
            canvas.StrokeSize = 2;
            canvas.StrokeLineCap = LineCap.Round;

            for (int stroke = 0; stroke < Check.Length; stroke++)
            {
                canvas.DrawLine(
                    Between(Check[stroke].From, Cross[stroke].From, morph),
                    Between(Check[stroke].To, Cross[stroke].To, morph));
            }

            canvas.RestoreState();
        }

        //A point part of the way between the two shapes, measured from the box's centre
        private static PointF Between(PointF from, PointF to, float amount) =>
            new((from.X + (to.X - from.X) * amount - 0.5f) * GlyphSide, (from.Y + (to.Y - from.Y) * amount - 0.5f) * GlyphSide);

        //Where the native box is drawn inside the checkbox, read from the control. Android shifts its drawable to the middle of
        //the view across only when it draws, so the drawable's bounds give the height alone. The middle of the view is the fallback
        private static PointF GlyphCenterIn(CheckBox checkBox)
        {
#if WINDOWS
            if (checkBox.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.CheckBox native
                && FindByName(native, "NormalRectangle") is { } box)
            {
                Windows.Foundation.Point center = box.TransformToVisual(native)
                    .TransformPoint(new Windows.Foundation.Point(box.ActualWidth / 2, box.ActualHeight / 2));

                return new PointF((float)center.X, (float)center.Y);
            }
#elif ANDROID
            if (checkBox.Handler?.PlatformView is Android.Widget.CompoundButton native
                && AndroidX.Core.Widget.CompoundButtonCompat.GetButtonDrawable(native) is { } drawable
                && native.Resources?.DisplayMetrics is { } metrics)
            {
                return new PointF((float)checkBox.Width / 2, drawable.Bounds.ExactCenterY() / metrics.Density);
            }
#endif
            return new PointF((float)checkBox.Width / 2, (float)checkBox.Height / 2);
        }

#if WINDOWS
        private static Microsoft.UI.Xaml.FrameworkElement? FindByName(Microsoft.UI.Xaml.DependencyObject parent, string name)
        {
            for (int i = 0; i < Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);

                if (child is Microsoft.UI.Xaml.FrameworkElement element && element.Name == name)
                {
                    return element;
                }

                if (FindByName(child, name) is { } found)
                {
                    return found;
                }
            }

            return null;
        }
#endif
    }
}
