# Arquitectura de Sui

## 1. Vista general

```
  [Web Sui] ──HTTPS/SignalR──┐
                             ├──►  [Sui.Api]  ◄──SignalR (saliente)──  [Sui.Agent en el PC]
  [App móvil] ─HTTPS/SignalR─┘      (auth, emparejamiento, relé, historial)
```

| Componente | Proyecto | Responsabilidad |
|---|---|---|
| API | `src/Sui.Api` | Autenticación, cuentas, PCs, emparejamiento, retransmisión (relé) entre celular y agente, historial y auditoría. **No ejecuta nada en el PC.** |
| Contratos | `src/Sui.Shared` | DTOs, enums y nombres de mensajes SignalR compartidos por API, agente y móvil. |
| Agente del PC | `src/Sui.Agent` | Corre en el PC del usuario. Conexión **saliente** a la API (no abre puertos). Ejecuta las herramientas permitidas y el bucle de IA. |
| App móvil | `src/Sui.Mobile` | .NET MAUI, solo Android. Login, emparejamiento por código o QR, chat. (Fase 4) |
| Dashboard web | `src/Sui.Web` | React + TypeScript + Vite. Login, código y QR de emparejamiento, estado en vivo, historial, ajustes, configuración de IA. (Fase 2) |

### Contratos para los clientes TypeScript

Decisión: los tipos de la API REST para `Sui.Web` se **generan desde el documento OpenAPI** de `Sui.Api` (herramienta `openapi-typescript`, Fase 2), para que no se desalineen a mano. Los eventos de SignalR no aparecen en OpenAPI; esos se escriben a mano en un único archivo TypeScript que refleja `Sui.Shared/Realtime`.

---

## 2. Agente del PC (decisión de la sección 5.1)

### 2.1 El problema

Un **servicio de Windows clásico corre en la sesión 0**, aislada del escritorio desde Windows Vista. Desde ahí **no puede**:

- abrir aplicaciones visibles en el escritorio del usuario,
- hacer capturas de pantalla del escritorio del usuario,
- leer o escribir el portapapeles del usuario,
- controlar el volumen de la sesión de audio del usuario de forma fiable.

Casi todo lo que Sui quiere hacer ocurre en el escritorio del usuario. Un servicio puro no sirve como ejecutor.

### 2.2 Decisión

1. `Sui.Agent` es un **Worker Service (Generic Host)** que **soporta los dos modos**: con `AddWindowsService()` se integra con el administrador de servicios si se lanza como servicio y, si no, corre como proceso normal. Está implementado así desde la Fase 0 (`src/Sui.Agent/AgentHost.cs`).
2. **Modo de uso real en la v1: proceso normal, oculto, en la sesión del usuario.**
   - Se compila como `WinExe`, así que no abre ventana ni consola.
   - Arranca **al iniciar sesión** el usuario mediante una **tarea programada** ("Al iniciar sesión", "Ejecutar solo cuando el usuario haya iniciado sesión", **sin** "Ejecutar con los privilegios más altos", reinicio automático si falla).
   - La tarea la crea el **instalador** (Fase 7) en un clic, sin consola. En la Fase 0 solo se documenta.
3. **Sin componente elevado en la v1**: el agente corre con los privilegios normales del usuario (ver 2.3).
4. Una sola instancia por usuario (mutex con nombre), a partir de la Fase 3.

### 2.3 ¿Hace falta elevar privilegios?

Análisis de las herramientas candidatas de la sección 8 del prompt:

| Herramienta | ¿Requiere administrador? | Notas |
|---|---|---|
| Información del sistema (CPU, RAM, batería, disco) | No | APIs de .NET y WMI de lectura |
| Abrir o cerrar aplicaciones del usuario | No | Cerrar procesos de **otros** usuarios o elevados sí requeriría administrador: fuera de alcance |
| Listar procesos | No | La lista completa con rutas de procesos elevados puede quedar parcial |
| Volumen | No | Core Audio de la sesión del usuario |
| Bloquear el PC | No | `LockWorkStation` |
| Suspender, apagar, reiniciar | No | Un usuario interactivo estándar tiene el privilegio de apagado en Windows 10/11 cliente |
| Abrir URL | No | Navegador predeterminado |
| Portapapeles | No | Necesita la sesión del usuario |
| Captura de pantalla | No | Necesita la sesión del usuario |
| Listar o abrir archivos en carpetas permitidas | No | Carpetas del propio usuario |

