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

Medidas de seguridad del token de vinculación: vida de 10 minutos, un solo uso, guardado como hash y exige sesión iniciada en la web. Mejora propuesta para la Fase 3: el agente muestra una notificación de Windows ("Este PC quedó vinculado a tu cuenta"), para que una vinculación no esperada se note enseguida.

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

*(Se completa en la Fase 1.)*
