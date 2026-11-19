# Reporte 00 — Fase 0: entorno y esqueleto

## 1. Resumen (máx. 5 líneas)
Esqueleto de la solución creado: `Sui.sln` con Shared, Api, Agent, Web (`.esproj`) y dos proyectos de prueba. Todo compila con 0 advertencias y 0 errores, y las pruebas pasan. Están escritos `docs/ARQUITECTURA.md` (con la decisión del agente del PC), `docs/DISENO.md` (con el contraste verificado) y `docs/COMO-EJECUTAR.md`.
**Bloqueo para el usuario: Visual Studio no está instalado**, así que no se pudo verificar F5 dentro de Visual Studio. Tampoco está la carga de .NET MAUI, por eso `Sui.Mobile` queda como carpeta pendiente.

## 2. Qué se hizo

**Entorno inspeccionado** (sin instalar nada):

| Elemento | Resultado |
|---|---|
| Windows | Windows 11 Pro 10.0.26100, 64 bits |
| .NET SDK | **11.0.100** (único SDK). Runtimes: NETCore 11.0.0, AspNetCore 11.0.0, WindowsDesktop 11.0.0 |
| Cargas de trabajo de .NET | **Ninguna** (no hay `maui` ni `maui-android`) |
| Visual Studio | **No instalado**: no existen `vswhere.exe`, `devenv` ni las carpetas `Microsoft Visual Studio` en Program Files |
| Node.js / npm | v24.21.0 / 11.19.0 |
| Git | 2.50.0.windows.2 (identidad global configurada) |
| JDK | 21.0.7 LTS (`C:\Program Files\Java\jdk-21`) |
| Android SDK | `%LOCALAPPDATA%\Android\Sdk`: plataformas android-34 y android-36.1; build-tools 33.0.1, 34.0.0 y 36.1.0; imagen de emulador android-36.1 google_apis_playstore x86_64. Variables `ANDROID_HOME` y `ANDROID_SDK_ROOT` no definidas |
| Certificado HTTPS de desarrollo | Existe, **no es de confianza** (Visual Studio ofrecerá confiar en él con F5) |
| Archivos de raíz | `SUI_PROMPT_01.md` y `tulipan-verde.png` presentes. La imagen fue revisada |

**Estructura creada** (sección 4):
- `Sui.sln` (formato clásico) con carpetas de solución `src` y `tests`, y plataforma única Any CPU.
- `Sui.slnLaunch`: perfil de arranque múltiple **"Sui (API + Web)"**.
- `global.json`: activa el modo Microsoft.Testing.Platform de `dotnet test` (requerido por xUnit v3, ver sección 7).
- `src/Sui.Shared` (biblioteca vacía), `src/Sui.Api` (Web API mínima con OpenAPI), `src/Sui.Agent` (Worker Service), `src/Sui.Web` (`.esproj` + Vite + React + TS), `src/Sui.Mobile` (solo README, ver decisión 4.4).
- `tests/Sui.Api.Tests` y `tests/Sui.Agent.Tests` (xUnit v3).
- `docs/`, `reportes/` (plantilla e índice), `assets/brand/` (vacía hasta la Fase 2), `README.md` y `.gitignore`.
- Repositorio git inicializado en la rama `main`.

## 3. Archivos y proyectos clave

| Ruta | Propósito |
|---|---|
| `Sui.sln` | Solución para Visual Studio |
| `Sui.slnLaunch` | Perfil de arranque múltiple "Sui (API + Web)" |
| `global.json` | Modo de pruebas Microsoft.Testing.Platform |
| `src/Sui.Agent/AgentHost.cs` | Construye el host del agente; soporta modo servicio y modo proceso normal |
| `src/Sui.Agent/AgentWorker.cs` | Trabajo en segundo plano (por ahora solo registra que arrancó) |
| `src/Sui.Web/Sui.Web.esproj` | Integra el frontend en la solución; `npm install` al compilar y `npm run dev` al iniciar |
| `src/Sui.Web/vite.config.ts` | Puerto 5173 y proxy de `/api` y `/hubs` hacia la API |
| `src/Sui.Web/.vscode/launch.json` | Navegador que abre Visual Studio al iniciar `Sui.Web` |
| `docs/ARQUITECTURA.md` | Arquitectura; decisión del agente del PC (sección 2) |
| `docs/DISENO.md` | Tokens, contraste verificado y reglas de estilo |
| `docs/COMO-EJECUTAR.md` | Instalación de Visual Studio, F5, pruebas y conexión del celular |

