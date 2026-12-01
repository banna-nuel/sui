# Reporte 03 — Fase 3: web pulida, API del agente y agente real

## 1. Resumen (máx. 5 líneas)
El agente de Windows ya es real: se registra, abre el navegador para que lo vincules, queda **En línea**, sigue la pausa y la reanudación, se reconecta solo tras cortes y vuelve a empezar si lo desvinculas desde la web. Su secreto se guarda cifrado con DPAPI.
La API suma tolerancia a reintentos de red en el refresh, `GET /api/devices/self`, renovación del token de vinculación y `DELETE /api/devices/{id}` (botón "Desvincular este PC" en la web).
Se corrigieron los 7 detalles de la web de las capturas 02 y hay dos variantes de logo para elegir.
Pruebas: 122 de .NET (82 API + 40 agente), 27 de Vitest y el e2e en Edge **con el agente real**: todo en verde. `origin/main` sin atribución de IA.

## 2. Qué se hizo

### Bloque A — Correcciones de la web
1. **Dos ojos en la contraseña:** se ocultan los botones propios de Edge (`::-ms-reveal`, `::-ms-clear`) en contraseña y email; solo queda el nuestro (registro y login).
2. **`/vincular`:** misma cabecera y contenedor que el panel (logo alineado con el contenido). Un solo título, "Vincular este PC", y el nombre del PC como dato destacado en una etiqueta con el icono de monitor (`data-testid="claim-device-name"`).
3. **Héroe en móvil:** reencuadre (`object-position: 50% 8%` en móvil) para que se vea la flor completa, manteniendo el degradado a negro. Capturado a 390 y a 360 px (`03-login-movil`, `03-login-360px-movil`).
4. **Avisos en móvil:** comprobado con un viewport real de 390x844 (`03-avisos-viewport-movil.png`, captura de pantalla, no de página completa). Ahora son píldoras compactas abajo y centradas, con margen de área segura, como máximo 2 (en móvil solo el último), desaparecen a los 3.5 s y **no capturan toques**: el e2e comprueba `pointer-events: none` y pulsa "Reanudar" con el aviso visible. El panel tiene relleno inferior extra.
5. **Partículas:** **qué había:** `AmbientBackground` sí estaba montado en el panel y en `/vincular`, pero el `body` pintaba un fondo negro opaco **por encima** del canvas (que está en `z-index` negativo), así que nunca se veía. Ahora solo `html` pinta el fondo, las partículas son algo más grandes y opacas (sutiles, pero perceptibles) y también están en login y registro. Siguen respetando `prefers-reduced-motion` y la pausa con la pestaña oculta.
6. **Logo:** dos variantes nuevas, sin cambiar el logo de la web:
   - `assets/brand/variantes/sui-variante-1-petalos.svg`: capullo cerrado con dos pétalos que se solapan.
   - `assets/brand/variantes/sui-variante-2-trazo.svg`: el mismo capullo en trazo continuo fino, con un punto de luz.
   - Renders en `reportes/capturas/03-logo-variante-{1,2}-{16,64,512}px.png`.
7. **Botones de "Tu PC":** mismo ancho en móvil y en escritorio. En el Bloque D se ajustó otra vez: en escritorio la columna es estrecha y "Desconectar todo" se partía en dos líneas, así que ahora la fila se parte en dos botones de ancho completo cuando no caben, sin cortar el texto (`03-dashboard-pc-en-linea-escritorio.png`).

### Bloque B — API para el agente
- **Tolerancia en el refresh:**
  - Si llega el refresh token inmediatamente anterior dentro de 10 s (`Jwt:RefreshReuseLeewaySeconds`) y su sucesor no se usó, se descarta el sucesor y se emite un par nuevo (auditoría `auth.refresh_retry_accepted`).
  - Fuera de la ventana, o con el sucesor ya usado, se revoca la sesión como antes.
  - Presentar el sucesor descartado da 401 sin revocar nada.
  - Columnas nuevas `ReplacedByTokenId` y `RevokedAt` (migración `RefreshLeewayAndDeviceRemoval`). `RevokedAt` es token de concurrencia, como `UsedAt`.