**Conclusión:** nada de la lista requiere privilegios elevados, así que la v1 no tiene servicio con privilegios.

Si más adelante una herramienta lo exige, la división mínima sería:

- un **servicio de Windows pequeño** con solo las operaciones elevadas concretas, en lista cerrada;
- comunicación local por **named pipe con ACL** restringida al usuario dueño;
- el agente en sesión sigue siendo quien habla con la API y con la IA, y el servicio nunca recibe texto libre de la IA.

### 2.4 Alternativas descartadas

| Alternativa | Por qué no |
|---|---|
| Servicio de Windows como ejecutor | Sesión 0: no puede tocar el escritorio del usuario |
| Servicio que lanza un proceso en la sesión del usuario (`CreateProcessAsUser`) | Requiere ejecutarse como SYSTEM: mucho más privilegio del necesario para la v1 |
| Clave `Run` del registro (HKCU) | Funciona y no requiere administrador, pero no reinicia el agente si falla. Queda como plan B del instalador |
| Paquete MSIX con `StartupTask` | Limpio y desactivable desde el Administrador de tareas, pero exige firmar el paquete con un certificado. Se reevalúa en la Fase 7 |

### 2.5 Limitaciones que el usuario debe conocer

- El agente funciona mientras haya una **sesión iniciada** (también con la pantalla bloqueada). Tras reiniciar el PC, hasta que el usuario inicie sesión, el dashboard muestra el PC como "sin conexión".
- Con el PC suspendido o apagado, el agente está "sin conexión". Sui no puede encender el PC.

### 2.6 Secretos en el PC

El secreto del dispositivo y las API keys de IA se guardan **cifrados con DPAPI** (ámbito del usuario actual) en `%LOCALAPPDATA%\Sui\`. Solo ese usuario de Windows puede descifrarlos. La API nunca recibe ni guarda las API keys.

---

## 3. Vinculación del PC con la cuenta (sección 5.2)

Flujo de autorización de dispositivo, sin escribir nada en el PC:

1. Primer arranque: el agente llama a `POST /api/devices/register` y recibe `deviceId`, un secreto de dispositivo y un **token de vinculación de un solo uso**. El secreto se guarda con DPAPI; en la base de datos solo queda su hash.
2. El agente abre el navegador predeterminado en `https://<web>/vincular?d=<token>`.
3. El usuario, con sesión iniciada en la web, ve el nombre del PC y pulsa **"Vincular este PC"**. La web llama a `POST /api/devices/claim`. Listo.

Medidas de seguridad del token de vinculación: vida de 10 minutos, un solo uso, guardado como hash y exige sesión iniciada en la web. Mejora propuesta: el agente muestra una notificación de Windows ("Este PC quedó vinculado a tu cuenta"), para que una vinculación no esperada se note enseguida. En la Fase 3 queda solo en el log: una notificación nativa exige registrar la aplicación (acceso directo con AppUserModelID o registro), y eso corresponde al instalador de la Fase 7.

---

## 4. Emparejamiento del celular (sección 5.3)

- La web pide un código para su PC (`POST /api/pairing/sessions`). La API devuelve un código de 8 caracteres `XXXX-XXXX` de un alfabeto sin ambigüedades, el contenido del QR (`sui://pair?c=XXXXXXXX`, con respaldo `https://<web>/emparejar?c=XXXXXXXX`) y la hora de expiración.
- El código vale 5 minutos, es de un solo uso, se invalida al generar otro y tiene límite de intentos fallidos por usuario y por IP.
- El celular (misma cuenta) lo canjea (`POST /api/pairing/redeem`) y queda creado un **enlace** (`Link`) entre su sesión y el PC.
- Ambos lados ven el estado en vivo por SignalR. Cualquiera puede desconectar (`POST /api/pairing/links/{id}/revoke`), lo que revoca el enlace al instante.
- **El QR se muestra en la web, nunca en el agente ni en una consola.**

Los detalles de implementación están en la sección 6.

---

## 5. La IA

