# Capturas de la App Store

Generadas con el workflow `.github/workflows/ios-screenshots.yml` (simuladores de GitHub Actions, modo capturas de `src/DHabit.App/Services/ScreenshotMode.cs`, solo Debug). Interfaz en inglÃ©s; se usan las mismas para la ficha en espaÃ±ol y en inglÃ©s.

| Carpeta | Apartado en App Store Connect | TamaÃ±o | Orden |
| --- | --- | --- | --- |
| `screenshots/iphone-6.9/` | iPhone 6,9" | 1320Ã—2868 | 1-today, 2-detail, 3-stats, 4-dark, 5-data |
| `screenshots/ipad-13/` | iPad 13" | 2064Ã—2752 | 1-dark, 2-data |

## CÃ³mo subirlas

1. App Store Connect â†’ D-Habit â†’ DistribuciÃ³n â†’ versiÃ³n 1.0 â†’ Â«Vistas previas de la app y capturas de pantallaÂ».
2. Con el idioma principal (EspaÃ±ol) seleccionado, arrastra las de `iphone-6.3/` al apartado «iPhone con Dynamic Island (pantalla mediana)» y las de `ipad-13/` al de iPad 13".
3. Si aÃ±ades la localizaciÃ³n en inglÃ©s y no subes capturas propias, App Store usa las del idioma principal.

## Encabezado de la página del producto (iOS 27)

| Archivo | Idioma | Tamaño |
| --- | --- | --- |
| `header/header-es.png` | Español | 3840×1646 (21:9), PNG sin transparencia |
| `header/header-en.png` | Inglés | 3840×1646 (21:9), PNG sin transparencia |

Logo y texto dentro de la zona segura (1646×661 centrada). Se sube en «Encabezado y resultados de la búsqueda» ? Encabezado ? Cargar. No se usa para resultados de búsqueda: ahí se prefieren las capturas.

Regenerar (Windows, PowerShell):

```powershell
docs/app-store/header/generate-header.ps1 -Out "$PWD/docs/app-store/header/header-es.png" -Line1 "Un día a la vez." -Line2 "Sin cuenta. Sin nube." -FontDir "$PWD/src/DHabit.App/Resources/Fonts"
```

## Pendiente

- Repetir la generaciÃ³n para tener las 5 pantallas tambiÃ©n en iPad y versiones en espaÃ±ol (lanzar Â«iOS capturasÂ» con Run workflow).