- **`GET /api/devices/self`** (token de PC): `deviceId`, `name`, `isClaimed`, `status`, `claimToken` (`None`/`Pending`/`Expired`) y su vencimiento. Ni email ni secretos.
- **`POST /api/devices/self/claim-token`:** token de vinculación nuevo (10 min). El anterior deja de servir. 409 `device.already_claimed` si ya está vinculado.
- **`DELETE /api/devices/{id}`:**
  - borrado lógico (`Status = Removed`; se conserva el historial)
  - secreto invalidado, códigos pendientes anulados y enlaces revocados (`device_removed`)
  - auditoría `device.removed` ("PC desvinculado")
  - evento `DeviceRemoved` por el hub al dueño y al PC
  - 404 para otra cuenta
- Un PC eliminado recibe 401 en `/token` y `/self`, y el hub lo rechaza. No aparece en el panel ni se pueden crear códigos para él.
- **Límite `agent`:** 60/min por PC (`RateLimits:AgentPerMinute`).
- **Web:** botón "Desvincular este PC" con confirmación ("Tendrás que volver a vincularlo desde el agente") en color de peligro. El evento `DeviceRemoved` lo quita del panel en vivo. Tipos regenerados con `npm run gen:api`.

### Bloque C — Agente real (`src/Sui.Agent`)
- **Máquina de estados explícita** (`Lifecycle/AgentLifecycle.cs`):
  - `Starting → Unregistered → WaitingClaim → Claimed → Online ↔ Reconnecting`
  - `Removed → Unregistered`
  - `Stopped` al cerrar
  - Detalle en `docs/ARQUITECTURA.md`, sección 8.
- **Esperas:**
  - Consulta de vinculación: 2, 3, 5, 8, 13 y luego 15 s.
  - Reconexión y errores de red: 1, 2, 4... hasta 60 s.
  - Todas con jitter de +-20 %.
  - La página de vinculación se abre una vez por token, con un límite de 3 aperturas por hora.
- **Estado:** `%LOCALAPPDATA%\Sui\agent\state.json` con escritura atómica. El secreto va cifrado con DPAPI (usuario actual). Si el archivo está dañado o no se puede descifrar, el agente se registra de nuevo. `SUI_AGENT_DATA_DIR` cambia la carpeta.
- **Cliente HTTP y hub:**
  - Contratos de `Sui.Shared`.
  - Errores como `AgentApiException` (sin tokens en los mensajes).
  - El token de PC va solo en memoria y se renueva antes de vencer.
  - En el hub, el token viaja en la cabecera `Authorization`.
- **URL segura:** `Agent:ApiBaseUrl` y la página de vinculación deben ser https. http solo se acepta hacia este mismo equipo, y nunca se abre `file:` ni `javascript:`.
- **Una sola copia** por usuario y carpeta (Mutex). **Logs** diarios con 7 días de retención en `%LOCALAPPDATA%\Sui\logs`.
- **`SUI_AGENT_NO_BROWSER=1`** escribe el enlace en `claim-url.txt` en lugar de abrir el navegador.
- **Pruebas** (`tests/Sui.Agent.Tests`, 40):
  - máquina de estados con reloj y esperas paso a paso
  - esperas y límite de aperturas
  - DPAPI y archivos dañados
  - validación de URLs
  - una sola copia y logs con rotación
  - integración del agente real (HTTP + SignalR + DPAPI) contra la API completa en memoria: vincular, en línea, pausa en el log, desvincular y volver a registrarse

### Bloque D — Verificación, arranque y documentación
- **e2e con el agente real** (`src/Sui.Web/e2e/agent.ts`): compila y lanza el agente con una carpeta temporal y `SUI_AGENT_NO_BROWSER=1`. Recorrido:
  1. Lee `claim-url.txt`, vincula y ve el PC **En línea**.
  2. Obtiene código y QR (decodificado) y lo canjea como celular.
  3. Desconecta.
  4. Pausa y reanuda, y lo confirma en el log del agente.
  5. Desconecta todo.
  6. **Desvincula** y vuelve a "Aún no hay un PC vinculado". El agente pide un enlace nuevo y vuelve a "esperando vinculación".
  7. Vuelve a vincular, **cierra el agente** y la web lo ve **"Sin conexión"**.