- El **bucle de IA corre en el agente del PC**: así Ollama local es alcanzable y las API keys nunca salen del PC.
- El servidor solo retransmite el chat entre celular y agente y guarda el historial.
- Proveedores intercambiables detrás de `ILlmProvider`, con tool calling y streaming (Fase 5).
- Herramientas (`ISkill`) registradas por inyección de dependencias, con nivel de riesgo y esquema JSON. Lo que no está registrado no se ejecuta. No hay herramienta de "ejecutar cualquier comando de shell" en la v1.

---

## 6. Backend (Fase 1)

### 6.1 Organización de `Sui.Api`

| Carpeta | Contenido |
|---|---|
| `Auth/` | Registro, login, refresh, logout (`AuthService`, `AuthEndpoints`, cookie del refresh token) |
| `Devices/` | Registro del agente, vinculación del PC y token del PC (`DeviceService`, `DeviceEndpoints`) |
| `Pairing/` | Códigos de emparejamiento, canje, enlaces y estado (`PairingService`, `LinkService`, `PairingCode`, `FailedAttemptTracker`) |
| `Realtime/` | Hub de presencia (`PresenceHub`), quién está conectado (`PresenceTracker`) y envío de eventos (`PresenceNotifier`) |
| `Security/` | Tokens JWT, hashes HMAC, claims y políticas de autorización |
| `Data/` | `SuiDbContext`, entidades, migraciones y configuración del proveedor |
| `Common/` | Errores uniformes (ProblemDetails), validación, auditoría y mapeo a DTOs |
| `Setup/` | CORS, límites de peticiones y OpenAPI/Swagger |

Los endpoints son Minimal APIs agrupadas por funcionalidad. Los errores esperados se lanzan como `SuiException` (catálogo en `Common/SuiException.cs`) y un único manejador los convierte en ProblemDetails con un `code` estable (`Sui.Shared/Errors/ErrorCodes.cs`).

### 6.2 Endpoints

| Método y ruta | Quién | Qué hace |
|---|---|---|
| `POST /api/auth/register` | Cualquiera | Crea una cuenta |
| `POST /api/auth/login` | Cualquiera | Inicia sesión (`client`: `Web` o `Mobile`) |
| `POST /api/auth/refresh` | Cualquiera con refresh token | Rota el refresh token y emite un token de acceso nuevo |
| `POST /api/auth/logout` | Cualquiera con refresh token | Cierra la sesión y revoca su enlace, si lo hay |
| `POST /api/devices/register` | Agente (anónimo) | Registra un PC; devuelve id, secreto y token de vinculación |
| `POST /api/devices/token` | Agente | Cambia id y secreto por un token de acceso de PC |
| `POST /api/devices/claim` | Usuario | Vincula el PC a la cuenta ("Vincular este PC") |
| `POST /api/pairing/sessions` | Usuario (web) | Genera código y QR para un PC |
| `POST /api/pairing/redeem` | Usuario (solo móvil) | Canjea el código y crea el enlace |
| `POST /api/pairing/links/{id}/revoke` | Usuario | Desconecta un enlace |
| `GET /api/pairing/status` | Usuario | PCs, en línea o no, enlace activo y código pendiente |
| Hub `/hubs/presence` | Usuario o PC | Eventos `DevicePresenceChanged` y `LinkStatusChanged` |

Los endpoints del agente para vincular PCs (`/api/devices/*`) son el lado API de la sección 3. Se construyeron en la Fase 1 porque sin un PC vinculado no se puede generar un código. El cliente del agente y la página `/vincular` llegan en las Fases 2 y 3.

### 6.3 Modelo de datos

Entidades de la sección 6 del prompt, con estos ajustes:

- **`UserSession` (nueva):** una sesión iniciada en un cliente (web o celular). Agrupa sus refresh tokens. `Link.MobileSessionId` apunta a la sesión móvil que canjeó el código, así que cerrar sesión en el celular revoca su enlace.
- **`RefreshToken` (nueva):** refresh tokens rotativos (solo el hash).
- **`Device`:** `UserId` es opcional (null hasta que se vincula) y tiene `ClaimTokenHash` y `ClaimTokenExpiresAt` para la vinculación. `Status` es el ciclo de vida (`Unclaimed`, `Active`, `Paused`). "En línea" no se guarda: sale de las conexiones al hub.
- **`PairingSession`:** en lugar de un booleano "usada", `Status` (`Active`, `Used`, `Replaced`) y `UsedAt`. Expirado se calcula con `ExpiresAt`.
- **`CommandRecord`:** "confirmado por" es `ConfirmedBySessionId` más `ConfirmedAt`.
- **`AuditLog`:** `UserId` opcional (eventos anónimos) y sin clave foránea, para conservar el registro.
- Ids `Guid` versión 7 (ordenables por fecha). Fechas `DateTime` siempre en UTC (conversor en `Data/UtcDateTimeConverter.cs`). Enums guardados como texto.

**Portabilidad a PostgreSQL:** sin SQL específico de SQLite. Cambiar de proveedor es agregar `Npgsql.EntityFrameworkCore.PostgreSQL`, un `case "Postgres"` en `Data/DatabaseSetup.cs` y la cadena de conexión. Las migraciones de EF Core son específicas de cada proveedor: en la Fase 8 se generará una migración inicial para PostgreSQL.

### 6.4 Autenticación

- Contraseñas: `PasswordHasher` de ASP.NET Core Identity (PBKDF2). Mínimo 10 caracteres y máximo 128, sin reglas de composición.
- **Token de acceso:** JWT HS256 de 15 minutos. Claims: `sub` (usuario o PC), `sui_actor` (`user` o `device`), `sid` (sesión) y `sui_client` (`Web` o `Mobile`).
- **Refresh token:** 256 bits aleatorios, 30 días y **rotativo**. Cada uso lo invalida y emite otro. Si llega uno ya usado, se asume robo y se revoca la sesión entera, incluido el enlace del celular.
- **Tolerancia a reintentos de red (Fase 3):** si se presenta el token **inmediatamente anterior** dentro de la ventana de su cliente (`Jwt:RefreshReuseLeewaySeconds:Web`, 10 s, y `Jwt:RefreshReuseLeewaySeconds:Mobile`, 30 s: las redes móviles tardan más en reintentar) y su sucesor **todavía no se usó**, no es robo sino un reintento (la respuesta anterior se perdió en la red): se descarta el sucesor y se emite un par nuevo, y queda en la auditoría como `auth.refresh_retry_accepted`. Fuera de esa ventana, o si el sucesor ya se usó, se revoca la sesión como antes. Presentar el sucesor descartado da 401 pero **no** revoca la sesión. Cada token guarda `ReplacedByTokenId` y `RevokedAt`; `UsedAt` y `RevokedAt` son tokens de concurrencia, así que de dos refresh simultáneos con el mismo token gana uno y el otro recibe 401, sin revocar la sesión.
- **Web: refresh token en cookie `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/auth`**, y el token de acceso solo en memoria. Motivo: un script inyectado (XSS) no puede leer la cookie, así que no puede robar la sesión larga. `SameSite=Strict` bloquea el envío desde otros sitios (CSRF). Requisito: la web y la API deben estar en el mismo sitio. En desarrollo lo garantiza el proxy de Vite; en producción, mismo dominio o subdominios (Fase 8).
- **Móvil:** refresh token en el cuerpo, para guardarlo en `SecureStorage`.
- **Agente:** `deviceId` + secreto, que se cambian por un token de PC de 15 minutos.
- SignalR: el token viaja en la query `access_token` solo en `/hubs/presence`. El log de hosting de ASP.NET Core está en `Warning`, así que esas URLs no se registran.
- Claves: `Jwt:SigningKey` y `Security:HashingKey` van en secretos de usuario (desarrollo) o variables de entorno (producción). Si faltan, la API no arranca y dice cuál falta.

### 6.5 Emparejamiento: reglas implementadas

