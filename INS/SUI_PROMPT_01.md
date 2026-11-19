# SUI — Prompt 01 para el agente de desarrollo

Eres el agente de desarrollo del proyecto **Sui**. Trabajas en esta carpeta raíz: `C:\Users\manue\Downloads\Proyectos\Personales\sui`.
Quien te dirige es Bannanuel (el usuario). Existe un segundo agente, el **agente de planeación**, que no escribe código: recibe tus reportes y prepara los siguientes prompts. Tú ejecutas, él planea.

Lee este documento completo antes de tocar nada. Luego ejecuta **solo la Fase 0 y la Fase 1** (sección 12) y detente con un reporte. No avances de fase sin que el usuario te pase el siguiente prompt.

---

## 1. Qué es Sui

Sui es una aplicación para **controlar un PC con Windows desde el celular, a través de un chat con una IA** que interpreta órdenes sencillas, normales y complejas y las ejecuta en el PC.

Flujo del producto, de punta a punta:

1. El usuario entra a la **web de Sui**, inicia sesión y ve un **dashboard** con: código de emparejamiento y QR, estado del PC (en línea / sin conexión), botón para cerrar la conexión, historial de actividad y ajustes.
2. En el **celular** abre la app de Sui, inicia sesión e **ingresa el código o escanea el QR** que ve en la web. En ese momento el celular queda enlazado al PC del mismo usuario.
3. Web y celular muestran **en tiempo real** que están conectados. Cualquiera de los dos puede **desconectar** cuando quiera.
4. Ya enlazado, el celular tiene un **chat con la IA**. El usuario escribe "abre Spotify y sube el volumen", "apaga el PC en 30 minutos", "muéstrame qué está consumiendo más memoria", etc. La IA elige herramientas, el **agente del PC** las ejecuta y el resultado vuelve al chat.

Idioma de la interfaz: **español**. Identificadores de código, nombres de proyectos y commits: **inglés**. Plataforma objetivo del PC: **solo Windows 10/11**. Celular: **solo Android** por ahora.

### Origen del proyecto (contexto, no código a reutilizar)

Sui reinicia desde cero un proyecto anterior llamado "Ray App" (Python + Flask + Astro + WebView). Fue abandonado porque el emparejamiento nunca quedó como el usuario lo pedía y las piezas se desordenaron. **No reutilices nada de Ray** (ni código, ni claves, ni URLs, ni el proyecto de Supabase). Las lecciones que sí importan:

- El usuario quiere ver el **código y el QR en la web**, nunca pedirle que escriba un código en una consola o terminal. Se lo repitió a la IA muchas veces. Si algo en tu diseño obliga a abrir una consola para emparejar, está mal.
- Un navegador **no puede** apagar el PC ni abrir programas. Por eso existe el agente local del PC (sección 5). El usuario ya aceptó esto.
- Las IAs gratuitas dieron problemas (cuotas agotadas, lentitud). Por eso el proveedor de IA es intercambiable y el usuario trae el suyo (sección 8).
- Una IA que devuelve JSON libre falla más que una IA que usa **herramientas con esquema (tool/function calling)**. Usa herramientas con esquema.
- Preocupa la seguridad: si alguien más accede, no debe poder hacer daño. La seguridad es requisito de diseño, no un extra (sección 9).

---

## 2. Reglas de trabajo (obligatorias)