- El simulador `tools/dev/simulate-pc.mjs` se conserva. El e2e lo usa solo para hacer de celular.
- `Sui.slnLaunch`: perfil nuevo **"Sui (API + Web + Agente)"**; se mantiene "Sui (API + Web)".
- Documentación:
  - `docs/ARQUITECTURA.md`: tolerancia del refresh en 6.4 y sección 8 nueva sobre el agente.
  - `docs/COMO-EJECUTAR.md`: perfil nuevo, sección 6.1 sobre el primer arranque, logs y estado, y el e2e.
  - `docs/DISENO.md`: avisos y acciones de la tarjeta "Tu PC".

## 3. Archivos y proyectos clave

| Ruta | Propósito |
|---|---|
| `src/Sui.Api/Auth/AuthService.cs` | Refresh con tolerancia (`HandleReusedTokenAsync`, `RotateAsync`) |
| `src/Sui.Api/Devices/DeviceService.cs`, `DeviceEndpoints.cs` | `/self`, renovación del token de vinculación, desvincular |
| `src/Sui.Api/Data/Migrations/*_RefreshLeewayAndDeviceRemoval.cs` | Columnas `ReplacedByTokenId` y `RevokedAt` |
| `src/Sui.Shared/Devices/DeviceContracts.cs` | `DeviceStatus.Removed`, `DeviceSelfResponse`, `ClaimTokenResponse`, `ClaimTokenState` |
| `src/Sui.Agent/Lifecycle/AgentLifecycle.cs` | Máquina de estados |
| `src/Sui.Agent/Lifecycle/Pacing.cs` | Esperas, jitter y límite de aperturas |
| `src/Sui.Agent/State/AgentStateStore.cs` | Estado con DPAPI y escritura atómica |
| `src/Sui.Agent/Api/SuiApiClient.cs`, `DeviceTokenSource.cs` | Cliente HTTP y token de PC en memoria |
| `src/Sui.Agent/Realtime/SignalRPresenceChannel.cs` | Conexión al hub |
| `src/Sui.Agent/Hosting/SingleInstanceGuard.cs`, `FileLoggerProvider.cs` | Una sola copia y logs diarios |
| `src/Sui.Agent/Configuration/AgentOptions.cs` | Configuración y validación de URLs |
| `tests/Sui.Api.Tests/Auth/RefreshLeewayTests.cs`, `EndToEnd/AgentEndpointsTests.cs` | Pruebas del Bloque B |
| `tests/Sui.Agent.Tests/*` | Pruebas del agente |
| `src/Sui.Web/e2e/agent.ts`, `e2e/servers.ts`, `e2e/dashboard.spec.ts` | e2e con el agente real |
| `src/Sui.Web/src/dashboard/DeviceCard.tsx`, `src/realtime/*` | Desvincular y evento `DeviceRemoved` |
| `Sui.slnLaunch` | Perfil "Sui (API + Web + Agente)" |
| `assets/brand/variantes/*.svg` | Variantes de logo |

## 4. Decisiones tomadas
- **Tolerancia del refresh tal como se pidió**, con dos refuerzos:
  - **Qué cuenta como reintento:** solo el token inmediatamente anterior y solo si su sucesor no se usó. Así un ladrón que reusa un token viejo sigue disparando la revocación.
  - **Concurrencia:** `RevokedAt` es token de concurrencia, así que de dos reintentos simultáneos gana uno.
  - **Riesgo residual:** quien robe un refresh token y lo use en menos de 10 s, antes que el dueño, gana esa carrera. Es el mismo riesgo que ya existía sin la tolerancia; la ventana es corta y configurable. No vi un riesgo que justificara otro diseño.
