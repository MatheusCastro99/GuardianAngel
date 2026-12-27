using System.Security.Cryptography;
using System.Text;

namespace GuardianAngel.WinUI
{
    /// <summary>
    /// Allows one running copy of the app per data folder (#232). Each copy loads its data once, so a second one could save
    /// old values over an edit made in the first, or run the same pending migration (ADR-002). Windows only.
    /// </summary>
    public static class SingleInstance
    {
        //Held for the life of the process: if it were collected, its handle would close and another copy could start
        private static Mutex? _mutex;

        /// <summary>
        /// Claims this data folder. False when another copy already holds it.
        /// </summary>
        public static bool TryClaim()
        {
            try
            {
                _mutex = new Mutex(initiallyOwned: false, KernelName("Mutex"), out bool createdNew);
                return createdNew;
            }
            catch (UnauthorizedAccessException)
            {
                return false; //The open copy runs as administrator, so this one may not open its mutex
            }
        }

        //Named after the data folder, so copies of the exe in different folders that share one database see each other, and
        //the throwaway-data build (#236) doesn't. Hashed, because a backslash in the path would be read as a namespace.
        private static string KernelName(string kind)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(FileSystem.AppDataDirectory));
            return $@"Local\GuardianAngel.{kind}.{Convert.ToHexString(hash)}";
        }
    }
}
