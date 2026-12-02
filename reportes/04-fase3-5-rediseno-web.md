# Reporte 04 — Fase 3.5: rediseño general de la web

## 1. Resumen (máx. 5 líneas)
La web se rediseñó entera con la estructura de la plantilla de Figma y la misma identidad: el mismo tulipán y los mismos colores.
Hay un Inicio, Seguridad y Ayuda públicos, y el panel pasa a `/panel` (Resumen con una guía de tres pasos y una sola acción principal a la vez) y `/panel/actividad` (historial por días con filtros).
Las páginas públicas ya no descargan SignalR ni el generador de QR (494 kB antes, unos 385 kB ahora).
La API rechaza pedir un código con el PC sin conexión, y la tolerancia del refresh depende del cliente: 10 s en la web y 30 s en el celular.
Pruebas: 127 de .NET, 39 de Vitest y 6 e2e en Edge con el agente real, en 1440, 834 y 390 px; axe sin violaciones en 13 páginas y estados. No se empezó la app móvil.

## 2. Qué se hizo

### Bloque A — Referencia
- `INS/figma/` trae **una sola imagen**, `general.png`: una vista del lienzo completo de 1209x773 px. Incluye miniatura, página de estilos, Inicio, `/archive`, `/article` y `/about`, cada una en escritorio, tablet y móvil. No estaba vacía, así que no me detuve.
- Revisé la imagen completa y recortes ampliados de cada página. Alcanza para leer la estructura, no para medir.
- `docs/REFERENCIA-FIGMA.md` analiza:
  - páginas y navegación
  - patrones de composición, tipografía, ritmo y espacios
  - los tres tamaños
  - qué se toma y qué no
- **Licencia:** la exportación no muestra ninguna; está pendiente de confirmar en la página de la plantilla (ver sección 9).
- `INS/figma/` no se versiona: son capturas de una plantilla ajena con fotografías de terceros.

### Bloque B — Rutas y carga
- **Mapa nuevo:**
  - Públicas: `/`, `/seguridad`, `/ayuda`, `/login`, `/registro`, `/vincular` (con sesión), `/emparejar` y 404.
  - Con sesión: `/panel` y `/panel/actividad`.
  - Sin sesión, el panel lleva a `/login?volver=...`. Tras iniciar sesión se vuelve ahí, o a `/panel` si no hay ruta pendiente.
- **Carga diferida por ruta** (`React.lazy`):
  - SignalR solo viaja con `PanelLayout`.
  - El QR solo viaja con el paso 2 del Resumen.
  - `npm run bundle:report` lo mide y falla si una página pública llega a cargarlos (sección 6).

### Bloque C — Sistema visual (misma identidad)
- **Tipografía:**
  - Titulares en Geist 700-800 con interletrado negativo.
  - Acentos en Instrument Serif cursiva (añadida desde `@fontsource`, local).
- **Navegación:**
  - Píldoras: la activa en `--sui-lime-300` con texto negro y `aria-current`.
  - En móvil van en una segunda fila con desplazamiento horizontal.
- **Componentes nuevos:**
  - Del prompt: `NavPills`, `SectionHeader` (con "Ver todo" en cursiva), `StepCard`, `CtaBlock` (crema), `WordmarkFooter` ("sui" enorme recortado), `Accordion` y `EmptyState`.
  - De apoyo: `PageShell`, `SiteHeader`, `PageIntro`, `FeatureCard` y `ButtonLink`.
- **Ritmo:**
  - Escala de espacios con base 4 px.
  - Secciones separadas 64, 96 o 128 px.
  - Contenido de máximo 1248 px.
  - Rejilla de 4, 8 o 12 columnas (`sui-container`, `sui-grid`, `sui-section`).
