# D-Habit — Especificación funcional y plan de construcción

> **Versión:** 0.2 (borrador revisado) · **Fecha:** 6 de diciembre de 2026 · **Autor:** Juan Daniel Vélez
> **Estado:** pendiente de aprobación de las decisiones marcadas con 🔶 (ver §12)

---

## 1. Visión

**D-Habit** (de *daily habit*) es un rastreador de hábitos **100 % local**: sin cuenta, sin servidor, sin analítica, sin anuncios. Todo vive en el teléfono del usuario. Se compra **una sola vez** y no tiene suscripciones ni compras dentro de la app.

**Propuesta de valor (una línea):** *Un día a la vez. Tus hábitos nunca salen de este dispositivo.*

### 1.1 Principios de producto

| Principio | Qué implica en la práctica |
| --- | --- |
| **Local-only** | La app de producción **no pide permiso de Internet** en Android y no hace ninguna llamada de red. Las fuentes y los recursos van empaquetados. |
| **Privado por diseño** | No se recolectan datos. Etiqueta de privacidad de Apple: *Data Not Collected*. Sección de seguridad de datos de Google: *No data collected / No data shared*. |
| **Pago único** | App de pago en ambas tiendas. Sin compras dentro de la app, sin anuncios y sin SDK de terceros que rastreen. |
| **Calma, no culpa** | Un día no cumplido es información, no un error: se ve en gris, nunca en rojo. Sin mensajes como "¡Perdiste tu racha!". |
| **Rápido** | Marcar el día de hoy toma un solo toque, desde la app o desde el widget. |

### 1.2 Público objetivo

Personas que quieren construir rutinas simples (leer, hacer ejercicio, tomar agua, meditar) y que:
- desconfían de apps que piden cuenta o venden datos,
- prefieren pagar una vez y no suscribirse,
- quieren algo bonito y sin ruido, no un "gamificador".

---

## 2. Alcance

### 2.1 Versión 1.0 (MVP publicable)

1. **Hábitos:** crear, editar, reordenar, archivar y eliminar.
2. **Programación:** todos los días o días específicos de la semana.
3. **Check-in:** marcar o desmarcar hoy y días pasados; marcar un **día de descanso**.
4. **Rachas:** racha actual y mejor racha por hábito.
5. **Recordatorios locales:** una o varias horas por hábito, solo en los días programados.
6. **Estadísticas:** cumplimiento (7 días, 30 días, histórico), calendario tipo heatmap de 12 semanas y distribución por día de la semana.
7. **Backup:** exportar a un archivo e importar desde un archivo, sin nube propia.
8. **Widget de pantalla de inicio:** hábitos de hoy con check-in interactivo (iOS y Android).
9. **Temas claro y oscuro** (siguen al sistema o se fuerzan desde Ajustes).
10. **Idiomas:** español e inglés.
11. **Onboarding** de 3 pantallas y estado vacío útil.

### 2.2 Fuera de alcance de la v1 (backlog)

- Hábitos cuantitativos (p. ej. "2 L de agua" medidos en vasos) y hábitos "X veces por semana".
- Hábitos negativos ("no fumar") con contador de días.
- Notas o diario por día.
- Sincronización entre dispositivos (iCloud/Drive). Rompería el principio local-only; si se hace, sería opcional y del usuario.
- Apple Watch / Wear OS, Siri o atajos, tablets con diseño propio.
- Importar desde otras apps.

---

## 3. Modelo de dominio

### 3.1 Entidades

```
Habit 1 ─── * CheckIn
  │
  ├── 1 ─── 1 Schedule  (embebido en Habit)
  ├── 1 ─── * Reminder
  └── 1 ─── * ArchivePeriod
AppSettings (fila única)
```

| Entidad | Campos | Notas |
| --- | --- | --- |
| **Habit** | `Id` (Guid), `Name` (1–60), `Description?` (≤200), `ColorKey` (paleta cerrada, ver §6.7), `IconKey?`, `ScheduleType` (Daily / Weekdays), `WeekdaysMask` (bits Lun–Dom), `StartDate` (fecha local), `SortOrder`, `IsArchived`, `CreatedAt`, `UpdatedAt` | El nombre no tiene que ser único. |
| **CheckIn** | `Id`, `HabitId`, `Date` (DateOnly local), `Status` (Done / Rest), `CreatedAt` | **Un registro por hábito y día como máximo.** Si no existe registro, el día está pendiente (hoy o futuro) o no cumplido (pasado). |
| **Reminder** | `Id`, `HabitId`, `Time` (TimeOnly), `IsEnabled` | Dispara solo en los días programados del hábito. |
| **ArchivePeriod** | `Id`, `HabitId`, `From` (DateOnly), `To?` (DateOnly, null = sigue archivado) | Días dentro de un periodo se tratan como no programados (RN-06). |
| **AppSettings** | `Theme` (System/Light/Dark), `FirstDayOfWeek`, `DayStartsAt` (TimeOnly, por defecto 00:00), `Language`, `LastBackupAt?`, `SchemaVersion` | `DayStartsAt` permite a quien se acuesta tarde que el "día" cierre, por ejemplo, a las 03:00. |

### 3.2 Estados de un día (para un hábito)

| Estado | Condición | Se muestra como |
| --- | --- | --- |
| **No programado** | El día no está en la programación o es anterior a `StartDate` | No se dibuja o se ve atenuado |
| **Futuro** | Día programado posterior a hoy | Aro fino (`line`) |
| **Hoy, pendiente** | Hoy, programado, sin check-in | Aro ember |
| **Hoy, hecho** | Hoy con `Done` | Relleno ember con check |
| **Hecho** | Día pasado con `Done` | Relleno moss con check |
| **Descanso** | Cualquier día con `Rest` | Relleno moss-soft, sin check |
| **No cumplido** | Día pasado programado, sin check-in | Aro punteado (`line`) |
| **Extra** | Día no programado con `Done` | Relleno moss-soft con check (atenuado) |

> Un hábito se puede marcar **también en un día no programado** (por ejemplo, salir a correr un sábado). Se muestra como "Extra" y suma al total de días hechos, pero **no afecta la racha ni el % de cumplimiento** (RN-05). En días no programados solo se permite `Done`, no `Rest`.

### 3.3 Reglas de negocio

