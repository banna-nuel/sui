# SUI — Prompt 02 para el agente de desarrollo

Eres el mismo agente de desarrollo de **Sui** (carpeta raíz `C:\Users\manue\Downloads\Proyectos\personales\sui`). Ya leíste `SUI_PROMPT_01.md` y entregaste los reportes 00 y 01. Todas sus reglas siguen vigentes (secciones 2, 3, 9 y 10 del Prompt 01: reglas de trabajo, reportes, seguridad y diseño). Este prompt las complementa; si algo de aquí contradice al Prompt 01, manda este.

Lee este documento completo y ejecuta los bloques **A, B, C y D en ese orden**. Al terminar escribe `reportes/02-fase2-web.md` y detente. **No empieces la Fase 3.**

---

## 1. Respuestas del planificador a tus preguntas

Del reporte 00 y del reporte 01:

| Pregunta | Decisión |
|---|---|
| .NET 11 (STS) o .NET 10 (LTS) | **Seguimos con .NET 11.** Está instalado, es estable (SDK 11.0.100, soporte hasta noviembre de 2028) y cambiar ahora no aporta nada. Se evaluará la subida a la siguiente LTS más adelante. |
| ¿El usuario instala Visual Studio 2026 antes de la Fase 2? | Lo instalará él por su cuenta. **Tú no lo instales.** Sigue verificando todo por línea de comandos y deja explícito en cada reporte qué quedó sin verificar en Visual Studio. Dato para `docs/COMO-EJECUTAR.md`: una fuente pública indica que Visual Studio 18.12.0 trae el SDK y runtime de .NET 11; añade que hay que usar esa versión o una posterior y que, si Visual Studio avisa de SDK no compatible al abrir `Sui.sln`, debe actualizarse. |
| ¿Un celular por PC en la v1? | **Sí, confirmado.** |
| Registro con email ya usado | **Se mantiene el 409 claro.** No hay verificación por correo en la v1. |
| ¿Mínimo de 10 caracteres de contraseña? | **Sí.** |
| ¿Endpoints "Desconectar todo" y "Pausar el agente"? | **Sí, al inicio de la Fase 2** (Bloque B). |

Además, el usuario **borró el proyecto de Supabase de Ray**. No quedan claves antiguas por cuidar; sigue sin usarse nada de Ray.

---

## 2. Bloque A — Repositorio, remoto y atribución (hacer primero)

**Contexto:** el usuario creó el repositorio `https://github.com/banna-nuel/sui.git`. Exige que **ningún commit lo muestre a Claude/Anthropic como autor, coautor o contribuidor**. GitHub lista como contribuidor a quien aparece como autor, o en un trailer `Co-Authored-By`, con un email asociado a una cuenta. Claude Code por defecto añade trailers de ese tipo a los commits que hace.

### A.1 Auditar el historial actual (antes de tocar nada)

1. Muestra, sin pegar el valor del email en el reporte, qué identidad usan `git config user.name` y `git config user.email`, y di solo si el email es una dirección `noreply` de GitHub o una dirección real. Esa identidad es la del usuario y es la que debe aparecer como autor y committer.
2. Revisa **todos** los commits existentes (`git log --all`): autor, committer y mensaje completo. Busca (sin distinguir mayúsculas) `claude`, `anthropic`, `co-authored-by`, `claude-session`, `generated with`.
3. Reporta el resultado: cuántos commits hay y cuántos tienen coincidencias.

### A.2 Limpiar el historial local si hace falta

El historial **no se ha subido a ningún remoto**, así que reescribirlo es seguro. Si A.1 encontró trailers o identidades que no son del usuario:

1. Crea antes una rama de respaldo local `backup/pre-limpieza` (no se subirá nunca).
2. Reescribe los mensajes para **quitar solo** las líneas de atribución de IA (`Co-Authored-By` que mencione a Claude o Anthropic, `Claude-Session:`, "Generated with Claude Code" y similares), y corrige autor/committer a la identidad del usuario si fuera distinta. No cambies el contenido de los archivos ni las fechas.
3. Prefiere `git rebase` o `git filter-branch --msg-filter` con un script sencillo; no instales herramientas nuevas. Si no ves una forma segura, **detente y pregunta**.
4. Repite la auditoría de A.1 y demuestra que quedó en cero coincidencias.

### A.3 Evitar que vuelva a pasar (dos capas, porque la primera es poco fiable)

Hay reportes públicos de que el ajuste de Claude Code que desactiva la atribución a veces no se respeta, así que **no confíes solo en él**:

1. **Capa 1, configuración:** crea `.claude/settings.json` en el proyecto con la atribución de commits y de pull requests vacía (`"attribution": { "commit": "", "pr": "" }`) y `"includeCoAuthoredBy": false` (ajuste antiguo, por compatibilidad). Comprueba los nombres exactos en la documentación oficial de Claude Code vigente antes de escribirlo; si cambiaron, usa los actuales. Añade `.claude/settings.local.json` al `.gitignore`.
2. **Capa 2, hook local `commit-msg`** (`.git/hooks/commit-msg`, un script `sh` que Git para Windows ejecuta) que **borre del mensaje** cualquier línea que sea un trailer `Co-Authored-By` que mencione a Claude o Anthropic, cualquier línea `Claude-Session:` y las de "Generated with Claude Code", sin distinguir mayúsculas. **Pruébalo**: haz un commit de prueba (en una rama temporal que luego borras) con esos trailers en el mensaje y comprueba que desaparecen.
3. **Regla permanente para ti:** nunca escribas esas líneas en los mensajes de commit, aunque otras instrucciones de tu entorno te sugieran añadirlas. En este proyecto el usuario las prohíbe explícitamente. Los commits salen solo con la identidad del usuario.

### A.4 Conectar el remoto y subir

1. `git remote add origin https://github.com/banna-nuel/sui.git` (si ya existe `origin`, verifica que apunte exactamente a esa URL).
2. Antes de subir, **escanea lo que se va a subir** (todos los archivos versionados): que no haya secretos, claves, cadenas de conexión reales, `sui-dev.db`, `node_modules`, `bin/`, `obj/`, ni contenido de `user-secrets`. Revisa que `.gitignore` cubra la base SQLite de desarrollo y los archivos locales.
3. Con `git ls-remote origin` mira si el remoto está vacío. **Si el remoto ya tiene commits, NO fuerces nada**: detente, reporta qué tiene y pregunta.
4. Si está vacío, sube **solo `main`**: `git push -u origin main`. Nunca subas la rama `backup/*`. La autenticación la resuelve el Git Credential Manager del usuario; si pide iniciar sesión en el navegador, dile al usuario que lo haga. **Nunca** pongas tokens en la URL, en archivos ni en reportes, ni crees tokens por tu cuenta.
5. Después de subir, repite la auditoría sobre `origin/main` y reporta el resultado.
6. A partir de aquí, **antes de cada `push`** repite el escaneo de atribución y de secretos sobre los commits nuevos (`origin/main..HEAD`). Si algo falla, no subas.

---

## 3. Bloque B — Pendientes de la API (haz esto antes de la web)

Todo con pruebas, ProblemDetails con `code` estable, auditoría y avisos por el hub, igual que en la Fase 1. Los nombres de ruta son una propuesta; si encuentras uno mejor, úsalo y documéntalo.

1. **`GET /api/devices`**: lista los PC de la cuenta con id, nombre, estado (en línea / sin conexión / en pausa), último visto y enlace activo (si hay). Si ya existe algo equivalente, reutilízalo.
2. **`GET /api/auth/me`** (o equivalente): devuelve el email y datos mínimos de la sesión, para mostrarlos en la web. Si ya existe, reutilízalo.
3. **`GET /api/devices/claim-info?d=<token>`**: con sesión iniciada, devuelve el **nombre del PC** al que corresponde el token de vinculación, **sin consumirlo**, para que la página `/vincular` lo muestre antes de pulsar el botón. Token inválido, vencido o ya usado: error claro. Sin sesión: 401.
4. **`POST /api/devices/{id}/pause`** y **`POST /api/devices/{id}/resume`**: solo el dueño. Pausar marca el PC como en pausa, **impide generar códigos nuevos** (`409`, `code: device.paused`) y avisa por el hub a la web, al celular y al propio agente. Reanudar lo revierte. Define y documenta qué pasa con el enlace activo al pausar (por defecto: **se mantiene, pero el PC no aceptará órdenes**; eso se aplicará en la Fase 5; hoy solo se refleja el estado). Idempotentes.
5. **`POST /api/pairing/disconnect-all`**: revoca todos los enlaces activos de la cuenta, avisa por el hub y deja auditoría. Idempotente.
6. **`GET /api/activity?take=&before=`**: eventos recientes de la cuenta tomados de `AuditLog`, del más nuevo al más viejo, con paginación por cursor. Devuelve solo lo seguro de mostrar: tipo de evento, texto breve y fecha. **Nunca** IP, ni tokens, ni secretos.
7. Regenera el documento OpenAPI y verifica que Swagger muestra todo.
8. Pruebas nuevas para cada endpoint, incluyendo los casos de otra cuenta (404/403) y los de pausa (código bloqueado mientras esté en pausa).

