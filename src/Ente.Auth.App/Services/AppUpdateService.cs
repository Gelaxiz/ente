using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace Ente.Auth.App.Services;

public sealed record AppUpdate(Version Version, Uri InstallerUri, Uri ChecksumUri);

public sealed class AppUpdateService
{
    private static readonly Uri LatestReleaseApi = new("https://api.github.com/repos/Gelaxiz/ente/releases/latest");
    private readonly HttpClient _httpClient;

    public AppUpdateService(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("EnteAuthCommunity-Windows");
        _httpClient.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public async Task<AppUpdate?> CheckAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(LatestReleaseApi, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        var tag = root.GetProperty("tag_name").GetString()?.TrimStart('v');
        if (!Version.TryParse(tag, out var latest) || latest <= CurrentVersion()) return null;

        Uri? installer = null;
        Uri? checksum = null;
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            var name = asset.GetProperty("name").GetString();
            var url = asset.GetProperty("browser_download_url").GetString();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) continue;
            if (name == "EnteAuth-Setup.exe") installer = uri;
            if (name == "EnteAuth-Setup.exe.sha256") checksum = uri;
        }
        return installer is not null && checksum is not null ? new AppUpdate(latest, installer, checksum) : null;
    }

    public async Task<string> DownloadVerifiedInstallerAsync(AppUpdate update, CancellationToken cancellationToken = default)
    {
        var expectedText = (await _httpClient.GetStringAsync(update.ChecksumUri, cancellationToken)).Trim();
        var expected = expectedText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (expected is null || expected.Length != 64) throw new InvalidDataException("The release checksum is invalid.");

        var updateDir = Path.Combine(Path.GetTempPath(), "EnteAuthCommunity", update.Version.ToString());
        Directory.CreateDirectory(updateDir);
        var installerPath = Path.Combine(updateDir, "EnteAuth-Setup.exe");
        await using (var source = await _httpClient.GetStreamAsync(update.InstallerUri, cancellationToken))
        await using (var destination = new FileStream(installerPath, FileMode.Create, FileAccess.Write, FileShare.None))
            await source.CopyToAsync(destination, cancellationToken);

        await using var file = File.OpenRead(installerPath);
        var actual = Convert.ToHexString(await SHA256.HashDataAsync(file, cancellationToken));
        if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(installerPath);
            throw new InvalidDataException("The downloaded update failed verification.");
        }
        return installerPath;
    }

    public static void LaunchInstaller(string installerPath)
    {
        Process.Start(new ProcessStartInfo(installerPath, "/SILENT /SUPPRESSMSGBOXES /NORESTART /AUTOLAUNCH=1")
        {
            UseShellExecute = true,
        });
    }

    private static Version CurrentVersion() =>
        Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0);
}
