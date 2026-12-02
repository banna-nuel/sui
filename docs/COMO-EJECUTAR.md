# Cómo ejecutar Sui en Visual Studio

Todo se hace desde Visual Studio, sin escribir comandos.

---

## 1. Requisitos (una sola vez)

| Herramienta | Estado en este PC (2026-11-18) | Qué hacer |
|---|---|---|
| .NET SDK 11.0.100 | Instalado | Nada |
| Node.js 24 y npm 11 | Instalado | Nada |
| Git | Instalado | Nada |
| JDK 21 y Android SDK | Instalados (Android SDK en `%LOCALAPPDATA%\Android\Sdk`) | Nada por ahora |
| **Visual Studio 2026** | **No instalado** | Instalar (ver abajo) |

### Instalar Visual Studio 2026

1. Descarga **Visual Studio 2026 Community** desde https://visualstudio.microsoft.com/ y abre el instalador.
2. Marca estas cargas de trabajo:
   - **Desarrollo de ASP.NET y web**. Obligatoria: incluye el soporte de proyectos JavaScript/TypeScript (`.esproj`) que usa `Sui.Web`.
   - **Desarrollo de .NET Multi-platform App UI** (.NET MAUI). Necesaria desde la Fase 4 (app móvil). Si el instalador pregunta por el Android SDK, puedes reutilizar el que ya está en `%LOCALAPPDATA%\Android\Sdk`.
   - **Desarrollo de Node.js**. Opcional: Node.js ya está instalado aparte.
3. Instala y, al terminar, abre Visual Studio y busca actualizaciones (**Ayuda > Buscar actualizaciones**). El proyecto usa **.NET 11**. Según una fuente pública, **Visual Studio 18.12.0** trae el SDK y el runtime de .NET 11: usa esa versión o una posterior. Si al abrir `Sui.sln` Visual Studio avisa de "SDK no compatible", actualízalo.

---

## 2. Abrir y compilar

1. Abre `Sui.sln` (doble clic o **Archivo > Abrir > Proyecto o solución**).
2. Visual Studio restaura los paquetes NuGet solo. El proyecto `Sui.Web` ejecuta `npm install` al restaurar y compilar, así que no hay que abrir ninguna consola.
3. **Compilar > Compilar solución** (`Ctrl+Mayús+B`). Debe terminar sin errores.

---

## 2.1 Secretos de desarrollo (claves de la API)

La API necesita dos claves secretas que **no están en el repositorio**: `Jwt:SigningKey` (firma los tokens) y `Security:HashingKey` (calcula los hashes de códigos y tokens). En desarrollo viven en los **secretos de usuario** de .NET, fuera de la carpeta del proyecto.

- **En este PC ya están configuradas**: se generaron al azar en la Fase 1.
- **En otro PC o si se borran**, la API no arranca y el mensaje dice qué clave falta. Para crearlas: clic derecho en el proyecto `Sui.Api` > **Administrar secretos de usuario**. Se abre `secrets.json`; pega esto y cambia los valores por dos textos largos y aleatorios (al menos 32 caracteres cada uno):

```json
{
  "Jwt:SigningKey": "pon-aqui-un-texto-largo-y-aleatorio-de-al-menos-32-caracteres",
  "Security:HashingKey": "pon-aqui-otro-texto-largo-y-aleatorio-distinto-del-anterior"
}
```

Cambiar `Security:HashingKey` invalida los códigos, las sesiones y los PCs registrados. En desarrollo basta con borrar la base de datos (sección 4.2).

---

## 3. Arrancar API + Web con F5

La solución trae un perfil de arranque múltiple guardado en `Sui.slnLaunch`.

1. Activa la función (solo la primera vez): **Herramientas > Opciones > Todas las opciones > Características en versión preliminar** y marca **"Enable Multi-Project Launch Profiles"**. Reinicia Visual Studio si lo pide.
2. En la barra de herramientas, en la lista de perfiles de inicio, elige **"Sui (API + Web)"**, o **"Sui (API + Web + Agente)"** para arrancar también el agente del PC (sección 6.1).
3. Pulsa **F5**.

Qué se levanta:

| Proyecto | Perfil | Dirección |
|---|---|---|
| `Sui.Api` | `https` (de `src/Sui.Api/Properties/launchSettings.json`) | https://localhost:7120 (y http://localhost:5025) |
| `Sui.Web` | `npm run dev` (Vite) + navegador según `src/Sui.Web/.vscode/launch.json` | http://localhost:5173 |
| `Sui.Agent` (solo en "API + Web + Agente") | `Sui.Agent` (entorno `Development`) | Se conecta a http://localhost:5025 |

La primera vez, Visual Studio pregunta si confías en el **certificado de desarrollo HTTPS de ASP.NET Core**. Responde **Sí**: es un certificado local solo para desarrollo.

### Si el perfil "Sui (API + Web)" no aparece

