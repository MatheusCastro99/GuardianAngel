# Current Architecture Design:

## Structure:

- Core/
  - Models/
    - Baby/
    - TaskList/
    - Vaccine/
    - Cub/
  - Services/
    - Baby/
    - TaskList/
    - Vaccine/
    - Cub/
  - Interfaces/
    - Baby/
    - TaskList/
    - Vaccine/
    - Cub/
  - Persistence/
    - Migrations/
  - Collections/
  - Exceptions/
  - Storage/
- Remote/
- UI/
  - Pages/
  - Controls/
  - Services/
  - Converters/
- test/GuardianAngel.Tests/
  - Infrastructure/
  - Services/
  - Models/
  - Remote/
- tools/GuardianAngel.DesignTime/

## Current key files:

Core/Models/

- Baby/
  - BabyModel.cs
  - BabySex.cs
- TaskList/
  - TaskModel.cs
  - AppointmentModel.cs
- Vaccine/
  - VaccineModel.cs
  - VaccinationRecordModel.cs
- Cub/
  - ChatTurn.cs
  - BabyChatContext.cs
  - CubPersonality.cs
  - CubReply.cs
  - CubThinking.cs
  - CubOutcome.cs

Core/Services/

- Baby/
  - BabyProfileService.cs
  - BabyFilterService.cs
  - MeasurementInput.cs
- TaskList/
  - TaskListService.cs
- Vaccine/
  - VaccineCatalog.cs
  - VaccineService.cs
- Cub/
  - CubGuidelines.cs
  - CubReplyChecks.cs
  - CubReplyService.cs
- TrackerDataSeeder.cs

Core/Interfaces/

- Baby/
  - IBabyProfileService.cs
  - IBabyFilterService.cs
- TaskList/
  - ITaskListService.cs
- Vaccine/
  - IVaccineCatalog.cs
  - IVaccineService.cs
- Cub/
  - ICubChatClient.cs
  - ICubPersonalityStore.cs
- ITrackerDbService.cs
- IApiKeyStore.cs

Core/Persistence/

- TrackerContext.cs
- EfTrackerDbService.cs
- Migrations/: the generated EF Core migrations and `TrackerContextModelSnapshot.cs` (never edited by hand)

Core/Collections/

- RangeObservableCollection.cs
- ObservableCollectionExtensions.cs

Core/Exceptions/

- DbCommunicationException.cs
- KeyStorageException.cs
- CubUnavailableException.cs

Core/Storage/

- SecureApiKeyStore.cs
- PreferencesCubPersonalityStore.cs

Remote/ (off-device implementations only; only `MauiProgram` references it, ADR-015 and ADR-017)

- ClaudeCubChatClient.cs

UI/Pages/

- MainPage
- ChecklistPage
- AddTaskPage
- AddBabyPage
- BabyProfilePage
- AddVaccineRecordPage
- CalendarPage
- ChatPage

UI/Controls/

- CompanionView
- CubSettingsPopup
- ChatItemTemplateSelector.cs
- ToastView
- PaletteSwitchView
- CubView.cs
- KeyboardFocusRing.cs
- PressFeedback.cs
- UndoMark.cs
- SwitchThumb.cs
- SavedMark.cs

UI/Services/

- ToastService.cs
- AlertService.cs
- PaletteService.cs
- ModalGuard.cs
- SystemAnimations.cs
- WordFit.cs
- CrowdedGrid.cs

Resources/Styles/

- Colors.xaml (shared neutrals)
- Palettes/BoyPalette.xaml
- Palettes/GirlPalette.xaml
- Styles.xaml

Resources/Raw/

