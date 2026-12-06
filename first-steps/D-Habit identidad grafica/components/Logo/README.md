# Logo

The D-Habit lockup: the week-D mark followed by the wordmark, with the hyphen in ember. Use it on the onboarding screen, the About screen and the store listing; inside the app, the screen title does the work.

Markup (inline SVG so the mark follows the theme):

```html
<span class="dh-logo" role="img" aria-label="D-Habit">
  <svg class="dh-logo-mark" viewBox="10 4 34 56" aria-hidden="true"><rect class="stem" x="12" y="8" width="8" height="48" rx="4"/><circle class="day" cx="25.18" cy="9.83" r="3.6"/><circle class="day" cx="32.97" cy="15.03" r="3.6"/><circle class="day" cx="38.17" cy="22.82" r="3.6"/><circle class="day" cx="40.0" cy="32.0" r="3.6"/><circle class="day" cx="38.17" cy="41.18" r="3.6"/><circle class="day" cx="32.97" cy="48.97" r="3.6"/><circle class="today" cx="25.18" cy="54.17" r="4.2"/></svg>
  <span>D<span class="dh-dash">-</span>Habit</span>
</span>
```

- Size it with `font-size` on `.dh-logo`; the mark scales with the text.
- On a moss ground add `dh-logo--reverse` (paper mark and text, ember stays).
- The consumer provides the font (Bricolage Grotesque 800).
- Don't recolour the today dot, stretch the mark, or set the wordmark in another face.