- **RN-01 · Fecha lógica de hoy:** `hoy = (ahora_local - DayStartsAt).Date`. Todas las fechas se guardan como `DateOnly` en la zona horaria local. Si el usuario viaja, la app sigue su reloj local.
- **RN-02 · Edición del pasado:** se puede editar cualquier día desde `StartDate` hasta hoy. **Los días futuros no se pueden marcar.**
- **RN-03 · Racha actual:** número de días **programados y hechos** consecutivos, contando hacia atrás desde hoy.
  - Hoy sin marcar **no rompe** la racha; se cuenta desde ayer.
  - Los días de **descanso** y los **no programados** se saltan: no suman ni rompen.
  - El primer día programado pasado **no cumplido** corta la racha.
- **RN-04 · Mejor racha:** el máximo histórico calculado con la misma regla.
- **RN-05 · Cumplimiento %:** `hechos_programados ÷ (programados − descansos_programados)` dentro de la ventana, sin contar hoy si aún está pendiente. Solo cuentan días **programados**; los "Extra" no entran ni en el numerador ni en el denominador, así que el resultado nunca supera 100 %. Si el denominador es 0, se muestra "—".
- **RN-06 · Archivar** oculta el hábito y sus recordatorios, pero conserva el historial. **Eliminar** borra todo después de confirmar.
  - **Restaurar** un hábito archivado: los días en que estuvo archivado se tratan como **no programados** (no rompen la racha). Para ello se guarda el periodo de archivo en `ArchivedRanges` (ver §3.1).
- **RN-07 · Cambiar la programación** no reescribe la historia. Los días pasados que dejan de estar programados pasan a "no programado" y la racha se recalcula.
  - **Cambiar `StartDate` a una fecha posterior:** los check-ins anteriores **se conservan** pero quedan ocultos y fuera de rachas y estadísticas; si se vuelve a adelantar la fecha, reaparecen.
  - **Cambiar `DayStartsAt`:** se aplica desde el siguiente cálculo; no mueve check-ins ya guardados (su `Date` es definitiva). La app recalcula "hoy", reprograma notificaciones y refresca el widget.
- **RN-08 · Límite:** máximo 50 hábitos activos (protege rendimiento y notificaciones).
- **RN-09 · Descansos:** máximo **2 descansos por hábito en cualquier ventana de 7 días** (configurable en una versión futura). Al superar el límite, la opción "Descanso" se deshabilita con una explicación amable. Evita que la racha se mantenga indefinidamente sin hacer el hábito.
- **RN-10 · Hechos totales:** `total_hechos` = todos los `Done`, programados o extra.

### 3.4 Algoritmo de racha (C#, dominio puro)

```csharp
namespace DHabit.Core.Domain;

public enum ScheduleType { Daily = 0, Weekdays = 1 }
public enum CheckInStatus { Done = 0, Rest = 1 }

[Flags]
public enum WeekdayMask : byte
{
    None = 0, Monday = 1, Tuesday = 2, Wednesday = 4, Thursday = 8,
    Friday = 16, Saturday = 32, Sunday = 64,
    All = Monday | Tuesday | Wednesday | Thursday | Friday | Saturday | Sunday
}

public sealed record HabitSchedule(
    ScheduleType Type, WeekdayMask Days, DateOnly StartDate,
    IReadOnlyList<(DateOnly From, DateOnly? To)>? ArchivePeriods = null)
{
    public bool IsScheduled(DateOnly date)
    {
        if (date < StartDate) return false;
        if (ArchivePeriods is not null)
            foreach (var (from, to) in ArchivePeriods)
                if (date >= from && (to is null || date < to)) return false;
        if (Type == ScheduleType.Daily) return true;
        var flag = date.DayOfWeek switch
        {
            DayOfWeek.Monday => WeekdayMask.Monday,
            DayOfWeek.Tuesday => WeekdayMask.Tuesday,
            DayOfWeek.Wednesday => WeekdayMask.Wednesday,
            DayOfWeek.Thursday => WeekdayMask.Thursday,
            DayOfWeek.Friday => WeekdayMask.Friday,
            DayOfWeek.Saturday => WeekdayMask.Saturday,
            _ => WeekdayMask.Sunday
        };
        return (Days & flag) != 0;
    }
}

public readonly record struct StreakResult(int Current, int Best);

public static class StreakCalculator
{
    /// <param name="checkIns">Check-ins del hábito, indexados por fecha.</param>
    /// <param name="today">Fecha lógica de hoy (RN-01).</param>
    public static StreakResult Calculate(
        HabitSchedule schedule,
        IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns,
        DateOnly today)
    {
        int current = 0, best = 0, run = 0;
        bool currentClosed = false;

        // Recorre de hoy hacia atrás hasta StartDate.
        for (var day = today; day >= schedule.StartDate; day = day.AddDays(-1))
        {
            bool hasCheckIn = checkIns.TryGetValue(day, out var status);

            if (!schedule.IsScheduled(day)) continue;                   // no programado / extra / archivado: se salta
            if (hasCheckIn && status == CheckInStatus.Rest) continue;   // descanso: se salta

            if (hasCheckIn && status == CheckInStatus.Done)
            {
                run++;
            }
            else if (day == today)
            {
                continue;                                               // hoy pendiente: no rompe
            }
            else
            {
                if (!currentClosed) { current = run; currentClosed = true; }
                best = Math.Max(best, run);
                run = 0;
            }
        }

        if (!currentClosed) current = run;
        best = Math.Max(best, run);
        return new StreakResult(current, best);
    }
}
```

Recorrer hacia atrás desde `StartDate` es O(días) por hábito. Con 50 hábitos y varios años de historia son decenas de miles de iteraciones: pocos milisegundos. Si hiciera falta, se puede cachear `Best` y recalcular solo la cola.

> **Fuente única de verdad:** rachas y estadísticas solo se calculan en C#. El widget de iOS (Swift) **no** calcula rachas; solo necesita `IsScheduled` y "hoy" (RN-01), cuya implementación en Swift se valida con un archivo de casos compartido (§8).

---

## 4. Pantallas y flujos

La navegación usa **Shell** con 3 pestañas: **Hoy · Estadísticas · Ajustes**. El detalle y la edición se abren encima.

### 4.1 Onboarding (solo la primera vez)

1. **"Un día a la vez."** La marca D-Habit y una explicación en una línea.
2. **"Tus datos se quedan aquí."** Sin cuenta, sin nube, con explicación de cómo funciona el backup.
3. **"Crea tu primer hábito."** Sugerencias de un toque (Leer, Agua, Caminar, Meditar) o "Crear el mío".
   Después de crear el primero se pide permiso de notificaciones **solo si** el usuario agrega un recordatorio. Nunca al abrir la app.

### 4.2 Hoy (pantalla principal)

