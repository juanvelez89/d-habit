# D-Habit — paquete de identidad

- `README.md` — manual de marca (logo, voz, colores, tipografía, estados de los días).
- `tokens/tokens.json` — fuente de verdad de los tokens (colores claro/oscuro, tipografía, espaciado, radios, sombras, tamaños).
- `tokens/tokens.css` — los mismos tokens como variables CSS. Tema claro por defecto; oscuro con `data-theme="dark"` en `<html>` o automático por `prefers-color-scheme`.
- `css/d-habit.css` — componentes (prefijo `dh-`). Cárgalo después de `tokens.css`. Importa las fuentes de Google; para uso 100 % offline quita la primera línea (`@import`) y empaqueta Bricolage Grotesque, IBM Plex Sans e IBM Plex Mono con la app.
- `components/<Nombre>/` — guía de uso (README) y un `preview.html` que puedes abrir directo en el navegador.
- `logos/` — marca en SVG (normal y en negativo), ícono de app en SVG, `app-icon.ico` (16–256) y PNG en varios tamaños (`logos/png`).

Uso mínimo:

```html
<link rel="stylesheet" href="tokens/tokens.css">
<link rel="stylesheet" href="css/d-habit.css">
<button class="dh-dot dh-dot--today" aria-label="Hoy, sin marcar"></button>
```
