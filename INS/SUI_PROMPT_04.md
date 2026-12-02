# SUI — Prompt 04 para el agente de desarrollo: rediseño general de la web (Fase 3.5)

Eres el mismo agente de desarrollo de **Sui**. Ya entregaste los reportes 00 a 03 y todo está en `https://github.com/banna-nuel/sui`. Siguen vigentes las reglas del Prompt 01 (trabajo, reportes, seguridad), del Prompt 02 (**sin atribución de IA en ningún commit**, escaneo antes de cada push, solo `main`, identidad del usuario) y del Prompt 03.

Esta fase es **un rediseño general de la web** para que sea **más intuitiva**, tomando como guía de estructura una plantilla de Figma. **No cambia la identidad:** se mantienen **el tulipán como logo** y **los colores del tulipán** (los tokens de `docs/DISENO.md`). Lo que cambia es la estructura, la navegación, la jerarquía y la composición.

Ejecuta los bloques **A a F en orden**, sin pausas, y detente solo ante un bloqueo o una decisión que cambie la arquitectura. Al terminar escribe `reportes/04-fase3-5-rediseno-web.md`. **No empieces la app móvil (Fase 4).**

Este archivo vive en `INS/SUI_PROMPT_04.md`.

---

## 1. Decisiones del usuario y del planificador

**Del usuario:**
- Rediseño **general** (todas las pantallas de la web), no solo el panel.
- El **tulipán sigue siendo el logo** y **los colores no cambian**. La plantilla de Figma aporta estructura y composición, no paleta ni marca.

**Del planificador, para cerrar preguntas del reporte 03:**
1. **Código con el PC sin conexión:** se bloquea "Obtener código" mientras el PC esté "Sin conexión", con un mensaje claro (Bloque D).
2. **Logo:** el usuario todavía no eligió entre la variante 1, la 2 o la actual. **Mantén el logo actual** en toda la web. Hazlo fácil de cambiar después: un único componente `Logo` y un único origen de los SVG en `assets/brand/`, para que cambiarlo sea una sola edición.
3. **Tolerancia del refresh:** 10 s en la web y **30 s para el cliente móvil** (Bloque D).
4. Las respuestas sobre `sui://`, desvincular desde el PC, aperturas del navegador y hubs son para la fase de la app móvil; no las toques ahora.

---

## 2. Bloque A — El material de referencia (hacer primero)

La referencia es una plantilla de la comunidad de Figma hecha con Figma Sites: **"Gritty Culture Blog (Community)"**, cuyo contenido de ejemplo se llama "Grain Archive". Enlace (no se puede leer desde aquí, solo es referencia):
`https://www.figma.com/site/YGVeVdaFb7By1G6JSWJuoX/Gritty-Culture-Blog--Community-`

1. **Busca las exportaciones** en `INS/figma/` (imágenes PNG o JPG de las pantallas de la plantilla). **Mira cada una** con la herramienta de lectura de imágenes.
2. **Si la carpeta no existe o está vacía, detente** y dile al usuario, en un mensaje corto, que debe exportar de Figma las pantallas de escritorio de Inicio, Archive, About y la página de estilos, y copiarlas a `INS/figma/`. No inventes la plantilla desde la memoria ni sigas sin ella.
3. Redacta en `docs/REFERENCIA-FIGMA.md` un **análisis breve de la plantilla**: estructura de páginas, navegación, patrones de composición, uso de tipografía, ritmo y espacios, y cómo cambia entre escritorio, tablet y móvil.

### Qué se toma de la plantilla y qué no

**Se toma (estructura y patrones):**
- Navegación superior con **botones en forma de píldora**.
- Página de inicio con **sección de entrada fuerte**, bloques claros y mucha jerarquía.
- **Rejillas de tarjetas**, encabezados de sección con un enlace "ver todo" en cursiva.
- **Bloque grande de llamada a la acción** casi al final de la página.
- **Pie de página con el nombre de la marca en tamaño enorme**.
- Contraste tipográfico: titulares gruesos en sans + acentos en cursiva serif.
- Tres versiones por página: **escritorio, tablet y móvil**.
- Una página de **estilos** documentando la tipografía, los colores, los botones y las tarjetas (en Sui es `docs/DISENO.md`).

