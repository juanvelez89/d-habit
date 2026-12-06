# HabitRow

A habit in the Today list: name, schedule (or a compact week strip), streak badge and today's check-in dot.

```html
<div class="dh-row">
  <div class="dh-row__text">
    <span class="dh-row__name">Read 20 pages</span>
    <span class="dh-row__meta">Every day · 21:30</span>
  </div>
  <span class="dh-streak"><b>12</b> days</span>
  <button class="dh-dot dh-dot--lg dh-dot--today" aria-label="Check in Read 20 pages"></button>
</div>
```

- Swap `dh-row__meta` for a `dh-week dh-week--compact` strip of `dh-dot--sm` dots to show the last seven days.
- `dh-row--selected` marks the row whose detail is open (two-pane layouts on desktop).
- A full `dh-week` with `dh-weekday` labels is the editable week on the habit's detail screen.
- One check-in dot per row, always at the trailing edge, so the thumb finds it in the same place.