- **Desvincular es un borrado lógico** (`Removed`): conserva la auditoría y el historial de enlaces, e invalida el secreto (se reemplaza su hash por el de un valor aleatorio).
- **La reconexión la hace la máquina de estados, no SignalR:** así cada intento vuelve a validar las credenciales y distingue "sin red" (reintentar) de "desvinculado" (401, empezar de cero). Para saber si el hub aceptó al PC se usa el mismo truco que las pruebas de la API: invocar un método inexistente.
- **Logs propios en lugar de Serilog:**
  - Verifiqué `Serilog.Sinks.File` 7.0.0 en NuGet, pero para un archivo diario con 7 días bastan unas 100 líneas sin dependencias, que además se prueban con reloj falso.
  - Los mensajes nunca incluyen el secreto, los tokens ni la URL de vinculación.
  - `StoredCredentials.ToString()` oculta el secreto.
- **Notificación de Windows al vincular: pendiente para la Fase 7.**
  - Una notificación nativa exige registrar un AppUserModelID (acceso directo en el menú Inicio o registro), y no se toca el registro sin permiso.
  - Hoy queda en el log: "Este PC quedó vinculado a tu cuenta".
- **Mutex por carpeta de datos:** permite que las pruebas y el e2e corran su propio agente sin chocar con el real del usuario.
- **Límite de aperturas del navegador en memoria:** se reinicia si el agente se reinicia. Persistirlo complica poco, pero no lo pidieron; lo dejo como pregunta.
- **`claim-url.txt` (solo con `SUI_AGENT_NO_BROWSER=1`):** contiene el token de vinculación, en la carpeta privada del usuario. Dura 10 minutos y se borra al vincular. Es solo para pruebas, como pedía el prompt.
- **Versiones verificadas en NuGet:** `Microsoft.AspNetCore.SignalR.Client` 11.0.0, `System.Security.Cryptography.ProtectedData` 11.0.0 y `Microsoft.Extensions.TimeProvider.Testing` 11.0.0.
- **Prueba existente del refresh ajustada:**
  - `Refresh_RotatesTheToken_AndReusingTheOldOneRevokesTheWholeSession` reusaba el token anterior al instante, lo que ahora es un reintento legítimo.
  - Ahora usa primero el sucesor y después reusa el viejo, que es el caso de robo.

## 5. Cómo probarlo (paso a paso en Visual Studio)
1. Abre `Sui.sln`. En la lista de perfiles de inicio elige **"Sui (API + Web + Agente)"** y pulsa **F5**.
2. El agente abre el navegador en `http://localhost:5173/vincular?d=...`. Inicia sesión si hace falta y pulsa **Vincular este PC**. En unos segundos, **Ir al panel** muestra el PC **En línea**.
3. **Pausar agente** / **Reanudar**: el log del agente (`%LOCALAPPDATA%\Sui\logs\agent-AAAAMMDD.log`, o la ventana Salida) muestra "Agente en pausa" y "Agente reanudado".
4. **Desvincular este PC** > **Desvincular**: el panel vuelve a "Aún no hay un PC vinculado" y el agente abre de nuevo el navegador para volver a vincularlo.
5. Detén la depuración: el panel muestra el PC **Sin conexión**.
6. Sin Visual Studio: `dotnet run --project src/Sui.Api --launch-profile https`, `npm run dev` en `src/Sui.Web` y `dotnet run --project src/Sui.Agent`.

**No verificado en Visual Studio** (sigue sin instalarse): el perfil "Sui (API + Web + Agente)" de `Sui.slnLaunch`, el perfil `Sui.Agent` en F5 y la ventana Salida. Lo verifiqué todo por línea de comandos: el ejecutable real del agente contra la API real, y el e2e.