**No se toma:**
- Su paleta (naranja, blanco, negro y verde): Sui usa **solo** los tokens del tulipán.
- Sus imágenes, textos, nombre "Grain Archive" ni ningún recurso gráfico. Es una plantilla de la comunidad: úsala como inspiración de estructura, **no copies activos ni texto**. Si en la página de la plantilla ves una licencia, anótala en `docs/REFERENCIA-FIGMA.md`.
- Detalles decorativos que no encajan con la marca (por ejemplo los remaches del bloque naranja).

---

## 3. Bloque B — Arquitectura de información y rutas

Hoy `/` es el panel. El nuevo mapa es:

**Públicas (sin sesión):**
- `/` — **Inicio** (página de presentación). Si hay sesión, el botón principal pasa a "Ir al panel".
- `/seguridad` — **Seguridad**: cómo protege Sui al usuario.
- `/ayuda` — **Ayuda**: guía de uso y solución de problemas comunes.
- `/login`, `/registro`, `/vincular`, `/emparejar` — se mantienen, rediseñadas.

**Con sesión:**
- `/panel` — **Resumen** (lo que hoy es `/`).
- `/panel/actividad` — **Actividad** (historial completo).
- `/ayuda` también es accesible con sesión.

Menú de cuenta en la cabecera (email y **Cerrar sesión**) se mantiene. Actualiza todos los enlaces internos, redirecciones tras el login (`volver=`), la ruta del e2e y la documentación. Las rutas antiguas no necesitan compatibilidad: el producto aún no tiene usuarios.

**Carga por rutas:** divide el código por rutas (carga diferida) para que las páginas públicas **no descarguen SignalR ni el generador de QR**. Reporta el peso antes y después.

---

## 4. Bloque C — Sistema visual renovado (misma identidad)

Mantén los tokens de color y el logo. Evoluciona la composición:

1. **Tipografía:** titulares grandes en **Geist** con peso alto, y **acentos en Instrument Serif cursiva** (enlaces "Ver todo", frases destacadas). Añade la cursiva de Instrument Serif (paquete `@fontsource`, alojado en local). Verifica contrastes (AA) y que los titulares no desborden a 390 px.
2. **Navegación superior con píldoras:** la sección activa en `--sui-lime-300` (texto oscuro), las demás con borde `--sui-moss-700` y texto `--sui-text-muted`. En móvil, las píldoras se desplazan en horizontal si no caben, sin romper la página.
3. **Componentes nuevos o rehechos:** `NavPills`, `SectionHeader` (título + enlace "Ver todo" en cursiva), `StepCard` (paso numerado con estado), `CtaBlock` (bloque grande de llamada a la acción), `WordmarkFooter` (nombre "sui" enorme en Instrument Serif, recortado por abajo, con enlaces pequeños), `Accordion` (para la ayuda), `EmptyState`. Reutiliza `Card`, `Button`, `Badge`, `StatusIndicator`, `AmbientBackground` y el resto.
4. **Ritmo y espacios:** una escala de espacios coherente (documéntala), más aire entre secciones, un ancho máximo de contenido y rejillas de 12 columnas en escritorio, 8 en tablet, 4 en móvil. Compruébalo en **1440, 834 y 390 px**.
5. **Efectos:** el resplandor sigue siendo escaso y sutil. Las partículas se mantienen (ya visibles desde la Fase 3). Nada de animaciones llamativas; respeta `prefers-reduced-motion`.
6. Cero emojis, solo iconos de Lucide, textos en español con trato de tú.

### Pantallas