- cub.json (Cub's Lottie animations)

tools/GuardianAngel.DesignTime/ (a plain `net10.0` project that only `dotnet ef` uses; it compiles the `Core/` sources the way the test project does and holds `TrackerContextDesignTimeFactory` and the `Microsoft.EntityFrameworkCore.Design` package; the app's csproj excludes `tools/**`, and nothing references this project)

- TrackerContextDesignTimeFactory.cs

tools/cub/ (run by hand, not part of the build)

- generate_cub.py
- preview.html

Platforms/Android/

- RadioButtonAccessibility.cs

Platforms/Windows/

- ShellTabBarFooter.cs
- WinUITapTargets.cs
- WinUIDatePicker.cs
- WinUIWindowSize.cs
- WinUITicker.cs
- SingleInstance.cs
- Program.cs

UI/Converters/

- AssociatedBabyNameConverter.cs
- IsAppointmentModelConverter.cs
- VaccineTagConverter.cs

test/GuardianAngel.Tests/ (a separate plain `net10.0` xUnit project; it links the `Core/` and `Remote/` sources instead of referencing the app, leaving out `SecureApiKeyStore.cs` and `PreferencesCubPersonalityStore.cs`, which need MAUI; ADR-018)

- Infrastructure/: TestDatabase.cs, TestServices.cs, DatabaseTest.cs, TestData.cs, TestHostTests.cs, FakeAnthropicHandler.cs, FakeApiKeyStore.cs, FakeCubChatClient.cs
- Services/ (through the cache services; feature subfolders mirror `Core/Services`):
  - Baby/: BabyProfileCrudTests.cs, BabyRemovalTests.cs, BabyMeasurementDateTests.cs, BabyFilterServiceTests.cs, MeasurementInputTests.cs
  - TaskList/: TaskCrudTests.cs, TaskConversionTests.cs, TaskSortingTests.cs, TaskFilteringTests.cs
  - Vaccine/: VaccinationRecordCrudTests.cs
  - Cub/: CubGuidelinesTests.cs, CubReplyChecksTests.cs, CubReplyServiceTests.cs
  - CollidingDataTests.cs, KeyedListUpdateTests.cs, MigrationTests.cs (cross-feature, stay at the root)
- Models/ (model logic; feature subfolders mirror `Core/Models`):
  - Baby/: BabyModelTests.cs
  - TaskList/: TaskModelTests.cs
  - Vaccine/: VaccinationRecordFlagTests.cs
  - Cub/: BabyChatContextTests.cs, CubPersonalityTests.cs
- Remote/ (off-device clients, on a fake network): ClaudeCubChatClientTests.cs

See the data-flow diagram: [DataFlow.excalidraw](../../docs/DataFlow.excalidraw)

## Future Architecture Direction

The layered Core/UI layout is current (ADR-015). When further redesign becomes necessary, Service-based, Feature-based, and Modular organization are candidates (ADR-005); none is scheduled on the roadmap.

The root-level `Remote/` folder holds off-device implementations (clients for external services, their DTOs and mapping). Contracts stay in `Core/Interfaces`, and only `MauiProgram` references `Remote/`. The rule is recorded in ADR-015 and ADR-017. Its first file is the Claude client for Cub's chat (`ClaudeCubChatClient`, #96).

## Platform notes

Details that the code doesn't explain on its own. Moved from the retired `AI_CONTEXT.md` (#121).

### Schema changes: add a migration (ADR-002)

A change to the EF model (the `TrackerContext` configuration, or a mapped property) comes with a migration, generated, never written by hand. Logic that isn't mapped needs none: `HasPendingModelChanges` (in `MigrationTests`) is the test. From the repo root:

1. `dotnet tool restore` (once; the manifest in `.config/dotnet-tools.json` pins `dotnet-ef`).
2. `dotnet ef migrations add <Name> --project tools/GuardianAngel.DesignTime --startup-project tools/GuardianAngel.DesignTime --output-dir ../../Core/Persistence/Migrations --namespace GuardianAngel.Core.Persistence.Migrations`. Both project options are needed: the tool otherwise takes the app project, which it can't run against.
3. EF writes the migration files into `Core/Persistence/Migrations`, but it writes the updated `TrackerContextModelSnapshot.cs` under `tools/GuardianAngel.DesignTime/GuardianAngel/Core/Persistence/Migrations` (it only looks for the snapshot inside the project's own folder). Move that file over `Core/Persistence/Migrations/TrackerContextModelSnapshot.cs` and delete the stray `tools/GuardianAngel.DesignTime/GuardianAngel` folder. Left there, the stray file is compiled into the design-time project next to the real one and the build fails on duplicate types.
4. `node .claude/scripts/check.cjs fast`. `MigrationTests` fail when the snapshot and the model disagree, and when rows written at `InitialCreate` don't survive the upgrade.

A migration that changes a column rebuilds the SQLite table, which is not atomic (ADR-002): generate it apart from added columns, and if it rebuilds a table other than `BabyProfiles`, drop that table's `ef_temp_` copy in `EfTrackerDbService.CreateDatabaseAsync` too.

Never edit or delete a migration that is merged: add a new one. `dotnet ef migrations list` (same two project options) shows what the snapshot knows.

### Throwaway data on Windows (#236)

How to build and start it: `docs/README.md`, Run on throwaway data.

- `-p:ThrowawayData=true` (Windows Debug only) builds a second exe whose `ApplicationId` is `guardianangel.throwaway`. MAUI names the app's data folder from the publisher name and that ID, both compiled into the assembly, so the database (`FileSystem.AppDataDirectory`), `Preferences` and `SecureStorage` move together, with no change to the storage code. The build also defines `THROWAWAY_DATA`, which adds the sample babies and vaccination records (ADR-009).
- It has its own `bin\Throwaway` and `obj\Throwaway`. Trap: MAUI's `MauiGeneratePackageAppxManifest` target doesn't list `ApplicationId` among its inputs, so changing only the ID in a shared `obj` can keep the old one, and the "throwaway" exe would open the real data. So the `CheckThrowawayDataId` target fails the build unless the compiled ID is the throwaway one, and `CheckThrowawayDataUse` rejects any other value of the property, Release, and other platforms.
- A new kind of on-device storage must stay under MAUI's app folder (`AppDataDirectory`, `Preferences`, `SecureStorage`) to be covered. Anything written to a fixed path or another system store would be shared with the real data.

### One copy at a time on Windows (#232)

- Each copy loads its data into memory once (ADR-001), so with two copies open, a later save in one could restore old values over an edit made in the other. Two copies starting on the same pending migration could also collide (ADR-002). So one copy per data folder runs: a second start opens no window, brings the open one forward and exits, before it touches the database.
- `SingleInstance` claims a named mutex whose name holds the SHA-256 of `FileSystem.AppDataDirectory`. Copies of the exe in different folders that share one database therefore see each other, and the throwaway-data build (#236), which has its own data folder, runs beside the real app. The second start passes its foreground right on (`AllowSetForegroundWindow`), sets a named auto-reset event and exits; the open copy restores its window if it is minimized and calls `SetForegroundWindow`.
- The Windows App SDK's `AppInstance` isn't used: it identifies an unpackaged app by the exe's full path, so `bin\Debug` and `bin\Release`, which share one database, would not see each other.
- The claim comes before WinUI starts, so the generated entry point is turned off (`DISABLE_XAML_GENERATED_MAIN`, Windows only) and `Platforms/Windows/Program.cs` has its own `Main`, which repeats the generated one with the claim added.
- Accepted: starting the app in the moment after its window closes, while the old process is still ending, can open nothing (the next start works). If the open copy runs as administrator, a normal start may exit without bringing it forward.

### Secrets at build time

- `.env` is for development only and is a build input only: the `GenerateBuildSecrets` target compiles its values into `BuildSecrets`. CI builds without the license on purpose, since nothing it builds ships; the Phase 8 release pipelines (#173, #178) will supply the key from GitHub Secrets to the builds they ship.
- Do not embed `.env` as an `EmbeddedResource`, and do not copy it to the output directory. Both approaches were removed due to security concerns.
- Server-side credentials never go into the client app.
- At startup, `MauiProgram` validates the registered Syncfusion key and writes the result to the debug output (Syncfusion's message when it is rejected, never the key).

### The user's API key (ADR-010)

- The user-supplied key is the one secret that is not compiled in. `IApiKeyStore` (`SecureApiKeyStore` in `Core/Storage`) keeps it in secure storage only, checks its format only, never reads it back into the UI and never logs it.
- A key the device cannot read is treated as "no key" and never deletes the stored value.
- Android keeps the secure storage file out of backups (`auto_backup_rules.xml` and `data_extraction_rules.xml`).

### Cub (Lottie)

- Cub is one generated Lottie file, `Resources/Raw/cub.json`, played through the shared `UI/Controls/CubView.cs`. `tools/cub/generate_cub.py` writes the file (run by hand, never by the build).
- The frame table in `CubView` mirrors `SEGMENTS` in the script, so the two must change together.
- `SkiaSharp.Extended.UI.Maui` targets .NET 9, so the csproj pins `Microsoft.Maui.Controls.Compatibility` explicitly (the csproj holds the current version); without it the Windows build breaks. Drop the pin once the Lottie package ships a .NET 10 build.

### Chat page

- `ChatPage` only asks the key store whether a key exists and never reads the key. The conversation is never stored.
- Replies come through `CubReplyService` (ADR-020), which calls `ICubChatClient` (ADR-017). `MainPage` passes the reply service, the personality store and the baby, filter, vaccine and catalog services to the page; the page never references `Remote/`.
- `CubReplyService` trims the history, asks for a reply, runs the code checks (`CubReplyChecks`: empty, cut off, markdown) and then the grader, and retries once with a fixed note. It returns a `CubOutcome`: `Reply` or `Declined`. `CubUnavailableException`, a grader that can't answer included, and cancellation pass through.
- The page shows a `Reply` and adds it to the history; `Declined` and a `CubUnavailableException` each show their own neutral line on the failure template, and the message never joins the history.
- The style and reply length (`CubPersonality`) are a device setting in Preferences (`ICubPersonalityStore`, like the palette), never in the database. The page reads them when a message is sent, so a change in the popup applies from the next message. `CubPersonality.FromSaved` falls back to Supportive and Balanced, each on its own, for a missing or unknown name.
- `ICubChatClient` takes the system prompt, the output-token cap, whether to think (`CubThinking`) and the turns, all built in Core (`CubGuidelines`, `CubReplyService`), and returns the reply unchecked as a `CubReply`: its trimmed text, which may be empty, and whether it was cut off at the cap. `Remote/` only fixes the model and maps to the SDK.
- The baby picker in Cub's card ("is talking about:") is read when a message is sent, so a change applies from the next message. "General advice" sends no baby data; a picked baby is turned into a `BabyChatContext` at that moment.
- The page keeps two lists: the items it shows (parent, Cub, thinking, failure) and the turns it sends (answered messages and their replies only). A message that failed is never sent again.
- Leaving the page (a pop, a pop to the tab's root, or a removal) cancels a reply still on its way, and a late reply is dropped. Opening the settings popup is a modal push and switching tabs is a replace, so neither does: the chat is still there when the parent comes back.
- The settings popup (`CubSettingsPopup`) is shown as a modal page, so `ChatPage.OnAppearing` runs again when it closes. Keep that: it is how the page picks up a key saved or removed there.
- `CubSettingsPopup` saves the style and length the moment a radio button is picked; there is no Save for them. The `RadioButton` style in `Styles.xaml` draws the circle with palette colors, so it follows the palette instead of the system accent; the radio semantics (selection, keyboard focus) stay.
- `CubSettingsPopup` shows the consent confirm before every `SaveKeyAsync`, a replace included. "Not now" returns before anything is stored. Keys saved before #96 never saw it.
- On Android the page switches the window to resize above the keyboard while it shows, and back to the default when it goes away.
- On Windows, focus returns to the message box after Send through the native control, because MAUI's `IsFocused` is stale there and `Focus()` does nothing.

### Theme

- The app is pinned to the light theme (`App.xaml.cs`, through `UserAppTheme`); the boy and girl palettes take the place of a dark mode (UI_GUIDELINES.md).
- `PaletteService` applies the palette and saves the choice in Preferences (a device UI setting, not database data). On Android it also paints the status bar in the palette's `GuardianAngelBackground` with dark icons (CommunityToolkit `StatusBar`), at window creation and after each switch, and gives each modal's own dialog window the same color and icons when it opens. It also layers the palette's theme overlay (`Platforms/Android/Resources/values/styles.xml`) over the activity's theme, from `MainActivity` each time a theme is applied and after each switch, so the native dialogs, pickers and entry underline take the palette's `PrimaryDark`.
- The Windows title bar uses the nav bar colors through a MAUI `TitleBar`.
- On Windows the window opens at 1200 x 800 device-independent units, capped to the work area of the screen it opens on (without the taskbar) and centered in it (`WinUIWindowSize`, on the `OnWindowCreated` lifecycle event). It is sized once, at creation; a size the user picks afterwards is kept while the app runs, and it isn't remembered between runs.
