# Recursos gráficos de la ficha de Play Store

| Archivo | Dónde va en Play Console | Requisito | Estado |
| --- | --- | --- | --- |
| `icon-512.png` | Ícono de la aplicación | PNG 512×512, ≤ 1 MB | 512×512, 22 KB, cuadrado completo (Play aplica su propia máscara) |
| `feature-graphic-es.png` | Gráfico de funciones (idioma predeterminado, español) | 1024×500 | 1024×500 |
| `feature-graphic-en.png` | Gráfico de funciones, traducción en inglés | 1024×500 | 1024×500 |
| `screenshots/es/1-hoy.png` … `6-tus-datos.png` | Capturas de pantalla de teléfono | 2 a 8, relación entre 16:9 y 9:16, lado mínimo 320 px | 6 capturas, 1080×1920 (9:16) |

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

## Pendiente

- Capturas de tablet (7 y 10 pulgadas) son opcionales; la v1 es solo para teléfono.
- Vídeo promocional: opcional.