**C.1 Inicio (`/`):**
- **Entrada:** titular grande, subtítulo corto, botones "Crear cuenta" y "Iniciar sesión", y la imagen del tulipán (`tulipan-verde.png` optimizada) con el degradado a negro.
- **Cómo funciona:** tres pasos con `StepCard`: 1) vincula tu PC, 2) empareja tu celular con un código o QR, 3) chatea con tu PC.
- **Seguridad primero:** tarjetas breves con lo que **hoy es verdad**: códigos de un solo uso que vencen en 5 minutos, un celular por PC, el secreto del PC se guarda cifrado en tu equipo, puedes desconectar o pausar cuando quieras.
- **Bloque de llamada a la acción** y **pie de página con la marca enorme**.
- **Regla de honestidad:** no prometas lo que aún no existe. El chat con IA y la ejecución de herramientas llegan en fases futuras: si se mencionan, van marcados como **"Próximamente"**. No inventes cifras, testimonios ni logos de clientes.

**C.2 Seguridad (`/seguridad`):** explicación clara y corta de cómo se protege el usuario (solo lo implementado hoy; lo previsto va como "Próximamente"). Encabezados, tarjetas y un `CtaBlock`.

**C.3 Ayuda (`/ayuda`):** preguntas frecuentes con `Accordion`. Como mínimo: cómo vincular el PC, cómo emparejar el celular, qué hacer si el código venció, qué significa "Sin conexión" y "En pausa", cómo desvincular el PC, dónde están los registros del agente. Texto verificado con el comportamiento real.

**C.4 Login y registro:** mantienen la pantalla dividida con el tulipán; ajusta tipografía y espacios al nuevo sistema. Enlaces de ida y vuelta entre ambas y vuelta a Inicio con el logo.

**C.5 Panel / Resumen (`/panel`):** el cambio más importante en usabilidad. **Un solo paso principal a la vez.**
- Arriba: título del panel y las píldoras de navegación (Resumen, Actividad, Ayuda).
- **Guía de inicio en tres pasos** (`StepCard`), con estado visible (pendiente / actual / hecho) y **una única acción principal** en el paso actual:
  1. **Vincula tu PC** (hecho cuando hay un PC vinculado). Si no hay PC: explica que el agente se instala en el PC y que, al abrirlo, trae al usuario a esta web.
  2. **Empareja tu celular** (actual cuando el PC está vinculado y en línea): aquí vive la tarjeta del código y el QR, con todos sus estados de hoy.
  3. **Chatea con tu PC** (bloqueado, con "Próximamente").
- **Tarjeta "Tu PC"** junto a la guía (en móvil, debajo): nombre, estado, pausa/reanudar, desconectar todo, desvincular. Los botones peligrosos se separan visualmente de los normales.
- **Actividad reciente:** las últimas 5 entradas con "Ver todo" (en cursiva) que lleva a `/panel/actividad`.
- Todo sigue actualizándose **en vivo** por el hub, sin recargar.

**C.6 Actividad (`/panel/actividad`):** historial completo en una lista **agrupada por día** ("Hoy", "Ayer", fecha), con **filtros** en chips (Todo, Sesión, PC, Emparejamiento) aplicados en el cliente según el tipo de evento, y "Cargar más" con la paginación existente. Estado vacío cuidado.

**C.7 `/vincular` y `/emparejar`:** mismo contenedor y cabecera que el resto; mensajes de error con `EmptyState` y acciones claras.

**C.8 404:** sobria, con enlace de vuelta.

---

## 5. Bloque D — Pequeños cambios funcionales

1. **Bloquear el código con el PC sin conexión:** la API rechaza generar un código si el PC está sin conexión (`409`, `code: device.offline`, mensaje en español) y la web deshabilita el botón con el texto "Tu PC está sin conexión. Abre el agente de Sui para continuar." Pruebas nuevas en la API y en el e2e.
2. **Tolerancia del refresh por cliente:** que sea configurable por tipo de cliente: **10 s** para la web y **30 s** para el cliente `Mobile` (`Jwt:RefreshReuseLeewaySeconds` por cliente). Pruebas para ambos.
3. Si al rediseñar necesitas un dato nuevo de la API (por ejemplo, un resumen para la guía de pasos), **primero intenta derivarlo de lo que ya existe**; añade un endpoint solo si es imprescindible, con pruebas y OpenAPI regenerado.