Configúralo a mano: clic derecho en la solución > **Configurar proyectos de inicio** > **Varios proyectos de inicio**. Pon `Sui.Api` primero con acción **Iniciar** y destino `https`, y `Sui.Web` con acción **Iniciar**.

### Sobre los perfiles de cada proyecto

- `Sui.Api`: `Properties/launchSettings.json`, perfiles `https` (el habitual) y `http`.
- `Sui.Agent`: `Properties/launchSettings.json`, perfil `Sui.Agent`. Es una aplicación sin ventana: sus mensajes se ven en la ventana **Salida** de Visual Studio.
- `Sui.Web`: los proyectos JavaScript (`.esproj`) de Visual Studio no usan `launchSettings.json`. Guardan su configuración de inicio en `.vscode/launch.json` (así lo exige Visual Studio) y el comando de arranque en `Sui.Web.esproj` (`StartupCommand`).

---

## 4. Probar la API

### 4.1 Swagger y el archivo `.http`

- Al arrancar `Sui.Api` con F5 se abre **Swagger** en https://localhost:7120/swagger. Ahí están todos los endpoints. Para los protegidos: haz login, copia `accessToken`, pulsa **Authorize** y pégalo.
- Más cómodo: abre `src/Sui.Api/Sui.Api.http` en Visual Studio y pulsa **Enviar solicitud** en cada bloque, en orden (registro, login, registrar y vincular el PC, generar código, login móvil, canjear, estado, desconectar). Los tokens pasan de una petición a la siguiente solos.

### 4.2 Base de datos de desarrollo

- Archivo SQLite `src/Sui.Api/sui-dev.db`. Se crea y se migra sola al arrancar la API en desarrollo, y está excluida de git.
- Para empezar de cero: detén la API y borra `sui-dev.db` (y `sui-dev.db-shm` y `sui-dev.db-wal` si existen).
- Migraciones nuevas (solo para quien desarrolla): la herramienta `dotnet-ef` está declarada en `dotnet-tools.json` y se instala para este repositorio, no para todo el sistema.

### 4.3 Pruebas automáticas

**Prueba > Explorador de pruebas > Ejecutar todas.** Los proyectos de prueba están en la carpeta `tests` de la solución. No necesitan los secretos de usuario ni la base de desarrollo: usan sus propias claves de prueba y SQLite en memoria.

---

## 5. Conectar el celular a la API local (solo desarrollo, Fase 4)

La app móvil necesita saber dónde está la API. Hay tres casos:

| Caso | URL base de la API | Notas |
|---|---|---|
| Emulador de Android | `http://10.0.2.2:5025` | `10.0.2.2` es el PC anfitrión visto desde el emulador. Se usa `http` porque el emulador no confía en el certificado de desarrollo |
| Teléfono real, con **Dev Tunnels** (recomendado) | La URL `https://....devtunnels.ms` que muestra Visual Studio | En Visual Studio: lista desplegable del botón de inicio > **Túneles de desarrollo** > **Crear un túnel** (inicia sesión con tu cuenta de Microsoft o GitHub, acceso **Privado**). Al arrancar la API con el túnel activo, Visual Studio muestra la URL pública |
| Teléfono real, misma red Wi-Fi | `http://<IP-del-PC>:5025` | Requiere que la API escuche en la red local y permitir el puerto en el firewall de Windows. Úsalo solo si Dev Tunnels no es una opción |

La URL base se configura en la app móvil (se definirá en la Fase 4, en una pantalla de ajustes de desarrollo o en `appsettings` de MAUI).

---

## 6. Usar la web

1. Arranca **"Sui (API + Web)"** con F5. Se abre http://localhost:5173.
2. **Crear cuenta** (email y contraseña de al menos 10 caracteres). Entras al panel (`/panel`): la guía marca el paso 1, "Vincula tu PC", como el actual.
3. Vincula un PC con el **agente real** (sección 6.1). El PC simulado (sección 7) sigue disponible para pruebas rápidas.
4. En el paso 2, "Empareja tu celular": **Obtener código** muestra el código `XXXX-XXXX`, el QR y la cuenta regresiva de 5 minutos. Con el PC sin conexión o en pausa, el botón está deshabilitado y explica por qué.
5. El celular canjea el código (app móvil en la Fase 4; mientras tanto, bloque 7 de `src/Sui.Api/Sui.Api.http` con un login `Mobile`). El paso 2 pasa solo a "Celular enlazado" o "Celular conectado" y se marca como hecho.
6. En "Tu PC": **Pausar agente** / **Reanudar** y, bajo "Acciones con cuidado", **Desconectar todo** y **Desvincular este PC** (piden confirmación; al desvincular, el agente vuelve a esperar que lo vincules). En "Actividad reciente", los últimos 5 eventos y **Ver todo**.

Qué ver en cada ruta:

