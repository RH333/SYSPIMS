# SYSPIMS — Gestión de inventario con lectura de código de barras

Sistema web para el proceso de recepción e ingreso a almacén de Prosemedic S.A.C.
Proyecto del curso Capstone Project Sistemas (UPN, 2026-2).

## Tecnología

- ASP.NET Core 8 MVC · Entity Framework Core 8 + Pomelo (MySQL / MariaDB)
- Bootstrap 5.1 (local) · lectura de códigos con `BarcodeDetector` del navegador y ZXing de respaldo
- Pruebas de aceptación automatizadas: `pruebas/aceptacion/` (Node.js + Chrome)

## Puesta en marcha (desarrollo)

1. Encender MySQL en XAMPP (MariaDB 10.4, puerto 3306). El servicio `MySQL80` de Windows debe estar detenido.
2. Configurar la cadena de conexión, que no se versiona:
   - con user-secrets:
     `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=barcode;User=...;Password=..." --project Barcode`
   - o copiando `Barcode/appsettings.Development.example.json` como `appsettings.Development.json`.
3. Aplicar los scripts de `Barcode/db/` en orden, si la base es nueva o anterior a la migración 01.
4. Ejecutar con el perfil `movil` para acceder desde la PC y desde el teléfono en la misma red:
   `dotnet run --project Barcode/Barcode.csproj --launch-profile movil`
   - PC: https://localhost:7137
   - Teléfono: https://<IP-de-la-PC>:7137 (`ipconfig | findstr IPv4`)

Siempre por HTTPS: la cookie de sesión es `Secure` y la cámara solo funciona en contexto seguro.

## Flujo de trabajo

- `main`: versiones liberadas, una etiqueta por sprint (`v0.1.0` = cierre del Sprint 1). Protegida.
- `develop`: integración del sprint en curso.
- `feature/HUxx-descripcion`: una rama por historia de usuario, integrada por pull request revisado.
- `hotfix/descripcion`: correcciones urgentes sobre `main`.
- Mensajes de confirmación según Conventional Commits, en español, con la historia de usuario: `feat(ingresos): consulta del producto al escanear (HU04)`.

## Lo que no se versiona

Compilados, configuración local, secretos, volcados de la base de datos (el respaldo previo a la migración 01
contiene contraseñas en claro) y los videos de cámara simulada de las pruebas. Ver `.gitignore`.