- **Logo:** el mismo, ahora con **un solo componente y un solo origen**. `Logo` carga `assets/brand/sui-mark.svg`, así que cambiar el logo es reemplazar ese archivo (y `npm run assets` para favicon e iconos).
- **Pantallas:**
  - **Inicio:**
    - entrada con el tulipán y titular enorme
    - "Cómo funciona" en tres pasos (el 3 en "Próximamente")
    - "Lo que ya te protege"
    - "Qué hay hoy", una tabla honesta de Disponible / Próximamente
    - bloque crema y pie con la marca
  - **Seguridad:** filas Tu cuenta, Tu PC, Tu celular, Lo que ves y Próximamente.
  - **Ayuda:** 9 preguntas en dos grupos, todas las que pedía el prompt, verificadas con el comportamiento real.
  - **Login y registro:** la misma pantalla dividida, con la nueva tipografía; el logo vuelve a Inicio.
  - **Resumen:**
    - guía de tres pasos con estado visible (Hecho / Ahora / Pendiente / Próximamente) y una sola acción principal
    - "Tu PC" con las acciones peligrosas aparte, bajo "Acciones con cuidado"
    - actividad reciente (5) con "Ver todo"
    - todo en vivo por el hub
  - **Actividad:**
    - agrupada por día ("Hoy", "Ayer", fecha)
    - filtros Todo, Sesión, PC y Emparejamiento, en el cliente y por tipo de evento
    - "Cargar más" y estados vacíos cuidados
  - **`/vincular`, `/emparejar` y 404:** misma cabecera; errores y avisos con `EmptyState`.

### Bloque D — Cambios funcionales
- **Código bloqueado sin conexión:**
  - `POST /api/pairing/sessions` responde `409` con `code: device.offline` ("Tu PC está sin conexión. Abre el agente de Sui para continuar.").
  - La web deshabilita el botón con ese mismo texto.
  - La pausa se comprueba antes y manda: un PC en pausa da `device.paused` aunque esté sin conexión.
- **Tolerancia del refresh por cliente:**
  - `Jwt:RefreshReuseLeewaySeconds` ahora es `{ Web: 10, Mobile: 30 }`.
  - Se aplica según el `ClientType` de la sesión, con un máximo de 120 s.
- **Sin endpoints nuevos:**
  - La guía sale de `GET /api/devices` (`lib/guide.ts`).
  - Los filtros salen del campo `type` que la actividad ya traía (`lib/activity.ts`).
  - No hizo falta regenerar OpenAPI.

### Bloque E — Calidad
- **axe** (`@axe-core/playwright` 4.14.0): 13 páginas y estados, **0 violaciones** de cualquier impacto. Tres arreglos que salieron de la auditoría:
  1. "Ver todo" tenía un nombre accesible distinto de su texto (WCAG 2.5.3).
  2. Los enlaces "Crear cuenta" e "Iniciar sesión" dentro de una frase se distinguían solo por el color. Este fallo venía de la Fase 2.
  3. El "404" decorativo tenía poco contraste.
- **Vitest** (12 pruebas nuevas): el estado de cada paso de la guía y la frase del panel, y la agrupación por día y los filtros de la actividad.
- **e2e en Edge con el agente real**, en tres proyectos (1440x900, 834x1112 y 390x844), cubre:
  - la navegación por píldoras
  - el acordeón con teclado y `/ayuda#id`
  - el acceso sin sesión a `/` y a `/panel`, y con sesión a `/`
  - la guía en todos sus estados, código y QR, y actividad con filtro
  - pausa, desconexión, desvincular y volver a vincular
  - **el código bloqueado con el PC sin conexión**, en la web y en la API
- **45 capturas** `reportes/capturas/04-*.png`: 15 pantallas y estados por cada ancho.

### Bloque F — Documentación
- `docs/DISENO.md`:
  - tipografía, resplandor y componentes
  - secciones nuevas: 9 (ritmo, rejilla y espacios), 10 (mapa de pantallas), 11 (reglas de honestidad) y 12 (accesibilidad verificada)
- `docs/ARQUITECTURA.md`:
  - 6.4 (tolerancia por cliente)
  - 6.5 (`device.offline`)
  - 7.1 y 7.3 (estructura nueva)
  - 7.6 nueva (mapa de rutas, carga diferida y pesos)
- `docs/COMO-EJECUTAR.md`: rutas nuevas, qué ver en cada una, el e2e y `bundle:report`.
- `docs/REFERENCIA-FIGMA.md` (Bloque A).

## 3. Archivos y proyectos clave