- Encabezado con la fecha y el progreso del día ("3 de 5").
- Lista de `HabitRow`: nombre, programación o mini-semana, `StreakBadge` y el `DayDot` grande de check-in al final de la fila.
- Muestra solo los hábitos **programados hoy**. Una sección plegable "No programados hoy" permite marcarlos igual.
- **Gestos:** tocar el punto marca o desmarca (con háptica ligera). Tocar la fila abre el detalle. Mantener presionado abre un menú (Descanso hoy, Editar, Archivar). "Descanso hoy" se deshabilita si se alcanzó el límite de RN-09 o si el hábito no está programado hoy.
- **Estado vacío:** ilustración con la marca y el botón "Añadir hábito".
- Botón primario flotante o en la barra: **"Añadir hábito"**.

### 4.3 Detalle del hábito

- Nombre, descripción y programación.
- **Racha hero** (número grande en ember) y mejor racha.
- Semana actual editable (`dh-week`) y calendario mensual con navegación para editar el pasado (RN-02).
- Mini-estadísticas: % de 30 días, % histórico y total de días hechos.
- Acciones: Editar, Archivar, Eliminar (con confirmación).

### 4.4 Crear / editar hábito

- Nombre (obligatorio), descripción, color (paleta cerrada de 6 colores, ver §6.7) e ícono opcional.
- Programación: *Todos los días* o selector de días L M X J V S D.
- Fecha de inicio (por defecto hoy; permite retroactivo para quien migra de otra app).
- Recordatorios: lista de horas con interruptor.
- Validación en línea y "Guardar" deshabilitado hasta que el formulario sea válido.

### 4.5 Estadísticas

- **Global:** cumplimiento de la semana (7 puntos por día), cumplimiento a 30 días y hábito con mejor racha.
- **Por hábito** (selector): heatmap de 12 semanas, barras por día de la semana y línea de cumplimiento semanal de las últimas 12 semanas.
- Los gráficos se dibujan con `GraphicsView` (Microsoft.Maui.Graphics) usando los tokens. **Sin librerías de gráficos de terceros.**

### 4.6 Ajustes

- Tema (Sistema / Claro / Oscuro), primer día de la semana, "Mi día termina a las…" (`DayStartsAt`) e idioma.
- **Datos:** Exportar backup, Importar backup, fecha del último backup y "Borrar todos los datos" (doble confirmación).
- Hábitos archivados (restaurar o eliminar).
- Acerca de: versión, política de privacidad, licencias de fuentes y "Calificar la app".

### 4.7 Widget de pantalla de inicio

| Tamaño | Contenido |
| --- | --- |
| Pequeño | Progreso de hoy ("3/5") y el próximo hábito pendiente con su punto tocable |
| Mediano | Hasta 4 hábitos de hoy con su punto tocable |
| Grande (solo Android redimensionable / iOS large) | Hasta 8 hábitos y la semana actual de cada uno |

Tocar un punto marca el día **sin abrir la app**. Tocar fuera del punto abre la app en "Hoy". El widget se actualiza al hacer check-in en la app, a medianoche lógica (RN-01) y al importar un backup.

### 4.8 Backup

- **Exportar:** genera `D-Habit-backup-AAAA-MM-DD.dhabit` (JSON UTF-8) y abre la hoja de compartir del sistema (Archivos, Drive, correo… lo que el usuario elija).
- **Importar:** el selector de archivos valida formato y versión, y muestra un resumen ("12 hábitos, 1 840 registros, exportado el …"). El usuario elige **Reemplazar todo**; antes de reemplazar se crea un backup automático local.
- Formato:

```json
{
  "format": "d-habit-backup",
  "version": 1,
  "exportedAt": "2026-12-06T16:30:00-05:00",
  "app": { "version": "1.0.0", "platform": "ios" },
  "settings": { "theme": "system", "firstDayOfWeek": "monday", "dayStartsAt": "00:00", "language": "es" },
  "habits": [
    {
      "id": "6f1c…", "name": "Leer 20 páginas", "description": null, "colorKey": "moss", "iconKey": "book",
      "schedule": { "type": "weekdays", "days": ["mon","tue","wed","thu","fri"], "startDate": "2026-11-01" },
      "sortOrder": 0, "isArchived": false,
      "archivePeriods": [ { "from": "2026-11-10", "to": "2026-11-15" } ],
      "reminders": [ { "id": "a3b9…", "time": "21:30", "enabled": true } ],
      "checkIns": [ { "date": "2026-12-05", "status": "done" }, { "date": "2026-12-04", "status": "rest" } ]
    }
  ]
}
```

---

## 5. Requisitos no funcionales

| Área | Requisito |
| --- | --- |
| **Privacidad** | Sin red en producción (Android sin `INTERNET`), sin SDK de analítica ni crash reporting remoto, `PrivacyInfo.xcprivacy` declarado en iOS. |
| **Rendimiento** | Arranque en frío < 1,5 s en un dispositivo de gama media. El check-in se refleja en < 100 ms (actualización optimista y escritura asíncrona). |
| **Accesibilidad** | Contraste AA (ya validado en el sistema de diseño). `SemanticProperties` en todos los puntos ("Lunes, hecho"). Objetivos táctiles ≥ 44 pt. Texto dinámico hasta 200 %. Movimiento reducido respetado. |
| **Fiabilidad** | Escrituras en transacción. SQLite en modo WAL. Migraciones versionadas e idempotentes. Backup automático local antes de cada migración o importación. |
| **Plataformas** | iOS **17+** (necesario para widgets interactivos) y Android **8.0+ (API 26)**. Solo teléfono en v1. Orientación vertical. |
| **Idiomas** | `es` y `en` con archivos `.resx`. Fechas y números formateados según la cultura del dispositivo. |
| **Calidad** | Dominio con ≥ 90 % de cobertura (rachas, programación, estadísticas y backup son lógica pura). |

---

## 6. Arquitectura técnica

### 6.1 Stack 🔶

