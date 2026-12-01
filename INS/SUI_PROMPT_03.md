# SUI — Prompt 03 para el agente de desarrollo

Eres el mismo agente de desarrollo de **Sui**. Ya entregaste los reportes 00, 01 y 02 y todo está subido a `https://github.com/banna-nuel/sui`. Siguen vigentes las reglas del Prompt 01 (trabajo, reportes, seguridad, diseño) y del Prompt 02 (**sin atribución de IA en ningún commit**, escaneo antes de cada push, solo `main`, identidad del usuario).

Ejecuta los bloques **A, B, C y D en orden**, sin pausas, y detente solo ante un bloqueo o una decisión que cambie la arquitectura. Al terminar escribe `reportes/03-fase3-agente.md`. **No empieces la Fase 4.**

Los prompts viven en `INS/`; este es `INS/SUI_PROMPT_03.md`.

---

## 1. Respuestas del planificador al reporte 02

El reporte 02 salió muy bien. Las capturas de escritorio y de móvil se ven coherentes, elegantes y fieles al tulipán. Decisiones sobre tus preguntas:

| Pregunta | Decisión |
|---|---|
| 1. Margen de tolerancia para el refresh concurrente | **Sí, ahora** (Bloque B.1). La app móvil de la Fase 4 depende de esto: una red móvil inestable reintenta peticiones. |
| 2. ¿El agente puede estar en línea estando en pausa? | **Sí, confirmado.** En pausa sigue conectado al hub (para recibir "reanudar") pero no aceptará órdenes (Fase 5). |
| 3. Código de emparejamiento solo en la pestaña que lo generó | **Aceptado tal cual.** |
| 4. ¿`GET /api/devices/self` o reintentos del hub? | **Ambos, con roles distintos** (Bloque B.2): el endpoint dice *en qué estado está el PC*; los reintentos con espera creciente cubren *la red caída*. |

Además, esta fase construye **el agente real del PC** y retira la dependencia del simulador para las pruebas principales.

---

## 2. Bloque A — Correcciones de la web (según las capturas)

Revisé las 21 capturas. Corrige esto, verifica con capturas nuevas (mismos nombres con prefijo `03-`) y compara contra las `02-` para no romper nada.

1. **Contraseña con dos ojos (registro, escritorio y móvil).** Edge pinta su propio botón de mostrar contraseña además del nuestro. Ocúltalo (`::-ms-reveal` y `::-ms-clear` en los campos de contraseña y email) y deja solo el nuestro. Comprueba también el login.
2. **`/vincular`.**
   - El logo queda pegado a la esquina izquierda, sin alinearse con el contenido como en el panel. Usa el mismo contenedor y cabecera que el panel (sin el menú de cuenta si no aplica, pero con la misma alineación).
   - "Vincular este PC" y el nombre del PC tienen el mismo peso. Jerarquía: un título único, y el **nombre del PC** como dato destacado (más pequeño, en una etiqueta o línea propia con el icono de monitor), no como segundo titular.
3. **Imagen de héroe en móvil (login y registro).** El capullo del tulipán queda cortado por arriba: solo se ve el tallo. Reencuadra para que se vea **la flor completa** (ajusta altura y `object-position`), manteniendo el degradado a negro hacia el formulario. Comprueba a 390 y a 360 px de ancho.
4. **Avisos (toasts) en móvil.** En la captura `02-dashboard-en-pausa-movil` los avisos aparecen sobre los botones "Reanudar" y "Desconectar todo". Puede ser un efecto de la captura de página completa, **pero compruébalo con un viewport real de 390x844** (captura normal, no de página completa, con la pantalla desplazada en la zona de los botones). Si tapan controles: posiciónalos abajo, centrados, con margen de área segura (`env(safe-area-inset-bottom)`), que no se apilen más de 2 y que desaparezcan solos; que **nunca** cubran un botón de acción mientras se pulsa.
5. **Partículas de fondo.** No se ven en el panel ni en `/vincular`. Confirma si `AmbientBackground` está montado en todas las pantallas. Debe estar presente y ser **perceptible pero sutil** en el login/registro y el panel (sobre el fondo negro). Si hoy es invisible por exceso de tenuidad, sube un poco la opacidad o el tamaño. Respeta `prefers-reduced-motion` y la pausa con pestaña oculta. Dime en el reporte qué había.
6. **Logo.** Hoy se lee como una llama o una hoja con tres puntas, más que como un capullo de tulipán. Sin romper el actual, **crea dos variantes nuevas** en `assets/brand/variantes/` (SVG + renders a 16, 64 y 512 px en `reportes/capturas/`), ambas minimalistas y originales:
   - **Variante 1:** capullo **cerrado** formado por **dos pétalos que se solapan** (silueta ovalada con una junta curva central y la punta superior suave), sin puntas múltiples.
   - **Variante 2:** el mismo capullo en **trazo continuo fino** (línea, sin relleno), con un punto de luz.
   No cambies el logo de la web todavía: el usuario elegirá en el reporte. Deja la actual como predeterminada.