## 4. Decisiones tomadas

### 4.1 .NET 11 en lugar de .NET 10
- **Qué:** todos los proyectos usan `net11.0` (el agente y sus pruebas, `net11.0-windows`).
- **Por qué:** el único SDK instalado es el 11.0.100. El prompt pide "la última LTS instalada" y, si hay otro SDK, usar ese y avisar. **Aviso: .NET 11 es STS (soporte estándar), no LTS.** Según fuentes públicas, su soporte llega hasta noviembre de 2028.
- **Descartado:** apuntar a `net10.0` sin el runtime de .NET 10 instalado. Compilaría, pero no se podría ejecutar ni probar.

### 4.2 Solución `.sln` clásica
No hay Visual Studio para verificar el soporte de `.slnx`, así que se usa `.sln`, como pide el prompt. Ojo: el SDK de .NET 11 crea `.slnx` por defecto y hubo que pedir `--format sln` explícitamente.

### 4.3 Agente del PC: proceso oculto en la sesión del usuario (sección 5.1)
- **Qué:** Worker Service con `AddWindowsService()` (soporta los dos modos), compilado como `WinExe` (sin ventana). En la v1 se ejecuta como **proceso normal en la sesión del usuario**, lanzado al iniciar sesión por una **tarea programada** que creará el instalador (Fase 7).
- **Por qué:** un servicio de Windows corre en la sesión 0 y no puede abrir apps visibles, capturar pantalla ni usar el portapapeles del usuario.
- **Privilegios:** se analizaron todas las herramientas candidatas y **ninguna necesita privilegios de administrador**. No hay componente elevado en la v1. Si en el futuro hace falta, el plan es un servicio mínimo con operaciones en lista cerrada y comunicación por named pipe con ACL.
- **Limitación:** el agente solo funciona con una sesión de Windows iniciada (también con la pantalla bloqueada).
- **Descartado:** servicio como ejecutor (sesión 0), servicio SYSTEM con `CreateProcessAsUser` (exceso de privilegio), clave `Run` del registro (no reinicia si falla; queda como plan B) y MSIX `StartupTask` (requiere certificado de firma; se reevalúa en la Fase 7).
- Detalle completo en `docs/ARQUITECTURA.md`, sección 2.
- **Verificado:** el agente arranca, no crea ventana (`MainWindowHandle = 0`) y registra "Agente de Sui iniciado.".

### 4.4 `Sui.Mobile` sin proyecto todavía
- **Qué:** solo existe `src/Sui.Mobile/README.md`. El proyecto MAUI no está en la solución.
- **Por qué:** sin la carga de trabajo MAUI, un proyecto MAUI no compila (error NETSDK1147) y rompería la compilación de toda la solución. Instalar la carga es un cambio a nivel sistema: no se hizo sin permiso.
- **Plan:** al instalar Visual Studio con la carga ".NET Multi-platform App UI", se crea el proyecto con la plantilla oficial (Fase 4).

