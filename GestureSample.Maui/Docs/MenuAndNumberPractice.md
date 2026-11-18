# Menu and Number practice

## Experimental menu artwork (2026-11-18)

`MainPage.UseExperimentalMenuArtwork` defaults to true. Set it to false before
opening the menu to restore the previous Data/PPW glyphs, icon backgrounds and
white menu cards. The original `IconGlyph` mappings and `LegacyIconBackground`
palette remain intact.

The experiment uses a personal record card for Data, a profile-and-pencil icon
for User Settings, PPW templates (whole above two parts) with + or × for the two
arithmetic categories, and a four-operation Mixed icon. All use white/gold strokes.
Keyboard category cards use a pale cool tint, PPW cards a pale warm tint, Data
green and User Settings lavender. All MathOPiano icon backgrounds share Arrow's
blue (#3167B3); category colors also carry into their immediate submenus.
The original User Settings gear is preserved as `LegacySettings` for rollback.
Windows build validation passed; no screen automation or iPad visual check was
performed for this experiment.

The combined app's main menu follows this order:

1. Logic & Patterns
2. Gripping
3. Number
4. Arrow
5. Weighted Keyboard
6. + −
7. × ÷
8. + − × ÷ Mixed
9. Data
10. User Settings (with the current user's name)

Logic, Gripping, Number, Weighted Keyboard, User Settings and the two Number activities use canvas diagrams, alongside
the existing drawn Arrow icon. Stable internal menu routes are retained so that
existing stages and saved identifiers continue to work. Tutorials, legacy keyboard
and numeric exercises, and custom stage tools remain accessible under **User
Settings → More activities**.

## Number activities

Both activities open directly into practice using saved options (or defaults on
first use). The in-practice **Settings** gear sits at the upper right of the
keyboard stage, matching the other stages, and opens the options;
**Apply** saves them and restarts the activity. Going back without applying
returns to the existing exercise. Weighted Keyboard uses increasing dot groups
above keys to represent different values, and User Settings uses a drawn gear.
In ASYNC (one-by-one) mode, the central **Check** button submits the editable
pattern. It returns after answer feedback so subsequent attempts can be checked.
Quantity now defaults to ASYNC, including users with the previous
SYNC default saved. Later explicit input-mode choices remain saved in settings.

Updated 2026-11-18: Number uses its stage gear without a duplicate navigation
toolbar gear. Partition history starts blind by default, including migration
from the earlier automatic default; later explicit feedback choices are saved.
Its keyboard uses half the available stage height (160–420 logical pixels),
leaving the rest for the target and scrollable history. Exercise review arrows
are hidden by default and can be enabled in stage navigation settings. Explicit
manual advance also shows arrows so the learner can continue.

**Quantity** accepts any key arrangement with the requested quantity.
**From number to number** defaults to on and carries the previous editable
pattern forward. It can be disabled in settings to start each exercise empty.
The default-on preference migrates once from the previous default-off version;
subsequent explicit choices are saved. Its default feedback starts
with three visible successful attempts, then remains blind. Quantity's feedback
and progress keys migrate once from the older activity so existing users also
receive the three visible attempts; subsequent progress and settings persist.
**Partition with history** has ten keys, split by the fixed central separator into
two sides of five. Each side represents one part, regardless of gaps between
pressed keys on that side. Each part is limited to 0–5 (or 1–5 when zero is disabled).
Targets up to ten remain available; ten has only the partition 5+5.
The history panel scrolls independently above a shorter keyboard.

Each activity saves its settings per user: parallel held input or individual taps,
an editable previous starting pattern or a clear keyboard, target range from 1 to
10, and all/even/odd targets. Partition also offers zero parts and whether swapped
parts count as the same answer. Invalid combinations cannot start a session.

Quantity's default feedback starts visibly; Partition starts blind. Three successful visible answers accumulate
across sessions and activate blind feedback. Mistakes do not reset this progress or
reveal the live counts. The target and history remain visible. Settings also allow
always visible or immediately blind feedback, plus an explicit restart of the
three visible attempts. Reviewing previous answers respects the current blind
setting. A carried starting pattern requires fresh key input before timed checking.

## Validation on 2026-11-17

- Windows .NET 8 MAUI build passed. Existing CS0162 unreachable-code warnings remain.
- NumberPracticeTests passed 3,976 checks covering all target ranges, parity,
  zero parts, swapped partitions, keyboard capacity and persistent blind progress.
- LanguageTests passed 122 checks.
- ArrowPreferencesTests passed 23,688 preference, progression, customization,
  review, arrow-color and XOR checks.
- Live Windows inspection was attempted, but opening the app through Computer Use
  returned `Computer Use app approval timed out`. Visual/device checks below remain.

## Interactive checks

- Check the main menu order and new icons at phone and tablet widths, including RTL.
- Open both Number activities. Try both input modes and both starting-pattern modes.
- In quantity practice, enter several different arrangements with the same count.
- In partition practice, try 5 + 5 across the separator, scattered presses on each side, an empty part on each side, and a
  repeated/swapped answer with the commutativity option both on and off.
- Verify history remains readable and scrollable with many completed partitions.
- Complete three visible answers, make a mistake while blind, review an earlier
  solution, reopen the activity and switch users. Only an explicit settings change
  or restart should restore visible counts for the original user/activity.
- Confirm a carried pattern does not submit itself before a fresh key press.

## Later app split

The intended later products are **MathOPiano** for keyboard stages (Logic & Patterns,
Gripping, Number, Arrow and Weighted Keyboard) and **PPW practice** for arithmetic
and part-part-whole practice. The existing Piano/PPW/Combined menu modes are retained.
This change does not create new app projects, package identifiers or releases.