- Código: 8 caracteres del alfabeto `ABCDEFGHJKMNPQRSTUVWXYZ23456789` (31 símbolos, sin 0/O ni 1/I/L), generado con `RandomNumberGenerator`.
- Se guarda **solo el hash HMAC-SHA256 con una clave del servidor** (`Security:HashingKey`). Con un hash sin clave, alguien con una copia de la base podría probar los ~852 mil millones de códigos posibles en poco tiempo; con la clave fuera de la base, no.
- Vale 5 minutos, es de un solo uso, generar otro lo invalida y el código de otra cuenta se trata como inexistente.
- **Límite de intentos:** 5 fallos en 15 minutos por usuario **y** por IP bloquean el canje, incluso con un código correcto, hasta que pasa la ventana (`429` con `Retry-After`). Además hay un límite general de peticiones por minuto.
- Concurrencia: `Status` es token de concurrencia. Si dos celulares canjean el mismo código a la vez, solo uno gana.
- En la v1, un PC tiene un celular enlazado y un celular un PC: canjear un código nuevo revoca los enlaces anteriores de ese PC y de esa sesión móvil, y avisa por el hub.
- **PC sin conexión (Fase 3.5):** no se puede pedir un código si el agente no está conectado al hub: `409` con `code: device.offline` ("Tu PC está sin conexión. Abre el agente de Sui para continuar."). Un código así vencería sin servir. La web deshabilita el botón con el mismo mensaje.

### 6.6 Presencia en tiempo real

- Grupos de SignalR: `user:{id}` (todas las sesiones del usuario: web y celular) y `device:{id}` (el agente).
- PC en línea: al menos una conexión del agente al hub. Al conectarse la primera o desconectarse la última se avisa al grupo del usuario y se actualiza `LastSeenAt`.
- Celular conectado: al menos una conexión de esa sesión móvil. Se avisa al usuario y al PC del enlace.
- Revocar un enlace (desde la web, el celular, un logout o una detección de robo) envía `LinkStatusChanged` con `Revoked` al usuario y al PC al instante. El hub verifica que la sesión del usuario siga activa al conectarse y rechaza PCs sin dueño.
- El estado de presencia vive en memoria (`PresenceTracker`): con varias instancias de la API (Fase 8) habrá que usar Azure SignalR Service o un backplane.

### 6.7 Seguridad transversal

- CORS: solo los orígenes de `WebApp:AllowedOrigins`, con credenciales.
- Límites de peticiones por minuto: autenticación y PCs por IP; emparejamiento por usuario.
- Errores uniformes: ProblemDetails con `code`. Los errores inesperados devuelven un 500 genérico y se registran sin datos de la petición.
- Auditoría (`AuditLogs`): registros, logins (también fallidos), cierres de sesión, detección de reutilización de refresh tokens, registro y vinculación de PCs, códigos creados, canjes (también fallidos), bloqueos y revocaciones. Nunca se guardan contraseñas, tokens ni códigos.
- HSTS y redirección a HTTPS fuera de desarrollo.

### 6.8 Endpoints agregados en la Fase 2

| Método y ruta | Qué hace |
|---|---|
| `GET /api/auth/me` | Cuenta y sesión actuales (email para la cabecera de la web) |
| `GET /api/devices` | PCs de la cuenta: estado (`Active`/`Paused`), en línea, último visto, enlace activo y código pendiente |
| `GET /api/devices/claim-info?d=` | Nombre del PC de un enlace de vinculación **sin consumirlo**. Errores distintos: `device.invalid_claim_token` (400), `device.claim_token_expired` (400), `device.already_claimed` (409) |
| `POST /api/devices/{id}/pause` y `/resume` | Solo el dueño (otra cuenta: 404). Idempotentes. Avisan por el hub (`DeviceStatusChanged`) a la web, al celular y al PC |
| `POST /api/pairing/disconnect-all` | Revoca todos los enlaces activos de la cuenta. Idempotente |
| `GET /api/activity?take=&before=` | Eventos de la cuenta (de `AuditLogs`), del más nuevo al más viejo, solo `id`, `type`, `text` en español y `occurredAt`. Paginación por cursor de fecha; si varios eventos comparten la fecha del borde, la página los incluye todos |

**Pausa:** marca el PC como `Paused`. No se pueden generar códigos (`409 device.paused`), los códigos pendientes se invalidan y uno ya generado no se puede canjear. **El enlace activo se mantiene**; que el PC no acepte órdenes en pausa se aplicará en la Fase 5 (hoy solo se refleja el estado). El agente sigue pudiendo conectarse al hub en pausa.

