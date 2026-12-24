# Current Feature Set

## Implemented:

✅ Tasks

✅ Task Completion

✅ Task Prioritization

✅ Appointment Creation

✅ Appointment Editing

✅ Appointment Locations

✅ Scheduler View

✅ Calendar Editing

✅ Real-Time Scheduler Refresh

✅ Baby Profile Management (Create, Update, Delete)

✅ Expected babies (name, due date and sex, until the parent says the baby is born) and an optional sex on every profile

✅ Dependency Injection

✅ Guid-Based IDs

✅ Companion Character

✅ Companion animations: Cub waves, dances, claps and nods (Lottie)

✅ Toast Messages confirming user actions

✅ "Talk to Cub" chat page and Cub's settings (the caregiver's own Claude API key, kept in the device's secure storage)

✅ Cub answers in the chat (Claude Haiku 5.5, on the caregiver's own key) within fixed guidelines: general tips, never a diagnosis or dosage, a firm "contact emergency services now" for emergencies. Cub knows about one baby only when the caregiver picks it; the chat is never stored

✅ Cub's personality in the chat: the caregiver picks a conversation style (Supportive, Neutral or Direct) and a reply length (Short, Balanced or Detailed) in Cub's settings. Every reply is checked before it is shown, and one that breaks the rules is never shown

✅ Linking tasks and appointments to baby profiles

✅ Filtering based upon upcoming date, priority, or specific baby profiles

✅ Local Data Persistence (EF Core + SQLite)

✅ Friendly recovery when saving or loading fails

✅ Baby Profile Page (dedicated details and navigation flow)

✅ Vaccine catalog shown read-only on the profile

✅ Per-baby vaccination records (doses given, last and next dose dates), edited from the profile

✅ Vaccine status on the profile (doses given, next dose, gentle overdue reminder)

✅ Due soon / due today tag on the dashboard baby cards and the profile's vaccine rows

✅ Seasonal vaccines (flu, COVID-19) tracked on the profile

✅ Dual UI mode: a boy / girl palette in place of light / dark mode, switched on the tab row (Windows) or the Home card (Android) and saved on the device

✅ "Last updated" date on a baby's weight and height, shown on the baby profile

✅ Screen-reader (TalkBack) names and headings

✅ Text up to 200% without clipping

✅ Toast messages read aloud by the screen reader

✅ Collapsible vaccine rows on the baby profile

## Planned Features:

App store release for mobile and desktop

User accounts and sign-in

Cloud Synchronization

Database Backup, Redundancy, and Restore

Personalized advice based on the baby's age and development stage