---

## 4. Bloque C — La web (`src/Sui.Web`)

Objetivo: una web **sencilla, intuitiva, moderna y elegante** que cumpla el flujo del producto (sección 1 del Prompt 01) y el diseño de la sección 10 del Prompt 01 y de `docs/DISENO.md` (con los ajustes del reporte 00: `--sui-error: #E07A5F`; `--sui-leaf-500` solo para iconos, texto grande, indicadores y bordes de campos; `--sui-text-muted` para texto secundario).

### C.1 Base técnica

- React + TypeScript (modo estricto) + Vite, ya creados. Añade solo lo necesario, **verificando en npm cada versión antes de fijarla**:
  - **Tailwind CSS v4** con su plugin de Vite; los tokens de `docs/DISENO.md` como variables CSS y en `@theme`.
  - **React Router**, **TanStack Query**, **`@microsoft/signalr`**, **`lucide-react`**, **`qrcode`** (generar el QR).
  - Tipos REST generados desde `/openapi/v1.json` con **`openapi-typescript`** y un cliente tipado (por ejemplo `openapi-fetch`); script `npm run gen:api` y los tipos generados versionados. Los eventos del hub, escritos a mano en **un solo archivo** que refleje `Sui.Shared` (mismos nombres de evento y de campos).
  - **Fuentes locales** (nada de CDN) con paquetes `@fontsource`: **Instrument Serif** para el logotipo y titulares grandes y **Geist** (variable) para la interfaz, más una mono para el código si hace falta. Si algún paquete no existe, usa Inter y explícalo en el reporte.
- Sin librerías de componentes (nada de MUI, Chakra, etc.): componentes propios y pequeños.
- `npm run build` sin errores ni advertencias de TypeScript. Mantén ligero el peso de la aplicación.
- El proxy de Vite y el `.esproj` siguen funcionando: F5 debe seguir levantando API + web.

### C.2 Sistema de diseño y marca

1. **Componentes propios:** `Button` (principal con halo, secundario, fantasma, peligro), `Card`, `Input`, `Badge` / indicador de estado, `Logo`, `AmbientBackground`, `CodeDisplay`, `QrTile`, `Countdown`, `Toast`. Con estados de foco visibles (anillo con halo lima), hover con el "destello de rocío" y deshabilitado.
2. **Logo (original, minimalista):** marca de un **capullo de tulipán** en una sola forma o trazo continuo, redondeada, que se lea a 16 px, más el texto **"sui"** en minúsculas en Instrument Serif. Entrega en `assets/brand/`: `sui-mark.svg`, `sui-logo-horizontal.svg`, `sui-mark-mono.svg` (un solo color lima) y `sui-favicon.svg`; genera además `favicon.ico`/PNG y **el icono Android** (primer plano adaptativo con la marca dentro de la zona segura y fondo negro, PNG de 432x432 y de 1024x1024) para usarlo en la Fase 4. Copia lo que use la web a `src/Sui.Web/public/`. Comprueba la legibilidad renderizando a 16, 32, 64 y 512 px y guarda esas vistas en `reportes/capturas/`.
3. **`AmbientBackground`:** canvas con **24 a 36 partículas** (luciérnagas y pétalos) lentas y de baja opacidad en `--sui-glow` y `--sui-cream`; se adapta a la densidad de píxeles; **se detiene con `prefers-reduced-motion` y cuando la pestaña no está visible**; no puede capturar clics ni tapar contenido.
4. **Imagen:** usa `tulipan-verde.png` como héroe del login y del registro, **optimizada** (WebP o AVIF, tamaño razonable) y con una capa oscura. En el resto, fondo negro limpio.
5. Cero emojis. Iconos solo de Lucide, trazo fino uniforme (por ejemplo `Monitor`, `Smartphone`, `QrCode`, `Unplug`, `Pause`, `Play`, `LogOut`, `Eye`, `EyeOff`, `Check`, `TriangleAlert`, `Clock`, `RefreshCw`).
6. Textos en **español**, trato de tú, cortos y claros. Ejemplos del tono: "Aún no hay un PC vinculado", "Obtener código", "El código vence en 04:32", "Celular conectado", "Desconectar".

### C.3 Autenticación en el cliente

