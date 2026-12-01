# Reporte 02 — Fase 2: repositorio, pendientes de la API y web

## 1. Resumen (máx. 5 líneas)
- **Bloque A:** historial limpio de atribución a IA, protecciones contra que vuelva a pasar (ajuste de Claude Code + hooks `commit-msg` y `pre-push`) y `main` subido a `https://github.com/banna-nuel/sui`.
- **Bloque B:** 7 endpoints nuevos de la API, con pruebas: **73/73** pasan.
- **Bloque C:** dashboard web completo, con marca propia, estado en vivo y QR que se escanea de verdad. Vitest **27/27**; recorrido e2e en Edge **2/2** (1440×900 y 390×844).
- **Bloque D:** documentación actualizada.
- **Sin verificar:** F5 dentro de Visual Studio (sigue sin instalarse).

## 2. Qué se hizo

**Bloque A: repositorio y atribución**
- Auditoría: la identidad es `banna-nuel` con un email *noreply* de GitHub. Los 7 commits previos llevaban `Co-Authored-By: Claude...`.
- Antes de reescribir, se guardó en un commit el traslado de los prompts a `INS/` y se creó la rama local `backup/pre-limpieza`, que nunca se sube.
- `git filter-branch --msg-filter` reescribió solo los mensajes de `main`: mismas fechas y mismo contenido (tree) en los 8 commits, verificado.
- Tres capas de protección:
  - `.claude/settings.json` con `attribution.commit` y `attribution.pr` vacíos, `attribution.sessionUrl: false` e `includeCoAuthoredBy: false`. Los nombres se comprobaron en la documentación oficial vigente.
  - Hook `commit-msg`: quita las líneas de atribución. Se probó en una rama temporal, que después se borró.
  - Hook `pre-push` (extra): bloquea atribución, identidades ajenas, ramas `backup/*`, rutas prohibidas y patrones de secretos.
  - Copias versionadas de los hooks en `tools/git-hooks/`.
- `.claude/settings.local.json` agregado a `.gitignore`. La regla quedó también en la memoria del agente.
- Remoto `origin` conectado (estaba vacío) y subido solo `main`. Antes de cada push se repitió el escaneo sobre `origin/main..HEAD`.

**Bloque B: API**
- `GET /api/auth/me`.
- `GET /api/devices`.
- `GET /api/devices/claim-info?d=`: no consume el token; distingue enlace no válido, vencido y ya usado.
- `POST /api/devices/{id}/pause` y `/resume`.
- `POST /api/pairing/disconnect-all`.
- `GET /api/activity` con paginación por cursor.
- Evento nuevo del hub `DeviceStatusChanged`. Política de límite `account` por usuario. Migración `DeviceOwnerConcurrency`.
- 18 pruebas nuevas.

**Bloque C: web**
- Dependencias: Tailwind v4 (tokens como variables CSS y en `@theme`), React Router, TanStack Query, `@microsoft/signalr`, `lucide-react` y `qrcode`. Fuentes locales con `@fontsource`: Instrument Serif, Geist y Geist Mono.
- Tipos REST generados con `openapi-typescript` y cliente `openapi-fetch`. Eventos del hub escritos a mano en `src/realtime/events.ts`.
- Componentes propios: `Button`, `Card`, `TextField`, `StatusIndicator`/`Badge`, `Logo`, `AmbientBackground`, `CodeDisplay`, `QrTile`, `Countdown`, `Toast`, `ConfirmDialog` y `LoadingScreen`.
- Logo original (capullo de tres puntas), favicon, iconos de Android y héroe WebP (71 KB frente a 1.4 MB del PNG).
- Páginas: login, registro, panel (tarjeta de emparejamiento con todos sus estados en vivo, "Tu PC" y actividad), `/vincular`, `/emparejar` y 404.
- Herramienta de desarrollo `tools/dev/simulate-pc.mjs`.
- Pruebas: Vitest y Playwright en Edge (`npm run e2e`).

**Bloque D:** `docs/COMO-EJECUTAR.md` (secciones 1 y 6 a 9), `docs/ARQUITECTURA.md` (6.8 y 7) y `docs/DISENO.md` (6 a 8).

## 3. Archivos y proyectos clave

| Ruta | Propósito |
|---|---|
| `.claude/settings.json`, `tools/git-hooks/` | Bloqueo de la atribución a IA |
| `src/Sui.Api/Devices/DeviceService.cs` | Información de vinculación, vinculación con errores claros y pausa/reanudación |
| `src/Sui.Api/Pairing/LinkService.cs` | Lista de PCs y "Desconectar todo" |
| `src/Sui.Api/Activity/` | Actividad de la cuenta |
| `tests/Sui.Api.Tests/EndToEnd/AccountEndpointsTests.cs`, `Devices/DeviceServiceTests.cs` | Pruebas del Bloque B |
| `src/Sui.Web/src/auth/session.ts` | Token en memoria y refresh de un solo vuelo (promesa compartida + Web Locks) |
| `src/Sui.Web/src/api/` | Tipos generados, cliente tipado y errores en español |
| `src/Sui.Web/src/realtime/` | Eventos del hub y conexión SignalR |
| `src/Sui.Web/src/dashboard/PairingCard.tsx` | Tarjeta principal y sus estados |
| `src/Sui.Web/e2e/dashboard.spec.ts`, `playwright.config.ts` | Recorrido de punta a punta |
| `src/Sui.Web/scripts/` | `gen-api.mjs` y `build-assets.mjs` |
| `tools/dev/simulate-pc.mjs` | PC simulado (solo desarrollo) |
| `assets/brand/`, `reportes/capturas/` | Marca y capturas |

