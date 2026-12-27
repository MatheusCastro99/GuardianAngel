namespace GuardianAngel.UI.Controls
{
    /// <summary>
    /// Moves the thumb of a drawn switch: it slides when the switch is toggled, and a switch shown for the first time already has
    /// its thumb in place. The colours stay with the XAML triggers.
    /// </summary>
    public static class SwitchThumb
    {
        private const double Travel = 8; //Either side of the track's centre
        private const uint SlideLength = 150;

        public static void Attach(Switch input, VisualElement thumb)
        {
            thumb.TranslationX = Position(input.IsToggled);
            input.Toggled += (_, e) => _ = thumb.TranslateToAsync(Position(e.Value), 0, SlideLength, Easing.CubicInOut);
        }

        private static double Position(bool isToggled) => isToggled ? Travel : -Travel;
    }
}