7. **Otros detalles menores:** la tarjeta "Tu PC" en móvil apila los dos botones con anchuras distintas: hazlos de ancho completo o de igual ancho. En escritorio, los botones "Pausar agente" y "Desconectar todo" deben tener el mismo ancho.

---

## 3. Bloque B — API: lo que necesita el agente real

Todo con pruebas, ProblemDetails con `code` estable, auditoría y eventos por el hub, como siempre. Si encuentras mejores nombres de ruta, úsalos y documéntalos.

1. **Tolerancia en el refresh (leeway).**
   - Problema (reporte 02, sección 8): si la red reintenta un refresh ya procesado, la API lo toma como robo y revoca la sesión y el enlace.
   - Diseño pedido: si se presenta el refresh token **inmediatamente anterior** dentro de una ventana corta (por defecto **10 segundos**, configurable) y su sucesor **aún no se usó**, no es un robo: invalida ese sucesor y emite un par nuevo. Fuera de la ventana, o si el sucesor ya se usó, se mantiene la detección de reutilización actual (revoca la sesión).
   - Pruebas: reintento dentro de la ventana (ok), fuera de la ventana (revoca), sucesor ya usado (revoca), dos refresh simultáneos con el mismo token (como mucho uno gana y no se revoca por error), y que el token intermedio quede inválido.
   - Si ves un riesgo serio en este diseño, propón la alternativa en el reporte antes de implementarla.
2. **`GET /api/devices/self`** (autenticado como PC con su token de dispositivo): devuelve si el PC está **vinculado** a una cuenta, su estado (activo / en pausa), su nombre y si tiene un token de vinculación **pendiente o vencido**. Nunca devuelve secretos ni datos de la cuenta (ni email).
3. **`POST /api/devices/self/claim-token`** (renovar el token de vinculación, autenticado como PC): si el PC aún **no está vinculado**, invalida el token anterior y emite uno nuevo (misma duración de 10 minutos) con su `claimUrl`. Si ya está vinculado: `409` con `code` estable.
4. **Desvincular un PC.** Hoy un PC vinculado no se puede quitar de la cuenta, y durante el desarrollo se vinculará muchas veces.
   - **`DELETE /api/devices/{id}`** (dueño): revoca los enlaces del PC, invalida su secreto y su token, marca el PC como eliminado (o bórralo, decide y documenta), deja auditoría y avisa por el hub (web, celular y el propio PC) con un evento específico.
   - **Web:** en la tarjeta "Tu PC", una acción secundaria **"Desvincular este PC"** con confirmación clara ("Tendrás que volver a vincularlo desde el agente"). Texto en español, sin emojis, color de peligro de la paleta.
5. **Eventos del hub para el agente:** el agente debe enterarse de: PC pausado, PC reanudado, enlace con el celular creado/revocado y **PC desvinculado**. Reutiliza `DeviceStatusChanged` y los de enlace; añade lo que falte, reflejándolo en `Sui.Shared` y en `src/realtime/events.ts` de la web.
6. Regenera OpenAPI y los tipos de la web (`npm run gen:api`). Pruebas nuevas para todo lo anterior, incluyendo accesos desde otra cuenta (404/403) y con un secreto de PC inválido (401).

---

## 4. Bloque C — El agente real (`src/Sui.Agent`)

Objetivo: el programa del PC que **se vincula solo con la cuenta, aparece "En línea" en el panel, reacciona a pausa/reanudar/desvincular y sobrevive a cortes de red**. Todavía **no ejecuta herramientas ni usa IA** (Fase 5).

Sigue la decisión de `docs/ARQUITECTURA.md` sección 2: proceso oculto (`WinExe`) en la sesión del usuario, soportando también el modo servicio.

### C.1 Estado y secretos

