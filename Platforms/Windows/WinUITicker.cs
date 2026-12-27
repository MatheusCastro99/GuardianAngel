using Microsoft.Maui.Animations;
using Windows.UI.ViewManagement;

namespace GuardianAngel.WinUI
{
    //MAUI's Windows ticker never reads the system's "Animation effects" setting, so animations ran with it off (#241).
    //With SystemEnabled false every MAUI animation jumps to its end state, as on Android
    public class WinUITicker : PlatformTicker
    {
        private readonly UISettings _settings = new();

        public override bool SystemEnabled => _settings.AnimationsEnabled;
    }
}
