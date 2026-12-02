# Diseño visual de Sui

Fuente de verdad: `tulipan-verde.png` (raíz del repositorio). Un capullo de tulipán verde lima neón que brilla sobre negro puro, con pétalos flotando, luciérnagas, gotas de rocío, musgo oscuro y hongos color crema. Atmósfera: bioluminiscente, orgánica, nocturna, elegante y moderna.

Este documento define los tokens y las reglas. La implementación (CSS en la web, recursos en MAUI) llega en las Fases 2 y 4.

---

## 1. Paleta (tokens)

Nombres iguales en web (variables CSS) y móvil (recursos de color de MAUI, en PascalCase: `SuiMoss950`, `SuiLime300`, etc.).

| Token | Valor | Uso |
|---|---|---|
| `--sui-black` | `#000000` | Fondo base |
| `--sui-void` | `#030400` | Superficie hundida |
| `--sui-moss-950` | `#070D00` | Superficie 1 (tarjetas, barras) |
| `--sui-moss-900` | `#0C1101` | Superficie 2 (tarjetas elevadas) |
| `--sui-moss-800` | `#131B02` | Bordes suaves, hover de superficie |
| `--sui-moss-700` | `#233006` | Bordes y divisores **decorativos**, estados inactivos |
| `--sui-moss-600` | `#3D540E` | Bordes activos decorativos, fondo de chips |
| `--sui-leaf-500` | `#648217` | Iconos tenues, texto grande secundario, borde de campos de formulario (ver 2.2) |
| `--sui-lime-400` | `#A9BD2C` | Acento secundario |
| `--sui-lime-300` | `#C8D838` | **Acento principal**: botones, enlaces, foco |
| `--sui-glow` | `#D8E828` | **Brillo neón**: halos, estado "en línea", realces |
| `--sui-cream` | `#F8E8A8` | Detalles cálidos: etiquetas, insignias, avisos |
| `--sui-text` | `#EEF2D2` | Texto principal |
| `--sui-text-muted` | `#8FA05A` | Texto secundario |
| `--sui-error` | `#E07A5F` | **Único color ajeno a la paleta.** Rojo cálido apagado para errores |

### Por qué `--sui-error` es `#E07A5F`

Es un rojo terracota apagado, cálido como los hongos crema de la imagen, sin la agresividad de un rojo puro. Tiene contraste suficiente en todas las superficies (ver tabla).

---

## 2. Contraste (WCAG 2.x, verificado)

Calculado con la fórmula de luminancia relativa de WCAG 2.x. Umbrales: **4.5:1** texto normal, **3:1** texto grande (>= 24 px, o >= 18.66 px en negrita), iconos y bordes que identifican un control.

### 2.1 Colores de primer plano sobre cada superficie

| Primer plano | black | void | moss-950 | moss-900 | moss-800 | Veredicto |
|---|---|---|---|---|---|---|
| `text` | 18.27 | 17.89 | 17.13 | 16.66 | 15.41 | AA en todo |
| `text-muted` | 7.34 | 7.19 | 6.89 | 6.70 | 6.20 | AA en todo. **No hace falta aclararlo** |
| `cream` | 17.10 | 16.74 | 16.03 | 15.60 | 14.43 | AA en todo |
| `glow` | 15.49 | 15.17 | 14.53 | 14.13 | 13.07 | AA en todo |
| `lime-300` | 13.34 | 13.06 | 12.50 | 12.16 | 11.25 | AA en todo |
| `lime-400` | 10.00 | 9.79 | 9.38 | 9.12 | 8.44 | AA en todo |
| `error` | 7.12 | 6.97 | 6.67 | 6.49 | 6.01 | AA en todo |
| `leaf-500` | 4.75 | 4.65 | 4.45 | 4.33 | 4.01 | **No pasa 4.5:1 sobre superficies moss.** Solo 3:1 |
| `moss-600` | 2.47 | 2.42 | 2.32 | 2.26 | 2.09 | Solo decorativo |
| `moss-700` | 1.50 | 1.47 | 1.40 | 1.37 | 1.26 | Solo decorativo |

