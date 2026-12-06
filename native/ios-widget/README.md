# Widget de iOS (pendiente)

Este directorio es el lugar del proyecto Xcode `DHabitWidget` (SwiftUI + WidgetKit + App Intents), descrito en la especificación §6.6.
**Aún no está implementado**: requiere un Mac con Xcode, así que no se pudo construir ni probar desde Windows.

Lo que ya está listo para cuando se construya:

- El contrato de datos y las reglas que Swift debe reproducir: [`docs/schema.md`](../../docs/schema.md).
- Los casos de prueba compartidos: [`tests/contract/schedule-cases.json`](../../tests/contract/schedule-cases.json) (para un `XCTest` del widget).
- `WidgetConfig` en la base de datos, para que Swift lea `DayStartsAt` sin parsear JSON.

Pasos pendientes:

1. Crear el target de extensión `DHabitWidget` con `TimelineProvider` que lea `dhabit.db3` del App Group con la API C de SQLite3.
2. `ToggleCheckInIntent` (App Intents) que escriba el `CheckIn` en una transacción corta y llame a `WidgetCenter.shared.reloadAllTimelines()`.
3. Añadir `Entitlements.plist` con el App Group a la app MAUI y apuntar `DHabitDataFactory` a ese contenedor en iOS.
4. Referenciar la extensión con `AdditionalAppExtensions` en `DHabit.App.csproj` (ver especificación §6.6).

Plan B de la especificación: publicar la v1.0 sin widget de iOS y añadirlo en la v1.1.
