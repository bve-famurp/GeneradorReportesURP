using System.Text.Json.Serialization;

namespace GeneradorReportesURP.Models;

public sealed class AppConfig
{
    public string ElogimUrl { get; set; } = "https://estadisticas.ejemplo.elogim.com/";
    public string ElogimUser { get; set; } = string.Empty;
    public string ElogimPasswordProtected { get; set; } = string.Empty;
    public string DefaultOutputFolder { get; set; } = string.Empty;

    public string InstitutionName { get; set; } = "Universidad Ejemplo";
    public string HeaderLibraryTitle { get; set; } = "BIBLIOTECA ESPECIALIZADA";
    public string WatermarkText { get; set; } = "BIBLIOTECA";
    public string LogoRelativePath { get; set; } = "branding\\logo.png";

    public string DefaultHeadName { get; set; } = "Lic. Nombre Apellido";
    public string DefaultHeadRole { get; set; } = "Jefa de Biblioteca";
    public string DefaultHeadEmail { get; set; } = "biblioteca@ejemplo.edu";
    public string ContactLibraryName { get; set; } = "BIBLIOTECA VIRTUAL Y ESPECIALIZADA";
    public string ContactPhone { get; set; } = "Telf.: 000-0000 anexo: 0000";
    public double UiFontScale { get; set; } = 1.0;

    [JsonIgnore]
    public string ElogimPasswordPlain { get; set; } = string.Empty;

    public bool HasValidCredentials() =>
        !string.IsNullOrWhiteSpace(ElogimUrl)
        && Uri.TryCreate(ElogimUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && !string.IsNullOrWhiteSpace(ElogimUser)
        && !string.IsNullOrWhiteSpace(ElogimPasswordPlain);

    public AppConfig Clone() => new()
    {
        ElogimUrl = ElogimUrl,
        ElogimUser = ElogimUser,
        ElogimPasswordProtected = ElogimPasswordProtected,
        ElogimPasswordPlain = ElogimPasswordPlain,
        DefaultOutputFolder = DefaultOutputFolder,
        InstitutionName = InstitutionName,
        HeaderLibraryTitle = HeaderLibraryTitle,
        WatermarkText = WatermarkText,
        LogoRelativePath = LogoRelativePath,
        DefaultHeadName = DefaultHeadName,
        DefaultHeadRole = DefaultHeadRole,
        DefaultHeadEmail = DefaultHeadEmail,
        ContactLibraryName = ContactLibraryName,
        ContactPhone = ContactPhone,
        UiFontScale = UiFontScale
    };
}
