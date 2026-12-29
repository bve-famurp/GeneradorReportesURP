using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Services;

public sealed class ConfigService
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("GeneradorReportesURP-DPAPI-v1");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string BaseDirectory { get; }
    public string DataDirectory { get; }
    public string ConfigPath => Path.Combine(DataDirectory, "config.json");
    public string ExampleConfigPath => Path.Combine(BaseDirectory, "config.example.json");

    public ConfigService(string? baseDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(baseDirectory))
        {
            BaseDirectory = baseDirectory;
            DataDirectory = baseDirectory;
            return;
        }

        BaseDirectory = AppContext.BaseDirectory;
        var portableConfig = Path.Combine(BaseDirectory, "config.json");
        if (File.Exists(portableConfig) && IsDirectoryWritable(BaseDirectory))
        {
            DataDirectory = BaseDirectory;
        }
        else
        {
            DataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeneradorReportesURP");
        }
    }

    public AppConfig Load()
    {
        AppConfig? config = null;

        if (File.Exists(ConfigPath))
        {
            config = TryReadJson(ConfigPath);
        }

        if (config is null && File.Exists(ExampleConfigPath))
        {
            config = TryReadJson(ExampleConfigPath);
        }

        config ??= new AppConfig();

        if (string.IsNullOrWhiteSpace(config.DefaultOutputFolder))
        {
            config.DefaultOutputFolder = GetDefaultDownloadsFolder();
        }

        config.ElogimPasswordPlain = UnprotectSecret(config.ElogimPasswordProtected);
        return config;
    }

    public void Save(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        var toPersist = config.Clone();
        toPersist.ElogimPasswordProtected = ProtectSecret(config.ElogimPasswordPlain);

        var dir = Path.GetDirectoryName(ConfigPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(toPersist, JsonOptions);
        var tempPath = ConfigPath + ".tmp";
        File.WriteAllText(tempPath, json, Encoding.UTF8);
        File.Move(tempPath, ConfigPath, overwrite: true);
    }

    public string ResolveLogoFullPath(AppConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.LogoRelativePath))
            return string.Empty;

        if (Path.IsPathRooted(config.LogoRelativePath))
            return File.Exists(config.LogoRelativePath) ? config.LogoRelativePath : string.Empty;

        var inData = Path.Combine(DataDirectory, config.LogoRelativePath);
        if (File.Exists(inData)) return inData;

        var inBase = Path.Combine(BaseDirectory, config.LogoRelativePath);
        return File.Exists(inBase) ? inBase : string.Empty;
    }

    public string CopyLogoToLocalBranding(string sourceFilePath)
    {
        if (!File.Exists(sourceFilePath))
            throw new FileNotFoundException("No se encontró el archivo de logotipo seleccionado.", sourceFilePath);

        var ext = Path.GetExtension(sourceFilePath).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg"))
            throw new InvalidOperationException("El logotipo debe ser una imagen PNG o JPG.");

        var brandingDir = Path.Combine(DataDirectory, "branding");
        Directory.CreateDirectory(brandingDir);
        var targetFile = Path.Combine(brandingDir, "logo" + ext);
        File.Copy(sourceFilePath, targetFile, overwrite: true);
        return Path.Combine("branding", "logo" + ext);
    }

    private static bool IsDirectoryWritable(string dir)
    {
        try
        {
            var probe = Path.Combine(dir, $".write_test_{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, string.Empty);
            File.Delete(probe);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static string ProtectSecret(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
            return string.Empty;

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var protectedBytes = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public static string UnprotectSecret(string protectedBase64)
    {
        if (string.IsNullOrWhiteSpace(protectedBase64))
            return string.Empty;

        try
        {
            var protectedBytes = Convert.FromBase64String(protectedBase64.Trim());
            var plainBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (CryptographicException)
        {
            // Config copied from another Windows user/PC: require password re-entry safely.
            return string.Empty;
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }

    public static string GetDefaultDownloadsFolder()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var downloads = Path.Combine(userProfile, "Downloads");
        if (Directory.Exists(downloads))
            return downloads;

        return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    private static AppConfig? TryReadJson(string path)
    {
        try
        {
            var text = File.ReadAllText(path, Encoding.UTF8);
            return JsonSerializer.Deserialize<AppConfig>(text, JsonOptions);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
