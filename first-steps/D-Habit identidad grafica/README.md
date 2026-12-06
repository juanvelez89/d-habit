# D-Habit

**D-Habit** (from *daily habit*) is a local-only habit tracker. No account, no cloud, no tracking: every habit and every check-in lives on the person's own device. The identity says two things at once — *one day at a time* and *this is yours*.

## The idea behind the mark

The logo is a **D drawn as a week**. The stem is the steady part (the commitment); the bowl is seven dots, one per day, running clockwise from the top. The last dot is **ember**: today. Every screen in the app repeats that grammar — moss dots for days done, an ember dot for today, quiet rings for days still ahead.

- `assets/Logos/d-habit-mark.svg` — moss mark on light grounds.
- `assets/Logos/d-habit-mark-reverse.svg` — paper mark for dark or moss grounds.
- `assets/Logos/d-habit-app-icon.svg` — 1024×1024 app icon (moss tile, radius ≈ 22%).

**Wordmark.** "D-Habit" set in Bricolage Grotesque 800, tracking −0.02em, in `ink`. The hyphen is the one ember element — the *dash* of a streak. Write the name exactly **D-Habit**: capital D, hyphen, capital H. Never "Dhabit", "D-habit" or "D Habit".

**Clear space** around the mark = the width of the stem (⅛ of the mark's height). **Minimum size** 16px for the mark, 24px for the app icon; below 20px drop the ember dot to moss so the D still reads.

## Voice

Calm, private, encouraging without cheering.

- Do: short sentences, second person, present tense. "Done for today." "3 days in a row." "Your data stays on this device."
- Do: treat a missed day as information, not failure. "Missed Tuesday. Pick it up today."
- Don't: exclamation marks, emoji, guilt ("You broke your streak!"), gamified hype ("Crushing it!").
- Don't: cloud words — "sync", "account", "sign in" — unless a future feature truly adds them.
- Sentence case everywhere; weekday labels are the only uppercase (`label` style).

## Visual foundations

**Colour.** Two brand colours and warm neutrals.
- `moss` is the brand: completed days, the primary action, the logo, focus.
- `ember` is the streak and only the streak: today's dot, streak numbers, the wordmark hyphen. It is a *fill* colour; small ember text uses `ember-ink`, text on an ember fill uses `on-ember` (dark ink, never white).
- `paper` is warm off-white (dark: deep green-black), so the app feels like a notebook, not a dashboard.
- A missed day is `line` (neutral), never `danger`. `danger` is reserved for destroying local data.

**Type.** Bricolage Grotesque for display (names, titles, the wordmark), IBM Plex Sans for reading, IBM Plex Mono for every count so streaks line up in columns. All three are open-source (Google Fonts) and can be bundled with the app for true offline use — ship the font files, do not load them from the web at runtime.

**Shape.** Round is the brand's shape: day dots, badges and toggles are `radius-pill`; buttons and rows `radius-md`; cards `radius-lg`. Spacing runs on a 4px base (`space-1` … `space-12`).

**Depth.** Light theme lifts cards with `shadow-card`; dark theme separates them by colour (`paper-raised`) only.

**Motion.** Checking a day fills the dot from the centre (150 ms, ease-out); reaching a streak milestone (7, 30, 100) pulses today's ember dot once. Respect reduced-motion: fill instantly, no pulse.

## Day dot states

| State | Look | Token |
| --- | --- | --- |
| Done | solid moss with an `on-moss` check | `moss` |
| Today, open | ember ring, 2px | `ember` |
| Today, done | solid ember with an `on-ember` check | `ember` |
| Missed | dashed ring | `line` |
| Rest day (skipped on purpose) | moss-soft fill, no check | `moss-soft` |
| Future | solid hairline ring | `line` |

Never tell states apart by colour alone: done carries a check, missed a dashed ring, future a solid ring.

## Iconography

Line icons, 24px grid, 1.75px stroke, round caps and joins, drawn in `currentColor` (Lucide fits this exactly). The D mark is never used as an icon inside the UI.

## Using this system

- Colour tokens have a light and a dark theme; light is the fallback. Set `data-theme="dark"` on `<html>` to switch.
- Components are CSS only (`components/bundle.css`, class prefix `dh-`), so they drop into Angular, React or plain HTML alike. Each component's README lists the markup it expects.
- Accessibility: all text pairs meet 4.5:1 in both themes; ember is used only for fills and 24px+ numerals. Focus is a 2px `paper` gap then a 2px `focus` ring. Tap targets are at least 44px even when a dot is drawn smaller.
