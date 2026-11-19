# Reporte 01 — Fase 1: backend base

## 1. Resumen (máx. 5 líneas)
Backend completo de la Fase 1: contratos en `Sui.Shared`; en `Sui.Api`, EF Core + SQLite con migración inicial, autenticación (registro, login, refresh rotativo y logout con JWT), vinculación de PCs (lado API), emparejamiento (generar, canjear, revocar, estado) y hub de presencia SignalR.
**55 pruebas pasan** (estables en 3 corridas extra) y la compilación da 0 advertencias y 0 errores. Además se recorrió el flujo completo a mano por HTTP real, a través del proxy de Vite.
**No verificado:** F5 dentro de Visual Studio, porque Visual Studio sigue sin estar instalado (reporte 00).

## 2. Qué se hizo

**Contratos (`Sui.Shared`)**
- DTOs con validación (DataAnnotations y mensajes en español): auth, PCs y emparejamiento.
- Eventos del hub (`IPresenceClient`, `DevicePresenceEvent`, `LinkStatusEvent`) y ruta `/hubs/presence`.
- Enums: `ClientType`, `DeviceStatus`, `LinkStatus`, `RiskLevel`, `CommandStatus` y `ChatRole`.
- Códigos de error estables (`ErrorCodes`).

**Datos**
- `SuiDbContext` con las 7 entidades de la sección 6 más `UserSession` y `RefreshToken`.
- Migración `InitialCreate`. Enums como texto, fechas siempre UTC, índices únicos y tokens de concurrencia.
- Proveedor elegido por configuración (`Database:Provider`) y migraciones automáticas solo en desarrollo.

**Autenticación**
- Registro e inicio de sesión con email y contraseña, usando el hasher de ASP.NET Core Identity.
- JWT de 15 minutos y refresh token rotativo de 30 días, con detección de reutilización.
- Web: refresh token en cookie HttpOnly. Móvil: en el cuerpo.
- Logout idempotente que además revoca el enlace del celular.

**PCs (lado API de la sección 5.2)**
- Registro anónimo del agente: devuelve id, secreto y token de vinculación de un solo uso (10 minutos), además de la URL `/vincular?d=...`.
- Vinculación desde la web.
- Token de acceso de PC con id + secreto.

**Emparejamiento**
- Código `XXXX-XXXX` (alfabeto de 31 símbolos sin ambigüedades), QR `sui://pair?c=...` con respaldo https, 5 minutos y un solo uso.
- Generar otro código invalida el anterior.
- 5 fallos en 15 minutos bloquean el canje por usuario y por IP.
- Solo el móvil canjea y solo códigos de PCs de la misma cuenta.
- Revocar es idempotente y existe un endpoint de estado.

**Tiempo real**
- Hub `/hubs/presence`, solo de presencia: PC en línea o sin conexión, celular conectado y revocaciones al instante para la web, el celular y el PC.

**Transversal**
- ProblemDetails uniformes con `code`, validación por endpoint y límites de peticiones (auth y PCs por IP, emparejamiento por usuario).
- CORS restringido, auditoría en `AuditLogs`, logs sin secretos, HSTS fuera de desarrollo.
- OpenAPI con el esquema Bearer y Swagger UI, solo en desarrollo.

**Herramientas**
- `dotnet-ef` 11.0.0 como herramienta local (`dotnet-tools.json`).
- Secretos de desarrollo configurados con `dotnet user-secrets`.
- `Sui.Api.http` con el flujo completo para probar desde Visual Studio.

**Pruebas:** 54 en `Sui.Api.Tests` y 1 en `Sui.Agent.Tests` (detalle en la sección 6).

## 3. Archivos y proyectos clave

