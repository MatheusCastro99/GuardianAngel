using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;

namespace GuardianAngel.WinUI
{
    /// <summary>
    /// Keeps the selected date in every date picker on Windows. WinUI's CalendarDatePicker clears its date when the
    /// selected day is clicked again, and MAUI passes that on as a null Date, which no form here can use.
    /// Windows only: Android's date dialog has no way to clear a date.
    /// </summary>
    public static class WinUIDatePicker
    {
        public static void Register()
        {
            DatePickerHandler.Mapper.AppendToMapping(nameof(WinUIDatePicker), (handler, view) =>
            {
                //The mapping runs again when a handler gets a new view, so remove first to stay subscribed once per native control
                handler.PlatformView.DateChanged -= KeepTheDate;
                handler.PlatformView.DateChanged += KeepTheDate;
            });
        }

        private static void KeepTheDate(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (args.NewDate is null && args.OldDate is not null)
            {
                sender.Date = args.OldDate;
            }
        }
    }
}