| Ruta | Propósito |
|---|---|
| `src/Sui.Web/src/router.tsx` | Rutas nuevas y carga diferida |
| `src/Sui.Web/src/components/{PageShell,SiteHeader,NavPills,WordmarkFooter,SectionHeader,PageIntro,StepCard,CtaBlock,FeatureCard,Accordion,EmptyState}.tsx` | Sistema visual nuevo |
| `src/Sui.Web/src/components/Logo.tsx` | Único componente de logo; único origen `assets/brand/sui-mark.svg` |
| `src/Sui.Web/src/pages/{HomePage,SecurityPage,HelpPage}.tsx` | Páginas públicas |
| `src/Sui.Web/src/panel/*` | Panel: layout con la conexión en vivo, Resumen, paso 2, Tu PC, actividad reciente y Actividad |
| `src/Sui.Web/src/lib/{guide,activity}.ts` (+ pruebas) | Estado de la guía; agrupación y filtros de la actividad |
| `src/Sui.Web/src/index.css` | Contenedor, rejilla, secciones y foco sobre crema |
| `src/Sui.Web/scripts/bundle-report.mjs` | Peso por ruta y control de SignalR y QR |
| `src/Sui.Web/e2e/{sitio.spec.ts,dashboard.spec.ts,helpers.ts}` | e2e en tres anchos con axe |
| `src/Sui.Api/Pairing/PairingService.cs`, `Common/SuiException.cs`, `Sui.Shared/Errors/ErrorCodes.cs` | `device.offline` |
| `src/Sui.Api/Security/SecurityOptions.cs`, `Auth/AuthService.cs` | Tolerancia del refresh por cliente |
| `tests/Sui.Api.Tests/Auth/RefreshLeewayTests.cs`, `EndToEnd/PairingFlowTests.cs`, `Pairing/PairingServiceTests.cs` | Pruebas del Bloque D |
| `docs/REFERENCIA-FIGMA.md`, `docs/DISENO.md`, `docs/ARQUITECTURA.md`, `docs/COMO-EJECUTAR.md` | Documentación |

## 4. Decisiones tomadas
- **Bloque de llamada a la acción en crema** (`--sui-cream`), en lugar del naranja de la plantilla: es el único token cálido de la paleta y da el mismo contraste de "bloque de color". Sin remaches ni texturas.
- **Todo oscuro:** la plantilla alterna secciones claras; Sui se queda en negro y diferencia bloques con bordes y `moss-950`.
- **Resplandor escaso:**
  - En la cabecera, "Crear cuenta" e "Ir al panel" son secundarios, para que cada pantalla tenga un único botón con halo.
  - Un botón deshabilitado pierde el halo.
- **Inicio con una tabla "Qué hay hoy"**, inspirada en la tabla de la plantilla: es la forma más clara de cumplir la regla de honestidad.
- **El paso 2 sigue siendo el "actual" aunque el PC esté sin conexión o en pausa:** explica por qué no se puede y bloquea su acción, en vez de saltar a otro paso.
- **Presencia simulada en las pruebas HTTP:**
  - Las que piden códigos pero no tratan de la presencia marcan el PC como conectado solo durante esa petición (`WhileDeviceOnlineAsync`).
  - Una prueba nueva conecta el PC de verdad por el hub.
  - La primera versión dejaba el PC marcado y rompía dos pruebas de presencia (sección 7).
- **Configuración de la tolerancia:** `Jwt:RefreshReuseLeewaySeconds:Web` y `:Mobile`, con un tope fijo de 120 s en el código. El valor antiguo, un número, deja de leerse; no hay configuraciones desplegadas que dependan de él.
- **axe 4.14.0** y no 4.14.1: la 4.14.1 salió hace una semana; la 4.14.0 tiene siete. Fijada con versión exacta.
- **Bloques B y C en un mismo commit:** las rutas nuevas son las páginas nuevas, y separarlas obligaba a escribir páginas provisionales para tirarlas.
- **Comparación con la referencia:**

| Se parece | Se aleja a propósito |
|---|---|
| Píldoras centradas en la cabecera; entrada fuerte con la marca como protagonista; rejillas de tarjetas; "Ver todo" en cursiva serif; bloque de color casi al final; pie con la marca enorme y enlaces pequeños; títulos centrados en las páginas secundarias; filas etiqueta / párrafo (About); filas con línea discontinua (Cinema Selects); cierre en cursiva ("End of feed") | Paleta (solo tokens del tulipán); sin fotografías salvo el tulipán; sin secciones claras; sin remaches; en el panel, el pie es compacto (la marca enorme distrae de la tarea) |

