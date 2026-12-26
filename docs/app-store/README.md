# Capturas de la App Store

Generadas con el workflow `.github/workflows/ios-screenshots.yml` (simuladores de GitHub Actions, modo capturas de `src/DHabit.App/Services/ScreenshotMode.cs`, solo Debug). Una tanda por idioma: `screenshots/es/` y `screenshots/en/`.

| Carpeta (dentro de `screenshots/es/` y `screenshots/en/`) | Apartado en App Store Connect | Tamaño |
| --- | --- | --- |
| `iphone-6.3/` | iPhone con Dynamic Island (pantalla mediana), **obligatorio** | 1206×2622 (reescaladas de las de 6,9") |
| `iphone-6.9/` | iPhone con Dynamic Island (pantalla grande), opcional | 1320×2868 |
| `ipad-13/` | iPad, pantalla de 13" | 2064×2752 |

Orden en todas: 1-today, 2-detail, 3-stats, 4-dark, 5-data.

## Cómo subirlas

1. App Store Connect → D-Habit → Distribución → versión 1.0 → «Vistas previas de la app y capturas de pantalla».
2. Con «Español (México)» seleccionado, sube `es/iphone-6.3/` a «iPhone con Dynamic Island (pantalla mediana)» y `es/ipad-13/` a «iPad, pantalla de 13"».
3. En la localización en inglés, lo mismo con las carpetas de `en/`.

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

- En iPad, la barra de estado muestra la fecha en inglés («Sat Dec 26») también en las capturas en español, porque el simulador está en inglés. Aceptable; para corregirlo, arrancar el simulador con el idioma `es` en el workflow.