## 6. Verificación realizada
- `dotnet build Sui.sln`: 0 advertencias, 0 errores.
- `dotnet test --solution Sui.sln`: **122 correctas** (`Sui.Api.Tests` 82, `Sui.Agent.Tests` 40), 0 errores. Las del agente, 4 veces seguidas sin fallos.
- Refresh con tolerancia, cinco casos:
  - reintento dentro de la ventana (`RetryWithinTheWindow_...`)
  - fuera de la ventana (`RetryOutsideTheWindow_RevokesTheSession`)
  - sucesor ya usado (`RetryAfterTheSuccessorWasUsed_...`)
  - token intermedio inválido sin revocar (`TheIntermediateTokenIsInvalid_...`)
  - dos refresh simultáneos dejan exactamente un token válido y la sesión viva (`TwoSimultaneousRefreshes_...`)
- `npx vitest run`: 27 correctas. `npx tsc --noEmit` y `npm run build`: sin errores.
- `npx playwright test` (Edge, 1440x900 y 390x844) con el agente real: **2 de 2 correctas**. Log del agente en el recorrido de escritorio:
  ```
  Estado del agente: Unregistered (sin registrar).
  Estado del agente: WaitingClaim (esperando que lo vincules desde el navegador).
  Este PC quedó vinculado a tu cuenta.
  Estado del agente: Claimed (vinculado, conectando).
  Estado del agente: Online (en línea).
  Agente en pausa desde la web: no aceptará órdenes hasta que se reanude.
  Agente reanudado desde la web.
  El PC se desvinculó desde la web.
  Estado del agente: Removed (desvinculado).
  Este PC ya no está vinculado a ninguna cuenta (...). Se borra su estado y se registrará de nuevo.
  Estado del agente: Unregistered (sin registrar).
  Estado del agente: WaitingClaim (esperando que lo vincules desde el navegador).
  Este PC quedó vinculado a tu cuenta.
  Estado del agente: Online (en línea).
  ```
- Prueba manual del ejecutable contra la API real (`http`, puerto 5025):
  - registro, `state.json` y `claim-url.txt` creados, log en UTF-8
  - una segunda copia se cierra con "Ya hay un agente de Sui en ejecución..."
  - el log no contiene `d=`, "secreto" ni "Bearer"
- Capturas nuevas `03-*` en escritorio y móvil, entre ellas `03-desvincular-confirmar-*`, `03-dashboard-desvinculado-*` y `03-dashboard-pc-sin-conexion-*`.
- **Auditoría de atribución sobre `origin/main`** (todo el historial, 18 commits antes del push de este bloque):
  - 0 coincidencias de `claude|anthropic|co-authored-by|claude-session|generated with` en autor, committer o mensaje.
  - Una sola identidad (`banna-nuel`, el correo del usuario).
  - 0 rutas prohibidas en el árbol (`.db`, `node_modules`, `bin`, `obj`, `secrets.json`, `.env`, `settings.local.json`).
  - 0 patrones de secretos en los cambios de la fase.
  - Ramas remotas: solo `main`; `backup/pre-limpieza` sigue solo en local.
  - Los hooks `commit-msg` y `pre-push` de `tools/git-hooks/` están activos y son idénticos a los versionados.
  - El escaneo se repitió antes de cada push (Bloques A, B, C y D).

## 7. Problemas y errores
- **Script de edición del Bloque B:** `bash: unexpected EOF while looking for matching '''`. El script de node en un heredoc no se pudo interpretar y no se aplicó nada. Se reescribió como archivo en la carpeta temporal y se ejecutó con `node`.
- **Dos pruebas fallaron tras el Bloque B:**
  - La del refresh ya citada (cambio de comportamiento esperado).
  - `Remove_...` esperaba "PC desvinculado" como primera actividad, pero la entrada "Un PC no pudo identificarse" (el intento de token del PC ya eliminado, que la prueba provoca a propósito) quedó primera por tener la misma hora. Se cambió a "contiene".
