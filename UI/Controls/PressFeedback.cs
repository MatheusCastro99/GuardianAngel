namespace GuardianAngel.UI.Controls
{
    /// <summary>
    /// Press and hover feedback for a Border that is tapped as a whole (a baby card, a vaccine row): it fades while held and,
    /// on Windows, while the pointer is over it. Buttons get the same look from their visual states in Styles.xaml.
    /// A pointer recognizer rather than the Toolkit's TouchBehavior, which stops the buttons inside a card from taking input.
    /// </summary>
    public static class PressFeedback
    {
        private const double PressedOpacity = 0.65;
        private const double HoverOpacity = 0.85;
        private const uint FadeLength = 80;

        public static readonly BindableProperty IsAttachedProperty = BindableProperty.CreateAttached(
            "IsAttached", typeof(bool), typeof(PressFeedback), false, propertyChanged: OnIsAttachedChanged);

        public static bool GetIsAttached(BindableObject view) => (bool)view.GetValue(IsAttachedProperty);

        public static void SetIsAttached(BindableObject view, bool value) => view.SetValue(IsAttachedProperty, value);

        private static void OnIsAttachedChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is not Border border || newValue is not true)
            {
                return;
            }

            bool isHovering = false; //Only Windows has a hover
            var pointer = new PointerGestureRecognizer();

            pointer.PointerEntered += (_, _) =>
            {
                if (OperatingSystem.IsWindows())
                {
                    isHovering = true;
                    Fade(border, HoverOpacity);
                }
            };
            pointer.PointerPressed += (_, _) => Fade(border, PressedOpacity);
            pointer.PointerReleased += (_, _) => Fade(border, isHovering ? HoverOpacity : 1);
            pointer.PointerExited += (_, _) => //Also how Android reports that a scroll took the touch over
            {
                isHovering = false;
                Fade(border, 1);
            };

            border.GestureRecognizers.Add(pointer);

            //A card that leaves the screen under the pointer (a page opens over it) or is reused may get no Exited
            void Reset()
            {
                isHovering = false;
                border.CancelAnimations();
                border.Opacity = 1;
            }

            border.Unloaded += (_, _) => Reset();
            border.BindingContextChanged += (_, _) => Reset();
        }

        private static void Fade(Border border, double opacity) => _ = border.FadeToAsync(opacity, FadeLength);
    }
}