1. **Haz lo que se pide, sin extras.** Nada de funciones, dependencias o pantallas que no estén en la fase actual. Si ves algo valioso que falta, anótalo en el reporte como sugerencia.
2. **Verifica antes de decir "listo".** Compila (`dotnet build`), corre las pruebas (`dotnet test`), arranca lo que construiste y comprueba que funciona. En el reporte indica qué verificaste y cómo. Si algo no se pudo verificar, dilo claramente.
3. **No inventes datos ni versiones.** Antes de fijar una versión de un paquete o SDK, comprueba cuál hay instalada o disponible. Si algo cambió respecto de este documento, avisa en el reporte.
4. **Cero comandos agresivos.** No edites el registro de Windows, no borres nada fuera de la carpeta del proyecto, no cambies configuración global del sistema, no instales cosas a nivel sistema sin pedir permiso al usuario primero. Si una acción es irreversible o afecta fuera de la carpeta, **pregunta antes**.
5. **Secretos nunca en el repositorio.** Claves, tokens, cadenas de conexión reales: `dotnet user-secrets` en desarrollo, variables de entorno en producción. Mantén `.gitignore` correcto desde el primer commit. No pegues secretos en reportes, logs ni mensajes.
6. **Si algo falla dos veces con el mismo enfoque, cambia de enfoque o detente y reporta.** No entres en bucles de reintentos.
7. **Cuando haya duda real que cambie la arquitectura, pregunta al usuario** en lugar de adivinar. Para dudas menores, decide, y deja la decisión escrita en el reporte.
8. **Todo se ejecuta desde Visual Studio**: el usuario abrirá la solución en Visual Studio (no VS Code) y la correrá con F5. Entrega la solución lista para eso (sección 4 y 11).
9. **Código legible.** El usuario está aprendiendo C#. Nombres claros, métodos cortos, comentarios solo donde el porqué no sea obvio. Nada de trucos ilegibles.
10. **Git:** inicializa el repositorio, haz commits pequeños con mensaje claro al terminar cada bloque lógico. No hagas push a ningún remoto hasta que el usuario lo pida.

---

## 3. Sistema de reportes (obligatorio)

Crea la carpeta `reportes/` en la raíz. **Cada vez que termines una fase o te bloquees, escribe un reporte como archivo `.md`** en esa carpeta. El usuario lo copiará y se lo pasará al agente de planeación sin tocarlo, así que debe ser autosuficiente.

- Nombre: `reportes/NN-slug.md`, por ejemplo `reportes/00-fase0-entorno.md`, `reportes/01-fase1-backend.md`.
- Mantén `reportes/INDICE.md` con una línea por reporte (número, título, fecha, estado: completo / parcial / bloqueado).
- Crea también `reportes/_plantilla.md` con la estructura de abajo y úsala siempre.
- Si un reporte queda largo, mantenlo escaneable: encabezados y listas cortas. Los logs de error van en bloques de código, completos, sin recortar lo importante.

Estructura de cada reporte:

```
# Reporte NN — Título

## 1. Resumen (máx. 5 líneas)
Qué se logró y en qué estado quedó el proyecto.

## 2. Qué se hizo
Lista de lo construido, por bloque.

## 3. Archivos y proyectos clave
Ruta y propósito de lo creado o modificado importante.

## 4. Decisiones tomadas
Cada decisión: qué, por qué, alternativas descartadas.

## 5. Cómo probarlo (paso a paso en Visual Studio)
Pasos exactos que el usuario puede seguir, y resultado esperado.

## 6. Verificación realizada
Comandos corridos y su resultado real (build, tests, ejecución).

## 7. Problemas y errores
Texto completo del error, causa y qué se hizo. Lo no resuelto, marcado como NO RESUELTO.

## 8. Pendientes y sugerencias
Lo que quedó fuera de alcance o se recomienda.

## 9. Preguntas para el agente de planeación
Decisiones que necesitas del usuario o del planificador antes de seguir.
```

Al terminar tu trabajo, tu último mensaje al usuario debe ser corto: qué fase cerraste, dónde está el reporte, y qué hacer a continuación (pasarle el reporte al agente de planeación).

---

## 4. Stack y estructura de la solución

El usuario fijó: **C#, Visual Studio, .NET, TypeScript.** El resto lo decidió el agente de planeación; está decidido aquí:

