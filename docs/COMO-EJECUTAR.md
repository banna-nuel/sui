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
3. Instala y, al terminar, abre Visual Studio y busca actualizaciones (**Ayuda > Buscar actualizaciones**). El proyecto usa **.NET 11**: comprueba que tu versión de Visual Studio lo soporta (al abrir la solución no debe aparecer "SDK no compatible"). Si la versión estable todavía no lo soporta, actualiza a la más reciente.

---

## 2. Abrir y compilar

1. Abre `Sui.sln` (doble clic o **Archivo > Abrir > Proyecto o solución**).
2. Visual Studio restaura los paquetes NuGet solo. El proyecto `Sui.Web` ejecuta `npm install` al restaurar y compilar, así que no hay que abrir ninguna consola.
3. **Compilar > Compilar solución** (`Ctrl+Mayús+B`). Debe terminar sin errores.

---

## 3. Arrancar API + Web con F5

La solución trae un perfil de arranque múltiple guardado en `Sui.slnLaunch`.

1. Activa la función (solo la primera vez): **Herramientas > Opciones > Todas las opciones > Características en versión preliminar** y marca **"Enable Multi-Project Launch Profiles"**. Reinicia Visual Studio si lo pide.
2. En la barra de herramientas, en la lista de perfiles de inicio, elige **"Sui (API + Web)"**.
3. Pulsa **F5**.

Qué se levanta:

| Proyecto | Perfil | Dirección |
|---|---|---|
| `Sui.Api` | `https` (de `src/Sui.Api/Properties/launchSettings.json`) | https://localhost:7120 (y http://localhost:5025) |
| `Sui.Web` | `npm run dev` (Vite) + navegador según `src/Sui.Web/.vscode/launch.json` | http://localhost:5173 |

La primera vez, Visual Studio pregunta si confías en el **certificado de desarrollo HTTPS de ASP.NET Core**. Responde **Sí**: es un certificado local solo para desarrollo.

### Si el perfil "Sui (API + Web)" no aparece

Configúralo a mano: clic derecho en la solución > **Configurar proyectos de inicio** > **Varios proyectos de inicio**. Pon `Sui.Api` primero con acción **Iniciar** y destino `https`, y `Sui.Web` con acción **Iniciar**.

### Sobre los perfiles de cada proyecto

- `Sui.Api`: `Properties/launchSettings.json`, perfiles `https` (el habitual) y `http`.
- `Sui.Agent`: `Properties/launchSettings.json`, perfil `Sui.Agent`. Es una aplicación sin ventana: sus mensajes se ven en la ventana **Salida** de Visual Studio.
- `Sui.Web`: los proyectos JavaScript (`.esproj`) de Visual Studio no usan `launchSettings.json`. Guardan su configuración de inicio en `.vscode/launch.json` (así lo exige Visual Studio) y el comando de arranque en `Sui.Web.esproj` (`StartupCommand`).

---

## 4. Pruebas

**Prueba > Explorador de pruebas > Ejecutar todas.** Los proyectos de prueba están en la carpeta `tests` de la solución.

---

## 5. Conectar el celular a la API local (solo desarrollo, Fase 4)

La app móvil necesita saber dónde está la API. Hay tres casos:

| Caso | URL base de la API | Notas |
|---|---|---|
| Emulador de Android | `http://10.0.2.2:5025` | `10.0.2.2` es el PC anfitrión visto desde el emulador. Se usa `http` porque el emulador no confía en el certificado de desarrollo |
| Teléfono real, con **Dev Tunnels** (recomendado) | La URL `https://....devtunnels.ms` que muestra Visual Studio | En Visual Studio: lista desplegable del botón de inicio > **Túneles de desarrollo** > **Crear un túnel** (inicia sesión con tu cuenta de Microsoft o GitHub, acceso **Privado**). Al arrancar la API con el túnel activo, Visual Studio muestra la URL pública |
| Teléfono real, misma red Wi-Fi | `http://<IP-del-PC>:5025` | Requiere que la API escuche en la red local y permitir el puerto en el firewall de Windows. Úsalo solo si Dev Tunnels no es una opción |

La URL base se configura en la app móvil (se definirá en la Fase 4, en una pantalla de ajustes de desarrollo o en `appsettings` de MAUI).