- Carpeta de datos del agente: `%LOCALAPPDATA%\Sui\agent\` (sobrescribible con la variable de entorno `SUI_AGENT_DATA_DIR`, para pruebas).
- Guarda ahí un archivo de estado con `deviceId` y el **secreto del PC cifrado con DPAPI** (`ProtectedData`, ámbito `CurrentUser`). El secreto no va nunca a logs, argumentos de línea de comandos ni variables de entorno.
- Escritura atómica del archivo (escribir a temporal y renombrar). Si el archivo está corrupto o no se puede descifrar, trátalo como "sin registrar" y vuelve al flujo de primer arranque (sin borrar nada más).
- Verifica la versión del paquete `System.Security.Cryptography.ProtectedData` antes de fijarla.

### C.2 Configuración

- `appsettings.json` del agente con la **URL base de la API** (desarrollo: la del perfil http/https de `Sui.Api`; producción se definirá en la Fase 8) y la URL base de la web para el `claimUrl` si hace falta.
- **TLS estricto:** nunca desactives la validación de certificados. Se acepta `http://` **solo para loopback** (`localhost`, `127.0.0.1`, `::1`); cualquier otro host exige `https://` o el agente rechaza arrancar con un error claro en el log. (Esto permite probar sin confiar en el certificado de desarrollo.)

### C.3 Máquina de estados

Implementa el ciclo de vida como una **máquina de estados explícita y testeable**, no como un `if` anidado:

1. **Sin registrar** → `POST /api/devices/register` con `Environment.MachineName` como nombre → guarda estado.
2. **Esperando vinculación** → abre el **navegador predeterminado** en `claimUrl` (una sola vez por token; `UseShellExecute`), y consulta `GET /api/devices/self` con **espera creciente** (por ejemplo 2 s, 3 s, 5 s... hasta un máximo de 15 s, con variación aleatoria) hasta que esté vinculado. Si el token vence, pide uno nuevo con `claim-token` y **vuelve a abrir el navegador una sola vez** avisando en el log (no abras pestañas en bucle: límite de reaperturas por hora).
3. **Vinculado** → obtiene el token de acceso del PC (`POST /api/devices/token`), lo renueva antes de vencer y conecta al hub `/hubs/presence`.
4. **En línea** ↔ **Reconectando**: reconexión automática con **espera exponencial con variación** (máximo unos 60 s); no satura la API si está caída; vuelve a obtener token si el anterior venció.
5. **Pausado:** al recibir el evento de pausa, el agente lo anota, sigue conectado y deja de "aceptar órdenes" (solo se registra en el log; las órdenes llegan en la Fase 5).
6. **Desvinculado o secreto inválido (401 persistente del PC):** borra su estado local (solo el archivo de estado del agente) y **vuelve al paso 1**.
7. **Apagado limpio:** al detenerse, cierra la conexión del hub para que el panel muestre "Sin conexión" al instante.

### C.4 Una sola instancia y modos de ejecución