| Ruta | Propósito |
|---|---|
| `src/Sui.Shared/{Auth,Devices,Pairing,Realtime,Commands,Chat,Errors}/` | Contratos compartidos |
| `src/Sui.Api/Program.cs` | Registro de servicios y pipeline HTTP |
| `src/Sui.Api/Data/SuiDbContext.cs` | Todo el mapeo de la base de datos |
| `src/Sui.Api/Data/Entities/` | Entidades |
| `src/Sui.Api/Data/Migrations/` | Migración `InitialCreate` |
| `src/Sui.Api/Data/DatabaseSetup.cs` | Proveedor, cadena de conexión y migración al arrancar |
| `src/Sui.Api/Security/` | JWT, HMAC, claims, políticas y lectura del token en el hub |
| `src/Sui.Api/Auth/` | Registro, login, refresh, logout y cookie del refresh token |
| `src/Sui.Api/Devices/` | Registro, vinculación y token de PCs |
| `src/Sui.Api/Pairing/` | Códigos, canje, límite de intentos, enlaces y estado |
| `src/Sui.Api/Realtime/` | Hub de presencia, seguimiento de conexiones y envío de eventos |
| `src/Sui.Api/Common/` | `SuiException` (catálogo de errores), manejador ProblemDetails, validación y auditoría |
| `src/Sui.Api/Setup/` | CORS, límites de peticiones y OpenAPI/Swagger |
| `src/Sui.Api/appsettings*.json` | Configuración (sin secretos) |
| `src/Sui.Api/Sui.Api.http` | Flujo completo para probar desde Visual Studio |
| `tests/Sui.Api.Tests/` | Pruebas unitarias, de integración y de punta a punta |
| `dotnet-tools.json` | Herramienta local `dotnet-ef` |
| `docs/ARQUITECTURA.md` (sección 6) | Diseño del backend |
| `docs/COMO-EJECUTAR.md` (2.1 y 4) | Secretos, Swagger, `.http` y base de datos |

## 4. Decisiones tomadas

1. **Se construyó el lado API de la vinculación de PCs** (`/api/devices/register`, `/token` y `/claim`). Sin un PC vinculado a la cuenta no se puede generar un código, así que el flujo "registro, login, generar código, canjear" no se podía probar sin esto. El cliente del agente (Fase 3) y la página `/vincular` (Fase 2) siguen pendientes.
2. **Entidades nuevas `UserSession` y `RefreshToken`.**
   - El prompt pide refresh tokens revocables y un `Link.mobileSessionId`.
   - `UserSession` representa una sesión iniciada (web o móvil) y es a lo que apunta `mobileSessionId`. Cerrar sesión en el celular revoca su enlace.
   - Otros ajustes del modelo: `Device.UserId` es opcional, `PairingSession` usa `Status` en lugar de un booleano y `CommandRecord` usa `ConfirmedBySessionId`. Detalle en `docs/ARQUITECTURA.md` 6.3.
3. **Web: refresh token en cookie `HttpOnly; Secure; SameSite=Strict; Path=/api/auth`** y token de acceso solo en memoria.
   - Así un XSS no puede robar la sesión larga, y `SameSite=Strict` bloquea CSRF.
   - Descartado: localStorage o memoria para el refresh token, porque lo expone a XSS o se pierde al recargar.
   - Condición: web y API en el mismo sitio. En desarrollo lo asegura el proxy de Vite; en producción hay que decidirlo en la Fase 8.
4. **Hash HMAC-SHA256 con clave del servidor** para códigos, refresh tokens, secretos de PC y tokens de vinculación.
   - El código de 8 caracteres tiene ~2^40 combinaciones. Con un SHA-256 sin clave, una copia de la base permitiría probarlas todas en poco tiempo.
5. **Límite de intentos:** 5 fallos en 15 minutos por usuario y por IP, en memoria (`FailedAttemptTracker`), configurable en `Pairing:*`.
   - Cuenta todo canje fallido, incluido un código mal formado.
   - Con el bloqueo activo se rechaza incluso un código correcto (`429` con `Retry-After`).
   - Aparte, el limitador general de ASP.NET Core frena el exceso de peticiones por minuto.
6. **v1: un celular por PC y un PC por celular.** Canjear un código nuevo revoca los enlaces anteriores de ese PC y de esa sesión móvil, y avisa por el hub.
7. **Minimal APIs agrupadas por funcionalidad.** Errores esperados como `SuiException`, convertidos a ProblemDetails por un único manejador.
   - Validación con un filtro propio (`ValidationFilter`) basado en `Validator.TryValidateObject`. Lee los atributos de los DTOs de `Sui.Shared` (otra biblioteca) sin generadores de código y es fácil de leer.