| Ruta | Qué mirar |
|---|---|
| `/` | Inicio: la entrada con el tulipán, los tres pasos, lo que ya te protege, "Qué hay hoy" y el pie con la marca. Con sesión, "Ir al panel" |
| `/seguridad` | Qué protege Sui hoy, por grupos, y lo que viene marcado como Próximamente |
| `/ayuda` | Preguntas frecuentes (se abren con clic o con el teclado); `/ayuda#vincular` abre esa pregunta |
| `/panel` | La guía de tres pasos en vivo: vincula el agente, pide un código, pausa, cierra el agente y mira cómo cambia todo sin recargar |
| `/panel/actividad` | El historial por días; prueba los filtros Sesión, PC y Emparejamiento |
| `/una-ruta-que-no-existe` | La página 404 |

## 6.1 Agente del PC (Fase 3)

Primer arranque (con API + Web arrancadas, por ejemplo con el perfil "Sui (API + Web + Agente)"):

1. El agente se registra en la API y **abre el navegador** en `http://localhost:5173/vincular?d=...`.
2. Inicia sesión si hace falta y pulsa **Vincular este PC**. En unos segundos el agente lo detecta y el panel lo muestra **En línea**.
3. Si no lo vinculas en 10 minutos, el agente pide un enlace nuevo y vuelve a abrir el navegador (como máximo 3 veces por hora).
4. Para arrancarlo sin Visual Studio: `dotnet run --project src/Sui.Agent` (usa el perfil `Sui.Agent`, entorno `Development`).

Dónde guarda las cosas:

| Qué | Dónde |
|---|---|
| Estado (id del PC y secreto cifrado con DPAPI) | `%LOCALAPPDATA%\Sui\agent\state.json` |
| Logs (uno por día, 7 días) | `%LOCALAPPDATA%\Sui\logs\agent-AAAAMMDD.log` |

- Para empezar de cero, cierra el agente y borra `state.json`: al arrancar se registra como un PC nuevo.
- Si la base de desarrollo se reinicia, el agente recibe 401, borra su estado y se registra solo.
- Variables útiles: `SUI_AGENT_DATA_DIR` (otra carpeta de estado; los logs van a su subcarpeta `logs`), `SUI_AGENT_NO_BROWSER=1` (escribe el enlace en `claim-url.txt` en vez de abrir el navegador) y `Agent__ApiBaseUrl` (otra API; fuera de este equipo debe ser https).
- Solo puede correr una copia por usuario: una segunda se cierra sola y lo deja en el log.

## 7. PC simulado (solo desarrollo)

`tools/dev/simulate-pc.mjs` **no es el agente real**: imita lo mínimo para probar la web. Con API + Web arrancadas, en una terminal en la raíz del repositorio:

```
node tools/dev/simulate-pc.mjs
node tools/dev/simulate-pc.mjs --name "Mi PC de pruebas" --web http://localhost:5173
```

1. Registra un PC e imprime una dirección `http://localhost:5173/vincular?d=...`.
2. Ábrela en el navegador (con tu sesión iniciada) y pulsa **Vincular este PC**.
3. El simulador se conecta al hub como ese PC: el panel lo muestra **En línea**.
4. **Ctrl+C** lo desconecta: el panel lo muestra **Sin conexión**.

## 8. Tareas del frontend (`src/Sui.Web`)

| Comando | Qué hace |
|---|---|
| `npm test` | Pruebas unitarias (Vitest): refresh de un solo vuelo, errores en español, formatos y decodificación del QR |
| `npm run e2e` | Sitio público y panel en **Microsoft Edge** (Playwright, no descarga navegadores) a 1440, 834 y 390 px, con auditoría de accesibilidad (axe) y el **agente real** (lo compila y lo lanza con una carpeta temporal y `SUI_AGENT_NO_BROWSER=1`). Levanta su propia API (puerto 5299, base `sui-e2e.db` nueva) y su propio Vite (5174): no choca con F5. Guarda capturas en `reportes/capturas/` |
| `npm run gen:api` | Regenera los tipos de la API (`src/api/schema.d.ts`) desde OpenAPI. Requiere `Sui.Api` arrancada con el perfil **http**. Usa `openapi-typescript` con TypeScript 5 vía `npx` (TypeScript 7 no expone la API que necesita) |
| `npm run assets` | Regenera logo, favicon, iconos de Android y el héroe WebP desde `assets/brand/` (usa Edge) |
| `npm run build` | Compilación de producción (TypeScript estricto + Vite) |
| `npm run bundle:report` | Peso del JavaScript que descarga cada ruta y comprobación de que las páginas públicas no cargan SignalR ni el QR |

Estos comandos se ejecutan en una terminal dentro de `src/Sui.Web`. El uso diario (F5) no los necesita.

## 9. Hooks de git (una vez por clon)

El repositorio trae dos hooks en `tools/git-hooks/`: `commit-msg` quita líneas de atribución de IA de los mensajes, y `pre-push` bloquea un push con atribución, identidades ajenas, ramas `backup/*`, archivos prohibidos o algo con forma de secreto. Git no los instala solo: copia ambos archivos a `.git/hooks/`.