- **Una instancia por sesión de usuario** con un `Mutex` con nombre; si ya hay una, la segunda sale en silencio con un mensaje en el log.
- Modos: ejecución normal (consola en desarrollo, con `dotnet run`) y `UseWindowsService()` (ya está). En el uso real corre oculto, sin ventana (el proyecto ya compila como `WinExe`).
- **Registro (logs) a archivo** en `%LOCALAPPDATA%\Sui\logs\`, con rotación diaria y retención corta (por ejemplo 7 días). Verifica si conviene `Serilog` + `Serilog.Sinks.File` o una implementación mínima propia; elige lo más simple y compruébalo. **Nunca** registres secretos, tokens ni cuerpos completos de respuesta.
- **Aviso al usuario "Este PC quedó vinculado a tu cuenta"** (sugerencia del reporte 01): intenta una notificación de Windows con un único intento de implementación sencilla. Si requiere empaquetado o registros del sistema, **no la implementes**: déjalo anotado como pendiente de la Fase 7 (instalador). No edites el registro de Windows.

### C.5 Estructura sugerida

`Config/`, `State/` (almacén protegido), `Api/` (cliente tipado de la API, reutilizando los contratos de `Sui.Shared`), `Realtime/` (conexión al hub y eventos), `Lifecycle/` (máquina de estados), `Hosting/` (instancia única, logging). Clases pequeñas, nombres claros, inyección de dependencias, `TimeProvider` para poder probar el tiempo.

### C.6 Pruebas del agente

En `tests/Sui.Agent.Tests` (solo Windows):
- Máquina de estados: todas las transiciones de C.3 con un cliente de API falso y reloj falso.
- Espera exponencial con variación: crece, tiene tope y se reinicia al conectar.
- Almacén de estado: ida y vuelta con DPAPI, archivo corrupto, escritura atómica, que el secreto no aparezca en claro en el archivo.
- Validación de URL: acepta `http` solo en loopback.
- Instancia única.
- **Prueba de integración con la API real en memoria** (`WebApplicationFactory<Program>` de `Sui.Api`, el hub por long polling si hace falta): el agente se registra → la prueba vincula el PC como usuario por la API → el agente pasa a **En línea** y la API lo reporta en línea → pausa y reanudación llegan al agente → "Desconectar todo" no lo tumba → **desvincular** lo devuelve al estado "sin registrar" → cerrar el agente lo deja "sin conexión".

---

## 5. Bloque D — Verificación de punta a punta, Visual Studio y cierre

1. **Recorrido real con el agente de verdad** (ya no el simulador): con la API y Vite en marcha, arranca el agente con `SUI_AGENT_DATA_DIR` temporal y una variable `SUI_AGENT_NO_BROWSER=1` que, en lugar de abrir el navegador, **escribe el `claimUrl` en un archivo** dentro de esa carpeta (solo para pruebas). Amplía el e2e de Playwright (Edge) para: leer ese archivo, abrir `/vincular` con la sesión iniciada, vincular, ver el PC **En línea**, obtener código y QR, canjear como celular por la API, pausar y reanudar (el agente lo registra en su log), **desvincular desde la web** y comprobar que el panel vuelve a "Aún no hay un PC vinculado" y el agente re-entra en "esperando vinculación". Cierra el agente y comprueba "Sin conexión". El simulador `tools/dev/simulate-pc.mjs` se conserva para pruebas rápidas.
2. **Perfil de arranque:** añade `Sui.Agent` a `Sui.slnLaunch` como **"Sui (API + Web + Agente)"** y deja el perfil anterior "Sui (API + Web)". Documenta en `docs/COMO-EJECUTAR.md` cómo usarlo, el paso a paso del primer arranque del agente (se abre el navegador, pulsas "Vincular este PC") y dónde están sus logs y su estado. Si aún no hay Visual Studio, indica lo que no se pudo verificar.
3. **Documentación:** `docs/ARQUITECTURA.md` (máquina de estados del agente, reintentos, DPAPI, leeway del refresh), `docs/COMO-EJECUTAR.md` y `docs/DISENO.md` (cambios de la web).
4. **Git:** commits pequeños por bloque lógico, **sin atribución de IA**, escaneo previo a cada push (los hooks de `tools/git-hooks/` siguen activos; verifica que lo estén). Sube a `origin/main` al terminar cada bloque.
5. **Reporte `reportes/03-fase3-agente.md`** con la plantilla de siempre. En la sección 6 incluye la **auditoría de atribución sobre `origin/main`**, y en la 9 tus preguntas para la Fase 4 (la app móvil). Actualiza `reportes/INDICE.md`.

---

## 6. Criterios de aceptación

- [ ] Los 7 puntos del Bloque A corregidos, con capturas `03-*` en escritorio y móvil; dos variantes de logo disponibles para elegir.
- [ ] Refresh con tolerancia implementado y probado en sus cinco casos.
- [ ] `GET /api/devices/self`, renovación del token de vinculación y `DELETE /api/devices/{id}` (con botón en la web) funcionan y tienen pruebas.
- [ ] El agente real se vincula solo, aparece En línea, reacciona a pausa/reanudar/desvincular, se reconecta tras cortes y deja "Sin conexión" al cerrarse. Estado cifrado con DPAPI; ningún secreto en logs.
- [ ] TLS estricto: `http` solo en loopback.
- [ ] Todas las pruebas pasan (backend, agente y Vitest) y el e2e con el agente real pasa en Edge.
- [ ] Documentación al día y `reportes/03-fase3-agente.md` + `INDICE.md` actualizados.
- [ ] `origin/main`: 0 coincidencias de atribución de IA, solo la identidad del usuario, sin secretos.

Empieza por el Bloque A. Tu primera acción debe ser decirle al usuario, en una frase, que vas a corregir los detalles de la web a partir de las capturas, y luego hacerlo.
