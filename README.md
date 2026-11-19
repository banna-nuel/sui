# sui

Sui permite **controlar un PC con Windows desde el celular**, a través de un chat con una IA que entiende órdenes sencillas y complejas ("abre Spotify y sube el volumen", "apaga el PC en 30 minutos") y las ejecuta en el PC.

## Cómo funciona

1. En la **web de Sui** inicias sesión y ves un código y un QR de emparejamiento.
2. En la **app Android** inicias sesión con la misma cuenta y escaneas el QR (o escribes el código).
3. Listo: desde el chat del celular controlas el PC. Un **agente** pequeño instalado en el PC ejecuta las órdenes permitidas.

## Estado

En desarrollo. Ver `reportes/INDICE.md`.

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/Sui.Api` | API (ASP.NET Core + SignalR + EF Core) |
| `src/Sui.Shared` | Contratos compartidos |
| `src/Sui.Agent` | Agente del PC (Worker Service para Windows) |
| `src/Sui.Web` | Dashboard web (React + TypeScript + Vite) |
| `src/Sui.Mobile` | App Android (.NET MAUI), a partir de la Fase 4 |
| `tests/` | Pruebas xUnit |
| `docs/` | Arquitectura, diseño y cómo ejecutar |
| `reportes/` | Reportes de cada fase |

## Ejecutar

Ver `docs/COMO-EJECUTAR.md`. En resumen: abrir `Sui.sln` en Visual Studio, elegir el perfil **"Sui (API + Web)"** y pulsar **F5**.
