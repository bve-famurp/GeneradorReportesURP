using System.Net;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Services;

public static class UserGuideGenerator
{
    public static async Task GenerateAsync(AppConfig config, ConfigService configService, string outputPdfPath, CancellationToken ct = default)
    {
        var html = BuildGuideHtml(config);
        var logo = configService.ResolveLogoFullPath(config);
        var pdf = new ChromePdfService();
        await pdf.ExportInstitutionalPdfAsync(
            html,
            outputPdfPath,
            config,
            "GUÍA DE USO DEL GENERADOR DE REPORTES DE BASES DE DATOS",
            logo,
            ct);
    }

    public static string BuildGuideHtml(AppConfig config)
    {
        var inst = WebUtility.HtmlEncode(config.InstitutionName);
        var head = WebUtility.HtmlEncode(config.DefaultHeadName);
        var role = WebUtility.HtmlEncode(config.DefaultHeadRole);

        return $$"""
        <!DOCTYPE html>
        <html lang="es">
        <head>
        <meta charset="UTF-8" />
        <style>
          @page { size: A4; margin: 22mm 18mm 22mm 18mm; }
          * { box-sizing: border-box; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
          body { font-family: "Segoe UI", Arial, sans-serif; color: #1F2933; margin: 0; font-size: 10pt; line-height: 1.55; }
          h1 { font-size: 15pt; color: #0B6B3A; border-bottom: 2px solid #0B6B3A; padding-bottom: 6px; margin: 0 0 10px 0; }
          h2 { font-size: 11.5pt; color: #1F2933; margin: 18px 0 6px 0; border-left: 3px solid #0B6B3A; padding-left: 8px; }
          p { margin: 6px 0; }
          ol, ul { margin: 6px 0 10px 0; padding-left: 20px; }
          li { margin-bottom: 5px; }
          .box { background: #F8FAFC; border: 1px solid #D9E2EC; padding: 10px 12px; margin: 10px 0; font-size: 9.5pt; }
          table { width: 100%; border-collapse: collapse; margin: 10px 0; font-size: 9.2pt; }
          th { background: #1F2933; color: #fff; text-align: left; padding: 6px 8px; }
          td { border: 1px solid #D9E2EC; padding: 6px 8px; vertical-align: top; }
        </style>
        </head>
        <body>
          <h1>Guía de Uso — Generador de Reportes de Bases de Datos</h1>
          <p><strong>Institución configurada:</strong> {{inst}}</p>
          <p>Esta aplicación descarga automáticamente las estadísticas mensuales desde el portal <strong>Elogim</strong> utilizando <strong>Google Chrome</strong>, calcula los totales, construye los gráficos a color y genera el reporte oficial en formato <strong>PDF</strong>.</p>

          <h2>1. Requisitos en la computadora</h2>
          <ul>
            <li>Sistema operativo <strong>Windows 10 u 11 (64 bits)</strong>.</li>
            <li><strong>Google Chrome</strong> instalado (el programa usa el Chrome de la PC).</li>
            <li>Conexión a internet para el <em>Modo Automático</em>. El <em>Respaldo Manual</em> funciona sin internet.</li>
          </ul>

          <h2>2. Cómo generar un reporte en Modo Automático (4 pasos)</h2>
          <ol>
            <li>Abra <strong>GeneradorReportesURP.exe</strong>. En el menú lateral izquierdo, verifique que esté seleccionada la opción <strong>Automático (Elogim)</strong>.</li>
            <li>En <strong>1. Periodo</strong>, elija el año y los meses (o presione los atajos <strong>Semestre I</strong> para Febrero–Julio o <strong>Semestre II</strong> para Agosto–Diciembre).</li>
            <li>En <strong>2. Autoría (opcional)</strong>:
              <ul>
                <li>Si <strong>deja los campos vacíos</strong>, el reporte se emitirá automáticamente a nombre de <strong>{{head}} ({{role}})</strong> y en la hoja de Contacto aparecerá únicamente la Jefatura y los datos de la biblioteca.</li>
                <li>Si escribe otro nombre, cargo o correo, aparecerá en el pie de página y en la hoja final de Contacto.</li>
              </ul>
            </li>
            <li>En <strong>3. Guardado y opciones</strong>, presione <strong>Elegir...</strong> para seleccionar la carpeta donde se guardará el PDF (y la subcarpeta <code>datos_csv</code> con los CSV mensuales), deje marcada la casilla <strong>Incluir mapas de calor</strong> si desea incluir las gráficas de frecuencia y presione <strong>Generar reporte PDF</strong>.</li>
          </ol>
          <div class="box">
            <strong>Vista previa integrada:</strong> Al finalizar, el PDF real se cargará automáticamente en el panel derecho. Puede usar el botón de la esquina superior del menú lateral para contraer la barra oscura y ver el PDF más grande, o presionar <strong>Abrir PDF</strong> / <strong>Abrir carpeta</strong>.
          </div>

          <h2>3. Cambiar contraseña, URL o datos institucionales</h2>
          <p>Si cambia la contraseña de Elogim, la dirección del portal, el logotipo o el nombre de la Jefatura de Biblioteca, haga clic en <strong>Configuración</strong> en el menú lateral izquierdo, actualice los datos y presione <strong>Guardar cambios</strong>. La contraseña se guarda cifrada localmente con la protección de usuario de Windows (DPAPI).</p>

          <h2>4. Respaldo manual desde archivos CSV (plan de contingencia)</h2>
          <p>Si algún día no hay conexión a internet o el portal Elogim cambia su diseño y falla la descarga automática:</p>
          <ol>
            <li>Ingrese manualmente a Elogim → <em>Consultas → Tablero inteligente → Recursos</em>.</li>
            <li>Filtre cada mes y presione el botón <strong>CSV</strong> de la tabla <em>Ranking de uso por recursos</em>.</li>
            <li>En la aplicación, seleccione <strong>Respaldo manual (CSV)</strong> en el menú lateral, agregue los archivos mes por mes, elija la carpeta destino y presione <strong>Generar reporte PDF (sin conexión)</strong>.</li>
          </ol>

          <h2>5. Solución rápida de problemas frecuentes</h2>
          <table>
            <thead><tr><th style="width:34%;">Situación</th><th>Cómo resolverlo</th></tr></thead>
            <tbody>
              <tr><td><strong>"Chrome no instalado"</strong></td><td>Instale Google Chrome en la PC y reinicie la aplicación.</td></tr>
              <tr><td><strong>"Falta configurar Elogim"</strong> o error de login</td><td>Abra <strong>Configuración</strong> e ingrese nuevamente la URL, el usuario y la contraseña vigente (si copió el programa desde otra PC, Windows solicita volver a escribir la contraseña por seguridad).</td></tr>
              <tr><td><strong>Elogim pide CAPTCHA o se queda cargando</strong></td><td>Marque la casilla <em>Mostrar Google Chrome durante la descarga</em> para ver qué muestra el portal, o utilice el <em>Respaldo manual (CSV)</em>.</td></tr>
              <tr><td><strong>Aviso sobre mapas de calor</strong></td><td>Si Elogim cambia la pestaña <em>Formatos y frecuencias</em>, el sistema generará igualmente el resto del reporte PDF omitiendo solo esa página.</td></tr>
            </tbody>
          </table>
        </body>
        </html>
        """;
    }
}
