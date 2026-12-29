using Microsoft.Playwright;

namespace GeneradorReportesURP.Services;

public static class ErrorMessageFormatter
{
    public static string ToFriendlyMessage(Exception ex, bool isManualMode)
    {
        if (ex is InvalidOperationException or InvalidDataException or FileNotFoundException)
            return ex.Message;

        var raw = ex.Message ?? string.Empty;

        if (ex is TimeoutException || raw.Contains("Timeout", StringComparison.OrdinalIgnoreCase))
        {
            return "El portal Elogim tardó demasiado en responder o cambió un elemento de su página.\n\n" +
                   "Verifique su conexión a internet e intente nuevamente. Si el problema persiste, use la opción 'Respaldo manual (CSV)'.";
        }

        if (raw.Contains("ERR_INTERNET_DISCONNECTED", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("ERR_NAME_NOT_RESOLVED", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("ERR_CONNECTION", StringComparison.OrdinalIgnoreCase))
        {
            return "No se pudo conectar con el portal de Elogim.\n\n" +
                   "Revise su conexión a internet o verifique que la URL en 'Configuración' sea correcta.";
        }

        if (raw.Contains("chrome", StringComparison.OrdinalIgnoreCase) &&
            raw.Contains("Executable doesn't exist", StringComparison.OrdinalIgnoreCase))
        {
            return "No se encontró Google Chrome instalado en esta computadora.\n\n" +
                   "Instale Google Chrome y vuelva a intentarlo.";
        }

        if (ex is IOException)
        {
            return "No se pudo guardar el archivo PDF porque está abierto en otro programa o la carpeta no tiene permisos de escritura.\n\n" +
                   "Cierre el PDF si lo tiene abierto o elija otra carpeta de destino.";
        }

        return isManualMode
            ? "Ocurrió un problema al procesar los archivos CSV. Revise que los archivos seleccionados correspondan a la tabla 'Ranking de uso por recursos'."
            : "Ocurrió un problema inesperado al comunicarse con Elogim.\n\nRevise el registro de actividad inferior o utilice el modo 'Respaldo manual (CSV)'.";
    }
}