Texto sobre botones de acento: negro sobre `lime-300` = 13.34; `moss-950` sobre `lime-300` = 12.50. Pasa con holgura.

### 2.2 Reglas que salen de la tabla

1. **`--sui-leaf-500` no se usa para texto de tamaño normal.** El prompt lo proponía como "texto secundario sobre superficies", pero sobre `moss-950/900/800` queda entre 4.01 y 4.45. Se reserva para **iconos tenues, texto grande e indicadores** (3:1 cumplido en todas las superficies). Para texto secundario normal se usa `--sui-text-muted`.
2. **`--sui-moss-700` y `--sui-moss-600` son solo decorativos** (bordes de tarjetas, divisores). No sirven para delimitar un control que el usuario deba identificar.
3. **Bordes de campos de formulario:** en reposo `--sui-leaf-500` (>= 4.0:1, cumple 3:1 de WCAG 1.4.11); en foco `--sui-lime-300` con halo `--sui-glow`.
4. **Estado "Desconectado":** el punto indicador en `--sui-leaf-500` (es un icono, 3:1 basta) y siempre acompañado de texto en `--sui-text-muted`. El estado nunca depende solo del color.

---

## 3. Estados

| Estado | Color | Notas |
|---|---|---|
| Éxito / en línea | `--sui-glow` | Con pulso lento del indicador |
| Aviso | `--sui-cream` | |
| Error | `--sui-error` | Único color fuera de la paleta |
| Desconectado | `--sui-leaf-500` (indicador) + `--sui-text-muted` (texto) | Ver regla 4 |

---

## 4. Principios de estilo

- **Tema oscuro único**, fondo negro puro. Sin modo claro en la v1.
- **Resplandor como lenguaje, y escaso:** solo el botón principal, el indicador "en línea", el código de emparejamiento y el foco de los campos emiten un halo suave `--sui-glow` de baja opacidad. Si todo brilla, nada brilla. Un botón deshabilitado no brilla. En la cabecera, "Crear cuenta" e "Ir al panel" son secundarios para que el único halo de cada pantalla sea su acción principal.
- **Superficies orgánicas y silenciosas:** tarjetas en `moss-950`/`moss-900`, borde fino `moss-700`, radio de 14 a 20 px. Sin sombras duras ni degradados chillones.
- **Ambiente:** fondo de 20 a 40 partículas (luciérnagas o pétalos) en canvas, lentas y de baja opacidad. Se **desactivan con `prefers-reduced-motion`** y se **pausan con la pestaña oculta**. Nunca compiten con el contenido.
- **Gota de rocío:** un destello pequeño en el borde de botones y tarjetas al pasar el cursor o enfocar. Nada pesado.
- **Movimiento:** transiciones de 150 a 250 ms con curvas suaves; pulso lento del indicador "en línea"; entradas con desvanecido y desplazamiento ligero.
- **Tipografía (Fase 3.5):**
  - **Titulares:** Geist 700-800, interletrado negativo (-0.03 a -0.05 em) e interlineado apretado (0.93 a 1.02). Tamaños fluidos con `clamp()`: la entrada de Inicio va de 46 a 116 px; los títulos de página, de 40 a 92 px; los de sección, de 32 a 60 px.
  - **Acentos:** Instrument Serif en cursiva para una o dos palabras dentro de un titular ("Tu *panel*", "uno *a la vez*"), los enlaces "Ver todo", el titular del bloque de llamada a la acción, los días de la actividad y los cierres ("Eso es todo por ahora."). En crema; en lima solo en la entrada de Inicio.
  - **Instrument Serif normal:** el logotipo y la marca enorme del pie.
  - **Interfaz:** Geist. **Códigos y horas:** Geist Mono.
  - Fuentes alojadas localmente (paquetes `@fontsource`, incluida la cursiva de Instrument Serif). Ningún titular desborda a 390 px (comprobado en el e2e y en las capturas).