| Capa | Elección propuesta | Por qué |
| --- | --- | --- |
| Framework | **.NET MAUI 11 (.NET 11)** | Sucesor oficial de Xamarin.Forms. Es la versión vigente desde nov-2026 (CoreCLR por defecto) y tendrá soporte más allá del lanzamiento; MAUI 10 pierde soporte en mayo de 2027. |
| Lenguaje / UI | C# 15 + XAML con bindings compilados (`x:DataType`) | Rendimiento y errores en compilación. |
| MVVM | **CommunityToolkit.Mvvm** (source generators) | `[ObservableProperty]` y `[RelayCommand]`, sin reflexión. |
| Utilidades UI | **CommunityToolkit.Maui** | Popups, behaviors, conversores, `StatusBar`. |
| Persistencia | **SQLite** con **sqlite-net-pcl** + `SQLitePCLRaw.bundle_green` | Ligera, rápida en móvil y amigable con trimming/AOT. Ver la alternativa EF Core en §12. |
| Notificaciones | **Plugin.LocalNotification** | Notificaciones locales programadas en iOS y Android desde C#. |
| Gráficos | `Microsoft.Maui.Graphics` (`GraphicsView`) | Cero dependencias y control total del estilo D-Habit. |
| Widget iOS | **Extensión WidgetKit en Swift** + App Intents, embebida con `AdditionalAppExtensions` | Los widgets de iOS solo pueden escribirse en Swift/SwiftUI. |
| Widget Android | `AppWidgetProvider` + `RemoteViews` **en C#** (Platforms/Android) | Se puede hacer sin código Java/Kotlin. |
| Pruebas | xUnit + FluentAssertions (dominio), pruebas de UI manuales y checklist en v1 | — |
| CI/CD | **Azure DevOps Pipelines** (agente macOS para iOS y Linux para Android) | Ya lo dominas; firma y publicación con las tareas de App Store y Google Play. |

### 6.2 Estructura de la solución

```
DHabit/
├─ DHabit.sln
├─ Directory.Build.props            # LangVersion, Nullable, TreatWarningsAsErrors
├─ src/
│  ├─ DHabit.Core/                  # net11.0 · dominio puro, sin MAUI
│  │  ├─ Domain/                    # Habit, CheckIn, Reminder, HabitSchedule, StreakCalculator
│  │  ├─ Stats/                     # StatsService (cumplimiento, heatmap, por día de semana)
│  │  ├─ Backup/                    # BackupDocument (DTOs), BackupSerializer (System.Text.Json source-gen), validador
│  │  ├─ Time/                      # IClock, LogicalDayProvider (RN-01)
│  │  ├─ Reminders/                 # ReminderPlanner (ventana dinámica, §6.5), lógica pura
│  │  └─ Abstractions/              # IHabitRepository, ICheckInRepository, IReminderScheduler, IWidgetUpdater
│  ├─ DHabit.Data/                  # net11.0 · sqlite-net-pcl, repositorios, migraciones
│  │  ├─ Entities/                  # *Row (tablas) + mapeo a dominio
│  │  ├─ Migrations/                # M001_Initial.cs, M002_…
│  │  ├─ DHabitDataFactory.cs       # construye repositorios sin MAUI (widget Android)
│  │  └─ DHabitDatabase.cs          # conexión, WAL, ruta (App Group en iOS)
│  └─ DHabit.App/                   # net11.0-ios; net11.0-android · MAUI
│     ├─ App.xaml / AppShell.xaml
│     ├─ MauiProgram.cs             # DI, fuentes, handlers
│     ├─ Features/
│     │  ├─ Today/                  # TodayPage.xaml, TodayViewModel.cs
│     │  ├─ HabitDetail/
│     │  ├─ HabitEditor/
│     │  ├─ Stats/
│     │  ├─ Settings/
│     │  └─ Onboarding/
│     ├─ Controls/                  # DayDot, HabitRow, StreakBadge, WeekStrip, Heatmap (GraphicsView)
│     ├─ Services/                  # ReminderScheduler, WidgetUpdater, BackupService (FilePicker/Share)
│     ├─ Resources/
│     │  ├─ Styles/Colors.xaml      # tokens del sistema de diseño
│     │  ├─ Styles/Styles.xaml
│     │  ├─ Fonts/                  # Bricolage Grotesque, IBM Plex Sans, IBM Plex Mono (.ttf)
│     │  ├─ AppIcon/                # d-habit-app-icon.svg
│     │  ├─ Splash/
│     │  └─ Strings/                # AppResources.resx, AppResources.es.resx
│     └─ Platforms/
│        ├─ Android/                # AndroidManifest.xml, TodayWidgetProvider.cs, layouts del widget
│        └─ iOS/                    # Info.plist, Entitlements.plist (App Group), PrivacyInfo.xcprivacy
├─ native/
│  └─ ios-widget/                   # Proyecto Xcode: DHabitWidget (SwiftUI + AppIntents + SQLite3)
└─ tests/
   └─ DHabit.Core.Tests/            # xUnit
```

**Regla de dependencias:** `App → Data → Core` y `App → Core`. `Core` no conoce MAUI ni SQLite, por eso se prueba con `dotnet test` en cualquier máquina.

### 6.3 Patrones

- **MVVM + inyección de dependencias** (`builder.Services`) con ViewModels `Transient` y servicios `Singleton`.
- **Repositorio** delgado sobre sqlite-net, que devuelve entidades de dominio.
- **Casos de uso** como métodos de servicio (`ToggleCheckInAsync`, `ArchiveHabitAsync`, …). Cada uno escribe en la base de datos, reprograma las notificaciones afectadas y pide actualizar el widget.
- **Mensajería** con `WeakReferenceMessenger` (CommunityToolkit) para notificar `HabitChanged` entre pantallas.
- **Reloj inyectable** (`IClock`) para probar rachas y la medianoche lógica.

### 6.4 Persistencia

- **Archivo:** `dhabit.db3`.
  - iOS: en el contenedor del **App Group** `group.com.<tu-dominio>.dhabit`, para que el widget lo lea y lo escriba.
  - Android: `FileSystem.AppDataDirectory`.
- **Al abrir:** `PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON; PRAGMA busy_timeout=2000;`
- **Ciclo de vida (iOS):** la app **cierra la conexión** al pasar a segundo plano (`OnSleep`/`Deactivated`) y la reabre al volver. Si un proceso queda suspendido con un bloqueo de archivo abierto en el App Group, iOS lo termina (`0xdead10cc`). El widget abre, escribe en una transacción corta y cierra en cada operación.
- **Tablas:**

