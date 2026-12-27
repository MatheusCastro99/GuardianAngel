using GuardianAngel.UI.Services;

namespace GuardianAngel.UI.Controls
{
    /// <summary>
    /// A save that went through: the Save or Update button narrows into a round ring in PrimaryDark and a check mark is drawn
    /// inside, then the form closes. Drawn over the button, which is made see-through while it plays. It takes no input and isn't
    /// in the accessibility tree: the button stays the only control. Not drawn at all with system animations off.
    /// </summary>
    public sealed class SavedMark : GraphicsView, IDrawable
    {
        private const string AnimationName = "SavedMark";
        private const uint Length = 400; //The button turns into the ring, the check is drawn, then it holds
        private const float RingEnd = 160f / Length;
        private const float CheckEnd = RingEnd + 120f / Length;
        private const float MaxDiameter = 48;
        private const float LineWidth = 2.5f;

        //The check mark as fractions of the circle's diameter
        private static readonly PointF Start = new(0.28f, 0.52f);
        private static readonly PointF Corner = new(0.44f, 0.68f);
        private static readonly PointF End = new(0.73f, 0.37f);

        private readonly Color _color;
        private readonly float _cornerRadius;
        private float _progress;

        private SavedMark(Color color, float cornerRadius)
        {
            _color = color;
            _cornerRadius = cornerRadius;
            Drawable = this;
            InputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(this, false);
        }

        /// <summary>
        /// Plays the mark over <paramref name="button"/>, in the same grid cell, and leaves it there, so the button doesn't come
        /// back on a form that is about to close. The task always completes: at the end, when the animation is stopped, when the
        /// form is closed meanwhile, and at once when there is nothing to draw (system animations off, or no button on screen).
        /// </summary>
        public static Task PlayOverAsync(Button button)
        {
            if (button.Parent is not Grid cell || button.Handler is null || !button.IsLoaded || button.Width <= 0
                || !SystemAnimations.AreOn(button)
                || Application.Current?.Resources.TryGetValue("PrimaryDark", out object? resource) != true || resource is not Color color)
            {
                return Task.CompletedTask;
            }

            float cornerRadius = button.CornerRadius >= 0 ? button.CornerRadius : (float)button.Height / 2;

            var mark = new SavedMark(color, cornerRadius)
            {
                WidthRequest = button.Width,
                HeightRequest = button.Height,
                Margin = button.Margin,
                HorizontalOptions = button.HorizontalOptions,
                VerticalOptions = button.VerticalOptions
            };

            Grid.SetRow(mark, Grid.GetRow(button));
            Grid.SetColumn(mark, Grid.GetColumn(button));
            cell.Children.Add(mark);

            if (mark.Handler is null)
            {
                cell.Children.Remove(mark);
                return Task.CompletedTask;
            }

            //Continuations run after the animation's own tick, so the form isn't closed from inside it
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            mark.Unloaded += (_, _) => done.TrySetResult();

            new Animation(progress =>
            {
                mark._progress = (float)progress;
                mark.Invalidate();

                if (progress > 0)
                {
                    button.Opacity = 0; //Hidden once the mark is over it, so there's no empty frame between the two
                }
            }).Commit(mark, AnimationName, length: Length, easing: Easing.Linear, finished: (_, _) => done.TrySetResult());

            return done.Task;
        }

        /// <summary>
        /// Puts <paramref name="button"/> back to normal if <paramref name="form"/> is still open. On a form that has closed the
        /// mark stays, so the button doesn't show again while the form leaves the screen.
        /// </summary>
        public static void ClearIfOpen(Button button, Page form)
        {
            if (button.Parent is not Grid cell || !form.Navigation.ModalStack.Contains(form))
            {
                return;
            }

            foreach (SavedMark mark in cell.Children.OfType<SavedMark>().ToList())
            {
                mark.AbortAnimation(AnimationName);
                cell.Children.Remove(mark);
                button.ClearValue(OpacityProperty);
            }
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float ring = (float)Easing.CubicInOut.Ease(Math.Clamp(_progress / RingEnd, 0, 1));
            float check = (float)Easing.CubicOut.Ease(Math.Clamp((_progress - RingEnd) / (CheckEnd - RingEnd), 0, 1));

            //The button's pill narrows to a circle in its middle
            float diameter = Math.Min(dirtyRect.Height, MaxDiameter);
            float width = Lerp(dirtyRect.Width, diameter, ring);
            float height = Lerp(dirtyRect.Height, diameter, ring);
            var shape = new RectF(dirtyRect.Center.X - width / 2, dirtyRect.Center.Y - height / 2, width, height);
            float radius = Math.Min(Lerp(_cornerRadius, diameter / 2, ring), height / 2);

            canvas.SaveState();

            //The fill fades as the outline appears
            canvas.FillColor = _color.WithAlpha(1 - ring);
            canvas.FillRoundedRectangle(shape, radius);

            canvas.StrokeSize = LineWidth;
            canvas.StrokeColor = _color.WithAlpha(ring);
            canvas.DrawRoundedRectangle(shape.Inflate(-LineWidth / 2, -LineWidth / 2), Math.Max(0, radius - LineWidth / 2));

            if (check > 0)
            {
                DrawCheck(canvas, shape.Center, diameter, check);
            }

            canvas.RestoreState();
        }

        //The two strokes are drawn one after the other, at the same speed
        private void DrawCheck(ICanvas canvas, PointF center, float diameter, float amount)
        {
            PointF At(PointF point) => new(center.X + (point.X - 0.5f) * diameter, center.Y + (point.Y - 0.5f) * diameter);

            float first = Start.Distance(Corner);
            float second = Corner.Distance(End);
            float drawn = amount * (first + second);

            var path = new PathF();
            path.MoveTo(At(Start));

            if (drawn <= first)
            {
                path.LineTo(At(Between(Start, Corner, drawn / first)));
            }
            else
            {
                path.LineTo(At(Corner));
                path.LineTo(At(Between(Corner, End, (drawn - first) / second)));
            }

            canvas.StrokeColor = _color;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.DrawPath(path);
        }

        private static float Lerp(float from, float to, float amount) => from + (to - from) * amount;

        private static PointF Between(PointF from, PointF to, float amount) =>
            new(Lerp(from.X, to.X, amount), Lerp(from.Y, to.Y, amount));
    }
}