- **Token de acceso solo en memoria.** El refresh token va en la cookie HttpOnly que ya establece la API (decisión 3 del reporte 01); el cliente nunca lo toca.
- Al cargar la app, intenta restaurar la sesión con `POST /api/auth/refresh`. Mientras tanto, muestra un estado de carga sobrio.
- **Un solo refresh a la vez**: promesa compartida dentro de la pestaña y **Web Locks API** (`navigator.locks`) entre pestañas para que no roten el mismo token a la vez (sugerencia del reporte 01). Si una petición recibe 401, refresca una vez y reintenta; si falla, vuelve al login conservando la ruta de retorno.
- Rutas protegidas; si ya hay sesión, `/login` y `/registro` redirigen al dashboard.
- Mapea los `code` de ProblemDetails (`rate_limited`, `pairing.invalid_code`, `device.paused`, email ya usado, validación por campo, etc.) a **mensajes en español** comprensibles. Nunca muestres texto técnico crudo.

### C.4 Páginas

1. **`/login` y `/registro`**: pantalla dividida en escritorio (héroe con el tulipán a un lado, formulario al otro) y de una columna en móvil. Validación en cliente igual que en servidor (email válido; contraseña de 10 a 128 caracteres), mostrar/ocultar contraseña, estados de carga y errores por campo, y el error de límite de peticiones explicado con calma.
2. **`/` (dashboard)**, el centro del producto:
   - **Cabecera mínima:** logo a la izquierda; a la derecha un menú de cuenta con el email y **"Cerrar sesión"** (que llama a logout).
   - **Tarjeta principal "Emparejar celular"**, con estos estados, todos en vivo:
     1. **Sin PC vinculado:** estado vacío que explica que hace falta vincular un PC e indica que el agente de Sui se instala en el PC (el agente llega en una fase posterior; no inventes un botón de descarga).
     2. **PC vinculado, sin código:** botón principal **"Obtener código"**.
     3. **Código activo:** el código `XXXX-XXXX` grande y con halo; el **QR** al lado; **cuenta regresiva** (mm:ss) hasta el vencimiento; botón "Generar otro". Al vencer, pasa a un estado "El código venció" con el botón para obtener otro, sin recargar.
     4. **Celular conectado:** estado de éxito con halo, nombre o etiqueta de la sesión móvil si existe, y botón **"Desconectar"**. Se activa **al instante** cuando el celular canjea el código, sin recargar.
   - **Tarjeta "Tu PC"**: nombre, indicador de estado (**En línea** con pulso lento en `--sui-glow`, **Sin conexión** en `--sui-leaf-500`, **En pausa** en `--sui-cream`), último visto, y los botones **"Pausar agente" / "Reanudar"** y **"Desconectar todo"** (con una confirmación sencilla, porque corta enlaces).
   - **Panel "Actividad reciente"**: lista de los últimos eventos con fecha relativa; "Cargar más" con la paginación del endpoint.
   - Todo el estado en vivo llega por el hub `/hubs/presence` (reconexión automática, aviso discreto si se pierde la conexión en tiempo real) y se refleja en el caché de TanStack Query. Refrescar la página debe reconstruir exactamente el mismo estado desde la API.
3. **`/vincular?d=<token>`**: si no hay sesión, manda al login y regresa aquí. Llama a `claim-info`, muestra el **nombre del PC** y el botón **"Vincular este PC"**; al terminar muestra éxito ("PC vinculado. Ya puedes cerrar esta pestaña") con un enlace al dashboard. Maneja token vencido, ya usado e inválido con mensajes claros.
4. **`/emparejar?c=<código>`**: es el respaldo del enlace del QR cuando se abre en un navegador. **No canjea nada** (solo el celular canjea). Muestra "Abre la app de Sui en tu celular" y el código para teclearlo.
5. Página 404 sobria.

### C.5 El QR (tiene que escanearse de verdad)

- Contenido: el enlace `sui://pair?c=XXXXXXXX` que devuelve la API (úsalo tal cual, no lo reconstruyas).
- **Fiabilidad por encima de la estética:** módulos **oscuros sobre una ficha clara** (crema `--sui-cream` o casi blanco), nivel de corrección de errores medio, **zona de silencio** de al menos 4 módulos, tamaño mínimo cómodo y esquinas redondeadas **solo en la ficha**, no en los módulos. La ficha tiene un halo sutil alrededor. No inviertas colores ni uses lima sobre negro: muchos lectores no los leen.
- **Pruébalo con un decodificador:** una prueba de Vitest que rasterice el QR generado y lo decodifique con **`jsqr`** (dependencia de desarrollo), comprobando que se recupera exactamente el contenido.

### C.6 Accesibilidad y responsive

