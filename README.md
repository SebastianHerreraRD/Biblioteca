# SGPB - Sistema de Gestión de Préstamos Bibliotecarios

Sistema web hecho con C# y ASP.NET Core, con pruebas automatizadas de Selenium WebDriver.

## Funciones
Inicio y cierre de sesión, gestión de libros (crear, buscar, editar, eliminar), registro de socios, préstamos (vencen a los 7 días, máximo 3 activos por socio), devoluciones y listado de préstamos activos con los vencidos resaltados.

## Requisitos
- .NET SDK 8 o superior
- Google Chrome 

## Ejecutar el sistema
```
cd SgpbApp
dotnet run
```
Abrir la dirección que aparece en la terminal (por ejemplo http://localhost:5000).
Usuario de demostración: `admin` / `Admin123!`

## Ejecutar las pruebas automatizadas (25 casos)
Desde la carpeta `SgpbSelenium`:
```
cd SgpbTests
dotnet run
```
El programa inicia la aplicación por su cuenta, usa un archivo de datos separado, ejecuta CP01 a CP25 con el navegador a la vista y genera `Resultados/<fecha>/reporte.html` con las capturas.

Opciones: `PAUSA_MS=1000` , `HEADLESS=1` (sin ventana), `BROWSER=edge`.
En PowerShell: `$env:PAUSA_MS="1000"; dotnet run`

## Estructura
- `SgpbApp/`: el sistema (Program.cs rutas, Models.cs datos y validaciones, Views.cs pantallas).
- `SgpbTests/`: pruebas (Browser.cs acciones, TestContext.cs pasos, TestCases.cs los 25 casos, Report.cs reporte HTML).
