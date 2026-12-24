# Future features and Roadmap.

## Phase 1: CONCLUDED

UI Redesign: CONCLUDED

- Complete redesign for all pages
- Calm and Encouraging soft colors palette and theme
- Card-based, rounded corners layouts for tasks and appointments
- Companion character theme and idealization
	> Current candidates: "Buddy Bear", "Cuddly Lion Cub", "Fox", "Robot"

Design System: CONCLUDED

- Design system remap for consistent UI components and layouts
- Reusable styles, templates, and controls

Main Page: CONCLUDED
- Turn Main Page into an informative day dashboard.
- Dashboard will include Today's appointment, Baby(ies) age, Baby(ies) weight

## Phase 2: CONCLUDED

BabyModel: CONCLUDED
- New model that will serve as different profiles for different babies / children
- Initial properties:
	- Name (string), DateOfBirth (DateTime), WeightInLbs (double), HeightInFt (double), LastFeed (DateTime), LastSleep (DateTime)

Baby Profiles: CONCLUDED

- Ability to add, edit, and delete babies profiles
- Refactor Tasks and Appointments to hold an optional BabyName property, indicating which baby the task is related to 

Companion Character: CONCLUDED

- Introduce a companion character to guide and accompany users through the app
- Character will provide tips, encouragement, and feedback
- Static SVG or Lottie animations for character interactions
- Simple and short animations to avoid overwhelming users
- Reside on MainPage only (at least initially)

Toast Messages: CONCLUDED

- Implement toast messages for Task Completion, added, deleted, and appointment scheduled
- Toasts will be designed to be non-intrusive and visually appealing
- Mascot interactions will be included in toast messages for added engagement

Toast Messages for Baby Profile Management: CONCLUDED

Filters Update: CONCLUDED

---

## Phase 3: CONCLUDED

> CodeBase Refactor: CONCLUDED

- Oversized-file audit completed.
- Filtering processes split into dedicated services.
- Baby profile and checklist/calendar filtering now run through service interfaces.
- Repository-wide secret audit completed; remaining hardening follow-ups are tracked in issue #51.

> Data Persistence: CONCLUDED

- BabyModel logic has been migrated from stored Age to DateOfBirth with computed age display.
- `ITrackerDbService` defines the persistence boundary.
- `TaskListService`, `BabyProfileService` and `VaccineService` are the cache services backed by `ITrackerDbService`.
- `EfTrackerDbService` is the active EF Core + SQLite implementation.
- Database-first writes are complete: `EfTrackerDbService` commits first, `DbCommunicationException` reports database failures, and startup load failures alert the user so they can retry.
- Debug-only `SimulateDbFailure` and `ResetDatabaseOnStartup` support development-time failure testing and one-run database resets.
- Phase 3 is complete.

---

## Phase 3.5: CONCLUDED

> Folder Restructure: CONCLUDED
- Layered Structure: 
	- Core/:
		- Models/ 
			- TaskModel, AppointmentModel, BabyModel, VaccineModel, VaccinationRecordModel
		- Services/ 
			- TaskListService, BabyProfileService, BabyFilterService, TrackerDataSeeder, VaccineCatalog, VaccineService
		- Interfaces/ 
			- ITrackerDbService, IBabyProfileService, ITaskListService, IBabyFilterService, IVaccineCatalog, IVaccineService
		- Persistence/ 
			- TrackerContext, EfTrackerDbService
		- Collections/ 
			- RangeObservableCollection
		- Exceptions/ 
			- DbCommunicationException
	- UI/:
		- Pages/
			- MainPage, ChecklistPage, AddTaskPage, AddBabyPage, BabyProfilePage, AddVaccineRecordPage, CalendarPage
		- Controls/
			- CompanionView, ToastView
		- Services/ 
			- ToastService, AlertService
		- Converters/
			- AssociatedBabyNameConverter, IsAppointmentModelConverter, VaccineTagConverter
- Rest remain unchanged (App.xaml, AppShell.xaml, Resources/, etc.)

## Phase 4: CONCLUDED

> Baby Profile Page: CONCLUDED