### 4.5 `Sui.Web` como proyecto JavaScript de Visual Studio (`.esproj`)
- **Qué:** `Microsoft.VisualStudio.JavaScript.Sdk/1.0.7204101` (última estable en NuGet). `npm install` corre al restaurar y compilar. `npm run dev` arranca con F5. No se ejecuta `npm run build` en cada compilación (valor recomendado por Microsoft para React).
- **Vite en `http://localhost:5173` con proxy** de `/api` y `/hubs` hacia `https://localhost:7120`. En desarrollo el navegador ve un solo origen y no hace falta exportar certificados para Vite.
- **Perfil de ejecución:** los `.esproj` no usan `launchSettings.json`. Visual Studio exige `.vscode/launch.json` (documentación oficial). Está documentado en `docs/COMO-EJECUTAR.md`.
- **Versiones verificadas en npm:** react y react-dom 19.3.1, vite 8.3.8, @vitejs/plugin-react 6.3.0, typescript 7.0.2, @types/react y @types/react-dom 19.3.0.
- **Tailwind y Lucide no se instalaron todavía**: son parte del sistema de diseño de la Fase 2. El esqueleto solo compila y muestra "sui".

### 4.6 Perfil de arranque múltiple en `Sui.slnLaunch`
Formato tomado de la documentación oficial de Visual Studio. **En Visual Studio 2026 la función está detrás de una casilla de "características en versión preliminar"** (Enable Multi-Project Launch Profiles). Está documentado, junto con la alternativa manual (Configurar proyectos de inicio). El campo `DebugTarget` (perfil `https` de la API) no aparece en el ejemplo oficial; si Visual Studio lo ignora, el resultado es el mismo porque `https` es el primer perfil.

### 4.7 Pruebas con xUnit v3 y Microsoft.Testing.Platform
- La plantilla `xunit` del SDK genera xUnit **v2** (2.9.3) y `Microsoft.NET.Test.Sdk` 17.14.1. Se cambió a las últimas estables verificadas en NuGet: **xunit.v3 4.0.3**, **xunit.runner.visualstudio 4.0.1** y **Microsoft.NET.Test.Sdk 18.12.0**.
- xunit.v3 4.x usa Microsoft.Testing.Platform. Con el SDK de .NET 10 o posterior, `dotnet test` exige activar ese modo en `global.json` (ver sección 7). Desde la línea de comandos ahora se usa `dotnet test --solution Sui.sln`.

