# Contrato de esquema (C# ↔ Swift)

La base de datos `dhabit.db3` es el contrato entre la app MAUI, el widget de Android (C#) y el widget de iOS (Swift).
Cualquier migración que toque algo de este documento exige actualizar el widget de iOS y `tests/contract/schedule-cases.json`.

## Archivo y conexión

| Plataforma | Ruta |
| --- | --- |
| Android | `Context.FilesDir/dhabit.db3` (= `FileSystem.AppDataDirectory`) |
| iOS | Contenedor del App Group `group.<dominio>.dhabit` |
| Windows | `FileSystem.AppDataDirectory` |

Al abrir: `PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON; PRAGMA busy_timeout=2000;`

En iOS se abre, se escribe en una transacción corta y se cierra en cada operación; nunca se deja una conexión o transacción abierta al pasar a segundo plano (`0xdead10cc`).

## Formatos

| Tipo | Formato | Ejemplo |
| --- | --- | --- |
| Fecha | `yyyy-MM-dd` (cultura invariante) | `2026-12-06` |
| Hora | `HH:mm` | `21:30` |
| Instante | ISO 8601 con offset (`o`) | `2026-12-06T16:30:00.0000000-05:00` |
| Id | GUID en minúsculas con guiones | `6f1c0a52-…` (Swift: `UUID().uuidString.lowercased()`) |
| Booleano | `INTEGER` 0/1 | |

## Tablas

```sql
Habit(Id, Name, Description, ColorKey, IconKey, ScheduleType, WeekdaysMask, StartDate, SortOrder, IsArchived, CreatedAt, UpdatedAt)
CheckIn(Id, HabitId → Habit ON DELETE CASCADE, Date, Status, CreatedAt, UNIQUE(HabitId, Date))
Reminder(Id, HabitId → Habit ON DELETE CASCADE, Time, IsEnabled)
ArchivePeriod(Id, HabitId → Habit ON DELETE CASCADE, "From", "To")   -- To NULL = sigue archivado; el día To ya cuenta como programado
AppSettings(Id = 1, Json)                                            -- solo la app lo lee
WidgetConfig(Id = 1, DayStartsAt, FirstDayOfWeek)                    -- copia plana para el widget
SchemaInfo(Version)
```

Valores enumerados:

| Campo | Valores |
| --- | --- |
| `ScheduleType` | 0 = diario, 1 = días de la semana |
| `WeekdaysMask` | bits: lun=1, mar=2, mié=4, jue=8, vie=16, sáb=32, dom=64 |
| `CheckIn.Status` | 0 = hecho, 1 = descanso |
| `FirstDayOfWeek` | `DayOfWeek` de .NET: dom=0 … sáb=6 |

## Reglas que Swift debe reproducir

1. **Hoy lógico (RN-01):** `hoy = (ahora_local − DayStartsAt).fecha`, con `DayStartsAt` de `WidgetConfig`.
2. **`IsScheduled(fecha)`:** falso si `fecha < StartDate`; falso si cae en un `ArchivePeriod` (`From ≤ fecha < To`, o `To` nulo); verdadero si es diario; si no, según `WeekdaysMask`.
3. **Marcar desde el widget:** no se marca un día futuro ni anterior a `StartDate`. Si ya existe un `CheckIn` con `Done` se borra; si no existe (o es `Rest`) se crea/actualiza como `Done`. Un solo registro por `(HabitId, Date)`.
4. El widget de iOS **no calcula rachas**.

Los puntos 1 y 2 se validan con `tests/contract/schedule-cases.json`, que ejecutan xUnit (`ContractTests`) y, cuando exista, XCTest.
