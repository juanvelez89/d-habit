# Recursos gráficos de la ficha de Play Store

| Archivo | Dónde va en Play Console | Requisito | Estado |
| --- | --- | --- | --- |
| `icon-512.png` | Ícono de la aplicación | PNG 512×512, ≤ 1 MB | 512×512, 22 KB, cuadrado completo (Play aplica su propia máscara) |
| `feature-graphic-es.png` | Gráfico de funciones (idioma predeterminado, español) | 1024×500 | 1024×500 |
| `feature-graphic-en.png` | Gráfico de funciones, traducción en inglés | 1024×500 | 1024×500 |
| `screenshots/es/1-hoy.png` … `6-tus-datos.png` | Capturas de pantalla de teléfono | 2 a 8, relación entre 16:9 y 9:16, lado mínimo 320 px | 6 capturas, 1080×1920 (9:16) |
| `screenshots/tablet-7/` | Capturas de tablet de 7 pulgadas | 2 a 8, relación entre 16:9 y 9:16, lado mínimo 320 px | 5 capturas, 1200×1920 (16:10 en vertical) |
| `screenshots/tablet-10/` | Capturas de tablet de 10 pulgadas | 2 a 8, lado mínimo 1080 px para destacar en tablets | 5 capturas, 1600×2560 (16:10 en vertical) |

## Orden recomendado de las capturas (el de la especificación §9.2)

1. `1-hoy.png`: Hoy, con progreso y rachas.
2. `2-detalle.png`: detalle de un hábito con la racha en grande.
3. `3-estadisticas.png`: estadísticas y mapa de 12 semanas.
4. `4-widget.png`: widget en la pantalla de inicio.
5. `5-tema-oscuro.png`: tema oscuro.
6. `6-tus-datos.png`: «Tus datos se quedan aquí».

## Cómo se hicieron

- Emulador Pixel (API 36) en 1080×1920, barra de estado limpia (9:41, sin notificaciones).
- Datos de ejemplo: 5 hábitos con 45 a 80 días de historial generados con una herramienta temporal (no incluida en el repositorio). Los nombres y números son ficticios.
- La captura del widget muestra la pantalla de inicio del emulador, con íconos de Google (Gmail, Fotos, YouTube, Chrome). Si prefieres evitar marcas de terceros, vuelve a capturarla con una pantalla de inicio sin esas apps.
- Las capturas están solo en español (idioma predeterminado). Play usa las del idioma predeterminado para el inglés si no subes otras.

## Tablet

- Orden: Hoy, detalle, estadísticas, tema oscuro y «Tus datos se quedan aquí» (no hay widget en tablet).
- Emulador de tablet en vertical (1600×2560, densidad 320). El contenido se centra con un ancho máximo de 640 dp.
- Las de 7 pulgadas son las de 10 reducidas a 1200×1920 (misma relación de aspecto).
- Si subes capturas de tablet, Play puede mostrar la app como compatible con tablets: pruébala en un dispositivo real antes.

## Pendiente

- Vídeo promocional: opcional.
