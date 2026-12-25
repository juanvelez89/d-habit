# D-Habit

Rastreador de hábitos **100 % local**: sin cuenta, sin servidor, sin analítica. Un día a la vez.

- Especificación: [`first-steps/D-Habit-especificacion.md`](first-steps/D-Habit-especificacion.md)
- Identidad gráfica: `first-steps/D-Habit identidad grafica/`
- Contrato de datos C# ↔ Swift: [`docs/schema.md`](docs/schema.md)

## Estructura

```
src/DHabit.Core     dominio puro (rachas, estadísticas, recordatorios, backup, HabitService). Sin MAUI ni SQLite
src/DHabit.Data     SQLite (sqlite-net-pcl): migraciones, repositorios, DHabitDataFactory
src/DHabit.App      .NET MAUI: Shell, Hoy, detalle, editor, estadísticas, ajustes, onboarding, widget de Android
tests/              xUnit: dominio, integración con SQLite y contrato C# ↔ Swift
native/ios-widget   widget de iOS (pendiente; requiere Mac)
```

## Requisitos

.NET SDK 11 con las cargas de trabajo `maui-android` y (en Windows) `maui-windows`.

## Comandos

```powershell
dotnet test tests/DHabit.Core.Tests                                   # pruebas
dotnet build src/DHabit.App -f net11.0-windows10.0.19041.0            # compilar para Windows
dotnet run   --project src/DHabit.App -f net11.0-windows10.0.19041.0  # ejecutar en Windows
dotnet build src/DHabit.App -f net11.0-android                        # compilar para Android
dotnet build src/DHabit.App -f net11.0-android -t:Run                 # instalar y ejecutar en emulador/dispositivo
```

En macOS, `-p:IosOnly=true` compila solo iOS sin requerir la carga de trabajo de Android:

```bash
dotnet build src/DHabit.App -f net11.0-ios -p:IosOnly=true -p:RuntimeIdentifier=iossimulator-arm64
```

## CI

- Azure Pipelines (`azure-pipelines.yml`): compila Core y Data y ejecuta las pruebas.
- GitHub Actions (`.github/workflows/ios.yml`): en el runner `xcode-27` (Xcode 27.3, que exige .NET para iOS 27.3) ejecuta las pruebas y compila la app para el simulador de iOS sin firmar. El `.app` queda como artefacto durante 7 días. Si falla la compilación, los errores aparecen como anotaciones de la ejecución.

## Estado

| Función de la especificación | Estado |
| --- | --- |
| Hábitos: crear, editar, archivar, restaurar, eliminar, reordenar (servicio) | Hecho |
| Programación diaria o por días, fecha de inicio retroactiva | Hecho |
| Check-in, descanso (límite 2/semana), días extra, edición del pasado | Hecho |
| Rachas, cumplimiento, heatmap, barras por día, línea semanal | Hecho |
| Recordatorios locales (ventana dinámica ≤ 60 notificaciones) | Hecho en Android/iOS; no se programan en Windows |
| Backup: exportar/importar `.dhabit`, copia automática antes de importar | Hecho |
| Temas claro/oscuro, español/inglés, onboarding | Hecho |
| Widget de Android (C#) | Hecho, sin probar en dispositivo |
| Widget de iOS (Swift) | Pendiente: ver `native/ios-widget/README.md` |
| iOS: compilación en CI (simulador, sin firmar) | Hecho (GitHub Actions) |
| iOS: firma y subida a TestFlight | Pendiente |
| iOS: entitlements/App Group, `PrivacyInfo.xcprivacy` revisado | Pendiente (requiere Mac) |

## Pendiente de decidir (ver §12 de la especificación)

El identificador de aplicación actual es `com.dhabit.app`; hay que cambiarlo por el definitivo antes de publicar. También quedan el nombre en tienda, el precio y el tipo de cuenta de Google Play.