- **Iconos:** Lucide, trazo uniforme de 1.5 a 2 px, color `--sui-text-muted` por defecto y `--sui-lime-300` cuando están activos.
- **Sin emojis** en ninguna parte.
- **Imagen de referencia:** `tulipan-verde.png` optimizada (WebP/AVIF) con una capa oscura encima puede usarse como héroe en el login web y en la bienvenida del móvil. En el resto, fondo negro limpio.

---

## 5. Logo (encargo original)

- Marca: silueta abstracta de un capullo de tulipán, en un trazo continuo o forma simple, con un halo muy discreto. Debe funcionar a 16 px. Diseño original: no copiar el contorno de la fotografía.
- Texto: **"sui"** en minúsculas, en Instrument Serif.
- Entregables en `assets/brand/`: `sui-mark.svg`, `sui-logo-horizontal.svg`, versión monocroma lima, icono adaptativo de Android (primer plano sobre fondo negro) y favicon.

---

## 6. Logo (entregado en la Fase 2)

- **Marca:** capullo de tulipán en una sola forma rellena, con tres puntas (una central más alta y dos laterales que se curvan hacia dentro) y un cuerpo esbelto. Degradado vertical `--sui-glow` a `--sui-lime-400` y halo radial muy discreto. Se revisó a 16, 32, 64 y 512 px (`reportes/capturas/02-logo-*.png`); la primera versión, más ancha, parecía una corona y se afinó.
- **Archivos** en `assets/brand/`:
  - `sui-mark.svg`: con halo.
  - `sui-mark-mono.svg`: lima `#C8D838`, sin halo.
  - `sui-favicon.svg`: sin halo y recortado para que se lea a 16 px.
  - `sui-logo-horizontal.svg`: marca + "sui" en Instrument Serif, con la fuente incrustada.
  - `sui-favicon.ico`: 16, 32 y 48 px.
  - `android/ic_launcher_foreground_{432,1024}.png`: primer plano adaptativo, transparente, con la marca al 56 % dentro de la zona segura.
  - `android/ic_launcher_{432,1024}.png`: versión con fondo negro.
- Se regeneran con `npm run assets` (Edge). La web usa las copias de `src/Sui.Web/public/`.

## 7. Componentes de la web