## 4. Decisiones tomadas

1. **Limpieza con `filter-branch --msg-filter`**, sin herramientas nuevas.
   - El filtro quita solo `Co-Authored-By` de Claude o Anthropic, `Claude-Session:` y "Generated with ... Claude". Un coautor humano se conserva (probado).
   - Se borró `refs/original`, porque el respaldo está en `backup/pre-limpieza`.
2. **Tercera capa `pre-push`**, además de lo pedido: automatiza el escaneo previo a cada push del punto A.4.6. Git no instala hooks al clonar, así que hay copias versionadas en `tools/git-hooks/`.
3. **Pausa:** el enlace activo se mantiene (como propuso el prompt). Además se invalidan los códigos pendientes y no se puede canjear un código de un PC en pausa. El agente puede seguir conectado al hub en pausa.
4. **Vinculación:** el hash del token se conserva tras usarlo, para responder "ya usado" (409 `device.already_claimed`) en lugar de "no válido". La concurrencia se controla ahora con `Device.UserId`.
5. **Política de límite `account`**, 120 por minuto por usuario, para lo que hace el panel. Así las consultas del dashboard no consumen el cupo de 10 por minuto por IP de autenticación.
6. **Actividad:** el texto en español lo pone la API y solo se exponen `id`, `type`, `text` y `occurredAt`. El cursor es la fecha; si varios eventos comparten la fecha del borde, la página los incluye todos para no perder ninguno.
7. **TypeScript 7 y `openapi-typescript`.**
   - TS 7.0.2 ya no expone la API de compilador (`factory` y `createPrinter` no existen; verificado), y `openapi-typescript` 7.13.0 la necesita (pide `typescript ^5.x`).
   - Solución: `npm run gen:api` ejecuta el generador con `npx -p typescript@5.9.3 -p openapi-typescript@7.13.0`. El proyecto sigue con TS 7.
   - Los tipos generados y `openapi/sui-api.json` quedan versionados.
8. **El código de emparejamiento en `sessionStorage`** (solo esa pestaña, hasta que vence).
   - La API guarda únicamente el hash, así que es imposible reconstruirlo desde la API al recargar.
   - Solo se muestra si coincide con el código que la API tiene pendiente.
   - Desviación menor del "refrescar reconstruye exactamente el mismo estado": otra pestaña ve "hay un código activo en otra pestaña" y puede generar otro.
9. **`/vincular` sin sesión** redirige al login con `?volver=`, y solo se aceptan rutas internas, para evitar redirecciones abiertas.
10. **Fuentes:** existen los tres paquetes `@fontsource` pedidos, así que no hizo falta usar Inter.
11. **Marca:** la primera versión del logo parecía una corona a 512 px; se afinó (cuerpo esbelto, puntas que se curvan hacia dentro) y se revisó a 16, 32, 64 y 512 px.
12. **Diseño tras revisar las capturas:**
    - El código se partía en dos líneas en escritorio: ahora va en una línea.
    - La tarjeta principal se estiraba y dejaba un hueco: ahora cada tarjeta toma la altura de su contenido.
13. **Fallo real encontrado por el e2e y corregido:** después de canjear el código y desconectar, la tarjeta volvía a mostrar el código ya usado (ver sección 7).

## 5. Cómo probarlo (paso a paso en Visual Studio)
1. **Compilar solución** y **Prueba > Ejecutar todas**. Esperado: 0 errores y 73 pruebas correctas.
2. Perfil **"Sui (API + Web)"** y **F5**. Se abren Swagger (con los endpoints nuevos) y http://localhost:5173.
3. Crear una cuenta. Esperado: el panel con "Aún no hay un PC vinculado".
4. En una terminal en la raíz: `node tools/dev/simulate-pc.mjs`. Abrir la dirección que imprime, pulsar **Vincular este PC** y luego **Ir al panel**. Esperado: "Tu PC" en **En línea**.
5. **Obtener código**. Esperado: código `XXXX-XXXX`, QR y cuenta regresiva.
6. Escanear el QR con la cámara de cualquier celular. Esperado: aparece el texto `sui://pair?c=...`. Para canjearlo sin app: en `src/Sui.Api/Sui.Api.http`, login `Mobile` (bloque 6) y canjear (bloque 7).
7. Esperado: la tarjeta pasa a "Celular enlazado" sin recargar. Probar también Desconectar, Pausar agente / Reanudar, Desconectar todo y Cerrar sesión.
8. Pruebas del frontend, en una terminal en `src/Sui.Web`: `npm test` y `npm run e2e`.