8. **OpenAPI:** documento con `Microsoft.AspNetCore.OpenApi` (integrado) y UI con `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1, apuntando a `/openapi/v1.json`. Se agregó el esquema Bearer para usar "Authorize". El perfil `https` abre `/swagger` con F5.
9. **Migraciones automáticas solo en desarrollo** (`Database:ApplyMigrationsOnStartup`). Producción las aplicará en el despliegue (Fase 8).
10. **Ruta de SQLite relativa a la carpeta del proyecto** (`src/Sui.Api/sui-dev.db`), sin depender de la carpeta desde la que se lance.
11. **Secretos de desarrollo creados por el agente** con `dotnet user-secrets` (la regla 5 del prompt lo indica): `Jwt:SigningKey` y `Security:HashingKey`, 48 bytes aleatorios en base64.
    - Están en `%APPDATA%\Microsoft\UserSecrets\sui-api-dev-6f3b2c1e-4a7d-4c9e-9b1a-2d8e5f0c7a41\secrets.json`, fuera del repositorio. No se imprimieron.
    - Para deshacerlo: borrar ese archivo.
    - Sin ellos, la API no arranca y dice cuál falta. `docs/COMO-EJECUTAR.md` 2.1 explica cómo crearlos desde Visual Studio, sin comandos.
12. **Hub sin métodos invocables por los clientes**: solo envía eventos.
    - Rechaza PCs sin dueño y sesiones de usuario revocadas, aunque el token de acceso siga vigente.
    - La presencia vive en memoria: para varias instancias hará falta Azure SignalR o un backplane (Fase 8).
13. **Registro con email ya usado: `409`.** Revela si un email existe, a cambio de un mensaje claro; lo frena el límite de 10 peticiones por minuto por IP. El login sí responde igual (y tarda lo mismo) con email inexistente que con contraseña incorrecta.
14. **Contraseña:** mínimo 10 y máximo 128 caracteres, sin reglas de composición (criterio NIST).
15. **Concurrencia:** tokens de concurrencia en `PairingSession.Status`, `RefreshToken.UsedAt` y `Device.ClaimTokenHash`. Dos usos simultáneos de un mismo código o token: solo uno gana.
16. **Pruebas:**
    - xUnit v3, SQLite en memoria con las migraciones reales y `FakeTimeProvider` para la expiración y la ventana de intentos.
    - `WebApplicationFactory` y cliente SignalR por long polling para la integración.
    - Se desactivó la advertencia `xUnit1051` en `Sui.Api.Tests` (pide pasar un `CancellationToken` en cada llamada) para que las pruebas se lean mejor.

## 5. Cómo probarlo (paso a paso en Visual Studio)
Requisito: Visual Studio 2026 instalado (reporte 00, sección 8).
1. Abrir `Sui.sln` y **Compilar solución**. Resultado esperado: 0 errores.
2. **Prueba > Explorador de pruebas > Ejecutar todas.** Resultado esperado: 55 correctas.
3. Elegir el perfil **"Sui (API + Web)"** (o solo `Sui.Api`, perfil `https`) y pulsar **F5**. Aceptar el certificado de desarrollo si lo pide. Resultado esperado: se abre https://localhost:7120/swagger con los grupos Autenticación, PCs y Emparejamiento.
4. Abrir `src/Sui.Api/Sui.Api.http` y pulsar **Enviar solicitud** en los bloques 1 a 10, en orden. Resultados esperados:
   - Registro `201`.
   - Login web `200`, con la cookie `sui_refresh` y `refreshToken: null`.
   - Registrar PC `201`; vincular `200` (`status: Active`).
   - Generar código `201`, con un código `XXXX-XXXX`.
   - Login móvil `200`, con `refreshToken`.
   - Canjear `200` (`status: Active`).
   - Estado `200`, con `activeLink`.
   - Desconectar `200` (`status: Revoked`).
   - Refresh `200`.
5. Repetir el bloque 7 (canjear) con el mismo código. Resultado esperado: `400` con `code: pairing.invalid_code`.

## 6. Verificación realizada

| Comando o acción | Resultado real |
|---|---|
| `dotnet build Sui.sln` | **Compilación correcta. 0 advertencias, 0 errores** |
| `dotnet test --solution Sui.sln` | **55/55 correctas** (Api.Tests 54, Agent.Tests 1). Duración unos 8 s |
| Las mismas pruebas 3 veces más | 55/55 en las tres (sin pruebas inestables) |
| Búsqueda de tokens (`eyJ...`, `access_token=`) y de las contraseñas y claves de prueba en los logs de las 3 corridas | 0 coincidencias |
| `dotnet ef migrations add InitialCreate` | Migración creada; revisada a mano (tipos, índices únicos, nada específico de SQLite en el modelo) |
| API con el perfil `https` + Vite `npm run dev` | Arrancaron. La API aplicó la migración y creó `sui-dev.db` |
| `GET https://localhost:7120/swagger/index.html` | **200** |
| `GET /openapi/v1.json` | Lista las 11 rutas: 4 de auth, 3 de PCs y 4 de emparejamiento |
| Flujo completo por HTTP real **a través del proxy de Vite** (script de Node) | Registro 201 → login web 200 (cookie sí, refresh en cuerpo no) → registrar PC 201 (claimUrl `http://localhost:5173/vincular?d=...`) → vincular 200 (`Active`) → código 201 (formato `XXXX-XXXX`, QR `sui://pair?c=`) → login móvil 200 → canje en minúsculas 200 (`Active`) → segundo canje 400 `pairing.invalid_code` → estado 200 (la web ve el enlace) → refresh web con cookie 200 → desconectar 200 (`Revoked`) → estado sin token 401 con ProblemDetails |
| 12 logins seguidos desde la misma IP | Sumados a las 4 peticiones anteriores del flujo: 6 × 401 y luego **429** con `code: rate_limited` (límite de 10 por minuto, correcto) |
| Búsqueda de tokens y contraseñas en el log de la API real | 0 coincidencias |
| Emojis en archivos del repositorio (71 archivos) | 0 |
| **F5 en Visual Studio** | **NO VERIFICADO**: Visual Studio no está instalado |