| Componente | Reglas |
|---|---|
| `Button` | Variantes principal (lima con halo), secundario, fantasma y peligro (`--sui-error`). Altura mínima 44 px, foco con anillo lima, destello de rocío al pasar o enfocar, estado de carga y deshabilitado |
| `Card` | `moss-950`, borde `moss-700`, radio 18 px, entrada con desvanecido |
| `TextField` | Borde `leaf-500` en reposo y `lime-300` en foco; error por campo con icono; mostrar u ocultar contraseña; texto de 16 px (evita el zoom en móviles) |
| `StatusIndicator` | Punto + texto: **En línea** (`glow`, pulso lento), **Sin conexión** (`leaf-500`), **En pausa** (`cream`) |
| `AmbientBackground` | Canvas con 24 (móvil) o 36 partículas (luciérnagas y pétalos) en `glow` y `cream`, lentas y tenues. Se adapta a la densidad de píxeles, no captura clics y se detiene con `prefers-reduced-motion` y con la pestaña oculta |
| `CodeDisplay` | Geist Mono, una sola línea, `glow` con halo; los lectores de pantalla lo oyen carácter a carácter |
| `Countdown` | "El código vence en mm:ss"; el número que cambia no se anuncia: los lectores de pantalla oyen una vez la hora de vencimiento |
| `Toast` y `ConfirmDialog` | Avisos en región `aria-live`; confirmación con el `<dialog>` nativo (foco atrapado y Escape). Como máximo 2 avisos (en móvil, solo el último), píldora compacta, 3.5 s, respetan el área segura inferior y **no capturan toques** |
| `DeviceCard` ("Tu PC") | Nombre, estado y **Pausar/Reanudar** (secundario, ancho completo). Debajo de una línea discontinua, bajo "Acciones con cuidado", **Desconectar todo** (peligro) y **Desvincular este PC** (fantasma en `--sui-error`), siempre con confirmación |
| `NavPills` | Navegación en píldoras de 40 px de alto. Activa: `--sui-lime-300` con texto negro y `aria-current="page"`. Resto: borde `--sui-moss-700` y texto `--sui-text-muted`. En móvil van en una segunda fila y se desplazan en horizontal si no caben |
| `SiteHeader` / `PageShell` | Cabecera común (logo a Inicio, píldoras al centro, acceso o cuenta a la derecha), enlace "Saltar al contenido", fondo de partículas y pie. Píldoras públicas: Inicio, Seguridad, Ayuda. Del panel: Resumen, Actividad, Ayuda |
| `SectionHeader` / `Accent` / `PageIntro` | Titular grueso con un acento en cursiva y, a la derecha, "Ver todo" en Instrument Serif cursiva lima con flecha. `PageIntro`: entrada centrada de las páginas públicas; `PanelTitle`: título del panel alineado a la izquierda |
| `StepCard` | Paso numerado con estado visible en texto: **Hecho** (número cambiado por un check lima), **Ahora** (borde lima, una sola acción principal), **Pendiente** y **Próximamente** (candado, título atenuado). Sin estado, es un paso informativo (Inicio) |
| `CtaBlock` | Bloque grande en `--sui-cream`, radio 28 px, titular en Instrument Serif cursiva negra y un único botón oscuro (variante `dark`, foco negro). Uno por página, casi al final |
| `WordmarkFooter` | Frase, enlaces pequeños en dos columnas y "sui" enorme (Instrument Serif, `clamp(144px, 40vw, 544px)`) recortado por abajo. En el panel, versión compacta sin la marca |
| `Accordion` | Botón por pregunta con `aria-expanded`/`aria-controls`; Tab, Enter y Espacio. Varias abiertas a la vez. `/ayuda#id` abre esa pregunta |
| `EmptyState` | Icono en círculo, título, explicación y acciones. Errores de `/vincular` y `/emparejar`, actividad vacía y filtros sin resultados |
| `FeatureCard` | Icono lima en círculo, título y una o dos líneas. Rejillas de Inicio |

Animaciones de 150 a 250 ms; todas se anulan con `prefers-reduced-motion`. Iconos solo de Lucide, con trazo de 1.5 a 1.75 px.

## 8. El QR

- La fiabilidad va antes que la estética: **módulos negros cuadrados sobre ficha crema** (`#F8E8A8`), corrección de errores **M**, **zona de silencio de 4 módulos** y 208 px. Solo la ficha tiene esquinas redondeadas, borde fino lima y halo sutil.
- Nunca se invierten los colores ni se usa lima sobre negro.
- Contenido: el `qrPayload` que devuelve la API (`sui://pair?c=XXXXXXXX`), sin reconstruirlo.
- Verificado de dos formas:
  - **Vitest:** se rasteriza la matriz y se decodifica con `jsqr`, en 26 contenidos distintos.
  - **e2e en Edge:** se dibuja en un canvas el QR que se ve en pantalla y se decodifica.

## 9. Ritmo, rejilla y espacios (Fase 3.5)

Referencia de estructura: `docs/REFERENCIA-FIGMA.md`. Utilidades en `src/Sui.Web/src/index.css` (capa `components`, ajustables con Tailwind).

