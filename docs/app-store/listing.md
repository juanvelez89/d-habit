# Ficha de la App Store: D-Habit

Límites de App Store Connect: nombre 30, subtítulo 30, texto promocional 170, palabras clave 100 (separadas por comas, sin espacios), descripción 4000.
Adaptada de `docs/play-store/listing.md`: sin el widget (aún no existe en iOS) ni el «permiso de Internet» (concepto de Android).

## Español (México)

**Subtítulo** (26/30)

```
Hábitos privados, sin nube
```

**Texto promocional** (150/170; se puede cambiar sin enviar una versión nueva)

```
Registra tus hábitos sin cuenta, sin anuncios y sin nube. Tus datos se quedan en tu iPhone o iPad. Marca el día con un toque y avanza un día a la vez.
```

**Palabras clave** (97/100)

```
rutina,racha,rastreador,tracker,metas,objetivos,diario,disciplina,constancia,recordatorio,offline
```

**Descripción**

```
D-Habit es un rastreador de hábitos que vive por completo en tu iPhone o iPad. Sin cuenta, sin anuncios, sin analítica y sin servidores. Un día a la vez.

PRIVADO POR DISEÑO
• La app no se conecta a ningún servidor: tus datos no salen de tu dispositivo.
• No necesitas registrarte. Abres la app y empiezas.
• Tú decides si exportas un backup y dónde lo guardas.

RÁPIDO
• Marca el día de hoy con un solo toque.
• Recordatorios locales solo en los días que programaste.

CALMO, NO CULPABLE
• Un día sin marcar es información, no un fracaso. Se ve en gris, nunca en rojo.
• Sin mensajes como «¡Perdiste tu racha!». Sin gamificación ni confeti.
• Días de descanso planificados que no rompen tu racha.

HÁBITOS A TU MANERA
• Todos los días o solo los días que elijas de la semana.
• Fecha de inicio retroactiva, si vienes de otra app.
• Seis colores para distinguirlos de un vistazo.
• También puedes marcar un hábito en un día no programado: cuenta, sin afectar tu racha.

RACHAS Y ESTADÍSTICAS
• Racha actual y mejor racha por hábito.
• Calendario mensual para corregir días pasados.
• Mapa de las últimas 12 semanas, cumplimiento por día de la semana y cumplimiento semanal.

TUS DATOS, EN TU ARCHIVO
• Exporta todo a un archivo .dhabit y guárdalo donde quieras.
• Importa un backup cuando cambies de dispositivo, incluso desde Android.
• Borra todos tus datos cuando quieras.

OTROS DETALLES
• Tema claro y oscuro, o el del sistema.
• Disponible en español e inglés.
• Define a qué hora termina tu día si te acuestas tarde.
• Pensada para la accesibilidad: contraste alto y etiquetas para VoiceOver.

D-Habit se paga una sola vez: sin suscripciones ni compras dentro de la app.
```

## English (U.S.)

**Subtitle** (23/30)

```
Private, offline habits
```

**Promotional text** (143/170)

```
Track your habits with no account, no ads and no cloud. Your data stays on your iPhone or iPad. Check in with one tap and go one day at a time.
```

**Keywords** (97/100)

```
tracker,routine,streak,goals,daily,checklist,reminder,discipline,productivity,planner,consistency
```

**Description**

```
D-Habit is a habit tracker that lives entirely on your iPhone or iPad. No account, no ads, no analytics and no servers. One day at a time.

PRIVATE BY DESIGN
• The app doesn't connect to any server: your data never leaves your device.
• No sign-up. Open the app and start.
• You decide whether to export a backup and where to keep it.

FAST
• Check in today with a single tap.
• Local reminders only on the days you scheduled.

CALM, NOT GUILTY
• A missed day is information, not failure. It shows in gray, never in red.
• No messages like "You broke your streak!". No gamification, no confetti.
• Planned rest days that don't break your streak.

HABITS YOUR WAY
• Every day or only the weekdays you choose.
• Backdated start date, if you're coming from another app.
• Six colors to tell them apart at a glance.
• You can also check a habit on an unscheduled day: it counts, without affecting your streak.

STREAKS AND STATS
• Current and best streak per habit.
• Monthly calendar to fix past days.
• Map of the last 12 weeks, completion by weekday and weekly completion.

YOUR DATA, IN YOUR FILE
• Export everything to a .dhabit file and keep it wherever you like.
• Import a backup when you switch devices, even from Android.
• Delete all your data whenever you want.

OTHER DETAILS
• Light and dark themes, or follow the system.
• Available in Spanish and English.
• Set when your day ends if you go to bed late.
• Built with accessibility in mind: high contrast and VoiceOver labels.

D-Habit is a one-time purchase: no subscriptions and no in-app purchases.
```

## Notas para el envío

- Las palabras clave no repiten palabras del nombre ni del subtítulo: Apple ya las indexa.
- «Se paga una sola vez» solo es cierto si la app es de pago; si es gratuita, quita esa última línea.
- «incluso desde Android» depende de que el backup `.dhabit` sea compatible entre plataformas (lo es: mismo formato en `DHabit.Core`). Pruébalo antes de publicar.
- «etiquetas para VoiceOver»: verificar en el iPhone con VoiceOver activado; si algo no se lee bien, quita esa línea.