## 5. Cómo probarlo (paso a paso en Visual Studio)
1. Perfil **"Sui (API + Web + Agente)"** y **F5**. Se abre **Inicio** en http://localhost:5173.
2. Recorre las píldoras **Inicio**, **Seguridad** y **Ayuda**. En Ayuda, abre las preguntas con clic o con Tab y Enter.
3. **Crear cuenta**: entras a **/panel** con el paso 1 como actual.
4. El agente abre `/vincular`: vincula y vuelve al panel. El paso 1 queda hecho y el paso 2 pasa a ser el actual.
5. **Obtener código** (código, QR y cuenta regresiva). Pausa y reanuda desde "Tu PC".
6. **Detén el agente** (o cierra solo el agente): "Sin conexión" y el botón del paso 2 deshabilitado con el mensaje.
7. **Actividad**: el historial por días; prueba los filtros.
8. Sin Visual Studio: API (`dotnet run --project src/Sui.Api --launch-profile https`), web (`npm run dev` en `src/Sui.Web`) y agente (`dotnet run --project src/Sui.Agent`).

**No verificado en Visual Studio** (sigue sin instalarse): F5 con los perfiles de `Sui.slnLaunch`. Todo lo demás se verificó por línea de comandos y con el e2e.

## 6. Verificación realizada
- **.NET:** `dotnet build Sui.sln` con 0 advertencias y 0 errores. `dotnet test --solution Sui.sln`: **127 correctas** (`Sui.Api.Tests` 87, `Sui.Agent.Tests` 40), dos corridas seguidas.
- **Web:**
  - `npx vitest run`: **39 correctas** (6 archivos).
  - `npx tsc --noEmit` y `npm run build`: sin errores.
- **e2e:** `npx playwright test` (Edge, proyectos escritorio 1440, tablet 834 y móvil 390). **6 de 6 correctas** en dos corridas completas seguidas, más una tercera de escritorio para el resumen de axe.
- **axe:** WCAG 2.0, 2.1 y 2.2, A y AA. **0 graves o críticas y 0 menores** en Inicio, Seguridad, Ayuda, login, registro, 404, `/emparejar`, `/vincular`, Resumen (sin PC, en línea, con código, sin conexión) y Actividad.
- **Capturas:** 45 `04-*.png`. Revisadas a mano en los tres anchos y comparadas con la referencia; lo que se corrigió está en la sección 7. Ningún desborde horizontal en ninguna página (medido).
- **Peso por ruta** (`npm run bundle:report`; antes era un solo paquete de **494.5 kB, 152.5 gzip**):

| Ruta | JS | gzip | SignalR | QR |
|---|---|---|---|---|
| `/` | 389.3 kB | 126.4 kB | no | no |
| `/seguridad` | 389.1 kB | 126.9 kB | no | no |
| `/ayuda` | 386.1 kB | 125.2 kB | no | no |
| `/login` | 382.0 kB | 123.9 kB | no | no |
| `/registro` | 382.1 kB | 123.9 kB | no | no |
| `/vincular` | 384.5 kB | 124.6 kB | no | no |
| `/panel` | 491.2 kB | 157.1 kB | sí | sí |
| `/panel/actividad` | 448.5 kB | 141.3 kB | sí | no |

  Las páginas públicas bajan unos 105 kB (un 21 %, unos 26 kB comprimidos).

- **Auditoría de atribución sobre `origin/main`:**
  - Antes del push de este bloque, 26 commits: 0 coincidencias de `claude|anthropic|co-authored-by|claude-session|generated with` en autor, committer o mensaje.
  - Una sola identidad (`banna-nuel`, el correo del usuario).
  - 0 rutas prohibidas (`.db`, `node_modules`, `bin`, `obj`, `secrets.json`, `.env`, `settings.local.json`) y 0 patrones de secretos.
  - Ramas remotas: solo `main`.
  - El escaneo se repitió antes de cada uno de los 5 pushes de esta fase.
  - Los hooks `commit-msg` y `pre-push` de `tools/git-hooks/` siguen activos.

