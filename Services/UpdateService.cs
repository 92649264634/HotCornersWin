using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace HotCornersWin.Services;

/// <summary>
/// 应用内更新：读取 GitHub Releases 最新正式版 → 下载 Setup 安装包 → SHA-256 校验。
/// 只走 github.com 网页与 releases 附件（releases/latest 302 + expanded_assets），
/// 不调用 api.github.com，避免未认证 API 限流；安装交给 Inno 安装向导。
/// </summary>
public static class UpdateService
{
    public const string ReleasesPageUrl = "https://github.com/92649264634/HotCornersWin/releases";
    private const string LatestReleaseUrl = "https://github.com/92649264634/HotCornersWin/releases/latest";
    private const string ExpandedAssetsUrl = "https://github.com/92649264634/HotCornersWin/releases/expanded_assets/";

    private static HttpClient CreateHttp(bool allowRedirect) => new(new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(15),
        AutomaticDecompression = DecompressionMethods.All,
        AllowAutoRedirect = allowRedirect,
    })
    {
        Timeout = Timeout.InfiniteTimeSpan,
        DefaultRequestHeaders = { { "User-Agent", "HotCornersWin" } },
    };

    // 检查不跟随 302，直接从 Location 读最新 tag；下载跟随跳转到 objects.githubusercontent.com
    private static readonly HttpClient CheckHttp = CreateHttp(allowRedirect: false);
    private static readonly HttpClient DownloadHttp = CreateHttp(allowRedirect: true);

    private static readonly SemaphoreSlim CheckGate = new(1, 1);
    private static readonly object Sync = new();

    private static UpdateInfo? _available;
    private static string? _downloadedVersion;
    private static string? _downloadedPath;

    public static string CurrentVersion { get; } = ReadCurrentVersion();

    public static string CurrentVersionShort
    {
        get
        {
            string[] parts = CurrentVersion.Split('.');
            return parts.Length >= 2 ? $"{parts[0]}.{parts[1]}" : CurrentVersion;
        }
    }

    public static string UpdatesDirectory => Path.Combine(SettingsService.DataDirectory, "updates");

    /// <summary>最近一次成功检查到的新版本；没有新版本时为 null。</summary>
    public static UpdateInfo? Available
    {
        get { lock (Sync) return _available; }
    }

    /// <summary>后台检查发现新版本（或失效）时触发，可能在非 UI 线程。</summary>
    public static event Action? AvailableChanged;

    /// <summary>返回已下载并校验、仍适用于该版本的安装包路径；没有则返回 null。</summary>
    public static string? DownloadedPathFor(UpdateInfo info)
    {
        lock (Sync)
        {
            if (_downloadedVersion != info.Version || _downloadedPath is null) return null;
            return File.Exists(_downloadedPath) ? _downloadedPath : null;
        }
    }

    /// <summary>检查最新正式版；有新版本返回信息，已是最新返回 null，失败抛出中文异常。</summary>
    public static async Task<UpdateInfo?> CheckAsync(CancellationToken cancellationToken = default)
    {
        await CheckGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await CheckCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            CheckGate.Release();
        }
    }

    private static async Task<UpdateInfo?> CheckCoreAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            string tag;
            string html;
            using (HttpResponseMessage response = await CheckHttp
                       .GetAsync(LatestReleaseUrl, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                       .ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                    throw new InvalidOperationException("尚未发布可用版本");
                string? location = response.Headers.Location?.ToString();
                tag = ExtractTag(location);
                if (tag.Length == 0)
                    throw new InvalidOperationException($"无法识别最新版本号（HTTP {(int)response.StatusCode}）");
            }

            string latest = NormalizeVersion(tag);
            if (!IsNewer(latest, CurrentVersion))
            {
                SetAvailable(null);
                return null;
            }

            using (HttpResponseMessage assets = await CheckHttp
                       .GetAsync(ExpandedAssetsUrl + Uri.EscapeDataString(tag), timeout.Token)
                       .ConfigureAwait(false))
            {
                if (!assets.IsSuccessStatusCode)
                    throw new InvalidOperationException($"读取发布附件失败（HTTP {(int)assets.StatusCode}）");
                html = await assets.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            }

            UpdateAsset? asset = PickInstallerAsset(html);
            if (asset is null)
                throw new InvalidOperationException($"v{latest} 未提供 Windows 安装包或缺少 SHA-256 校验值");

            var info = new UpdateInfo(latest, tag, asset.Name, asset.Url, asset.Sha256,
                $"{ReleasesPageUrl}/tag/{tag}");
            SetAvailable(info);
            return info;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException("连接 GitHub 超时，请稍后重试");
        }
        catch (HttpRequestException error)
        {
            throw new InvalidOperationException($"无法访问 GitHub：{error.Message}");
        }
    }

    /// <summary>下载安装包并校验 SHA-256；成功返回本地路径。</summary>
    public static async Task<string> DownloadAsync(
        UpdateInfo info, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(info.Sha256))
            throw new InvalidOperationException("发布信息缺少 SHA-256 校验值，已拒绝下载");

        Directory.CreateDirectory(UpdatesDirectory);
        string fileName = Path.GetFileName(info.AssetName);
        string finalPath = Path.Combine(UpdatesDirectory, fileName);
        string partPath = finalPath + ".part";

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(30));
        try
        {
            using HttpResponseMessage response = await DownloadHttp
                .GetAsync(info.AssetUrl, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"服务器返回 HTTP {(int)response.StatusCode}");

            long total = response.Content.Headers.ContentLength ?? 0;
            string actualHash;
            using (Stream stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false))
            using (var file = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None,
                       81920, useAsync: true))
            using (IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                byte[] buffer = new byte[81920];
                long received = 0;
                int read;
                while ((read = await stream.ReadAsync(buffer, timeout.Token).ConfigureAwait(false)) > 0)
                {
                    await file.WriteAsync(buffer.AsMemory(0, read), timeout.Token).ConfigureAwait(false);
                    hash.AppendData(buffer, 0, read);
                    received += read;
                    progress?.Report(new DownloadProgress(received, total));
                }
                actualHash = Convert.ToHexString(hash.GetHashAndReset());
            }

            if (!actualHash.Equals(info.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("安装包 SHA-256 校验失败，已丢弃下载文件");

            if (File.Exists(finalPath)) File.Delete(finalPath);
            File.Move(partPath, finalPath);
            lock (Sync)
            {
                _downloadedVersion = info.Version;
                _downloadedPath = finalPath;
            }
            return finalPath;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            TryDelete(partPath);
            throw new InvalidOperationException("下载超时，请稍后重试");
        }
        catch (HttpRequestException error)
        {
            TryDelete(partPath);
            throw new InvalidOperationException($"下载失败：{error.Message}");
        }
        catch
        {
            TryDelete(partPath);
            throw;
        }
    }

    private static void SetAvailable(UpdateInfo? value)
    {
        bool changed;
        lock (Sync)
        {
            changed = !Equals(_available, value);
            _available = value;
            if (_downloadedVersion is not null && (value is null || value.Version != _downloadedVersion))
            {
                TryDelete(_downloadedPath);
                _downloadedVersion = null;
                _downloadedPath = null;
            }
        }
        if (changed) AvailableChanged?.Invoke();
    }

    private static string ReadCurrentVersion()
    {
        Version? version = Assembly.GetExecutingAssembly().GetName().Version;
        return version is null
            ? "0.0.0"
            : $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}";
    }

    private static string ExtractTag(string? releaseUrl)
    {
        if (string.IsNullOrEmpty(releaseUrl)) return "";
        const string marker = "/releases/tag/";
        int index = releaseUrl.IndexOf(marker, StringComparison.Ordinal);
        if (index < 0) return "";
        string tag = releaseUrl[(index + marker.Length)..];
        int suffix = tag.IndexOfAny(new[] { '?', '#' });
        if (suffix >= 0) tag = tag[..suffix];
        return Uri.UnescapeDataString(tag.Trim('/'));
    }

    private static string NormalizeVersion(string raw)
    {
        string value = raw.Trim();
        return value.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? value[1..] : value;
    }

    private static bool IsNewer(string latest, string current) =>
        TryParseVersion(latest, out Version? left) &&
        TryParseVersion(current, out Version? right) &&
        left!.CompareTo(right!) > 0;

    private static bool TryParseVersion(string raw, out Version? version)
    {
        version = null;
        string value = NormalizeVersion(raw);
        int suffix = value.IndexOfAny(new[] { '-', '+' });
        if (suffix >= 0) value = value[..suffix];
        if (!Version.TryParse(value, out Version? parsed)) return false;
        version = new Version(
            Math.Max(parsed.Major, 0), Math.Max(parsed.Minor, 0),
            Math.Max(parsed.Build, 0), Math.Max(parsed.Revision, 0));
        return true;
    }

    private static UpdateAsset? PickInstallerAsset(string html)
    {
        foreach (Match block in Regex.Matches(html, "<li[^>]*>(.*?)</li>", RegexOptions.Singleline))
        {
            string content = block.Groups[1].Value;
            Match link = Regex.Match(content, "href=\"([^\"]*/releases/download/[^\"]+)\"");
            if (!link.Success) continue;
            string path = WebUtility.HtmlDecode(link.Groups[1].Value);
            string name = Uri.UnescapeDataString(path[(path.LastIndexOf('/') + 1)..]);
            if (!name.StartsWith("Setup_HotCornersWin_", StringComparison.OrdinalIgnoreCase) ||
                !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                continue;
            Match digest = Regex.Match(content, "sha256:([0-9a-fA-F]{64})");
            if (!digest.Success) continue;
            string url = path.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? path
                : "https://github.com" + path;
            return new UpdateAsset(name, url, digest.Groups[1].Value.ToLowerInvariant());
        }
        return null;
    }

    private static void TryDelete(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // 清理失败不影响主流程
        }
    }
}

public sealed record UpdateAsset(string Name, string Url, string Sha256);

public sealed record UpdateInfo(
    string Version, string Tag, string AssetName, string AssetUrl, string Sha256, string ReleaseUrl);

public sealed record DownloadProgress(long Received, long Total);
