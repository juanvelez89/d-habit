# StreakBadge

How many scheduled days in a row a habit has been done. The only place ember text appears in a list.

```html
<span class="dh-streak"><b>12</b> days</span>
<div class="dh-streak-hero"><b>42</b><span>days in a row · best 58</span></div>
```

- `dh-streak--zero` for no current streak: neutral, never red. Copy: "0 days", not "Streak lost".
- Rest days and unscheduled days do not break a streak.
- The hero form (`numeral-lg` in ember) is for the habit detail screen only.
- The consumer provides singular/plural ("1 day", "12 days").