## 7. Problemas y errores
- **El gate de edición y un script viejo:**
  - **Qué pasó:** dos veces mandé crear un script y ejecutarlo en el mismo paso. El gate rechazó la escritura y `node` ejecutó el script de la fase anterior que seguía en esa ruta.
  - **Primera vez:** falló antes de escribir nada.
  - **Segunda vez:** creó un `src/Sui.Web/Sui.slnLaunch` suelto (escribe relativo a la carpeta actual) y falló en el siguiente paso. Lo vi en `git status`, lo borré al momento, sin efecto en el repositorio.
  - **Desde entonces:** los scripts se escriben y se ejecutan en pasos distintos, comprobando antes su primera línea.
- **Dos pruebas de presencia fallaron** (`Devices_ListsOnlyTheAccountsPcs_WithTheActiveLink` y `PresenceHub_ShowsPcOnline_...`): el PC se quedaba marcado como conectado. Resuelto con `WhileDeviceOnlineAsync` (sección 4).
- **`error CS0103: El nombre 'StatusCodes' no existe en el contexto actual`** en una prueba nueva. Se comprueba el número (409).
- **e2e, primera corrida:**
  - **`/ayuda#vincular` no abría la pregunta** si ya estabas en Ayuda: el acordeón solo leía el ancla al montarse. Ahora también reacciona al cambio de ancla.
  - **Tres violaciones de axe**, las de la sección 2 (Bloque E).
  - **Una cuarta, `color-contrast`, en Inicio (tablet):** axe midió a mitad de la animación de entrada de las tarjetas. La prueba ahora espera a que terminen las animaciones finitas antes de auditar.
- **Revisión visual de las capturas:**
  - En escritorio, la imagen del tulipán terminaba en un borde recto: se añadió un fundido inferior.
  - En tablet, el párrafo de la entrada cruzaba el tallo: se estrechó. Un intento de mover la imagen no tuvo efecto (a ese ancho la imagen desborda en vertical, no en horizontal) y se revirtió.
  - En el paso 2, el texto "Obtén un código" salía dos veces.
  - El botón deshabilitado conservaba el halo.
- **En mi script de capturas** (no en el e2e), esperar a "network idle" contra el servidor de desarrollo de Vite no terminaba nunca. Uso la carga de la página y la aparición de `main`.
- Nada NO RESUELTO.

## 8. Pendientes y sugerencias
- **Referencia de Figma en alta resolución:** con exportaciones a tamaño real de cada página se podrían comparar tamaños y espacios con más precisión. La estructura sí se pudo comparar.
- **Lector de pantalla real:** la accesibilidad se verificó con axe y el teclado (e2e). Falta una pasada con NVDA o Narrador.
- **Peso común:** React, React Router y TanStack Query son unos 380 kB en todas las rutas. Si se quiere bajar más, el siguiente paso sería revisar qué parte de TanStack Query necesitan de verdad las páginas públicas (hoy solo el menú de cuenta y la sesión).
- La página `/emparejar` se queda como respaldo del QR hasta que exista la app.

## 9. Preguntas para el agente de planeación (Fase 4, app móvil)
1. **Logo:** sigue pendiente elegir entre la variante 1, la 2 o el actual. Con el componente único, cambiarlo en la web es reemplazar `assets/brand/sui-mark.svg`. ¿Se elige antes de la app para que el icono de Android salga con el definitivo?
2. **Canjear con el PC sin conexión:** hoy solo se bloquea **pedir** un código. Si el agente se cae después, el celular aún puede canjearlo y queda enlazado a un PC sin conexión. ¿La app debe avisar ("tu PC está sin conexión") o la API debe rechazar también el canje?
3. **Diseño de la app:** ¿la app reutiliza este sistema (píldoras, `StepCard`, crema para la llamada a la acción, Geist con acentos en Instrument Serif) adaptado a MAUI, o se define un sistema propio para Android?
4. **Licencia de la plantilla de Figma:** ¿puede el usuario confirmar la licencia en la página de la plantilla para anotarla en `docs/REFERENCIA-FIGMA.md`?
5. **Distribución de la app:** ¿APK para instalar a mano durante el desarrollo, o se prepara ya la ficha de Google Play (afecta al identificador del paquete y a la firma)?
6. **Esquema `sui://pair`:** siguen pendientes las preguntas del reporte 03 que se dejaron para la Fase 4: el registro del esquema `sui://`, desvincular desde el PC, las aperturas del navegador y si la app usará el hub de presencia actual.
