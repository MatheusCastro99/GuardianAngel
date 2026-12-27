using Microsoft.Maui.LifecycleEvents;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace GuardianAngel.WinUI
{
    /// <summary>
    /// Allows one running copy of the app per data folder (#232). Each copy loads its data once, so a second one could save
    /// old values over an edit made in the first, or run the same pending migration (ADR-002). A second start asks the open
    /// window to come forward and exits. Windows only.
    /// </summary>
    public static class SingleInstance
    {
        private const int AnyProcess = -1; //ASFW_ANY

        //Both held for the life of the process. If the mutex were collected, its handle would close and another copy could start
        private static Mutex? _mutex;
        private static EventWaitHandle? _showRequest;

        private static RegisteredWaitHandle? _listener;

        /// <summary>
        /// Claims this data folder. False when another copy already holds it: that copy has then been asked to come forward.
        /// </summary>
        public static bool TryClaim()
        {
            try
            {
                //The event before the mutex: whichever copy wins the mutex already holds the event, so no request is lost.
                //Auto-reset stays signalled until a wait takes it, so a request made while the first copy starts isn't lost either.
                _showRequest = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, KernelName("Show"));
                _mutex = new Mutex(initiallyOwned: false, KernelName("Mutex"), out bool createdNew);

                if (!createdNew)
                {
                    //This start holds the right to take the foreground, and the open copy doesn't until it is handed over
                    AllowSetForegroundWindow(AnyProcess);
                    _showRequest.Set();
                }

                return createdNew;
            }
            catch (UnauthorizedAccessException)
            {
                return false; //The open copy runs as administrator, so this one may not open its handles
            }
        }

        /// <summary>
        /// Brings the window forward when a later start asks for it.
        /// </summary>
        public static void Register(MauiAppBuilder builder)
        {
            builder.ConfigureLifecycleEvents(events =>
                events.AddWindows(windows => windows.OnWindowCreated(ListenForRequests)));
        }

        private static void ListenForRequests(Microsoft.UI.Xaml.Window window)
        {
            if (_showRequest is null)
            {
                return;
            }

            _listener?.Unregister(null); //A window created again replaces the earlier wait

            DispatcherQueue queue = window.DispatcherQueue;
            bool closed = false; //Read and written on the window's thread only
            RegisteredWaitHandle listener = ThreadPool.RegisterWaitForSingleObject(
                _showRequest,
                (_, _) => queue.TryEnqueue(() =>
                {
                    if (!closed)
                    {
                        ComeForward(window);
                    }
                }),
                state: null,
                Timeout.Infinite,
                executeOnlyOnce: false);
            _listener = listener;

            window.Closed += (_, _) =>
            {
                closed = true;
                listener.Unregister(null);
            };
        }

        private static void ComeForward(Microsoft.UI.Xaml.Window window)
        {
            //Restore returns a window that was maximized before it was minimized to maximized
            if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            {
                presenter.Restore();
            }

            SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        }

        //Named after the data folder, so copies of the exe in different folders that share one database see each other, and
        //the throwaway-data build (#236) doesn't. Hashed, because a backslash in the path would be read as a namespace.
        private static string KernelName(string kind)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(FileSystem.AppDataDirectory));
            return $@"Local\GuardianAngel.{kind}.{Convert.ToHexString(hash)}";
        }

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);
    }
}
