# Capturas de la App Store

Generadas con el workflow `.github/workflows/ios-screenshots.yml` (simuladores de GitHub Actions, modo capturas de `src/DHabit.App/Services/ScreenshotMode.cs`, solo Debug). Interfaz en inglés; se usan las mismas para la ficha en español y en inglés.

| Carpeta | Apartado en App Store Connect | Tamaño | Orden |
| --- | --- | --- | --- |
| `screenshots/iphone-6.9/` | iPhone 6,9" | 1320×2868 | 1-today, 2-detail, 3-stats, 4-dark, 5-data |
| `screenshots/ipad-13/` | iPad 13" | 2064×2752 | 1-dark, 2-data |

## Cómo subirlas

1. App Store Connect → D-Habit → Distribución → versión 1.0 → «Vistas previas de la app y capturas de pantalla».
2. Con el idioma principal (Español) seleccionado, arrastra las de `iphone-6.9/` al apartado de iPhone 6,9" y las de `ipad-13/` al de iPad 13".
3. Si añades la localización en inglés y no subes capturas propias, App Store usa las del idioma principal.

## Pendiente

- Repetir la generación para tener las 5 pantallas también en iPad y versiones en español (lanzar «iOS capturas» con Run workflow).
