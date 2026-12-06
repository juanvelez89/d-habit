# Button

Actions. **Primary** (moss) at most once per screen, for the thing the screen is for ("Add habit", "Save"). Verb first, sentence case.

```html
<button class="dh-btn dh-btn--primary">Add habit</button>
```

- Variants: default (outlined), `dh-btn--primary`, `dh-btn--ghost` (low-emphasis, e.g. "Skip today"), `dh-btn--danger` (deleting a habit or wiping local data — always behind a confirm).
- 44px minimum height. Checking in a day is a `DayDot`, never a button.