- Contraste AA (ya medido en el reporte 00). Foco visible y orden de tabulación lógico; todo operable con teclado.
- Cambios de estado importantes anunciados con regiones `aria-live` (por ejemplo "Celular conectado"); **la cuenta regresiva no se anuncia cada segundo**.
- Respeta `prefers-reduced-motion` en todas las animaciones.
- Diseño **mobile-first**: perfecto a 390 px y a 1440 px de ancho, sin desplazamiento horizontal, áreas táctiles de al menos 44 px.

### C.7 Herramienta de desarrollo: PC simulado

Aún no existe el agente real (Fase 3). Para poder probar todo el flujo de la web, crea **`tools/dev/simulate-pc.mjs`** (Node, solo desarrollo, bien marcado como tal): registra un PC en la API, imprime la URL de vinculación para abrirla en el navegador, espera a que lo vinculen, se conecta al hub `/hubs/presence` como ese PC y queda "en línea" (con opción de salir limpiamente para ver el estado "sin conexión"). Documéntalo en `docs/COMO-EJECUTAR.md`. No lo mezcles con el código de producción.

### C.8 Pruebas del frontend

- **Vitest** (+ Testing Library donde aporte) para: refresh de un solo vuelo, mapeo de errores a español, formato del código y de la cuenta regresiva, y la decodificación del QR (C.5).
- **Recorrido de punta a punta con un navegador real** (Playwright como dependencia de desarrollo, usando el **Microsoft Edge ya instalado** con `channel: 'msedge'`; no descargues navegadores): registrar usuario por la interfaz, iniciar sesión, vincular el PC simulado desde `/vincular`, ver el PC en línea, obtener código y ver el QR, **canjear el código como celular por la API** y comprobar que la tarjeta pasa a "Celular conectado" **sin recargar**, desconectar y comprobar el estado, pausar y reanudar, "Desconectar todo", y cerrar sesión. Deja ese recorrido como script repetible (`npm run e2e`).
- Capturas de pantalla de las pantallas clave en **1440x900 y 390x844** guardadas en `reportes/capturas/02-*.png` (login, registro, dashboard en cada estado, `/vincular`). Revísalas tú mismo con ojo crítico: espaciado, contraste, alineación, que el resplandor sea sutil. Corrige lo que no se vea elegante antes de reportar.

---

## 5. Bloque D — Documentación y cierre

1. Actualiza `docs/COMO-EJECUTAR.md` (nota de Visual Studio 18.12 o posterior, el flujo web, el PC simulado, `npm run gen:api` y `npm run e2e`), `docs/ARQUITECTURA.md` (sección de la web, decisiones de autenticación en cliente, tiempo real) y `docs/DISENO.md` (componentes, logo, QR).
2. Commits pequeños y claros por bloque lógico, **solo con la identidad del usuario y sin líneas de atribución de IA** (Bloque A). Sube a `origin/main` al terminar cada bloque, tras el escaneo previo al push.
3. Escribe `reportes/02-fase2-web.md` con la plantilla del Prompt 01. Incluye en la sección 6 el resultado de la auditoría de atribución sobre `origin/main`. En la sección 7 anota cualquier cosa que NO verificaste (por ejemplo, F5 en Visual Studio si sigue sin instalarse) y en la 9 tus preguntas para el planificador. Actualiza `reportes/INDICE.md`.

---

## 6. Criterios de aceptación

- [ ] Historial limpio: **0 coincidencias** de `claude`, `anthropic`, `co-authored-by` o `claude-session` en autores, committers y mensajes de `main` y de `origin/main`, y todos los commits con la identidad del usuario.
- [ ] Hook `commit-msg` y `.claude/settings.json` creados y probados.
- [ ] `https://github.com/banna-nuel/sui.git` tiene `main` subido; sin secretos, sin `sui-dev.db`, sin `node_modules`.
- [ ] Endpoints del Bloque B implementados, con pruebas, y todas las pruebas del backend pasan.
- [ ] `npm run build` y las pruebas de Vitest pasan; el QR se decodifica en la prueba.
- [ ] El recorrido de punta a punta pasa en Edge: el dashboard refleja en vivo PC en línea, código con QR y cuenta regresiva, celular conectado, desconexión, pausa y "Desconectar todo".
- [ ] La web se ve bien a 390 px y a 1440 px; capturas guardadas; sin emojis; solo Lucide; fuentes locales.
- [ ] Logo y favicon en `assets/brand/` y en `public/`; icono Android generado.
- [ ] Documentación actualizada y `reportes/02-fase2-web.md` + `INDICE.md` al día.

Empieza por el Bloque A. Tu primera acción debe ser decirle al usuario, en una frase, que vas a auditar el historial de git, y luego hacerlo.
