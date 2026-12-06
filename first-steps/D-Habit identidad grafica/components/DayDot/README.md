# DayDot

One day of one habit — the atom of D-Habit, and the same dot as in the logo.

```html
<button class="dh-dot dh-dot--done" aria-label="Monday, done"></button>
```

States (combine `dh-dot--today` with `dh-dot--done`):

- `dh-dot--done` moss fill + check · `dh-dot--today` ember ring · `dh-dot--today dh-dot--done` ember fill + check
- `dh-dot--missed` dashed ring · `dh-dot--rest` moss-soft, a planned rest day · no modifier = future
- Sizes: `dh-dot--sm` (12px, display only, no check), default 28px, `dh-dot--lg` 40px for today's check-in.

The consumer provides an `aria-label` naming the day and state, and `aria-pressed` when it toggles. Pad tappable dots to a 44px target. Only today and past days are tappable; future dots are `disabled`.