```sql
CREATE TABLE Habit (
  Id TEXT PRIMARY KEY, Name TEXT NOT NULL, Description TEXT, ColorKey TEXT NOT NULL,
  IconKey TEXT, ScheduleType INTEGER NOT NULL, WeekdaysMask INTEGER NOT NULL,
  StartDate TEXT NOT NULL, SortOrder INTEGER NOT NULL, IsArchived INTEGER NOT NULL DEFAULT 0,
  CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);

CREATE TABLE CheckIn (
  Id TEXT PRIMARY KEY, HabitId TEXT NOT NULL REFERENCES Habit(Id) ON DELETE CASCADE,
  Date TEXT NOT NULL, Status INTEGER NOT NULL, CreatedAt TEXT NOT NULL,
  UNIQUE (HabitId, Date));

CREATE TABLE Reminder (
  Id TEXT PRIMARY KEY, HabitId TEXT NOT NULL REFERENCES Habit(Id) ON DELETE CASCADE,
  Time TEXT NOT NULL, IsEnabled INTEGER NOT NULL DEFAULT 1);

CREATE TABLE ArchivePeriod (
  Id TEXT PRIMARY KEY, HabitId TEXT NOT NULL REFERENCES Habit(Id) ON DELETE CASCADE,
  "From" TEXT NOT NULL, "To" TEXT);

CREATE TABLE AppSettings (Id INTEGER PRIMARY KEY CHECK (Id = 1), Json TEXT NOT NULL);
-- Copia plana de los ajustes que necesita el widget (evita parsear JSON en Swift):
CREATE TABLE WidgetConfig (Id INTEGER PRIMARY KEY CHECK (Id = 1), DayStartsAt TEXT NOT NULL, FirstDayOfWeek INTEGER NOT NULL);
CREATE TABLE SchemaInfo (Version INTEGER NOT NULL);
CREATE INDEX IX_CheckIn_Date ON CheckIn(Date);
```

Las fechas se guardan como `TEXT` ISO (`yyyy-MM-dd`), las horas como `HH:mm` y los instantes como ISO 8601 con offset, para que Swift y C# las lean igual. Los `Id` son GUID en minúsculas con guiones (Swift: `UUID().uuidString.lowercased()`).

**Notas de implementación con sqlite-net-pcl:**
- Las tablas se crean con **SQL explícito en las migraciones**, no con `CreateTable<T>()`, porque sqlite-net no genera `REFERENCES … ON DELETE CASCADE`, `UNIQUE` compuestos ni `CHECK`.
- sqlite-net no mapea `DateOnly`/`TimeOnly`: las clases `*Row` usan `string` y el mapeo a dominio convierte con formato invariante (`CultureInfo.InvariantCulture`).
- **Contrato de esquema:** el esquema y los formatos anteriores se documentan en `docs/schema.md` y son contrato entre C# y Swift. Cualquier migración que los toque exige actualizar el widget de iOS.

### 6.5 Recordatorios

- Un recordatorio genera **una notificación por cada día programado** dentro de una **ventana móvil** de hasta 7 días.
- **Presupuesto de notificaciones (iOS, máximo 64 pendientes por app):** se reserva un margen y se usa un presupuesto de **60**. La ventana se calcula según la carga real:
  `ventana_días = clamp(floor(60 ÷ recordatorios_activos_por_día), 1, 7)`.
  Ejemplos: 8 recordatorios diarios → 7 días; 10 → 6 días; 30 → 2 días; 60 o más → 1 día (solo hoy y, si cabe, mañana). Si aun así no caben, se priorizan por hora más próxima. En Android se usa la misma lógica por simplicidad.
- Como la ventana puede ser corta, la reprogramación al abrir la app y en segundo plano es **obligatoria**, no opcional. Si el usuario no abre la app durante más días que la ventana, los recordatorios se detienen hasta la siguiente apertura: se avisa de esto en el editor cuando haya más de 20 recordatorios activos.
- Se reprograma al abrir la app, después de cada cambio de hábito o recordatorio, y desde un trabajo en segundo plano diario (BGTaskScheduler en iOS, WorkManager en Android) cuando el sistema lo permita.
- Si el hábito ya está hecho hoy, la notificación de hoy se cancela.
- Android: canal "Recordatorios", alarmas exactas **no** requeridas (una precisión de ±minutos es aceptable). Permiso `POST_NOTIFICATIONS` (Android 13+).
- Texto con la voz de la marca: título = nombre del hábito; cuerpo = "Un día a la vez. ¿Lo marcamos?".

### 6.6 Widgets

**iOS (Swift):**
- Extensión `DHabitWidget` con `TimelineProvider` que lee `dhabit.db3` del App Group usando la API C de SQLite3 (solo lectura en el timeline). Lee `DayStartsAt` de la tabla `WidgetConfig` (no del JSON de ajustes).
- Lógica en Swift limitada a: calcular "hoy" (RN-01), `IsScheduled` y leer/escribir `CheckIn`. **No** calcula rachas (el widget no las muestra).
- Botones con **App Intents** (`ToggleCheckInIntent`) que escriben el `CheckIn` en una transacción corta (abrir → `BEGIN IMMEDIATE` → escribir → `COMMIT` → cerrar) y llaman a `WidgetCenter.shared.reloadAllTimelines()`. El toggle respeta las mismas reglas que la app: no marca días futuros y en días no programados solo crea `Done`.
- La app relee la base de datos y recalcula al volver a primer plano, para reflejar los cambios hechos desde el widget.
- La app MAUI llama a `WidgetCenter` mediante un pequeño binding o, de forma más simple, el widget refresca su timeline cuando la app vuelve a segundo plano.
- Integración en el `.csproj` de iOS:

```xml
<ItemGroup Condition="$(TargetFramework.Contains('-ios'))">
  <AdditionalAppExtensions Include="$(MSBuildProjectDirectory)/../../native/ios-widget/build">
    <Name>DHabitWidget</Name>
    <BuildOutput Condition="'$(Configuration)' == 'Debug'">Debug-iphonesimulator</BuildOutput>
    <BuildOutput Condition="'$(Configuration)' == 'Release'">Release-iphoneos</BuildOutput>
  </AdditionalAppExtensions>
</ItemGroup>
```