**Vinculación:** el hash del token de vinculación se conserva después de usarlo, para poder responder "ya usado" en lugar de "no válido". La concurrencia de la vinculación ahora se controla con `Device.UserId` (migración `DeviceOwnerConcurrency`, sin cambios de columnas).

**Límites de peticiones:** nueva política `account` (120 por minuto **por usuario**) para todo lo que hace una persona con sesión en el panel. `auth` y `devices` siguen por IP, y generar o canjear códigos sigue con `pairing` (20 por minuto por usuario).

---

## 7. Dashboard web (Fase 2)

### 7.1 Estructura de `src/Sui.Web/src`

| Carpeta | Contenido |
|---|---|
| `api/` | `schema.d.ts` (generado desde OpenAPI), `client.ts` (cliente tipado `openapi-fetch` con token y reintento) y `errors.ts` (códigos a mensajes en español) |
| `auth/` | `session.ts` (token en memoria y refresh de un solo vuelo) y `AuthProvider.tsx` (estado de sesión para React) |
| `realtime/` | `events.ts` (eventos del hub escritos a mano, espejo de `Sui.Shared/Realtime`) y `PresenceProvider.tsx` (conexión SignalR) |
| `lib/` | Formatos, QR, consultas de TanStack Query y almacenamiento del código vigente |
| `components/` | Componentes propios: los de la Fase 2 (`Button`/`ButtonLink`, `Card`, `TextField`, `StatusIndicator`/`Badge`, `Logo`, `AmbientBackground`, `CodeDisplay`, `QrTile`, `Countdown`, `Toast`, `ConfirmDialog`, `LoadingScreen`) y los de la Fase 3.5 (`PageShell`, `SiteHeader`, `NavPills`, `WordmarkFooter`, `SectionHeader`, `PageIntro`, `StepCard`, `CtaBlock`, `FeatureCard`, `Accordion`, `EmptyState`) |
| `pages/` | Inicio, Seguridad, Ayuda, login, registro, `/vincular`, `/emparejar` y 404 |
| `panel/` | `PanelLayout` (conexión en vivo), Resumen (`OverviewPage`, `PairingStep`, `DeviceCard`, `RecentActivity`) y Actividad |

Rutas: ver la sección 7.6.

### 7.2 Autenticación en el cliente

- **Token de acceso solo en memoria** (`auth/session.ts`). Nunca va a `localStorage` ni a `sessionStorage`; una prueba lo comprueba.
- **Refresh token:** solo en la cookie HttpOnly que pone la API. El JavaScript nunca lo ve.
- Al abrir la app se intenta `POST /api/auth/refresh`; mientras tanto se muestra una carga sobria.
- **Un solo refresh a la vez:** una promesa compartida dentro de la pestaña y la **Web Locks API** (`navigator.locks`, candado `sui-auth-refresh`) entre pestañas, para que dos pestañas no roten el mismo token a la vez (lo que la API trataría como robo).
- El cliente tipado añade el token; si la API responde 401, refresca una vez y reintenta. Si el refresh falla, la sesión termina y el router vuelve al login, conservando la ruta en `?volver=` (solo rutas internas).

### 7.3 Tiempo real

- Mientras el panel está abierto, `PresenceProvider` mantiene la conexión a `/hubs/presence` (lo monta `panel/PanelLayout.tsx`: la conexión sigue viva al pasar de Resumen a Actividad y no existe en las páginas públicas), con reconexión automática con espera creciente y un aviso discreto mientras se reconecta.
- Cada evento actualiza al instante el caché de TanStack Query (`patchDevice`) y además pide de nuevo el estado a la API. La API es la fuente de verdad: refrescar la página reconstruye lo mismo.
- **El código de emparejamiento** solo llega en claro al generarlo (la API guarda el hash). Para que recargar la pestaña lo siga mostrando, se guarda en `sessionStorage` (solo esa pestaña) hasta que vence. Solo se muestra si coincide con el código que la API tiene pendiente; así, un código canjeado, invalidado por la pausa o reemplazado desde otra pestaña desaparece. Otra pestaña ve "hay un código activo en otra pestaña" y puede generar otro.

### 7.4 Tipos compartidos