### 4.8 Diseño: ajuste de la paleta tras medir el contraste
- `--sui-text-muted` (#8FA05A) **pasa AA** en todas las superficies (6.20 a 7.34:1). No se cambió.
- `--sui-leaf-500` (#648217) **no pasa 4.5:1** sobre moss-950, 900 y 800 (4.45, 4.33 y 4.01). Se mantiene el valor, pero se **restringe a iconos, texto grande, indicadores y bordes de campos**. Para texto secundario normal se usa `--sui-text-muted`.
- Color de error definido: **`--sui-error: #E07A5F`** (rojo terracota apagado, 6.01 a 7.12:1).
- `moss-700` y `moss-600` quedan solo como bordes decorativos (menos de 3:1).

### 4.9 Contratos TypeScript
Los tipos REST se generarán desde OpenAPI con `openapi-typescript` (Fase 2). Los eventos de SignalR se escribirán a mano en un solo archivo.

## 5. Cómo probarlo (paso a paso en Visual Studio)
**Requisito previo: instalar Visual Studio 2026** con las cargas indicadas en `docs/COMO-EJECUTAR.md`, sección 1.
1. Abrir `Sui.sln`.
2. **Compilar > Compilar solución.** Resultado esperado: 0 errores. `Sui.Web` ejecuta `npm install` automáticamente.
3. **Prueba > Explorador de pruebas > Ejecutar todas.** Resultado esperado: 1 prueba correcta (`AgentHostTests.Build_RegistersAgentWorker`).
4. Activar "Enable Multi-Project Launch Profiles" (Herramientas > Opciones > Características en versión preliminar), elegir el perfil **"Sui (API + Web)"** y pulsar **F5**. Resultado esperado: la API arranca en https://localhost:7120 (en la Fase 0 todavía no tiene endpoints) y el navegador abre http://localhost:5173 con el texto "sui".

## 6. Verificación realizada

| Comando | Resultado real |
|---|---|
| `dotnet build Sui.sln` | **Compilación correcta. 0 advertencias, 0 errores.** Incluye el `.esproj`, que ejecutó `npm install` vía MSBuild |
| `dotnet test --solution Sui.sln` | **Correcta.** Sui.Agent.Tests: 1/1. Sui.Api.Tests: sin pruebas todavía (llegan en la Fase 1) |
| `npm run build` en `src/Sui.Web` | Correcto. `tsc --noEmit` sin errores; Vite generó `dist/` (219.74 kB de JS) |
| `dotnet run --project src/Sui.Api --launch-profile http` | Arrancó; `GET /openapi/v1.json` devolvió **200** |
| `dotnet run --project src/Sui.Agent` | Arrancó en segundo plano **sin ventana** (`MainWindowHandle = 0`); log: "Agente de Sui iniciado." Detenido después |
| **F5 en Visual Studio** | **NO VERIFICADO**: Visual Studio no está instalado |

## 7. Problemas y errores

**7.1 `dotnet sln add` anidó mal los proyectos.** Al agregar los proyectos de prueba con `--solution-folder tests`, también metió `Sui.Api`, `Sui.Agent` y `Sui.Shared` (referencias de las pruebas) dentro de la carpeta `tests`. Solución: se reescribió `Sui.sln` a mano con el anidamiento correcto, solo la plataforma Any CPU y el `.esproj` incluido en la compilación (`Build.0`/`Deploy.0`). Resuelto.

**7.2 `dotnet test` falló con xUnit v3 en modo VSTest.**
```
C:\Users\manue\.nuget\packages\microsoft.testing.platform.msbuild\2.5.2\buildMultiTargeting\Microsoft.Testing.Platform.MSBuild.targets(395,5): error : Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later. If you use dotnet test, you should opt-in to the new dotnet test experience. For more information, see https://aka.ms/dotnet-test-mtp-error [C:\Users\manue\Downloads\Proyectos\personales\sui\tests\Sui.Api.Tests\Sui.Api.Tests.csproj]
```
Causa: xunit.v3 4.x usa Microsoft.Testing.Platform 2.x, que ya no corre bajo el modo VSTest de `dotnet test` con SDK .NET 10 o posterior. Solución (documentación oficial de Microsoft): `global.json` con `"test": { "runner": "Microsoft.Testing.Platform" }`. Resuelto.

## 8. Pendientes y sugerencias

**Lo que falta instalar (lo hace el usuario):**
1. **Visual Studio 2026** con la carga **"Desarrollo de ASP.NET y web"** (obligatoria ya).
2. Carga **"Desarrollo de .NET Multi-platform App UI"** (necesaria para la Fase 4). Se puede elegir en la misma instalación.
3. Opcional: carga "Desarrollo de Node.js" (Node.js ya está instalado aparte).
4. Al primer F5, aceptar la confianza en el certificado HTTPS de desarrollo.

Pasos detallados en `docs/COMO-EJECUTAR.md`, sección 1.

**Sugerencias:**
- No se encontró una nota oficial de Microsoft que confirme qué versión estable de Visual Studio 2026 trae .NET 11. VS 2026 LTSC 18.11 trae .NET 10, no 11. Al instalar, hay que comprobar que la solución abre sin el aviso de "SDK no compatible".

## 9. Preguntas para el agente de planeación
1. **¿Seguimos con .NET 11 (STS, ya instalado) o se instala .NET 10 LTS y se cambia el destino?** Cambiar es trivial ahora (una línea por `.csproj` más las versiones de paquetes) y más costoso después. Recomendación: seguir con .NET 11 y planificar la subida a .NET 12 LTS cuando salga.
2. ¿El usuario instala Visual Studio 2026 antes de la Fase 2? Sin él, F5 y el flujo "todo desde Visual Studio" no se pueden verificar.