- **Escala de espacios** (base 4 px): 4, 8, 12, 16, 24, 32, 40, 48, 64, 96 y 128 px. Dentro de una tarjeta, 16 a 24 px; entre tarjetas, 16 a 24 px; entre secciones, mucho más.
- **Entre secciones** (`sui-section`): 64 px en móvil, 96 en tablet y 128 en escritorio.
- **Ancho de contenido** (`sui-container`): máximo 1248 px, con márgenes de 16 px (móvil), 24 px (tablet) y 40 px (escritorio). El texto corrido no pasa de unos 70 caracteres por línea (`max-w-xl` a `max-w-2xl`).
- **Rejilla** (`sui-grid`): 4 columnas en móvil, 8 desde 768 px y 12 desde 1024 px; 16 px de separación en móvil y 24 px desde tablet. Patrones habituales: tarjetas de 3 o 4 por fila en escritorio y 2 en tablet; filas "título a la izquierda (4 columnas) y contenido a la derecha (7 columnas)" en Seguridad, Ayuda y "Qué hay hoy".
- **Comprobado en 1440, 834 y 390 px:** el e2e captura cada pantalla en los tres anchos y la revisión mide que nada desborde en horizontal.

## 10. Mapa de pantallas (Fase 3.5)

| Ruta | Pantalla | Composición |
|---|---|---|
| `/` | Inicio | Entrada con el tulipán y titular enorme; "Cómo funciona" (3 pasos); "Lo que ya te protege" (4 tarjetas); "Qué hay hoy" (tabla Disponible / Próximamente); bloque crema; pie con la marca |
| `/seguridad` | Seguridad | Título centrado; filas Tu cuenta, Tu PC, Tu celular, Lo que ves y Próximamente; bloque crema hacia la ayuda |
| `/ayuda` | Ayuda | Título centrado; acordeones "Primeros pasos" y "Si algo no va"; bloque crema |
| `/login`, `/registro` | Acceso | Pantalla dividida con el tulipán; el logo vuelve a Inicio |
| `/panel` | Resumen | Guía de tres pasos (una sola acción principal), "Tu PC" y actividad reciente con "Ver todo" |
| `/panel/actividad` | Actividad | Filtros (Todo, Sesión, PC, Emparejamiento), días agrupados, "Cargar más" y cierre en cursiva |
| `/vincular`, `/emparejar` | Páginas breves | Misma cabecera; contenido en una tarjeta centrada con `EmptyState` |
| otra | 404 | "404" grande y decorativo, título, enlaces a Inicio (y al panel con sesión) |

## 11. Reglas de honestidad del contenido

- Solo se describe lo que hoy funciona. Cada afirmación de Seguridad y de Ayuda se comprobó contra `docs/ARQUITECTURA.md` y el comportamiento real (por ejemplo: códigos de 5 minutos y un solo uso, 5 intentos en 15 minutos, un celular por PC, DPAPI, https fuera de este equipo, logs de 7 días).
- Lo que todavía no existe va marcado **Próximamente** (insignia crema): la app para Android, el chat con el PC y sus herramientas permitidas, el instalador y el aviso de Windows al vincular.
- Sin cifras inventadas, testimonios, logos de clientes ni promesas de tiempos ("en dos minutos").
- Trato de tú, español neutro, sin emojis.

## 12. Accesibilidad verificada (Fase 3.5)

- Auditoría automática con `@axe-core/playwright` 4.14.0 (WCAG 2.0, 2.1 y 2.2, niveles A y AA) en 13 páginas y estados: Inicio, Seguridad, Ayuda, login, registro, 404, `/emparejar`, `/vincular` y el Resumen sin PC, con el PC en línea, con código y sin conexión, más Actividad. Resultado: **0 violaciones de cualquier impacto**.
- Corregido gracias a la auditoría:
  - "Ver todo" de la actividad: su nombre accesible empieza por el texto visible (WCAG 2.5.3).
  - Los enlaces dentro de un párrafo van subrayados, no solo en lima (WCAG 1.4.1).
  - El "404" decorativo pasa a `--sui-leaf-500` (más de 3:1).
- **Navegación:** `aria-current="page"` en la píldora activa, enlace "Saltar al contenido", orden de tabulación natural (cabecera, contenido, pie), foco visible (anillo lima; negro sobre el bloque crema).
- **Cambios de estado anunciados:** el estado del PC y el del paso 2 están en regiones `aria-live="polite"`. Los avisos también.