- Los tipos REST se generan con `npm run gen:api` (`openapi-typescript` 7.13.0) y quedan versionados en `src/api/schema.d.ts` y `openapi/sui-api.json`.
- `openapi-typescript` necesita la API de compilador de TypeScript 5; TypeScript 7.0.2 (el del proyecto) ya no la expone. Por eso el generador se ejecuta con `npx` y `typescript@5.9.3` en un entorno aparte, sin cambiar el TypeScript del proyecto.

### 7.5 Herramienta de desarrollo

`tools/dev/simulate-pc.mjs` simula un PC (registro, vinculación y presencia) implementando lo mínimo del protocolo JSON de SignalR sobre WebSocket, sin dependencias. Solo para desarrollo. Desde la Fase 3 el recorrido e2e usa el **agente real**; del simulador solo usa `connectToPresenceHub` para hacer de celular.

### 7.6 Mapa de rutas y carga diferida (Fase 3.5)

| Ruta | Acceso | Pantalla |
|---|---|---|
| `/` | Pública | Inicio. Con sesión, el botón principal es "Ir al panel" |
| `/seguridad`, `/ayuda` | Públicas (también con sesión) | Seguridad y Ayuda (`/ayuda#id` abre una pregunta) |
| `/login`, `/registro` | Sin sesión (con sesión, llevan a `?volver=` o a `/panel`) | Acceso |
| `/panel` | Con sesión | Resumen: guía de tres pasos, Tu PC y actividad reciente |
| `/panel/actividad` | Con sesión | Historial agrupado por día, con filtros por tipo |
| `/vincular?d=` | Con sesión (sin ella, login y vuelta) | Vincular el PC |
| `/emparejar?c=` | Pública | Respaldo del QR: **no canjea nada** |
| otra | Pública | 404 |

- Sin sesión, `/panel` y `/vincular` llevan a `/login?volver=<ruta>`. Tras iniciar sesión se vuelve ahí; si no hay ruta pendiente, a `/panel`. Las rutas antiguas no tienen redirección (aún no hay usuarios).
- **Carga diferida:** cada página es un fragmento (`React.lazy`) que se descarga al entrar. SignalR (`@microsoft/signalr`) solo lo importa `PresenceProvider`, y este solo `PanelLayout`. El generador de QR (`qrcode`) solo lo importa `QrTile`, usado únicamente por el paso 2 del Resumen.
- **Peso medido** (`npm run bundle:report`: JavaScript que descarga cada ruta, entrada incluida, sin comprimir y con gzip):

| Ruta | Antes (un solo paquete) | Después | ¿SignalR? | ¿QR? |
|---|---|---|---|---|
| `/` | 494.5 kB (152.5 gzip) | 389.3 kB (126.4 gzip) | no | no |
| `/seguridad` | 494.5 kB | 389.1 kB (126.9 gzip) | no | no |
| `/ayuda` | 494.5 kB | 386.1 kB (125.2 gzip) | no | no |
| `/login`, `/registro` | 494.5 kB | 382.0 kB (123.9 gzip) | no | no |
| `/vincular` | 494.5 kB | 384.5 kB (124.6 gzip) | no | no |
| `/panel` | 494.5 kB | 491.2 kB (157.1 gzip) | sí | sí |
| `/panel/actividad` | 494.5 kB | 448.5 kB (141.3 gzip) | sí | no |

  El script falla si una página pública llega a descargar SignalR o el QR. La mayor parte del resto es React, React Router y TanStack Query, comunes a todas las rutas.

## 8. Agente del PC (Fase 3)

### 8.1 Endpoints que usa

| Endpoint | Quién | Para qué |
|---|---|---|
| `POST /api/devices/register` | Agente (anónimo, límite por IP) | Primer arranque: id, secreto y token de vinculación |
| `POST /api/devices/token` | Agente (id + secreto) | Token de acceso de PC (15 min). Un PC desvinculado recibe 401 |
| `GET /api/devices/self` | Agente (token de PC, límite `agent` por PC) | ¿Ya me vincularon? Estado (`Active`/`Paused`) y estado del token de vinculación (`None`/`Pending`/`Expired`). Nunca devuelve datos de la cuenta |
| `POST /api/devices/self/claim-token` | Agente | Token de vinculación nuevo (el anterior deja de servir). 409 si ya está vinculado |
| `DELETE /api/devices/{id}` | Usuario | Desvincula el PC: lo marca `Removed` (no se borra, conserva su historial), invalida su secreto y sus códigos, revoca sus enlaces y envía `DeviceRemoved` a la web y al propio PC |