- **"Desvincular este PC" se veía verde oliva:** la variante fantasma del botón imponía su color de texto. Se fuerza `--sui-error` con el modificador importante de Tailwind 4.
- **"Desconectar todo" en dos líneas en escritorio:** corregido (ver Bloque A, punto 7).
- **Acentos mal en la consola** al lanzar el agente a mano (`Se abri� la p�gina`): solo afecta a la consola por su página de códigos. El agente es `WinExe` y en uso normal no tiene consola; el archivo de log está en UTF-8 correcto.
- **`Error: Failed to start the connection: ... stopped during negotiation`** en la consola del navegador durante el e2e: aparece al navegar mientras SignalR negocia. Ya ocurría en la Fase 2, es inofensivo y la conexión se rehace en la página siguiente.
- **Redirección http → https en desarrollo (encontrado al dejar el proyecto corriendo):**
  - Con la API en el perfil `https` (el de F5), `http://localhost:5025` respondía 307 hacia https.
  - Al seguir la redirección, `HttpClient` quita la cabecera `Authorization`. El agente recibía 401, lo tomaba como "desvinculado" y se habría registrado de nuevo en bucle.
  - Mi prueba manual no lo vio porque usé el perfil `http`, que no redirige.
  - El certificado de desarrollo **no está marcado como confiable** en este equipo (`dotnet dev-certs https --check --trust`). No lo marqué porque cambia el almacén de certificados de Windows.
  - Arreglo, en dos partes:
    1. En `Development` la API ya no redirige http a https (todo escucha en localhost). Fuera de desarrollo siguen la redirección y HSTS.
    2. El agente no sigue redirecciones (`AllowAutoRedirect = false`): una redirección es un error de configuración y queda en el log, nunca se convierte en un falso "desvinculado".
  - Verificado: API con perfil `https`, `http://localhost:5025` responde 200, y el agente en `Development` se registra y abre la página de vinculación.
- Nada NO RESUELTO.

## 8. Pendientes y sugerencias
- **Notificación de Windows** "Este PC quedó vinculado a tu cuenta": Fase 7, con el instalador (requiere AppUserModelID).
- **Arranque automático del agente** con la sesión del usuario: Fase 7 (instalador). No se tocó el registro.
- **Agente como servicio de Windows:** `AddWindowsService` sigue presente, pero no se probó. DPAPI con alcance de usuario no serviría bajo una cuenta de servicio, lo que refuerza la decisión de la v1 (proceso en la sesión del usuario).
- Con el PC **Sin conexión**, el panel sigue permitiendo "Obtener código" (ya pasaba antes de esta fase). Ver pregunta 1.
- La API no cierra la conexión al hub cuando vence el token de 15 minutos del PC (`CloseOnAuthenticationExpiration` desactivado). La conexión sigue viva y cada reconexión pide un token nuevo. Si se quiere expulsar al PC justo al desvincular, ya se hace con el evento `DeviceRemoved`.
- En las capturas de página completa los avisos aparecen a mitad de página porque son fijos al viewport. Es un efecto de la captura; la de viewport real (`03-avisos-viewport-*`) muestra la posición correcta.

## 9. Preguntas para el agente de planeación
1. **Código con el PC sin conexión:** ¿se bloquea "Obtener código" mientras el agente está "Sin conexión", o se permite emparejar el celular y que espere a que el PC vuelva? Para la app móvil cambia el mensaje que verá el usuario.
2. **Logo:** ¿cuál prefieres, la variante 1 (dos pétalos que se solapan) o la 2 (trazo continuo con punto de luz), o se queda el actual? La app móvil (Fase 4) usará el elegido para el icono de Android.
3. **App móvil y tolerancia del refresh:** ¿10 s bastan para redes móviles lentas, o se sube (por ejemplo, a 30 s) solo para el cliente `Mobile`?
4. **Esquema `sui://pair`:** confirmo que la app MAUI registrará el esquema `sui://` para abrirse al escanear el QR desde la cámara del sistema. ¿O el QR solo se escanea desde dentro de la app?
5. **Desvincular desde el PC:** ¿hace falta una opción en el propio agente (por ejemplo, en el icono de la bandeja, Fase 7), o basta con la web?
6. **Aperturas del navegador:** ¿se persiste el límite de 3 por hora para que reiniciar el agente no lo reinicie, o así está bien?
7. **Celular en la Fase 4:** ¿la app usará el mismo hub `/hubs/presence` para su presencia (como hoy el e2e) o se reserva un hub nuevo para el chat de la Fase 5?