**Android (C#):**
- `TodayWidgetProvider : AppWidgetProvider` con `RemoteViewsService` para la lista y `PendingIntent` por punto que envía un broadcast `ACTION_TOGGLE(habitId)`.
- El receptor escribe en la base de datos con los mismos servicios de `DHabit.Data` y luego llama a `AppWidgetManager.NotifyAppWidgetViewDataChanged`.
- **El receptor puede ejecutarse sin que MAUI esté inicializado** (la app no está abierta), así que no puede depender del contenedor de DI de `MauiProgram`. `DHabit.Data` expone una fábrica estática (`DHabitDataFactory.Create(dbPath, clock)`) que construye repositorios y casos de uso sin MAUI; la app la usa también para registrar sus servicios.
- El broadcast se procesa con `goAsync()` y una escritura corta, para no exceder el tiempo límite de un `BroadcastReceiver`.

### 6.7 Sistema de diseño → MAUI

Los tokens del paquete `D-Habit-identidad.zip` se convierten en un `ResourceDictionary` con soporte claro/oscuro:

```xml
<!-- Resources/Styles/Colors.xaml -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
  <!-- Claro -->
  <Color x:Key="PaperLight">#F5F2EA</Color>       <Color x:Key="PaperDark">#141A16</Color>
  <Color x:Key="PaperRaisedLight">#FFFFFF</Color> <Color x:Key="PaperRaisedDark">#1C241F</Color>
  <Color x:Key="LineLight">#E2DDD0</Color>        <Color x:Key="LineDark">#2C3630</Color>
  <Color x:Key="InkLight">#18211C</Color>         <Color x:Key="InkDark">#EEF0EA</Color>
  <Color x:Key="InkMutedLight">#5B655E</Color>    <Color x:Key="InkMutedDark">#A3ADA5</Color>
  <Color x:Key="MossLight">#2E6A4D</Color>        <Color x:Key="MossDark">#6FBF92</Color>
  <Color x:Key="MossSoftLight">#DCEADF</Color>    <Color x:Key="MossSoftDark">#1F3328</Color>
  <Color x:Key="OnMossLight">#FFFFFF</Color>      <Color x:Key="OnMossDark">#0E1511</Color>
  <Color x:Key="EmberLight">#D9652B</Color>       <Color x:Key="EmberDark">#F08A4B</Color>
  <Color x:Key="EmberSoftLight">#FBE3D3</Color>   <Color x:Key="EmberSoftDark">#3A2416</Color>
  <Color x:Key="EmberInkLight">#A8461A</Color>    <Color x:Key="EmberInkDark">#F5A374</Color>
  <Color x:Key="OnEmber">#18211C</Color>
  <Color x:Key="DangerLight">#B3261E</Color>      <Color x:Key="DangerDark">#F2867E</Color>

  <!-- Espaciado y radios -->
  <x:Double x:Key="Space1">4</x:Double>   <x:Double x:Key="Space2">8</x:Double>
  <x:Double x:Key="Space3">12</x:Double>  <x:Double x:Key="Space4">16</x:Double>
  <x:Double x:Key="Space6">24</x:Double>  <x:Double x:Key="Space8">32</x:Double>
  <x:Double x:Key="RadiusMd">12</x:Double> <x:Double x:Key="RadiusLg">20</x:Double>
  <x:Double x:Key="DotSm">12</x:Double>   <x:Double x:Key="DotMd">28</x:Double> <x:Double x:Key="DotLg">40</x:Double>
</ResourceDictionary>
```

Ejemplo de uso con `AppThemeBinding`:

```xml
<ContentPage BackgroundColor="{AppThemeBinding Light={StaticResource PaperLight}, Dark={StaticResource PaperDark}}">
  <Label Text="Hoy" FontFamily="BricolageBold" FontSize="36"
         TextColor="{AppThemeBinding Light={StaticResource InkLight}, Dark={StaticResource InkDark}}" />
</ContentPage>
```

Registro de fuentes empaquetadas (nada se descarga en tiempo de ejecución):

```csharp
builder.UseMauiApp<App>()
       .UseMauiCommunityToolkit()
       .ConfigureFonts(fonts =>
       {
           fonts.AddFont("BricolageGrotesque-Bold.ttf", "BricolageBold");
           fonts.AddFont("BricolageGrotesque-ExtraBold.ttf", "BricolageExtraBold");
           fonts.AddFont("IBMPlexSans-Regular.ttf", "PlexSans");
           fonts.AddFont("IBMPlexSans-SemiBold.ttf", "PlexSansSemiBold");
           fonts.AddFont("IBMPlexMono-SemiBold.ttf", "PlexMono");
       });
```

Las tres fuentes tienen licencia **SIL Open Font License**. Hay que incluir los textos de licencia en "Acerca de → Licencias".

El control `DayDot` es un `GraphicsView` con un `IDrawable` que pinta los 8 estados de §3.2. La misma clase se reutiliza en el heatmap.

**Paleta de hábitos (`ColorKey`)** 🔶 — el sistema de diseño solo define moss y ember, y ember está **reservado para "hoy"** (pendiente y hecho hoy), así que no se ofrece como color de hábito. Propuesta de 6 colores, a validar con contraste AA sobre `paper` y `paper-raised` en ambos temas antes de la fase 2:

| `ColorKey` | Claro | Oscuro | Uso |
| --- | --- | --- | --- |
| `moss` (por defecto) | `#2E6A4D` | `#6FBF92` | token existente |
| `lake` | `#2F5F8A` | `#7DB0DE` | nuevo |
| `plum` | `#6B3F7A` | `#C49BD3` | nuevo |
| `clay` | `#8A4B3A` | `#E09A85` | nuevo |
| `ochre` | `#7A6220` | `#D9BE6A` | nuevo |
| `slate` | `#4A5560` | `#A9B4BF` | nuevo |

El color del hábito se aplica al relleno de días **hechos en el pasado**, al heatmap y al acento de la fila. Los estados de **hoy** siempre usan ember, y el descanso/extra usa la versión suave (`*-soft`, 20 % de opacidad sobre `paper`) del color del hábito. Los colores nuevos se agregan a `tokens.json` para mantener una sola fuente.

---

## 7. Seguridad y privacidad

- **Android:** quitar `INTERNET` en Release:

```xml
<!-- Platforms/Android/AndroidManifest.xml -->
<manifest xmlns:android="http://schemas.android.com/apk/res/android"
          xmlns:tools="http://schemas.android.com/tools">
  <uses-permission android:name="android.permission.INTERNET" tools:node="remove" />
  <uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
  <uses-permission android:name="android.permission.RECEIVE_BOOT_COMPLETED" />
  <application android:allowBackup="true" android:fullBackupContent="@xml/backup_rules" />
</manifest>
```

  En Debug, MAUI necesita red para el depurador o hot reload: usa un manifiesto o condición solo para Release.
- **Backup del sistema:** se permite el backup cifrado del sistema operativo (Auto Backup de Android / iCloud Backup del dispositivo). Lo gestiona el usuario y no es "nuestra nube". Se declara en la política de privacidad. 🔶
  - **Consistencia con WAL:** en Android, `backup_rules.xml` (y `data_extraction_rules.xml` para Android 12+) **excluye** `dhabit.db3-wal` y `dhabit.db3-shm` e incluye solo `dhabit.db3`. Para que ese archivo esté completo, la app ejecuta `PRAGMA wal_checkpoint(TRUNCATE);` al pasar a segundo plano y después de cada importación. En iOS, el mismo checkpoint antes de cerrar la conexión (§6.4) cubre iCloud Backup.
  - Al abrir, si `SchemaVersion` de la base restaurada es mayor que la que conoce la app (restauración desde una versión más nueva), se muestra un mensaje pidiendo actualizar y no se escribe nada.
- **iOS:** `PrivacyInfo.xcprivacy` con `NSPrivacyTracking = false`, sin dominios, y las *required reason APIs* que usen MAUI y las librerías (UserDefaults → `CA92.1`, timestamps de archivo → `C617.1`, etc.). Revisar el aviso de App Store Connect en la primera subida.
- **Política de privacidad:** una página estática (GitHub Pages) que dice "no recolectamos nada". Ambas tiendas exigen URL de política aunque no se recolecten datos.

---

## 8. Calidad y pruebas

| Nivel | Qué | Herramienta |
| --- | --- | --- |
| Unitarias | `StreakCalculator` (tabla de ≥ 30 casos: descansos, días no programados, días extra, hoy pendiente, cambio de programación, cambio de `StartDate`, periodos de archivo, `DayStartsAt`), `StatsService` (incluye que el % nunca supere 100 % y denominador 0), límite de descansos (RN-09), `ReminderPlanner` (ventana dinámica con 1, 10, 30 y 60 recordatorios), `BackupSerializer` (ida y vuelta, versiones inválidas) | xUnit |
| Integración | Repositorios contra SQLite en memoria o archivo temporal, migraciones M001→Mn, checkpoint WAL | xUnit |
| Contrato C# ↔ Swift | Archivo compartido `tests/contract/schedule-cases.json` (fecha, programación, `DayStartsAt`, hora local → "hoy" e `IsScheduled` esperados). Lo ejecutan xUnit y XCTest del widget; ambos deben pasar. También se prueba que una base creada por C# es leída y escrita correctamente por Swift. | xUnit + XCTest |
| Manual (checklist por release) | Check-in desde app y widget, notificaciones en dispositivo real, cambio de zona horaria, medianoche lógica, modo oscuro, texto grande, VoiceOver/TalkBack, importar backup de versión anterior | Dispositivos reales iOS + Android |
| Beta | TestFlight (iOS) y **prueba cerrada** en Google Play (ver §9) | — |

Ejemplo de prueba:

```csharp
public class StreakCalculatorTests
{
    private static readonly HabitSchedule Weekdays =
        new(ScheduleType.Weekdays,
            WeekdayMask.Monday | WeekdayMask.Tuesday | WeekdayMask.Wednesday | WeekdayMask.Thursday | WeekdayMask.Friday,
            new DateOnly(2026, 11, 2));

    [Fact]
    public void Weekend_does_not_break_streak_and_today_pending_does_not_count()
    {
        // Lunes 7-dic-2026 es "hoy", pendiente. Hechos: jue 3, vie 4. Sáb/dom no programados.
        var checkIns = new Dictionary<DateOnly, CheckInStatus>
        {
            [new(2026, 12, 3)] = CheckInStatus.Done,
            [new(2026, 12, 4)] = CheckInStatus.Done,
        };

        var result = StreakCalculator.Calculate(Weekdays, checkIns, today: new(2026, 12, 7));

        result.Current.Should().Be(2);
    }

    [Fact]
    public void Missed_scheduled_day_breaks_streak_but_rest_day_does_not()
    {
        var checkIns = new Dictionary<DateOnly, CheckInStatus>
        {
            [new(2026, 12, 1)] = CheckInStatus.Done,
            [new(2026, 12, 2)] = CheckInStatus.Rest,
            [new(2026, 12, 3)] = CheckInStatus.Done,
            // vie 4: no cumplido
        };

        var result = StreakCalculator.Calculate(Weekdays, checkIns, today: new(2026, 12, 7));

        result.Current.Should().Be(0);
        result.Best.Should().Be(2);
    }
}
```

---

## 9. Publicación

### 9.1 Requisitos previos

| | Apple App Store | Google Play |
| --- | --- | --- |
| Cuenta | Apple Developer Program (cuota anual) | Play Console (cuota única de registro) |
| Para cobrar | Firmar el **Paid Apps Agreement** y completar datos bancarios y fiscales en App Store Connect | Crear el **perfil de pagos (merchant)** vinculado a la cuenta |
| Máquina | **Mac obligatorio** con la versión de Xcode que Apple exija al momento de subir (hoy Xcode 26 / SDK iOS 26) | Cualquier SO |
| SDK objetivo | El que exija Apple al momento de subir | **Android 16 (API 36)** como `targetSdkVersion` y soporte de páginas de 16 KB (MAUI 9+ lo trae) |
| Requisito extra | — | Cuentas **personales** nuevas: **prueba cerrada con ≥ 12 testers durante 14 días seguidos** antes de pedir acceso a producción |

> ⚠️ Si la cuenta de Play Console es personal, recluta **15–20 testers** (familia, colegas, comunidad .NET de Medellín) y empieza la prueba cerrada **apenas el MVP sea usable** (fase 3), no al final. Una cuenta de organización evita el requisito, pero pide número D-U-N-S.

### 9.2 Ficha de tienda

- **Nombre:** D-Habit — Daily Habit Tracker. Verificar disponibilidad del nombre en ambas tiendas antes de la fase 1. 🔶
- **Subtítulo (iOS):** "Private, offline habit tracker".
- **Categoría:** Salud y forma física (alternativa: Productividad).
- **Precio:** pago único. Rango sugerido USD 2,99–4,99, a validar contra la competencia. 🔶
- **Clasificación por edad:** 4+ / Todos.
- **Privacidad:** "Data Not Collected" / "No data collected".
- **Capturas:** 6 por plataforma (Hoy, Detalle con racha, Estadísticas, Widget, Tema oscuro, "Tus datos se quedan aquí").
- **Ícono:** `d-habit-app-icon.svg` del paquete de identidad. MAUI genera todos los tamaños con `<MauiIcon>`.

### 9.3 Pipeline (Azure DevOps)

1. **CI en cada PR:** `dotnet build` de Core y Data + `dotnet test` (agente Linux).
2. **Android Release:** `dotnet publish -f net11.0-android -c Release` → `.aab` firmado con keystore (Secure Files) → tarea Google Play → pista *internal* o *closed*.
3. **iOS Release:** agente macOS → `xcodebuild` de la extensión del widget → `dotnet publish -f net11.0-ios -c Release` con perfil de distribución y App Group → `.ipa` → App Store Connect / TestFlight.
4. Versionado: `ApplicationDisplayVersion` = SemVer y `ApplicationVersion` = número de build del pipeline.

---

## 10. Plan de trabajo

Estimación a **tiempo parcial (~10–12 h/semana)**:

| Fase | Contenido | Duración | Entregable |
| --- | --- | --- | --- |
| **0 · Preparación** | Repos, solución, CI básico, cuentas de desarrollador, App Group e IDs de bundle, fuentes y tokens a XAML | 1 sem | App vacía corriendo en iOS y Android con tema D-Habit |
| **1 · Dominio y datos** | Entidades, `StreakCalculator`, `StatsService`, `ReminderPlanner`, SQLite + migraciones, repositorios, `DHabitDataFactory`, `docs/schema.md`, pruebas y casos de contrato | 2,5 sem | `DHabit.Core` y `DHabit.Data` con pruebas en verde |
| **2 · UI núcleo** | Shell, Hoy, crear/editar, detalle con calendario, controles `DayDot`, `HabitRow`, `StreakBadge`, onboarding, validación de la paleta | 3,5 sem | App usable de punta a punta (sin extras) |
| **3 · Recordatorios + estadísticas** | `ReminderScheduler`, permisos, pantalla de estadísticas con `GraphicsView` | 2 sem | **Inicia la prueba cerrada de Google Play y TestFlight** |
| **4 · Backup + ajustes** | Exportar/importar, ajustes, archivados, borrar datos, localización es/en, reglas de Auto Backup | 1,5 sem | Funcionalidad v1 completa salvo widgets |
| **5a · Widget Android** | `AppWidgetProvider` en C#, receptor sin MAUI | 1,5 sem | Widget Android interactivo |
| **5b · Widget iOS** | Swift + App Intents + App Group, pruebas de contrato, manejo de suspensión | 3 sem | Widget iOS interactivo (**o se mueve a v1.1**, ver §11) |
| **6 · Pulido y lanzamiento** | Accesibilidad, rendimiento, capturas, ficha, política de privacidad, revisión de tiendas | 2 sem | **v1.0 publicada** |

**Total estimado:** ~16 semanas sin widget de iOS y **~19 semanas** con él (≈ 190 h). La estimación anterior de 14 semanas no dejaba margen para la fase 5b, la más incierta. **Punto de decisión al final de la fase 5a:** si el plan va retrasado más de 2 semanas, se publica la v1.0 sin widget de iOS y la fase 5b pasa a v1.1. La prueba cerrada de 14 días de Google corre en paralelo a las fases 4–5.

---

## 11. Riesgos

| Riesgo | Impacto | Mitigación |
| --- | --- | --- |
| Widget iOS requiere Swift y un proyecto Xcode aparte | Alto (fase más incierta) | Hacerlo al final, con la base de datos estable. Plan B: lanzar v1.0 sin widget iOS y agregarlo en v1.1. |
| Acceso concurrente app/widget a SQLite | Medio | WAL, transacciones cortas, `busy_timeout` de 2 s y releer al volver a primer plano. |
| iOS termina la app o el widget por bloqueo de archivo en el App Group (`0xdead10cc`) | Alto | Cerrar la conexión al pasar a segundo plano, abrir/cerrar por operación en el widget, nunca dejar transacciones abiertas (§6.4). Probar en dispositivo real. |
| La lógica de Swift y la de C# divergen (fecha "hoy", programación, esquema) | Medio | Swift limitado a lo mínimo (§6.6), contrato de esquema en `docs/schema.md` y casos de prueba compartidos (§8). |
| Límite de 64 notificaciones pendientes en iOS | Medio | Ventana dinámica según número de recordatorios (§6.5) y reprogramación al abrir la app y en background. |
| Requisito de 12 testers × 14 días en Google Play | Medio (retrasa el lanzamiento) | Reclutar desde la fase 2 e iniciar en la fase 3. |
| Cambios de SDK exigidos por las tiendas | Medio | Seguir la versión de MAUI con soporte (actualizar a la siguiente cada noviembre) y planear la actualización a .NET 12 antes de que MAUI 11 salga de soporte. |
| App de pago sin prueba gratuita = menos descargas | Medio | Buenas capturas y precio bajo. Evaluar en v1.1 una versión "Lite" gratuita aparte (no compras dentro de la app). |

---

## 12. Decisiones pendientes de tu aprobación 🔶

| # | Decisión | Propuesta | Alternativa |
| --- | --- | --- | --- |
| D1 | Versión del framework | **.NET MAUI 11** (vigente desde nov-2026) | MAUI 10 (soporte hasta may-2027, antes del lanzamiento probable) |
| D2 | Acceso a datos | **sqlite-net-pcl** (ligero, rápido, compatible con trimming) | EF Core + SQLite (LINQ completo y migraciones automáticas, pero más pesado en móvil) |
| D3 | Escritura desde el widget iOS | **Swift escribe directo en SQLite** del App Group (una sola fuente de verdad), con las precauciones de §6.4 y §6.6 | Swift escribe una cola JSON en el App Group y la app la aplica al abrirse (más simple, pero la racha queda desactualizada hasta abrir la app) |
| D4 | Versiones mínimas | **iOS 17 / Android 8.0** | iOS 16 (widgets solo de lectura en 16) |
| D5 | Backup automático del SO | **Permitido** (Auto Backup / iCloud Backup del dispositivo) | Deshabilitado, solo backup manual |
| D6 | Nombre en tienda y precio | "D-Habit — Daily Habit Tracker", USD 2,99–4,99 | — |
| D7 | Tipo de cuenta de Google Play | Personal + prueba cerrada | Organización (requiere D-U-N-S, sin prueba obligatoria) |
| D8 | Límite de descansos (RN-09) | **2 por cada 7 días** | Sin límite (más fiel a "calma, no culpa", pero la racha pierde sentido) |
| D9 | Paleta de hábitos (§6.7) | 6 colores: moss + 5 nuevos, sin ember | Solo moss (más simple, menos personalización) |
| D10 | Widget iOS en v1.0 | **Decidir al final de la fase 5a** según el avance | Mover directamente a v1.1 y publicar antes (~16 sem) |

---

## 13. Referencias

- Sistema de diseño D-Habit (artifact) y `D-Habit-identidad.zip`: tokens, componentes y logos.
- Política de soporte de .NET MAUI: https://dotnet.microsoft.com/platform/support/policy/maui
- Fin de soporte de Xamarin: https://dotnet.microsoft.com/platform/support/policy/xamarin
- Requisitos de prueba para cuentas personales nuevas de Google Play: https://support.google.com/googleplay/android-developer/answer/14151465