### 8.2 Máquina de estados

```
Starting --sin estado--> Unregistered --registro--> WaitingClaim --vinculado--> Claimed
Claimed --el hub acepta--> Online --conexión perdida--> Reconnecting --espera--> Claimed
401 del PC o evento DeviceRemoved --> Removed --borra el estado--> Unregistered
```

- **Starting:** con estado guardado, `/self` decide si ir a `Claimed` o a `WaitingClaim` (en ese caso pide un token de vinculación nuevo, porque el anterior no se guarda).
- **WaitingClaim:** abre la página de vinculación **una vez por token** y consulta `/self` cada 2, 3, 5, 8, 13 y luego 15 s, con jitter de +-20 %. Si el token vence, pide otro y vuelve a abrir la página, como máximo 3 veces por hora (ventana deslizante; si se alcanza, espera y lo deja en el log).
- **Claimed / Online:** conecta al hub con el token de PC (cabecera `Authorization`). Para saber si el servidor aceptó la conexión invoca un método inexistente: si responde con error de método, la conexión quedó aceptada; si se cae, la rechazó (PC sin vincular o desvinculado) y `/self` explica por qué. En línea escucha `DeviceStatusChanged` (pausa y reanudación, que deja en el log) y `DeviceRemoved`.
- **Reconnecting:** la reconexión la hace la máquina de estados, no SignalR: espera 1, 2, 4... hasta 60 s con jitter y vuelve a pedir un token si hace falta.
- **Removed:** cualquier 401 de las credenciales del PC o el evento `DeviceRemoved` borra el estado y el agente se registra de nuevo (vuelve a `WaitingClaim` y abre la página).
- **Errores de red:** nunca cambian de fase; se reintenta con la espera de reconexión. Un error inesperado se registra y la máquina vuelve a `Starting`.
- **Cierre:** al detener el host se cancela todo y se cierra la conexión al hub.
- Reloj (`TimeProvider`), esperas (`IAgentDelay`) y jitter se inyectan: las pruebas avanzan paso a paso con un reloj falso.

### 8.3 Estado y secretos

- Carpeta: `%LOCALAPPDATA%\Sui\agent\state.json` con `{ version, deviceId, protectedSecret }`. `SUI_AGENT_DATA_DIR` la cambia (pruebas).
- El secreto se cifra con **DPAPI, alcance usuario actual** (`System.Security.Cryptography.ProtectedData` 11.0.0) y una entropía propia. Solo ese usuario de Windows en ese equipo puede descifrarlo.
- Escritura atómica: archivo temporal y reemplazo. Un archivo dañado, de versión desconocida o que DPAPI no puede descifrar (copiado de otro usuario o equipo) se borra y el agente se registra de nuevo.
- El token de acceso del PC solo vive en memoria y se renueva cuando le quedan menos de 2 minutos.
- La dirección de la API (`Agent:ApiBaseUrl`) debe ser https; http solo se acepta hacia este mismo equipo (desarrollo). Si no, el agente no arranca y lo dice en el log. La página de vinculación que se abre en el navegador pasa la misma validación (nunca se abre un `file:` ni un `javascript:`), y los mensajes de error nunca incluyen la URL, que lleva el token.

### 8.4 Ejecución

- Una sola copia por usuario y carpeta de datos (Mutex `Local\Sui.Agent.<hash de la carpeta>`). Una segunda copia lo anota en el log y se cierra.
- Logs: `%LOCALAPPDATA%\Sui\logs\agent-AAAAMMDD.log`, uno por día y 7 días de retención. Implementación propia mínima (`FileLoggerProvider`) en lugar de Serilog: no suma dependencias y se puede probar con reloj falso. Con `SUI_AGENT_DATA_DIR` los logs van a su subcarpeta `logs`.
- `SUI_AGENT_NO_BROWSER=1`: en vez de abrir el navegador, escribe la página de vinculación en `claim-url.txt` dentro de la carpeta de datos y la borra al vincular. Lo usa el e2e.
- Notificación de Windows al vincular: pendiente para la Fase 7 (ver sección 3).