- Baby's name as the title
- Age (computed from DateOfBirth), weight and height
- Last feed and last sleep
- A read-only Vaccines section (full catalog, "Not started", disclaimer) shipped with the catalog (#43). Vaccination records and their editor have shipped; the per-vaccine status display has shipped too (#47): a pill (Not started / X of N / Complete), the next dose date, and a gentle overdue reminder; seasonal vaccines show Not started / Current / Last: {date} (#82).
- Reads baby data only from IBabyProfileService (ADR-001/008); the Vaccines section reads the fixed catalog from IVaccineCatalog (ADR-012). The profile also reads vaccination records from IVaccineService.
- Profile Navigation: CONCLUDED
	- MainPage -> Tap Baby Profile Card -> BabyProfilePage
	- BabyProfilePage -> Tap Edit Button -> AddBabyPage

> Vaccine Catalog: CONCLUDED

- VaccineModel: 
	- Guid Id (Not Instantiated, these will be fixed and hardcoded)
	- string CvxCode
	- string Name
	- string Description
	- bool IsRecurrent (seasonal vaccine: no total, never complete)
- IVaccineCatalog: Vaccines (display order), RecurrentVaccines (seasonal, display order), GetById (looks in both lists), SourceName, SourceVersion, SourceUrl, LastReviewed
- Source: US CDC schedule 2025 (in effect under the March 2026 court stay), parent-facing CDC link, last reviewed 2026-09-28
- 10 routine entries and 2 seasonal entries (flu, COVID-19); descriptions stored with their "Helps protect against …" lead-in (final wording); RSV is described as an antibody shot
- Catalog does not touch the database, it is a static list of vaccines
- Explicit Disclaimers:
	- Vaccine catalog is for personal tracking purposes only and not a substitute for professional medical advice
	- Mention source of information (CDC, WHO, etc.) and provide links to official resources

> Vaccination Records: CONCLUDED

- VaccinationRecordModel:
	- Guid Id
	- Guid BabyId
	- Guid VaccineId
	- int? TotalDoses (empty for a seasonal vaccine)
	- int CompletedDoses
	- DateTime? LastAdministered
	- DateTime? NextDose
	- Bool IsOverdue => Computed property: NextDose is before today and the record is not complete
	- Bool IsCompleted => Computed property based on CompletedDoses and TotalDoses (false without a total)
	- Bool IsDueToday => Computed property: NextDose is today and the record is not complete
	- Bool IsDueSoon => Computed property: NextDose is 1 to 14 days away and the record is not complete (due today is not due soon)
	- Bool IsCurrent => Computed property: a seasonal record (no total) with at least one shot, the last one less than 12 months ago (CurrentWindowMonths = 12), and no next dose due yet (none set, or still ahead; due today is not current). A date rule, not "up to date"
- IVaccineService
- VaccineService:
	- cache service and single source of truth for vaccination records
	- Handles vaccination records for each baby profile
- At most one vaccination record per baby per vaccine (unique (BabyId, VaccineId) index)
- Deleting Baby Profile deletes all associated vaccination records (No orphaned records)
- SQLite: entity mapping plus EF Core integration. The strategy then was `EnsureCreated`, and the new table reached existing databases through one debug reset run; EF Core migrations replaced it in #76 (ADR-002).

> AddVaccineRecordPage: CONCLUDED

- Opened by tapping a vaccine row in the profile's Vaccines section.
- Creates a record for a "Not started" vaccine, or edits an existing one; a record can also be removed, with a confirmation.
- Fields: total doses (depends on the brand), completed doses, last applied date, next dose date. A seasonal vaccine has no total; see #82.
- Total and completed doses use -/+ counters.
- Last dose date is required once a dose is given (pre-filled, and follows new doses).
- Next dose date is optional, and dropped when the record is complete.
- Footer disclaimer.

> Phase 4 Cleanup: CONCLUDED

- Documentation updates: ROADMAP, FeaturesSet, ARCHITECTURE_DESIGN, CURRENT_STATE, AI_CONTEXT (done)
- Decisions ammendments (done):
	- ADR-001: IVaccineService is the single owner of vaccination records.
	- ADR-004: AddVaccineRecordPage is the single record editor; BabyProfilePage is the entry point.
	- ADR-006: add IVaccineCatalog as an example. (done)
	- ADR-008: add IVaccineService as a cache service.
- Wording review (disclaimer, overdue label, empty states, vaccine descriptions) against UI_GUIDELINES.md using ux-design skill. Done; the catalog descriptions are final.
- Re-verify the vaccine catalog and the disclaimer's schedule version after the First Circuit rules on the stayed January 2026 CDC schedule. Moved to #79.
- Backlog issues for the epic's out-of-scope items and any annotated follow-ups. Done: Backlog Implementations (#80) holds Due soon tag (#81) and Recurring vaccines: flu, COVID (#82).
- Not planned: combination vaccines, reminders and notifications, a suggested next dose, non-US schedules.
- Task-card icon buttons (edit and delete) and a delete confirmation for tasks and appointments.

---

## Backlog Implementations (#80) CONCLUDED

> Due soon tag: CONCLUDED (#81)

- Dashboard baby cards show a tag under the age: "Due today: {vaccine}" or "Due soon: {vaccine}"; for several vaccines, "{label}: N vaccines · check baby profile"
- Due today wins over due soon. Overdue never shows on the dashboard; it stays a gentle reminder on the profile
- Profile vaccine rows: a due soon row reads "Next dose: {date}" followed by a "Due soon" pill; due today shows "Due today" with no pill
- Due soon means the next dose is 1 to 14 days away (DueSoonWindowDays = 14) and the record is not complete; computed, never stored

> Recurring vaccines: flu, COVID (#82): CONCLUDED

- Second catalog list: IVaccineCatalog.RecurrentVaccines holds Flu (Influenza, CVX 88) and COVID-19 (CVX 213), flagged IsRecurrent; Vaccines stays the 10 routine entries and GetById looks in both
- Same source as the routine list (US CDC 2025 schedule): flu is routine yearly from 6 months, COVID-19 is shared clinical decision-making from 6 months
- TotalDoses is optional (empty for a seasonal record), so a seasonal record is never complete
- "Current" (IsCurrent): at least one shot, the last one less than 12 months ago, and no next dose due yet. A date rule, not "up to date"; the profile says so in a caption above "Last reviewed"
- Profile: a "Seasonal vaccines" sub-section inside the Vaccines card; pill reads "Not started", a green "Current", or "Last: {date}"
- AddVaccineRecordPage for a seasonal vaccine: no total counter or brand note, "Doses given" capped at 30, next dose date always available, no "all doses given" state, saved with no total
- Schema change reached existing databases through one debug reset (EnsureCreated; migrations are #76)

---

## Phase 5: CONCLUDED

Epic: Issue #92. Sub-phases run in order, one issue and one PR each.

> 5.1 Dual UI mode (Issue #93): CONCLUDED

- Instead of regular light / dark mode, the app features a boy / girl palette; the app stays pinned to the light theme
- Two palette dictionaries with identical keys: `BoyPalette` (the previous look, the default) and `GirlPalette` (soft pink, rose and plum); `Colors.xaml` keeps the shared neutrals
- `PaletteStyle` enum (Boy, Girl) and `PaletteService` swap the palette at runtime; the choice is saved in Preferences, with no database change
- A switch on the tab row (Off = Boy / On = Girl) with a boy and a girl symbol icon, on Windows, and at the top right of the Home greeting card on Android (#175). The saved palette applies on every platform
- Buttons use the firmer `PrimaryDark` fill so white text reaches 4.5:1; the edit and trash icons have one SVG per palette

> 5.2 Companion animations (Issue #94): CONCLUDED

- Cub is now a Lottie animation: one file, `Resources/Raw/cub.json`, holds four animations back to back (wave, clap, dance, nod), each starting and ending on the rest pose. It replaces the static `companion_cub.png`, and Cub was redrawn from the original SVG with arms added
- The file is generated by `tools/cub/generate_cub.py` (run by hand, never by the build); `tools/cub/preview.html` previews it in a browser
- `CubView` (`UI/Controls/`) is the shared control that plays one animation at a time (`CubAnimation`: Wave, Clap, Dance, Nod); both `CompanionView` and `ToastView` use it
- Companion card: Cub waves each time MainPage appears (after a short delay) and when tapped, and dances on "Tell me something". The 5-minute automatic tip and the whole-badge transform animations were removed
- Toasts: Cub claps for a completed task and for a vaccination record that just became complete (new `ToastKind.VaccineRecordCompleted`), nods for adds and updates, and stays still for removals. The toast badge grew from 40 to 64
- Reduced-motion handling was left out on purpose (owner decision)

> 5.3 AI groundwork (Issue #95): CONCLUDED

- Groundwork for the companion AI agent, the way Phase 3 prepared the app for data persistence. No AI call and no key handling
- ADRs for the off-device data path, the user-supplied key and the root-level `Remote/` folder (off-device implementations only; contracts stay in `Core/Interfaces`)
- CommunityToolkit.Maui and the official `Anthropic` C# SDK are added, and the app is built for Windows and Android
- A baby's weight and height each get a "last updated" date, stamped when that value changes and shown on the baby profile, so the agent can later tell how fresh they are. A new profile gets a date only for a value that was entered; profiles that already exist get none
- 0 means "not measured" and has no date; weight and height are rounded to two decimals; AddBabyPage rejects a weight above 300 lbs or a height above 10 ft (typo ceilings only)
- Schema change reached existing databases through one debug reset (EnsureCreated; migrations are #76)
- Replaces "Companion customization", which was dropped (appearance options cost more than they give caregivers)

> 5.4 Chat page and Cub settings (Issue #100): CONCLUDED

- A "Talk to Cub" button on the companion card, beside "Tell me something", opens the chat
- `ChatPage` is a pushed page (ADR-016) with Cub (still, no animation) and a settings gear in its header. With no key it shows a gentle setup state ("Cub needs a key to chat" and "Add my key"). With a key it shows the conversation (the user's messages as right-aligned bubbles), a message box with Send, and a fixed "not medical advice" line under it. The conversation lives in the page and is never stored
- The gear opens a small settings popup (the app's first CommunityToolkit.Maui popup) where the user enters, replaces or removes their own API key (Claude only for now; there is no backend holding a key). The key is typed in plain text and only its format is checked (no network call); a bad format shows an inline hint. After saving, only a read-only "Key safely stored" line shows, and the key is never shown again. Replace and Remove ask for a confirmation; Replace keeps the old key until a new one is saved
- `IApiKeyStore` / `SecureApiKeyStore` (`Core/Storage`) keep the key in the device's secure storage only. A save is read back and a failure throws `KeyStorageException`; a key the device cannot read right now is treated as "no key" and is not removed
- On Android, the secure storage file is kept out of Auto Backup and device transfers (the database is still backed up)
- Nothing replies and there is no AI call yet; the reply arrives with 5.5
- The "Tell me something" tip button stays. It and the chat are completely separate

> 5.5 Companion AI agent (Issue #96): CONCLUDED

- Introduce an AI agent for the companion character to provide personalized tips and answer basic questions. Cub is the agent
- The Claude client lives in `Remote/`, behind a contract in `Core/Interfaces`
- Enforce well rounded and structured guidelines for AI agent, this is not a doctor or therapist
- The conversation is not kept after the chat closes, and Cub replies in the language the user writes in
- The AI is optional: the app stays fully usable offline and without a key
- Cub answers with Claude Haiku 5.5 (one fixed model), in whole replies of at most 400 tokens (#97 ties the cap to the reply length the caregiver picks); the last 20 turns are sent, starting with the caregiver's
- The rules are fixed in `Core` (`CubGuidelines`): the owner's baseline (never negative, not medical advice with a nudge to the pediatrician, on topic) plus a firm "contact emergency services now", no diagnosis, dosage or delaying care, kindness for the parent, no judgement on parenting choices, and vaccines following the schedule and the pediatrician. They are checked by hand with `CUB_GUIDELINES_CHECKLIST.md`
- A baby picker in Cub's card on the chat ("Cub is talking about: …"): "General advice" by default, or one baby, which shares its name, sex, age (marked "not born yet" for an expected baby), height and weight (each with its date state) and a vaccine summary. Cub may then use the baby's name; otherwise it says "your baby" or "the little one". The birth date, last feed and last sleep are never shared
- Every key save first shows a consent confirm listing what is sent; "Not now" stores nothing. Keys saved before #96 never saw it (left to the owner)
- A failed reply shows one neutral inline line, not an alert and not in Cub's voice. Decisions recorded in ADR-019

> 5.6 Companion personality (Issue #97): CONCLUDED

- Allow user to minimally adjust how Cub talks: conversational style (supportive, neutral, direct) and verbosity, in the settings popup
- In the gear popup: "Conversation style" (Supportive, the default, Neutral or Direct) and "Reply length" (Short, Balanced, the default, or Detailed), saved on the device as soon as they are picked. They shape the chat replies only; tips, toasts and animations don't change
- Each length has its own cap: 250, 400 or 700 output tokens
- A sanity layer checks every reply before it is shown: code checks (empty, cut off, markdown), then a Haiku grader that must answer PASS. A failed reply is retried once with a fixed note; if the retry fails too, a neutral line says "Cub couldn't find a good answer to that. Try asking another way." A grader that can't answer shows the usual failure line. Decisions recorded in ADR-020

---

## Phase 6: Release-safe data (Epic #166) CONCLUDED

> Goal of Phases 6 to 8: a first public release (v1.0) on Android and Windows that a caregiver can install from a store, with data that survives updates. iOS follows in v1.1.
> Phase 6 comes first: once real users hold data, every schema change without migrations wipes it.

> 6.1 Adopt EF Core migrations (Issue #76): CONCLUDED

- `InitialCreate` and `Database.Migrate`; `ResetDatabaseOnStartup` keeps working

> 6.2 Remove unused and stale package references (Issue #169): CONCLUDED

- Drop `Microsoft.Extensions.AI` (unused) and re-check the `Microsoft.Maui.Controls.Compatibility` pin: the package is gone; the pin stays because `SkiaSharp.Extended.UI.Maui` still has no .NET 10 build (checked 2026-11-16)

---

## Phase 7: Mobile ready (Epic #167) CONCLUDED

> 7.1 CI builds the mobile targets (Issue #71): CONCLUDED

- Android on every pull request for v1.0 (CI already builds Windows); iOS and Mac Catalyst in v1.1

> 7.2 Mobile UI/UX polish (Issue #72): CONCLUDED

- 7.2a Known fixes (Issue #175): CONCLUDED: resume refresh, the priority counter, the palette switch on mobile, the status bar, chat picker clipping, 48 dp targets
- 7.2b Phone-width audit (Issue #176): CONCLUDED: every page checked with the ux-design skill
- 7.2c Accessibility pass (Issue #177): CONCLUDED: TalkBack and large fonts
- The audit findings the owner deferred from 7.2b shipped as Issues #191 to #197: Home focus after Add baby (#191), more room for the checklist task title (#192), 48 dp scheduler header controls and palette colours (#193), a compact header on modal pages (#194), Android dialogs and pickers in the palette (#195), collapsible vaccine rows on the baby profile (#196), and the tab bar hidden on pushed pages (#197)

> 7.3 Dependency sort-out (Issue #205): CONCLUDED

- CommunityToolkit.Maui 16; the .NET 11 majors (EF tools, Logging.Debug, MAUI Controls) are declined with a Dependabot ignore rule until the move to .NET 11 after v1.0 (Issue #211); `windows-build` restores and builds only the Windows target (the `maui-windows` install still pulls the mobile packs)

---

## Phase 8: Release and distribution (Epic #168)

> 8.1 App identity (Issue #170):

- The application ID (final before the first Play upload), the name, icon and splash, the Windows publisher display name, and a versioning scheme (written in `docs/README.md` › Versioning). The Windows `Publisher` and Store identity name come from the Partner Center reservation and move to 8.6

> 8.2 Privacy policy and store declarations (Issue #171):

- The policy at a public URL, linked in the app; Google Play Data safety and the health-apps declaration; the Microsoft Store privacy answers

> 8.3 Cub real-key checklist run (Issue #172):

- All 22 rows. Cub's AI ships in v1.0, with the user's own key, if the run passes; otherwise the chat is hidden behind a flag for v1.0

> 8.4 Vaccine catalog re-verify (Issue #79):

- A release check, run right before 8.7: the catalog and the disclaimer's schedule version

> 8.5 Signed Android pipeline and Google Play beta (Issue #173):

- A tag builds a signed AAB, with the versions computed from the tag (`docs/README.md` › Versioning); internal testing, then the closed test (currently 12 testers for 14 days for new personal accounts; recheck the rule)
- Google Play is the only Android channel: no direct APK

> 8.6 Windows release (Issue #178):

- MSIX packaging (today `WindowsPackageType` is `None`), the Partner Center account, a Microsoft Store build and a signed GitHub download from the same tag, Store certification, and smoke and upgrade tests
- The Windows `Publisher` (`CN=…`) and the Store identity name from the Partner Center reservation; `PublisherDisplayName` must match the Partner Center publisher name (`Matheus Castro`); and the Start-menu icon check (an unpackaged build has no tile)
- The signing format and the certificate for the download are open on #178
- Nothing shows while the app starts on Windows: measure startup on the MSIX build first, then choose what to show (#233)

> 8.7 Store listings and v1.0 (Issue #174):

- The Google Play and Microsoft Store listings, content ratings, the rollout, and the README install section

> Order: 6.1 and 6.2 come first, then 7.1, 7.2 and 7.3. 8.1, 8.2 and 8.3 don't depend on Phases 6 and 7 and can run in between. 8.5 and 8.6 run side by side, then 8.4 and 8.7.

---

## Phase 9:

> Authentication and User Accounts:

- Implement user authentication and account management features
- Allow users to create accounts, log in, and manage their profiles
- Ensure secure handling of user credentials and sensitive information

> Cloud Synchronization:

- Implement cloud synchronization for tasks and appointments
- Allow users to sync data across multiple devices
- Ensure data security and privacy during synchronization
- Azure is the preferred cloud provider for this feature

> Database Backup and Restore:

- Implement backup and restore functionality for local data
- Allow users to create backups of their data and restore them when needed
- Ensure backup files are secure and easily accessible
---

## Phase 10:

> Advanced AI Features:

- Personalized advice based on their baby's age and development stage
- Introduce machine learning algorithms to provide insights and recommendations based on user data
- Ensure AI features are safe, reliable, and adhere to privacy regulations