**Pruebas por área** (`tests/Sui.Api.Tests`, 54 en total):
- `Pairing/PairingServiceTests` (17):
  - formato del código, QR y caducidad;
  - solo se guarda el hash;
  - canje válido, en minúsculas y un segundo antes de expirar;
  - **expirado a los 5 minutos**;
  - **un solo uso**;
  - **generar otro invalida el anterior**;
  - código de otra cuenta;
  - canje desde la web (403);
  - sesión móvil revocada;
  - **bloqueo tras 5 fallos aun con el código correcto**, y **fin del bloqueo tras la ventana**;
  - un celular nuevo revoca el enlace anterior;
  - **revocación** con notificación;
  - revocar el enlace de otra cuenta (404);
  - generar un código para el PC de otra cuenta (404).
- `Pairing/FailedAttemptTrackerTests` (4) y `Pairing/PairingCodeTests` (16 casos, incluidos los teóricos).
- `Auth/AuthEndpointsTests` (11):
  - registro, login y tokens;
  - email duplicado sin importar mayúsculas (409);
  - errores de validación por campo;
  - contraseña incorrecta y email desconocido, con el mismo error;
  - cookie HttpOnly/Secure/SameSite y sin refresh token en el cuerpo (web);
  - refresh de la web con la cookie;
  - **rotación y revocación de la sesión al reutilizar un token**;
  - logout;
  - 401 sin token;
  - contraseña guardada solo como hash.
- `EndToEnd/PairingFlowTests` (3):
  - **registro → login → vincular PC → generar código → canjear**, más el estado en ambos lados y el código de un solo uso;
  - **hub de presencia**: PC en línea, celular conectado, desconexión vista al instante por el celular y el PC, y PC sin conexión;
  - logout del celular revoca su enlace.