## 6. Verificación realizada

| Comando o acción | Resultado real |
|---|---|
| `dotnet build Sui.sln` | **0 advertencias, 0 errores** |
| `dotnet test --solution Sui.sln` | **73/73** (Api 72, Agent 1). Antes de la Fase 2: 55 |
| `npx vitest run` | **27/27** (4 archivos): refresh de un solo vuelo y Web Lock, token solo en memoria, errores en español, formatos, decodificación del QR con `jsqr` en 26 contenidos y zona de silencio |
| `npm run build` (tsc estricto + Vite) | Correcto. JS 492 KB (152 KB gzip), CSS 29 KB, héroe 71 KB |
| `npx playwright test` (Edge, `channel: 'msedge'`) | **2/2** (escritorio 1440×900 y móvil 390×844). Recorrido: registro por la interfaz → cerrar e iniciar sesión → vincular el PC simulado en `/vincular` → PC **En línea** → código, cuenta regresiva y **QR decodificado desde la pantalla** igual a `sui://pair?c=...` → celular canjea por API y la tarjeta pasa a **Celular conectado sin recargar** → Desconectar → Pausar (**En pausa**, botón de código deshabilitado) y Reanudar → Desconectar todo (con confirmación y evento en la actividad) → PC apagado: **Sin conexión** → cerrar sesión |
| Capturas | `reportes/capturas/02-*-escritorio.png` y `02-*-movil.png` (login, registro, panel sin PC, `/vincular`, PC en línea, código, celular conectado, en pausa) y `02-logo-*.png`. Revisadas a mano; se corrigió lo indicado en la decisión 12 |
| Emojis en archivos versionables | 0 |
| Escaneo antes de cada push (`origin/main..HEAD`): atribución, identidades ajenas, rutas prohibidas y secretos | 0 en los tres pushes del bloque (A, B y C) |
| **Auditoría de atribución sobre `origin/main`** (tras el push del Bloque C) | **13 commits, 0 coincidencias** de `claude`, `anthropic`, `co-authored-by`, `claude-session` o `generated with`; 0 identidades ajenas. Ramas en GitHub: solo `main` |

## 7. Problemas y errores

**7.1 Código usado que reaparecía (fallo real, corregido).** El e2e falló en "desconectar":
```
Locator: getByRole('region', { name: 'Emparejar celular' }).getByRole('heading', { name: 'Conecta tu celular' })
Expected: visible
Error: element(s) not found
```
Causa: la tarjeta seguía mostrando el código recién creado en la pestaña mientras la API no informara de un código pendiente, también después de canjearlo. Solución: al crear el código se marca como pendiente en el caché, y solo se muestra un código si coincide con el pendiente de la API. Después de la corrección, el e2e pasa en los dos tamaños.

**7.2 Prueba de Vitest con un texto equivocado** ("El enlace..." frente a "Este enlace..."). Se corrigió la prueba; el mensaje de la app era el correcto.

**7.3 Avisos en consola durante el e2e:** `Failed to start the connection: Error: The connection was stopped during negotiation.` Vienen del doble montaje de React StrictMode en desarrollo y de las navegaciones completas (la conexión se detiene mientras negocia). No afectan al resultado y en producción no hay doble montaje.

**7.4 No verificado (NO RESUELTO por falta de herramientas):**
- F5 en Visual Studio y el perfil "Sui (API + Web)" dentro de Visual Studio: Visual Studio sigue sin instalarse.
- El QR escaneado con la cámara de un celular real: sí se verificó decodificando la imagen renderizada.
- Lectores de pantalla reales (NVDA o Narrador): sí se verificaron roles, etiquetas y regiones `aria-live` mediante los selectores accesibles del e2e.

## 8. Pendientes y sugerencias
- **Fase 3 (agente):** el hub rechaza PCs sin vincular. El simulador lo resuelve reintentando; el agente real podría usar un endpoint propio de estado. Falta también renovar el token de vinculación si vence.
- **Refresh concurrente en el celular:** si la red reintenta un refresh ya procesado, la API lo toma como robo y revoca la sesión (y el enlace). Sugerencia: un margen de pocos segundos en el que reusar el token anterior devuelva 401 sin revocar.
- **Peso del JS (152 KB gzip):** aceptable, pero se puede dividir por rutas (SignalR y QR solo en el panel) si hace falta.
- Contraste: `leaf-500` se usa solo en iconos, indicadores y bordes de campo, como dice `docs/DISENO.md`.

## 9. Preguntas para el agente de planeación
1. ¿Se agrega el margen de tolerancia para el refresh concurrente (sección 8) antes de la app móvil?
2. ¿Confirmas que el agente puede seguir conectado (en línea) mientras está en pausa?
3. ¿Mantener el código de emparejamiento solo en la pestaña que lo generó (decisión 8) o se prefiere otra solución?
4. Para la Fase 3: ¿endpoint de estado para el agente (`GET /api/devices/self`) o reintentos de conexión al hub?
