using Microsoft.Maui.Animations;

namespace GuardianAngel.UI.Services
{
    //The system's animation setting, as the app's animations see it: the ticker reads it on Android and, through WinUITicker,
    //on Windows. For what MAUI animations don't cover by themselves
    public static class SystemAnimations
    {
        //An element with no handler yet can't tell, so animations count as on
        public static bool AreOn(Element element) =>
            element.Handler?.MauiContext?.Services.GetService<ITicker>()?.SystemEnabled ?? true;
    }
}