- `EndToEnd/OpenApiTests` (2): OpenAPI lista los endpoints y Swagger UI responde.
- `Data/UtcDateTimeTests` (1): las fechas se leen en UTC, también las opcionales.

## 7. Problemas y errores

**7.1 Generar las claves desde PowerShell 5.1.** El primer intento falló sin guardar nada:
```
Error en la invocación del método porque [System.Security.Cryptography.RandomNumberGenerator] no contiene ningún
método llamado 'GetBytes'.
...
Missing parameter value for 'value'.
```
Causa: Windows PowerShell 5.1 usa .NET Framework, que no tiene el método estático `RandomNumberGenerator.GetBytes(int)`. Solución: usar la instancia (`RandomNumberGenerator.Create().GetBytes(buffer)`). Resuelto; las claves quedaron guardadas.

**7.2 Ubicación del manifiesto de herramientas.** En .NET 11, `dotnet new tool-manifest` crea `dotnet-tools.json` en la raíz, no en `.config/`. No es un error; solo se anota.

**7.3 Avisos esperados en los logs** (no son errores):
- `The ASP.NET Core developer certificate is not trusted`: el certificado de desarrollo aún no es de confianza; Visual Studio lo ofrece con el primer F5.
- `Failed to determine the https port for redirect`: aparece en las pruebas, que corren sin HTTPS.

No hay problemas sin resolver.

## 8. Pendientes y sugerencias

**Para la Fase 2 (web):**
- Página `/vincular?d=...` (llama a `POST /api/devices/claim`) y ruta `/emparejar?c=...` (respaldo del QR).
- Sugerencia: un endpoint para que `/vincular` muestre el nombre del PC antes de pulsar el botón (hoy solo se ve después de vincular).
- La sección 9.8 pide **"Desconectar todo"** y **"Pausar el agente"** en la v1 del dashboard. La API aún no tiene esos endpoints, aunque `DeviceStatus.Paused` ya existe en el modelo. Conviene agregarlos al inicio de la Fase 2.
- El cliente web debe hacer **un solo refresh a la vez**. Si dos pestañas rotan el mismo token a la vez, la segunda recibe 401 (no se trata como robo) y tendría que reintentar o volver a iniciar sesión.
- Generar los tipos TypeScript desde `/openapi/v1.json` (decisión 4.9 del reporte 00).

**Para la Fase 3 (agente):**
- Endpoint para renovar el token de vinculación si expiró antes de usarse.
- Notificación de Windows "Este PC quedó vinculado a tu cuenta".
- El hub rechaza PCs sin vincular, así que el agente tendrá que consultar o reintentar hasta que lo vinculen.

**Para la Fase 8 (despliegue):**
- Proveedor Npgsql y migración inicial para PostgreSQL.
- Headers reenviados (IP real detrás del proxy de Azure; hoy la IP se usa en los límites y la auditoría).
- Presencia, límites e intentos en un almacén compartido si hay más de una instancia.
- Mismo sitio para web y API (requisito de la cookie).

**Más adelante:**
- Tarea de limpieza de sesiones de emparejamiento expiradas, refresh tokens viejos y auditoría antigua.
- Borrado de cuenta (fuera de alcance).

## 9. Preguntas para el agente de planeación
1. **(Sigue pendiente del reporte 00) ¿.NET 11 (STS, instalado) o .NET 10 LTS?** Cuanto más código haya, más cuesta cambiar.
2. **¿Confirmar "un celular por PC" en la v1?** Hoy un canje nuevo desconecta el celular anterior de ese PC. La alternativa es permitir varios celulares por PC.
3. **Registro con un email ya usado:** ¿se mantiene el `409` claro o se prefiere una respuesta que no revele qué emails existen (requeriría verificación por correo)?
4. ¿Mínimo de 10 caracteres para la contraseña está bien para el usuario?
5. ¿Se agregan los endpoints "Desconectar todo" y "Pausar el agente" al inicio de la Fase 2 (recomendado) o en otra fase?
