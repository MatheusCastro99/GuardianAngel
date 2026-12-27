using GuardianAngel.Core.Interfaces.Baby;
using GuardianAngel.Core.Interfaces.Cub;
using GuardianAngel.Core.Interfaces.TaskList;
using GuardianAngel.Core.Interfaces.Vaccine;
using GuardianAngel.Core.Interfaces;
using GuardianAngel.Core.Persistence;
using GuardianAngel.Core.Services.Baby;
using GuardianAngel.Core.Services.Cub;
using GuardianAngel.Core.Services.TaskList;
using GuardianAngel.Core.Services.Vaccine;
using GuardianAngel.Core.Storage;
using GuardianAngel.Remote;
using CommunityToolkit.Maui;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;
using Syncfusion.Maui.Core.Hosting;
using System.Diagnostics;

namespace GuardianAngel
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            RegisterSyncfusionLicense();

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .UseSkiaSharp()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
                .ConfigureSyncfusionCore()
                .Services.AddSingleton<ITaskListService, TaskListService>()
                .AddSingleton<IBabyProfileService, BabyProfileService>()
                .AddSingleton<IBabyFilterService, BabyFilterService>()
                .AddSingleton<IVaccineCatalog, VaccineCatalog>()
                .AddSingleton<IVaccineService, VaccineService>()
                .AddSingleton<ITrackerDbService, EfTrackerDbService>()
                .AddSingleton<IApiKeyStore, SecureApiKeyStore>()
                .AddSingleton<ICubChatClient, ClaudeCubChatClient>() //The only place that references Remote/ (ADR-017)
                .AddSingleton<CubReplyService>()
                .AddSingleton<ICubPersonalityStore, PreferencesCubPersonalityStore>()
                .AddDbContextFactory<TrackerContext>(options =>
                    options.UseSqlite($"Data Source={Path.Combine(FileSystem.AppDataDirectory, "guardianangel.db3")}"));

#if WINDOWS
            WinUI.ShellTabBarFooter.Register();
            WinUI.WinUITapTargets.Register();
            WinUI.WinUIDatePicker.Register();
            WinUI.WinUIWindowSize.Register(builder);
            WinUI.SingleInstance.Register(builder);
            builder.Services.AddScoped<Microsoft.Maui.Animations.ITicker, WinUI.WinUITicker>(); //Follows the system's animation setting
#endif

#if ANDROID
            Platforms.Android.RadioButtonAccessibility.Register();
#endif

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        //The license is compiled into BuildSecrets by the GenerateBuildSecrets target in the .csproj, so it travels
        //with the app on every platform. Nothing is read from disk at runtime, and the key is never logged.
        private static void RegisterSyncfusionLicense()
        {
            try //tryCatch prevents app from crashing if the license is missing or invalid
            {
                if (string.IsNullOrWhiteSpace(BuildSecrets.SyncfusionLicense))
                {
                    Debug.WriteLine("Syncfusion license missing at build time. Running unlicensed.");
                    return;
                }

                Syncfusion.Licensing.SyncfusionLicenseProvider
                .RegisterLicense(BuildSecrets.SyncfusionLicense);

                //RegisterLicense only stores the key; Syncfusion checks it when the first control loads.
                //Keys are valid for one major version, so a package upgrade can silently invalidate it (#118).
                bool isValid = Syncfusion.Licensing.SyncfusionLicenseProvider
                .ValidateLicense([Syncfusion.Licensing.Platform.MAUI], out string message);

                Debug.WriteLine(isValid
                    ? "Syncfusion license registered and valid."
                    : $"Syncfusion license rejected: {message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error registering Syncfusion license: {ex.Message}");
            }
        }
    }
}
