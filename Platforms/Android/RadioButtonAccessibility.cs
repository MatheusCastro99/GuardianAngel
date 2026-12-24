using Android.Views.Accessibility;
using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AView = Android.Views.View;

namespace GuardianAngel.Platforms.Android
{
    /// <summary>
    /// Gives every RadioButton on Android its role and checked state. The app's own template (Styles.xaml) makes MAUI build
    /// a plain view group instead of a native radio button, and MAUI hands accessibility only its name, so a screen reader
    /// can't tell what it is or which one is picked.
    /// Android only: Windows keeps the native control.
    /// </summary>
    public static class RadioButtonAccessibility
    {
        public static void Register()
        {
            //Appended to the IsChecked mapping, so it runs when the control is created and again on every change
            RadioButtonHandler.Mapper.AppendToMapping(nameof(IRadioButton.IsChecked), (handler, view) => Update(handler));
        }

        private static void Update(IRadioButtonHandler handler)
        {
            AView platformView = handler.PlatformView;
            AccessibilityDelegateCompat? current = ViewCompat.GetAccessibilityDelegate(platformView);

            //Already installed, so this call is a change of IsChecked: tell accessibility services to read the view again
            if (current is RadioButtonDelegate)
            {
                platformView.SendAccessibilityEvent(EventTypes.WindowContentChanged);
                return;
            }

            ViewCompat.SetAccessibilityDelegate(platformView, new RadioButtonDelegate(handler, current));
        }

        //Derived from MAUI's delegate on purpose: its semantics mapping keeps a delegate of that type, and would wrap any other
        private sealed class RadioButtonDelegate(IElementHandler handler, AccessibilityDelegateCompat? original)
            : MauiAccessibilityDelegateCompat(original)
        {
            public override void OnInitializeAccessibilityNodeInfo(AView? host, AccessibilityNodeInfoCompat? info)
            {
                base.OnInitializeAccessibilityNodeInfo(host, info);

                if (info is null)
                    return;

                info.ClassName = "android.widget.RadioButton";
                info.Checkable = true;
                info.Checked = handler.VirtualView is IRadioButton { IsChecked: true };
            }
        }
    }
}
