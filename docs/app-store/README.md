# Capturas de la App Store

Generadas con el workflow `.github/workflows/ios-screenshots.yml` (simuladores de GitHub Actions, modo capturas de `src/DHabit.App/Services/ScreenshotMode.cs`, solo Debug). Interfaz en inglés; se usan las mismas para la ficha en español y en inglés.

| Carpeta | Apartado en App Store Connect | Tamaño | Orden |
| --- | --- | --- | --- |
| `screenshots/iphone-6.3/` | iPhone con Dynamic Island (pantalla mediana), **obligatorio** | 1206×2622 (reescaladas de las de 6,9") | 1-today, 2-detail, 3-stats, 4-dark, 5-data |
| `screenshots/iphone-6.9/` | iPhone con Dynamic Island (pantalla grande), opcional | 1320×2868 | 1-today, 2-detail, 3-stats, 4-dark, 5-data |
| `screenshots/ipad-13/` | iPad, pantalla de 13" | 2064×2752 | 1-dark, 2-data |

## Cómo subirlas

1. App Store Connect → D-Habit → Distribución → versión 1.0 → «Vistas previas de la app y capturas de pantalla».
2. Con el idioma principal (Español) seleccionado, arrastra las de `iphone-6.3/` al apartado «iPhone con Dynamic Island (pantalla mediana)» y las de `ipad-13/` al de «iPad, pantalla de 13"».
3. Si añades la localización en inglés y no subes capturas propias, App Store usa las del idioma principal.

## Encabezado de la página del producto (iOS 27)

| Archivo | Idioma | Tamaño |
| --- | --- | --- |
| `header/header-es.png` | Español | 3840×1646 (21:9), PNG sin transparencia |
| `header/header-en.png` | Inglés | 3840×1646 (21:9), PNG sin transparencia |

Logo y texto dentro de la zona segura (1646×661 centrada). Se sube en «Encabezado y resultados de la búsqueda» → Encabezado → Cargar. No se usa para resultados de búsqueda: ahí se prefieren las capturas.

Regenerar (Windows, PowerShell):

```powershell
docs/app-store/header/generate-header.ps1 -Out "$PWD/docs/app-store/header/header-es.png" -Line1 "Un día a la vez." -Line2 "Sin cuenta. Sin nube." -FontDir "$PWD/src/DHabit.App/Resources/Fonts"
```

## Pendiente

- Repetir la generación para tener las 5 pantallas también en iPad y versiones en español (lanzar «iOS capturas» con Run workflow).
