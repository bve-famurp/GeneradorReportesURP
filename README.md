# Generador de Reportes de Uso de Bases de Datos (Elogim → PDF)

Aplicación de escritorio para Windows desarrollada en **C# (.NET 10 LTS + WPF)** que automatiza la extracción mensual de estadísticas desde **Elogim** usando **Microsoft Playwright (Google Chrome)** y genera reportes institucionales en **PDF** con tablas consolidadas, gráficos vectoriales SVG y mapas de calor.

## Características principales

- **Modo Automático (Elogim + Google Chrome):** Inicia sesión en Elogim, descarga los archivos CSV mensuales (`Ranking de uso por recursos`), clasifica por tipo de acceso (`Suscripción`, `Acceso Abierto`, `Libre`) y extrae opcionalmente los mapas de calor de *Formatos y frecuencias*.
- **Modo Respaldo Manual (sin conexión):** Permite cargar archivos CSV descargados manualmente si no hay internet o si el portal cambia su interfaz.
- **Exportación PDF libre de licencias comerciales:** Genera el PDF institucional A4 directamente con Google Chrome (`Page.PdfAsync`) a partir de HTML/CSS y gráficos vectoriales SVG.
- **Autoría configurable:** Si el campo de autor queda vacío, el reporte se emite automáticamente a nombre de la Jefatura de Biblioteca configurada.
- **Visor PDF integrado:** Muestra una vista previa estructurada en vivo antes de generar y el PDF real mediante `WebView2` al finalizar, con barra lateral colapsable.
- **Cero datos sensibles en el repositorio:** Credenciales, URL real, nombres institucionales y logotipo se gestionan mediante `config.json` y `branding/` (excluidos en `.gitignore`). Contraseña cifrada localmente con Windows DPAPI.

## Requisitos

- **Compilación:** .NET 10 SDK (`net10.0-windows`).
- **Ejecución (paquete portable):** Windows 10 u 11 (64 bits) y **Google Chrome** instalado.

## Configuración inicial

1. Copie `config.example.json` como `config.json` (o configúrelo directamente desde el botón **Configuración** dentro de la aplicación).
2. Coloque su logotipo institucional en `branding/logo.png` (o selecciónelo desde **Configuración → Cambiar logo...**).

## Compilación y empaquetado portable multi-PC

```powershell
# Compilar y ejecutar pruebas unitarias
dotnet test GeneradorReportesURP.sln

# Generar carpeta portable autocontenida (win-x64) lista para copiar a otras PCs
.\scripts\publish_portable.ps1
```

La carpeta resultante en `publish/GeneradorReportesURP/` incluye `GeneradorReportesURP.exe` y todas las dependencias de .NET 10 y Playwright (usa el Google Chrome ya instalado en cada PC).