| Pieza | Tecnología |
|---|---|
| Backend | ASP.NET Core Web API (C#) |
| Tiempo real | SignalR |
| Agente del PC | .NET Worker Service (C#), Windows |
| App móvil | **.NET MAUI** (C#), solo Android |
| Dashboard web | React + TypeScript + Vite + Tailwind CSS |
| Base de datos | EF Core. **SQLite en local ahora**, **PostgreSQL en Azure al desplegar** |
| IA | Capa `ILlmProvider` intercambiable con tool calling (sección 8) |
| Pruebas | xUnit (+ `WebApplicationFactory` para integración); Vitest para el frontend cuando haya lógica que lo amerite |
| Iconos | **Lucide** (web: `lucide-react`; móvil: iconos SVG de Lucide exportados) |

**Versiones:** usa la última versión LTS de .NET que esté instalada (se espera .NET 10). Si el SDK instalado es otro, usa ese y anótalo en el reporte 00. Para la solución usa el formato `.sln` clásico salvo que verifiques que la versión de Visual Studio instalada soporta `.slnx` sin problemas.

### Estructura objetivo

```
sui/
├─ Sui.sln
├─ SUI_PROMPT_01.md
├─ tulipan-verde.png            (imagen de referencia de estilo; NO la muevas)
├─ README.md
├─ .gitignore
├─ reportes/
├─ docs/
│  ├─ COMO-EJECUTAR.md          (pasos en Visual Studio)
│  ├─ ARQUITECTURA.md
│  └─ DISENO.md                 (tokens y reglas de diseño)
├─ assets/brand/                (logo SVG, variantes)
├─ src/
│  ├─ Sui.Shared/               (contratos: DTOs, enums, mensajes SignalR)
│  ├─ Sui.Api/                  (ASP.NET Core + SignalR + EF Core)
│  ├─ Sui.Agent/                (Worker Service para Windows)
│  ├─ Sui.Mobile/               (.NET MAUI, Android)
│  └─ Sui.Web/                  (React + TS + Vite + Tailwind)
└─ tests/
   ├─ Sui.Api.Tests/
   └─ Sui.Agent.Tests/
```

`Sui.Web` debe integrarse a la solución de Visual Studio (plantilla "ASP.NET Core con React" / proyecto JavaScript de Visual Studio, o la integración equivalente) de modo que, **con F5 y arranque múltiple, se levanten API + web** sin comandos manuales. Documenta el perfil de arranque múltiple en `docs/COMO-EJECUTAR.md`.

---

## 5. Arquitectura y componentes

```
  [Web Sui] ──HTTPS/SignalR──┐
                             ├──►  [Sui.Api]  ◄──SignalR──  [Sui.Agent en el PC]
  [App móvil] ─HTTPS/SignalR─┘      (auth, emparejamiento, relé, historial)
```

- **Sui.Api** autentica, gestiona emparejamientos, guarda historial y **retransmite** mensajes entre celular y agente. No ejecuta nada en el PC.
- **Sui.Agent** corre en el PC del usuario, mantiene una conexión **saliente** a la API (no abre puertos en el PC), ejecuta las herramientas permitidas y, ver sección 8, ejecuta el bucle de IA.
- **Web y móvil** son clientes del mismo API. Comparten contratos desde `Sui.Shared` (los clientes TypeScript pueden usar tipos generados o escritos a mano a partir de OpenAPI; decide y documenta).

### 5.1 El agente del PC (decisión del usuario)

El usuario aceptó un componente **que se instala una sola vez**, corre **en segundo plano, sin ventana ni consola**, y nunca le pide escribir comandos. Lo llamó "servicio de Windows".

**Advertencia técnica que debes resolver y documentar en el reporte 00:** un Windows Service clásico corre en la sesión 0 y **no puede abrir aplicaciones visibles** en el escritorio del usuario, ni hacer capturas de pantalla. Para lo que Sui necesita (abrir apps, volumen, captura, etc.) el agente tiene que operar **en la sesión del usuario**. Mi recomendación por defecto:

- Construye `Sui.Agent` con la plantilla Worker Service (Generic Host) y que **soporte los dos modos** (`UseWindowsService()` y ejecución normal).
- Para el uso real, que se ejecute **oculto en la sesión del usuario al iniciar sesión** (tarea programada "al iniciar sesión", sin ventana).
- Evalúa si algo requiere privilegios elevados y, si es así, propón la división mínima (servicio con privilegios mínimos + ayudante en sesión) en lugar de ejecutar todo elevado.
- El **instalador** (fase tardía) lo hace todo en un clic y sin consola. En la Fase 0 solo se documenta la decisión; no se construye.

### 5.2 Vinculación del PC con la cuenta (cómo el agente sabe de quién es)

Para que el usuario **nunca escriba un código en consola**, el agente se vincula con el flujo de **autorización de dispositivo**:

1. En el primer arranque, el agente se registra en la API y recibe un `deviceId` y un secreto de dispositivo (se guarda cifrado con DPAPI en el PC; en la base de datos solo se guarda su hash).
2. El agente abre el **navegador predeterminado** en `https://<web-de-sui>/vincular?d=<token-de-un-solo-uso>`.
3. El usuario, ya con sesión iniciada en la web (o iniciándola ahí), pulsa **"Vincular este PC"**. Fin. El agente queda asociado a su cuenta.

Después, el **dashboard** muestra ese PC con su estado en vivo. Si propones un flujo mejor que cumpla "sin consola, sin escribir nada en el PC", justifícalo en el reporte.

### 5.3 Emparejamiento del celular con el PC (el núcleo del producto)

- En el dashboard, el usuario pulsa **"Obtener código"**. La API genera una **sesión de emparejamiento** para ese PC y la web muestra:
  - Un **código** de 8 caracteres, alfabeto sin ambigüedades (sin 0/O, 1/I/L), agrupado `XXXX-XXXX`.
  - Un **QR** que codifica un enlace profundo `sui://pair?c=XXXXXXXX` (con respaldo `https://` equivalente).
  - Cuenta regresiva de expiración.
- El código vale **5 minutos**, es de **un solo uso**, se invalida al usarse o al generar otro, y tiene **límite de intentos** por usuario/IP para impedir fuerza bruta.
- En el celular: el usuario ya inició sesión (misma cuenta). Escanea el QR **o** teclea el código. Éxito → el celular queda enlazado al PC.
- El **QR debe verse en la web, nunca en el agente ni en una consola.** Este punto no es negociable.
- Estado en tiempo real para ambos lados: "PC en línea", "Celular conectado", "Desconectado". Cualquiera puede pulsar **Desconectar**; el otro lado lo ve al instante y el enlace se revoca.
- El modelo de datos admite varios PC por cuenta, pero **la interfaz de la v1 maneja un PC activo**.

---

## 6. Modelo de datos inicial (EF Core)

Entidades mínimas (ajusta nombres si hay razón, documentándola):

- `User` (id, email, hash de contraseña, fecha de creación)
- `Device` (id, userId, nombre, hash del secreto, último visto, estado)
- `PairingSession` (id, deviceId, hash del código, expira, usada, creada)
- `Link` (id, deviceId, mobileSessionId, estado, creado, revocado)
- `ChatMessage` (id, linkId, rol, contenido, fecha)
- `CommandRecord` (id, linkId, herramienta, argumentos, nivel de riesgo, estado, confirmado por, resultado, fecha)
- `AuditLog` (id, userId, evento, detalle, ip, fecha)

Reglas: contraseñas con el hasher de ASP.NET Core Identity o equivalente (Argon2/PBKDF2 con parámetros actuales); **nunca** guardes códigos o secretos en claro; usa migraciones de EF Core; escribe el código para que cambiar de SQLite a Npgsql sea cambiar el proveedor y la cadena de conexión, sin tocar la lógica (evita funciones SQL específicas de SQLite).

---

## 7. Autenticación

- Registro e inicio de sesión con **email + contraseña** (sin terceros por ahora). Validación de email y contraseña en servidor y cliente.
- **JWT de acceso de vida corta + refresh token** rotativo, revocable. Web y móvil usan el mismo esquema (en móvil, el refresh token en `SecureStorage`; en web, decide entre cookie `HttpOnly` y almacenamiento en memoria, y justifícalo).
- El agente se autentica con su `deviceId` + secreto, **no** con el usuario.
- SignalR autenticado en cada hub; el servidor verifica en cada mensaje que el actor pertenece al `Link`.
- CORS restringido a los orígenes conocidos. Límite de peticiones en login y emparejamiento.

---

## 8. La IA (decisión del usuario: traes tu propio modelo)

El usuario decidió que **cada persona elige su IA**: puede poner **su propia API key** (Groq, Gemini, OpenAI, Anthropic, etc.), usar un **modelo gratuito**, o usar un **LLM local con Ollama**.

Diseño:

- Interfaz `ILlmProvider` (en `Sui.Shared` o en un proyecto de abstracciones) con soporte de **tool calling** y respuesta en flujo (streaming). Implementaciones previstas, a construir en fases posteriores, una por una: **compatible con OpenAI** (cubre Groq, NVIDIA NIM, OpenAI y muchos más cambiando `baseUrl`/modelo), **Ollama** (local), y luego Anthropic y Gemini.
- **El bucle de IA (mensaje → herramientas → resultado → respuesta) se ejecuta en el agente del PC**, no en el servidor. Motivos: (1) Ollama vive en el PC del usuario y un servidor en la nube no lo alcanza; (2) las **API keys quedan solo en el PC**, cifradas con DPAPI, y el servidor nunca las guarda ni las registra en logs. Si ves un problema serio con esto, propón la alternativa en el reporte antes de implementarla.
- El servidor solo **retransmite** el chat entre celular y agente y guarda el historial.
- La configuración de la IA (proveedor, modelo, key, URL base) se captura desde la pestaña **"IA" del dashboard** y viaja por TLS directamente al agente, que la cifra y la guarda. No se persiste en la base de datos ni se imprime en logs.
- Las **herramientas ("skills")** son clases que implementan `ISkill`: nombre, descripción, esquema JSON de parámetros, **nivel de riesgo** y método de ejecución. Se registran por inyección de dependencias para poder agregar una por una con el tiempo (el usuario quiere crecer así, estilo OpenClaw).
- Herramientas candidatas para fases siguientes (no las construyas en la Fase 1): información del sistema (CPU, RAM, batería, disco), abrir/cerrar aplicaciones, listar procesos, volumen, bloquear, suspender, apagar/reiniciar (con confirmación), abrir URL, portapapeles, captura de pantalla enviada al celular, listar/abrir archivos dentro de carpetas permitidas.
- **No habrá una herramienta de "ejecutar cualquier comando de shell"** en la v1. Si más adelante se agrega, será un modo avanzado, desactivado por defecto, con confirmación en cada uso.

---

## 9. Seguridad (requisitos de diseño)

El usuario teme que alguien con acceso pueda hacer daño. Por eso:

1. **Niveles de riesgo** en cada herramienta: `Bajo` (se ejecuta directo), `Medio` (se ejecuta y queda en historial visible), `Alto` (apagar, reiniciar, borrar, cualquier cosa destructiva o irreversible: **exige confirmación explícita en el celular antes de ejecutarse**, con tiempo de espera y cancelación).
2. **Lista de herramientas permitidas** (allowlist). Lo que no está registrado, no se ejecuta, diga lo que diga la IA.
3. La **IA es no confiable**: valida los parámetros de cada herramienta en el agente contra su esquema; las rutas de archivos se restringen a carpetas permitidas; nada de concatenar texto de la IA en comandos de shell.
4. Todo comando queda en `CommandRecord` y `AuditLog`, visible en el dashboard.
5. Códigos de emparejamiento: corta vida, un solo uso, límite de intentos (sección 5.3).
6. Revocación inmediata: desconectar invalida el enlace y corta los hubs.
7. TLS obligatorio fuera de desarrollo. Sin secretos en logs.
8. Un botón de **"Desconectar todo"** y **"Pausar el agente"** en el dashboard desde la v1 del dashboard.

---

## 10. Diseño visual (toma todo de `tulipan-verde.png`)

La imagen está en la raíz: un **capullo de tulipán de verde lima neón que brilla** sobre **negro puro**, con pétalos luminosos flotando, luciérnagas, gotas de rocío, musgo oscuro, hongos color crema, tréboles y margaritas. Atmósfera: **bioluminiscente, orgánica, nocturna, elegante y moderna.** Mírala antes de diseñar y tómala como fuente de verdad; la paleta de abajo se extrajo de ella.

### 10.1 Paleta (tokens)

Estos son los valores extraídos de la imagen. Defínelos como **variables CSS** (web) y **recursos de color** (MAUI). No uses colores fuera de esta paleta salvo estados de error/aviso (sección 10.3).

| Token | Valor | Uso |
|---|---|---|
| `--sui-black` | `#000000` | Fondo base (la imagen es ~50% negro puro) |
| `--sui-void` | `#030400` | Fondos de superficie hundida |
| `--sui-moss-950` | `#070D00` | Superficie 1 (tarjetas, barras) |
| `--sui-moss-900` | `#0C1101` | Superficie 2 (tarjetas elevadas) |
| `--sui-moss-800` | `#131B02` | Bordes suaves, hover de superficie |
| `--sui-moss-700` | `#233006` | Bordes, divisores, estados inactivos |
| `--sui-moss-600` | `#3D540E` | Bordes activos, fondos de chips |
| `--sui-leaf-500` | `#648217` | Texto secundario sobre superficies, iconos tenues |
| `--sui-lime-400` | `#A9BD2C` | Acento secundario |
| `--sui-lime-300` | `#C8D838` | **Acento principal** (botones, enlaces, foco) |
| `--sui-glow` | `#D8E828` | **Brillo neón** (el capullo): halos, estados "en línea", realces |
| `--sui-cream` | `#F8E8A8` | Detalles cálidos (hongos): etiquetas, insignias, texto destacado |
| `--sui-text` | `#EEF2D2` | Texto principal (blanco verdoso cálido, no blanco puro) |
| `--sui-text-muted` | `#8FA05A` | Texto secundario (verifica contraste AA sobre negro y superficies) |

**Contraste:** comprueba WCAG AA (4.5:1 texto normal, 3:1 texto grande e iconos). Si `--sui-text-muted` no pasa sobre alguna superficie, aclara ese valor y anótalo en `docs/DISENO.md`. El lima sobre negro tiene contraste muy alto; el riesgo está en los verdes oscuros.

### 10.2 Principios de estilo

- **Tema oscuro único**, fondo negro puro. No hay modo claro en la v1.
- **Resplandor como lenguaje:** los elementos importantes (botón principal, indicador "en línea", código de emparejamiento, foco de inputs) emiten un halo suave `--sui-glow` con baja opacidad (box-shadow/blur). Que sea sutil y escaso: si todo brilla, nada brilla.
- **Superficies orgánicas y silenciosas:** tarjetas en `moss-950/900` con borde fino `moss-700` y esquinas generosas (radio 14–20 px). Sin sombras duras ni degradados chillones.
- **Ambiente:** un fondo muy sutil de **partículas flotantes** (luciérnagas/pétalos) en canvas, pocas (unas 20–40), lentas, baja opacidad, **desactivadas con `prefers-reduced-motion`** y pausadas cuando la pestaña no está visible. Nunca deben competir con el contenido ni afectar el rendimiento.
- **Gota de rocío:** pequeños realces de brillo en bordes de botones y tarjetas al pasar el cursor o al enfocar (un destello, no un efecto pesado).
- **Movimiento:** transiciones de 150–250 ms con curvas suaves; pulso lento del indicador "en línea"; aparición con ligero desvanecido/desplazamiento. Nada de animaciones llamativas.
- **Tipografía:** una serif con carácter, elegante y usada con moderación, para el logotipo y titulares grandes (recomendada: **Instrument Serif**), y una sans moderna y legible para toda la interfaz (recomendada: **Geist** o **Inter**). Alojar las fuentes localmente (web y MAUI). Jerarquía clara, mucho aire, textos cortos.
- **Iconos:** **Lucide**, trazo fino uniforme (1.5–2 px), color `--sui-text-muted` por defecto y `--sui-lime-300` en estado activo.
- **Sin emojis en ninguna parte** (interfaz, textos, commits de interfaz, mensajes del chat de la app). Sin ilustraciones recargadas.
- **Imagen de referencia como recurso:** puedes usar `tulipan-verde.png` (optimizada a WebP/AVIF y con capa oscura encima) como héroe en el login y en la pantalla de bienvenida del móvil. En el resto de pantallas, fondo negro limpio.

### 10.3 Estados

- Éxito / en línea: `--sui-glow`. Aviso: `--sui-cream`. Error: un rojo cálido apagado (define uno y documéntalo; es el único color ajeno a la paleta). Desconectado: `--sui-leaf-500`.

### 10.4 Logo

- **Minimalista.** Marca: la silueta abstracta de un **capullo de tulipán** en un solo trazo continuo o forma simple, con un halo muy discreto. Nada de realismo, hojas ni detalles. Debe funcionar en 16 px.
- Texto de marca: **"sui"** en minúsculas, en la serif elegida.
- Entregables en `assets/brand/`: `sui-mark.svg`, `sui-logo-horizontal.svg`, versión monocroma lima, y a partir de la marca el **icono de la app Android** (primer plano adaptativo sobre fondo negro) y el **favicon**.
- Es un diseño original: no copies el contorno exacto de la fotografía.

### 10.5 Aplicación en cada superficie

- **Web:** layout sobrio con barra lateral delgada o barra superior mínima; el centro del dashboard es la tarjeta de **código + QR + estado**. Mobile-first responsivo también.
- **Móvil (MAUI):** pantallas a pantalla completa, grandes áreas táctiles, el chat como centro (burbujas sobrias, mensaje de la IA con acento lima sutil, tarjeta de confirmación clara para acciones de riesgo alto). Navegación mínima.

---

## 11. Entregables de ejecución en Visual Studio

El usuario debe poder, sin escribir comandos:

1. Abrir `Sui.sln` en Visual Studio.
2. Restaurar y compilar todo (incluye `npm install` del front vía el proyecto de Visual Studio o un paso documentado).
3. Elegir el perfil de arranque **"Sui (API + Web)"** y presionar **F5**.
4. Para probar el celular: documentar en `docs/COMO-EJECUTAR.md` cómo conectar un teléfono real o el emulador a la API local. Para teléfono real, usa **Dev Tunnels de Visual Studio** (o la IP de la red local como alternativa) y explica cómo configurar la URL base en la app. Para el emulador Android, el equipo anfitrión es `10.0.2.2`. Esto solo aplica en desarrollo.
5. Cada proyecto debe tener un perfil de ejecución claro en `launchSettings.json`.

Si Visual Studio no tiene instalada alguna carga de trabajo necesaria (ASP.NET y desarrollo web, desarrollo de .NET Multi-platform App UI, desarrollo de Node.js, Android SDK), **no la instales por tu cuenta**: indícalo en el reporte 00 con los pasos para que el usuario la agregue desde el instalador de Visual Studio.

---

## 12. Plan por fases

El proyecto se ejecuta en fases. **En este prompt ejecutas solo las fases 0 y 1.** Las demás se muestran para que entiendas hacia dónde vas y tomes decisiones compatibles.

### Fase 0 — Entorno y esqueleto (reporte `00-fase0-entorno.md`)

1. Inspecciona el entorno y reporta versiones: Windows, .NET SDK(s), Visual Studio instalado (versión y cargas de trabajo, si puedes detectarlo), Node.js y npm, Git, Android SDK/JDK. No instales nada del sistema sin permiso.
2. Verifica que existen en la raíz `SUI_PROMPT_01.md` y `tulipan-verde.png`. Mira la imagen.
3. Crea la estructura de la sección 4: solución, proyectos vacíos que compilen, `.gitignore`, `README.md` breve, `docs/`, `reportes/` con plantilla e índice.
4. Inicializa git y haz el primer commit.
5. Resuelve y documenta la decisión del agente del PC (sección 5.1) en `docs/ARQUITECTURA.md`.
6. Escribe `docs/DISENO.md` con los tokens de la sección 10 (ya con contraste verificado).
7. Reporte 00. Incluye una lista de lo que falta instalar, si algo falta.

### Fase 1 — Backend base (reporte `01-fase1-backend.md`)

1. `Sui.Shared` con contratos iniciales (DTOs de auth, emparejamiento, estados).
2. `Sui.Api`: EF Core + SQLite, entidades de la sección 6 y migración inicial, registro/login/refresh/logout con JWT, validación, límites de peticiones, CORS, manejo de errores uniforme (ProblemDetails), Swagger/OpenAPI en desarrollo, logging sin secretos.
3. Endpoints de emparejamiento: generar sesión (código + datos para QR), canjear código (con límites de intentos), revocar enlace, consultar estado.
4. Hub de SignalR **solo con presencia y estado** (PC en línea, celular conectado, desconexión); aún sin chat ni IA.
5. Pruebas xUnit: lógica de emparejamiento (expiración, un solo uso, límite de intentos, revocación), autenticación, y una prueba de integración de punta a punta del flujo registro → login → generar código → canjear.
6. Todo compila, las pruebas pasan, la API arranca desde Visual Studio con F5 y Swagger responde.
7. Reporte 01.

### Fases siguientes (no ejecutar todavía)

- **Fase 2 — Web:** sistema de diseño, logo, login/registro, dashboard (código + QR en vivo, estado, desconectar, historial).
- **Fase 3 — Agente:** registro, vinculación por navegador (5.2), conexión saliente a SignalR, presencia real.
- **Fase 4 — Móvil (MAUI):** login, emparejamiento por código y por QR (cámara), estado en vivo, desconectar, base del chat.
- **Fase 5 — Chat e IA:** `ILlmProvider` (compatible OpenAI primero), bucle en el agente, `ISkill`, primeras herramientas de bajo riesgo, flujo de confirmación para riesgo alto.
- **Fase 6 — Herramientas:** una por una, según pida el usuario.
- **Fase 7 — Endurecimiento e instalador** del agente (un solo clic, sin consola).
- **Fase 8 — Despliegue:** PostgreSQL en Azure, API en Azure, web desplegada, dominio y TLS.

---

## 13. Criterios de aceptación de esta entrega (Fases 0 y 1)

- [ ] `Sui.sln` abre en Visual Studio y compila sin errores ni advertencias relevantes.
- [ ] Estructura de carpetas conforme a la sección 4; `.gitignore` correcto; ningún secreto en el repo.
- [ ] `docs/ARQUITECTURA.md` y `docs/DISENO.md` escritos; la decisión del agente de la sección 5.1 está tomada y justificada.
- [ ] La API arranca con F5; Swagger lista los endpoints de auth y emparejamiento.
- [ ] Flujo registro → login → generar código → canjear funciona, y las pruebas lo demuestran.
- [ ] El código de emparejamiento expira, es de un solo uso y tiene límite de intentos (con pruebas).
- [ ] `reportes/00-fase0-entorno.md`, `reportes/01-fase1-backend.md`, `reportes/_plantilla.md` y `reportes/INDICE.md` existen y siguen la plantilla.
- [ ] No hay emojis en código, textos ni documentos.

Empieza por la Fase 0. Tu primera acción debe ser decirle al usuario, en una frase, que vas a inspeccionar el entorno, y luego hacerlo.
