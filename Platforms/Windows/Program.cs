using Microsoft.UI.Dispatching;

namespace GuardianAngel.WinUI
{
    /// <summary>
    /// The Windows entry point, in place of the generated one (DISABLE_XAML_GENERATED_MAIN in the .csproj), so a second
    /// copy exits before the app starts and opens the database (#232).
    /// </summary>
    public static class Program
    {
        [STAThread]
        private static void Main()
        {
            WinRT.ComWrappersSupport.InitializeComWrappers();

            if (!SingleInstance.TryClaim())
            {
                return;
            }

            Microsoft.UI.Xaml.Application.Start(_ =>
            {
                DispatcherQueueSynchronizationContext context = new(DispatcherQueue.GetForCurrentThread());
                SynchronizationContext.SetSynchronizationContext(context);
                new App();
            });
        }
    }
}
