# UI_GUIDELINES.md

## Purpose

This document defines the user interface and experience guardrails for GuardianAngel.

Its purpose is to keep the product aligned with the project vision: 

a warm, encouraging, offline-first parenting companion that helps caregivers manage routines, appointments, and baby-care tasks without feeling overwhelmed.

These guidelines apply to all screens, components, flows, and future redesigns across the app.

---

## Product Identity

GuardianAngel is not a generic productivity tool, enterprise dashboard, or clinical application.

It should feel like a Parenting Companion.

### Desired experience

- Warm
- Calm
- Supportive
- Encouraging
- Low stress
- Family-oriented
- Friendly

### Avoid

- Corporate or cold visual language
- Dense productivity dashboards
- Clinical or intimidating interfaces
- Generic task management aesthetics
- Anything that feels overly technical or transactional

The app should make caregivers feel supported, reassured, and capable—not rushed, judged, or distracted.

---

## Core Experience Principles

### 1. Warm First

The interface should feel welcoming and emotionally safe.

Favor:

- Rounded corners and soft shapes
- Friendly visual language
- Soft contrast and approachable surfaces
- Encouraging copy and tone

Avoid:

- Sharp edges or harsh visual styling
- Cold, sterile UI patterns
- Heavy or overly technical UI treatments

---

### 2. Calm First

The interface should reduce stress and help users focus on what matters.

Favor:

- Comfortable spacing
- Clear hierarchy
- Minimal clutter
- Focused screens
- Breathing room between content blocks

Avoid:

- Dense layouts
- Too many controls in one screen
- Visual noise
- Overcrowded forms and cards

---

### 3. Encouragement First

The app should celebrate progress, completion, and momentum.

Favor:

- Positive feedback after task completion
- Friendly reminders and subtle encouragement
- Task states that feel rewarding and manageable
- Gentle messaging that reduces guilt

Avoid:

- Punitive language
- Harsh warnings
- Overly intense alerts
- Shaming or guilt-based UX patterns

---

### 4. simplicity First

Navigation and interactions should feel obvious and easy to learn.

Favor:

- Clear labels
- Predictable flows
- Obvious primary actions
- Minimal cognitive effort
- One clear path per task

Avoid:

- Hidden actions
- Deep navigation chains
- Unclear entry points
- Too many competing focus elements

---

## Visual Design Direction

### Color palette

The app should use a soft, family-friendly, encouraging palette.

Preferred directions:

- Soft blues
- Pastel greens
- Warm creams
- Gentle accent tones
- Light neutrals with comfortable contrast

The app has two palettes in place of a light / dark mode, and both follow these directions:

- Boy (default): the soft blues, greens and creams above
- Girl: soft pink, rose and plum, with rose standing in for red
- Success stays green in both palettes
- Buttons fill with the firmer `PrimaryDark` so white button text reaches 4.5:1 contrast; the soft primary stays elsewhere
- Typed text uses `GuardianAngelText`; placeholders, secondary text and unselected tabs use `GuardianAngelMuted`. Both are set per palette to keep text at 4.5:1 contrast. A disabled state may stay grey
- On Android the native date and time dialogs, the focused entry underline and cursor, and the buttons of the native alert, action-sheet (the baby filter and select sheets) and picker (Chat's baby picker) dialogs take the palette's `PrimaryDark` as their accent, through a theme overlay per palette (`Platforms/Android/Resources/values/styles.xml`), and follow a switch; one already on screen keeps its color until its page is rebuilt (a modal when it is reopened, a tab page when the app restarts). They stay native, with the system font and shape

Avoid:

- Harsh reds used as primary colors
- Aggressive contrast ratios
- Corporate grayscale palettes
- Dark, heavy themes that feel serious or stressful

Color usage should support accessibility and emotional comfort while remaining visually consistent across screens.

---

### Typography

Typography should feel readable, familiar, and reassuring.

Favor:

- Clear hierarchy
- Comfortable text sizes
- Strong readability
- Consistent weights and spacing
- Friendly, approachable type choices

Avoid:

- Tiny text
- Excessive font variety
- Dense paragraph blocks
- Highly stylized or decorative type that hurts readability

---

### Layout and structure

Favor:

- Card-based layouts
- Rounded containers
- Flexible spacing systems
- Clear grouping of related information
- Logical screen composition

The app should use generous whitespace to create clarity and calm.

On a wide window the content stays in a centred column: Home, Baby Profile, the three forms (Add task's Cancel and Save row too) and Chat are at most 760 wide, and the Checklist's list 750.

Avoid:

- Cramped lists
- Overly dense content blocks
- Flat abstract layouts with no visual rhythm
- Too much decoration without meaning

---

## Screen Priorities

### Dashboard

Purpose: reassure the user and give quick situational awareness.

Should answer:

- What does my day look like?
- What is most important now?
- What can I do next?

The dashboard should feel supportive and informative, not overloaded.

The greeting is the card's headline and follows the hour: "Good morning" (05:00–11:59), "Good afternoon" (12:00–17:59) or "Good evening" (18:00–04:59). On Android the greeting card carries the boy / girl palette switch at its top right, beside the greeting, and when a word of the greeting would not fit beside it (large text) the greeting takes its own full-width row under the switch; on Windows the switch stays on the tab row. The dashboard refreshes when it appears and when the app comes back from the background, so the greeting, the week count, the ages and the vaccine tags are never stale. The baby list itself is redrawn only when the day has changed since it was drawn, so it doesn't blink on return.

The greeting wraps instead of truncating, so it is never cut off on a phone. The three stat tiles read Week, Tasks and Babies over one short line: "Nothing planned" or "{n} planned", "None yet" or "{n} done", "None yet", "1 baby" or "{n} babies". The tiles sit side by side; when a title would not fit its column (a narrow phone or large text) they become three full-width rows, emoji on the left. Android is locked to portrait: the lock is set on the app's only Android activity, so it covers the whole app on every Android device, and a landscape phone would leave too little height for the lists and forms (#176). One exception: Android 16 ignores the lock on large screens (sw600dp and up) for apps that target API 36.

A baby card shows the name, the age (for an expected baby, the time to or since the due date), a weight pill, height, last feed and last sleep, and "View profile". For an expected baby the pill, height, feed and sleep are hidden. For a born baby with no weight the pill is hidden, and a missing height reads "Not recorded", never "0 ft". Sex is not shown on Home.

Each baby card can carry one gentle vaccine tag under the age: "Due today: {vaccine}" or "Due soon: {vaccine}". Due today wins over due soon. For several vaccines the tag reads "{label}: N vaccines · check baby profile". Overdue never shows on the dashboard (it stays a gentle reminder on the profile). The tag is spelled out in words, never color alone, and uses the soft blue DueTag style with no alarm styling.

---

### Checklist

Purpose: help users complete tasks with low friction.

Should answer:

- What needs my attention?
- What is finished?
- What is next?

Checklist items should be easy to scan, easy to complete, and visually calm.

With "Upcoming first" on, the list reads in three groups: open appointments dated today or later (by date, then start time, then priority), then tasks by priority, then past or completed appointments, most recent first. "Past" is by day, so today's appointments stay upcoming until the day is over.

A refresh changes only the cards that changed, matched by Id, so after an add, an edit or a delete the list stays where the user scrolled to. On Windows a sort switch refills the list from the top instead, so the switch stays in view. A card has no selected state. A new card is drawn narrow or wide from the list's width (the window's before the list has one), so it is in its final layout on first showing at the default text size; with large text a card can still move what sits beside its title once it has been measured.

Unchecking a task or appointment is animated over its done box (`UndoMark`, about 420 ms): the check mark turns into an "x", holds, then the box pops away and leaves the empty box. On Android the box keeps its check mark until the change is saved, then the motion starts. It is drawn in the checkbox's own palette color, never red, and only for the parent's own tap: scrolling, a refresh or reopening the page never plays it. Checking keeps each platform's own animation.

Edit and delete are 48x48 icon buttons with screen-reader labels. Deleting a task or appointment asks first. On a narrow card (a phone: less than 280 dp left for the title with all three beside it) the done box stays beside the title and edit and delete move onto the priority chip row, right-aligned with an 8 dp gap; on a wide card (a Windows window) all three sit beside the title. With large text, whatever sits beside the title drops under it when a word would not fit.

The filter row (two switches and the baby button) wraps instead of using fixed columns, so no switch draws over the next label at any width. On Windows a handler (`WinUITapTargets`) sizes every native switch and checkbox to a 49x49 DIP hit area, one over the 48 minimum so pixel snapping at fractional display scales can not take it under, and centres the checkbox glyph.

The title block and the filter card are the list's header: they scroll away with it, so a short phone gives the cards the whole height, and Add task stays pinned under the list. A task that is not an appointment shows no date row; an appointment without a location shows no separator after the time. The invisible switches keep a near-zero opacity on Android (0.01, not 0) so TalkBack can still reach them.

---

### Calendar

Purpose: provide clarity around appointments and schedule rhythm.

Should answer:

- When is everything happening?
- What is upcoming?
- What is available or free?

Calendar views should prioritize readability and schedule awareness without becoming visually heavy.

The week starts on the first day of the device's culture, the same as Home's week count.

The baby filter sits on the title row, to the right of the left-aligned title, so the time grid keeps its height on a short phone. On Android one tap on an appointment opens its editor; double tap works everywhere and, on an empty slot, adds a care moment.

The scheduler's own arrows and Today button are hidden (35x32 dp, under the 48 dp minimum); the header template holds our own Previous week, Today and Next week buttons, each at least 48x48 dp with a screen-reader name, in `PrimaryDark` on the `GuardianAngelSurface` header with the date text in `GuardianAngelText`. The today circle and the selected cell's border are `PrimaryDark`, the circle with a white numeral; appointments are a `GuardianAngelAccent` block with a `GuardianAngelText` label. The Calendar opens on the current week, starting 75 minutes before the current time so the current hour's label and anything under way stay in view (never before midnight of the same day), and Today returns there (#231). The page applies these colours each time it appears and, while it is shown, on a palette switch (on Windows the switch sits on the tab row, beside the Calendar).

---

### Baby Profile

Purpose: give a calm, at-a-glance picture of one baby.

Should answer:

- How is my baby doing?
- What happened last (feed, sleep), and how are they growing?
- Which vaccines are on the schedule, and how far along is each one?

The profile is read-only. Editing routes to AddBabyPage (ADR-004), vaccine records route to AddVaccineRecordPage (row tap or the pencil icon), and the profile is a pushed page with a back arrow (ADR-016). While a form over the profile is closing, Back does nothing, so a second Back can't close the profile under it. A pushed page (the profile and Chat) hides the Shell tab bar so nothing sits above the keyboard or the content; Windows keeps its top tab row, which also holds the palette switch (#197).

The header reads the age under the name, with the sex before it when known ("Girl · 3 months old"). For an expected baby the Growth and Feeding & sleep cards are hidden; Vaccines stays for every baby. A weight or height that was never entered reads "Not recorded".

Under each Growth value that has a date, a CaptionText line reads "Updated {date}" (the year shows only when it isn't this year). A value with no date shows nothing. The wording is neutral, with no staleness styling.

Each vaccine row starts collapsed: the name, the pencil, a chevron and the status pill, plus the status line (next dose, due today, overdue, or the due soon date and pill) when there is one. The chevron is a 48x48 icon button after the pencil in the palette's mid-tone; it shows or hides the vaccine's description and turns to point up while the description is open, and its screen-reader label reads "Show about {name}" or "Hide about {name}". The open state is view-only and not remembered: every row is collapsed again each time the page appears. The row tap and the pencil still open the record, and the chevron does not.

Vaccine status is always spelled out, never shown by color alone. Overdue is a gentle reminder with no alarm styling. A due soon vaccine shows a "Due soon" pill after the "Next dose" date; due today shows "Due today" with no pill. Complete uses Success with PrimaryDarkText because caption text is too faint on green. A due soon row's date and pill wrap onto the next line, and a vaccine row whose name would break mid-word moves its status pill under the name.

Seasonal vaccines (flu, COVID-19) sit in their own sub-section inside the Vaccines card, below the routine list, with the same row layout. They are never complete, so their pill reads "Not started", a green "Current" (same Success styling as Complete), or "Last: {date}". "Current" is a date rule (a shot in the last 12 months, next dose not due yet), so a caption above "Last reviewed" says it doesn't mean the baby is up to date and points to the pediatrician.

---

### Chat with Cub

Purpose: an optional place to ask Cub about everyday baby care.

Should answer:

- Can I ask Cub something right now?
- What do I need to set up first?
- Is this medical advice? (No: a fixed line under the message box says so and points to the pediatrician.)

With no key saved, the page shows a gentle setup state, never an error. The chat looks like the rest of the app (cards, Cub, warm copy), not an AI console.

Cub's card reads "Cub – is talking about: [picker]" over its tagline, "Here for everyday tips and a kind word." The picker offers "General advice" (the default) or one baby by name, and its screen-reader hint is "Which baby Cub can know about" (a Hint, never a Description, on a picker). It sits in the same field box as the pickers on AddBabyPage (GuardianAngelSurfaceAlt fill, GuardianAngelBorder stroke, RoundRectangle 12, at least 48 high) with its text in GuardianAngelText. When that first line doesn't fit (a phone), the box moves onto its own line under it, and a name longer than the line is cut short inside the box instead of running past the card. With large text, when the picker box alone is wider than the space beside Cub and the gear, the whole line moves under them across the card. The page scrolls when the card, the message box and the disclaimer together are taller than the screen. Without a key there is nothing to pick, so the first line is just "Cub". The parent's messages are on the right (GuardianAngelSecondary, RoundRectangle 18,18,18,6) and Cub's replies on the left (GuardianAngelSurface, RoundRectangle 18,18,6,18), both in PrimaryDarkText, with 16 of space between messages; screen readers hear "You said: …" and "Cub said: …". While a reply is on its way, "Cub is thinking…" shows on the left, with a small activity indicator beside it that is not read out, and Send waits.

When Cub can't answer, one neutral line takes the thinking line's place: "Cub couldn't answer just now. Check your connection and key, then try again." It is not an alert and not in Cub's voice (ADR-013), and the rest of the app keeps working. When every reply Cub wrote failed the checks (ADR-020), the same kind of line says "Cub couldn't find a good answer to that. Try asking another way."

Settings live behind the gear in a small popup. A saved key is never shown again: only a "Key safely stored" line remains. A mistyped key gets a calm inline hint, not an alert. Replace and Remove ask first. Under the key, "Conversation style" (Supportive, Neutral, Direct) and "Reply length" (Short, Balanced, Detailed) are radio buttons, saved the moment one is picked; they wrap on a narrow phone. The circles are drawn in the palette (a PrimaryDark dot and ring when picked, a GuardianAngelMuted ring when not), so the dot, not only the color, shows the choice.

Every key save, a replace included, first shows a neutral confirm, "Before Cub can chat", that lists what goes to Anthropic: the messages in the chat and, if a baby is picked, their name, sex, age, height, weight and vaccines. It also says feeds and sleeps are never sent, that Anthropic bills the key for each message (Cub's reply and a quick check of it), and that the chat isn't kept. "Save key" stores the key: the key leaves the entry at once, the Save button turns into the ring and check mark, and the popup closes. "Not now" stores nothing and leaves the popup as it was. Like the failure line, it is in the app's voice, not Cub's (ADR-013).

---

### Add and Edit Experience

Purpose: enable fast, low-stress data entry.

Should answer:

- What information do I need right now?
- What is the fastest path to saving this task or appointment?

The add/edit flow should be direct, streamlined, and supportive.

Each modal opens with a compact header: the title (`PageTitle`) and one encouraging caption (`CaptionText`) on the page background, with no card, scrolling away with the form. Modals keep clear of the system bars (`SafeAreaEdges`), so scrolled content stops below the status bar and above the navigation bar.

Add task pins Cancel and Save under the scrolling form, so they are in view when it opens and above the keyboard (the page resizes for the keyboard on Android). A date field fills its whole border, so a tap on the field (outside its thin padding) opens the date dialog. Name and task text start with a capital letter on the keyboard.

When a save goes through, the Save or Update button narrows into a round PrimaryDark ring, a check mark is drawn inside, and the form closes; the toast follows. The button takes no second tap meanwhile (nor does the vaccine form's "Remove record"), and Cancel or Back still close the form once. With system animations off the mark is not drawn and the form closes at once.

A date field always holds a date: on Windows, clicking the selected day again keeps it (`WinUIDatePicker`). A form saved with a date missing, or an appointment with a time missing, shows an alert and keeps what was entered.

The Add task form asks, in this order, for the task name, the description, "Appointment" (ticking it reveals the date, start, end and location directly under it), "Baby (optional)" and priority; adding and editing share it. Appointment stays visible without scrolling when the form opens at the Windows opening size.

The baby form asks, in this order, for the name, "Not born yet", the date, sex ("Girl", "Boy" or "Not known yet", the default, never required), weight and height, last feed and last sleep. With "Not born yet" ticked the date is labelled "Due date" (the screen reader's hint follows), and weight, height, last feed and last sleep are hidden and saved empty; the date and what was typed are kept while the box changes. A baby stays expected, past the due date too, until the parent unticks it. A born baby can't be saved with a date still ahead: "That date is still ahead" asks for the birth day or the tick. Weight and height may stay empty, with "No measurements yet? You can add them later." under them; last feed and last sleep keep their prefilled times.

Favor:

- Minimal steps
- Clear labels
- Helpful defaults
- Strong visual grouping
- Direct actions

Avoid:

- Overly complex forms
- Multiple unnecessary questions
- Interruptive validation moments
- Jarring transitions

---

## Interaction Patterns

### Task and appointment actions

Actions should feel reliable and encouraging.

Favor:

- Clear primary actions
- Distinct but subtle secondary actions
- Quick completion patterns
- Positive feedback after success

Avoid:

- Disturbing or loud confirmation flows
- Excessive modal interruption
- Overly aggressive animations
- Unclear edit or delete pathways

---

### Companion alignment

Future companion features should feel helpful, gentle, and supportive.

The companion acts as a guide or cheerleader. The chat is opt-in: Cub never opens it, prompts for it, or interrupts with it.

Characteristics to favor:

- Helpful nudges
- Encouraging tone
- Light and appropriate presence
- Context-aware support

Avoid:

- Loud behavior
- Over-animated distraction
- Annoying reminders
- A companion that overwhelms the interface or steals attention

The mascot or companion should support the experience, not dominate it.

Cub has four short animations: wave, clap, dance and nod. Each plays once and never loops.

- Wave: when MainPage appears and when Cub is tapped
- Dance: when the user asks for a tip ("Tell me something")
- Clap: in the toast for a completed task or a vaccination record that just became complete, and when the API key is saved
- Nod: in the toast for an add or an update, and when the API key is removed
- Cub stays still in removal toasts (the API key is the exception: its removal toast nods)
- Cub stays still in the chat page header

---

### Toasts and feedback

Feedback should be gentle and situationally appropriate.

Favor:

- Brief success toasts
- Friendly completion language
- Non-intrusive design
- Companion-themed reinforcement where relevant
- Cub claps for a completion, nods for an add or update, and stays still for a removal (the API key is the exception: Cub claps when it is saved and nods when it is removed)

Avoid:

- Persistent, blocking messages (failures the user must acknowledge use AlertService instead, ADR-013)
- Repetitive or noisy implementations
- Overly dramatic success states

---

### Motion and press feedback

Everything that can be tapped answers the touch. A button or icon button, the Calendar's arrows and Today included, fades while it is held and, on Windows, more lightly while the pointer is over it. A baby card and a vaccine row do the same (`PressFeedback`), and return to normal when the finger lifts or drags off, or when a scroll takes the touch over. Only opacity changes, so both palettes keep their colors. The buttons inside a card work as before.

Motion is short (about 80-420 ms; Cub's own animations run longer) and calm. It confirms the parent's own action or Cub's greeting, and nothing replays it when a list item is recycled or a page refreshes: a page that opens shows the end state at once.

- On Windows a form fades and rises into place, and fades and sinks as it closes (`ModalGuard`). Android keeps its own slide.
- The drawn switches slide their thumb (`SwitchThumb`).
- A save that went through turns its Save or Update button into a ring with a check mark before the form closes (`SavedMark`, about 400 ms): the three forms and Cub's settings popup. A validation message, a failed save, "Not now" and "Remove record" never play it.
- A vaccine's description opens and closes with the chevron turning; a second tap mid-motion reverses it.
- Chat's thinking line has a small spinner beside it, the one thing that loops, while a reply is awaited.

With the system's animations off (Windows "Animation effects", Android's animator duration scale), all of this, the toasts and Cub jump to the end state, and the spinner is not shown. The Save mark and the undo are not drawn then, and on Android a form closes without its slide.

---

### Medical reference content

Vaccine information is reference data for personal tracking, not medical advice.

Favor:

- A visible disclaimer that names the source and version and points to the pediatrician
- A link to the official source
- Plain language
- Gentle reminders for anything due (for example "Due since May 3 · check with your pediatrician")

Avoid:

- Red, alarming, or urgent styling
- Wording that diagnoses, prescribes, or implies the app knows what a specific baby needs
- Guilt about missed or late doses

---

## Design System Guidance

Reusable styling is centralized in `Resources/Styles/Palettes/BoyPalette.xaml` and `GirlPalette.xaml` (palette colors and the per-palette icons), `Resources/Styles/Colors.xaml` (shared neutrals) and `Resources/Styles/Styles.xaml` (named styles such as PageTitle, SectionTitle, ItemTitle, BodyText, CaptionText, PrimaryAction, SecondaryAction, CounterButton, DueTag and DueTagText). New tokens and styles belong there.

- The two palette files hold identical keys. A new palette color goes into both.
- Read palette colors with `DynamicResource`, so a palette swap restyles the live pages. Styles are still consumed with `StaticResource`.
- Do not use `AppThemeBinding`; the app is pinned to the light theme and the palette is the only variation.
- A property must not get a `DynamicResource` from both its base value and a trigger setter.

Recommended areas:

- Colors
- Typography
- Spacing tokens
- Common component styles
- Shared templates
- Standardized card patterns

Consistency is important because the app should feel cohesive across checklist, calendar, dashboard, and entry flows.

---

## Accessibility and Inclusivity

The interface should be easy to use for caregivers across a wide range of abilities and contexts.

Favor:

- Clear contrast for text and controls
- Large tap targets
- Readable spacing
- Keyboard-friendly interactions where possible
- Reduced motion awareness
- Simple, understandable language

Avoid:

- tiny controls
- low contrast text
- overuse of decoration that reduces readability
- inaccessible pattern repetition

What the app does today:

- Text scales to 200% at 360 dp without clipping, truncating or breaking a word mid-word. Rows wrap, and a layout moves a part aside when a word would not fit: Home tiles become rows, the Add profile button and the Cub card buttons take their own row, a vaccine pill drops under its name, a task card moves what sits beside the title (the done box on a phone) to a row under the text, and two-cell form rows stack. The chat page scrolls when the card, the message box and the disclaimer together are taller than the screen.
- Every control has a spoken name. Buttons, switches and check boxes use Description; Entry, Editor and pickers use Placeholder or Hint, never Description, which stops TalkBack actions on Android. A visible label that repeats its control's name is hidden from the screen reader so it is not read twice.
- Radio buttons say their role and whether they are picked. On Android the app's own template loses both, so `Platforms/Android/RadioButtonAccessibility` puts them back; Windows keeps the native control.
- Page titles are headings (Level1) and section titles Level2; a label that only borrows the look sets HeadingLevel to None.
- Cub, the tile emoji and the palette symbols are decorative and out of the accessibility tree.
- Every toast is announced to the screen reader through ToastService.
- The system's animation setting is followed on Windows and Android: with animations off, the app's motion and Cub jump to their end state and the thinking spinner is not shown.
- Text contrast is 4.5:1 in both palettes: typed text uses `GuardianAngelText`; placeholders, secondary text and the unselected tab labels use `GuardianAngelMuted`. A disabled control may stay grey.

---

## Guardrails and Anti-Patterns

Do not design the app like:

- a spreadsheet
- a business productivity dashboard
- a clinical dashboard
- a generic to-do app
- an AI assistant front-end

Do not allow the interface to become:

- visually noisy
- emotionally cold
- difficult to scan
- overly complex
- stressful to use

Instead, the UI should consistently reinforce the parenting companion identity and support low-friction daily routines.

---

## Review Questions

Before approving a UI or experience change, ask:

1. Does this feel like a Parenting Companion?
2. Does this reduce stress rather than add it?
3. Is it visually calm and approachable?
4. Is the information easy to scan and understand?
5. Does the flow feel predictable and low-friction?
6. Is the design consistent with the rest of the app?
7. Does it support the user's daily routine without overwhelming them?
8. Does the experience feel encouraging and supportive?

If the answer is no, revisit the design.

---

## Recommendation

The app should continue to evolve toward a soft, encouraging, family-centered visual system.

This means:

- simple but polished screens
- warm and calm visual hierarchy
- supportive, low-friction interactions
- consistent design language across features
- companion-inspired personality without distraction

The visual design should always serve the user’s emotional comfort and practical clarity.