---

## 6. Bloque E — Calidad: accesibilidad, pruebas y capturas

1. **Accesibilidad:** contraste AA, foco visible, orden de tabulación lógico, `aria-current` en la navegación activa, regiones `aria-live` para los cambios de estado, acordeón accesible por teclado. Añade **`@axe-core/playwright`** (verifica la versión en npm) y ejecuta una auditoría automática en cada página pública y del panel; **0 violaciones graves o críticas**.
2. **Vitest:** lógica nueva (estado de cada paso de la guía según PC y enlace, agrupación y filtrado de la actividad, textos de ayuda si dependen de datos).
3. **e2e en Edge** (con el agente real, como en la Fase 3): actualiza todas las rutas y selectores y cubre además la navegación entre Inicio, Seguridad, Ayuda, el panel y la actividad, el paso 2 de la guía, el bloqueo del código con el PC sin conexión, y los accesos con y sin sesión a `/`.
4. **Capturas** de cada pantalla (Inicio, Seguridad, Ayuda, login, registro, `/vincular`, Resumen en sus estados principales, Actividad, 404) en **1440, 834 y 390 px** como `reportes/capturas/04-*.png`. Revísalas con ojo crítico y **compáralas con las referencias de `INS/figma/`**: jerarquía, ritmo, alineación, que el resplandor siga siendo sutil, que ningún texto desborde. Corrige antes de reportar.
5. Peso de la aplicación antes y después de dividir por rutas.

---

## 7. Bloque F — Documentación y cierre

1. `docs/DISENO.md`: tipografía actualizada, escala de espacios, rejilla, componentes nuevos, mapa de pantallas, reglas de honestidad del contenido.
2. `docs/REFERENCIA-FIGMA.md` (Bloque A) y `docs/ARQUITECTURA.md` (mapa de rutas y carga diferida).
3. `docs/COMO-EJECUTAR.md`: rutas nuevas y qué ver en cada una.
4. **Git:** commits pequeños por bloque, **sin atribución de IA**, escaneo antes de cada push (los hooks de `tools/git-hooks/` deben seguir activos), subida de `main` al terminar cada bloque.
5. **Reporte `reportes/04-fase3-5-rediseno-web.md`** con la plantilla de siempre. En la sección 6 incluye la **auditoría de atribución sobre `origin/main`**; en la 9, tus preguntas para la app móvil (Fase 4). Actualiza `reportes/INDICE.md`.

---

## 8. Criterios de aceptación

- [ ] Se revisó `INS/figma/` (o te detuviste avisando al usuario si estaba vacía) y existe `docs/REFERENCIA-FIGMA.md`.
- [ ] El tulipán sigue como logo y los colores no cambiaron; no hay colores nuevos salvo los ya documentados.
- [ ] Mapa de rutas nuevo funcionando (`/`, `/seguridad`, `/ayuda`, `/panel`, `/panel/actividad`) con redirecciones y enlaces actualizados.
- [ ] El panel guía en tres pasos con una sola acción principal a la vez, todo en vivo.
- [ ] Páginas públicas sin SignalR ni QR en su carga; pesos reportados.
- [ ] Textos honestos: lo no construido está marcado "Próximamente".
- [ ] Código bloqueado con el PC sin conexión (API + web) y tolerancia del refresh por cliente, con pruebas.
- [ ] axe: 0 violaciones graves o críticas en todas las páginas. Vitest, pruebas de .NET y e2e en verde.
- [ ] Capturas `04-*` en 1440, 834 y 390 px revisadas contra el Figma.
- [ ] Documentación al día y `reportes/04-fase3-5-rediseno-web.md` + `INDICE.md` actualizados.
- [ ] `origin/main`: 0 coincidencias de atribución de IA, solo la identidad del usuario, sin secretos.

Empieza por el Bloque A. Tu primera acción debe ser decirle al usuario, en una frase, que vas a revisar las imágenes de referencia en `INS/figma/`, y luego hacerlo.
