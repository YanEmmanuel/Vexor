using System.Security.Cryptography;

namespace Vexor.AI;

public sealed class ModelManager
{
    private readonly HttpClient _httpClient;
    private readonly EmbeddedModelSpec _modelSpec;
    private readonly string _rootDirectory;
    private readonly SemaphoreSlim _downloadGate = new(1, 1);

    public ModelManager(
        HttpClient httpClient,
        EmbeddedModelSpec? modelSpec = null,
        string? rootDirectory = null)
    {
        _httpClient = httpClient;
        _modelSpec = modelSpec ?? EmbeddedModelSpec.Default;
        _rootDirectory = rootDirectory ?? GetDefaultRootDirectory();
    }

    public string GetResolvedModelPath()
    {
        return Path.Combine(_rootDirectory, "models", _modelSpec.Id, _modelSpec.Version, _modelSpec.FileName);
    }

    public async Task<bool> IsModelAvailableAsync(CancellationToken cancellationToken = default)
    {
        var modelPath = GetResolvedModelPath();
        return File.Exists(modelPath) && await IsModelValidAsync(modelPath, cancellationToken);
    }

    public async Task<string> EnsureModelAsync(CancellationToken cancellationToken = default)
    {
        var modelPath = GetResolvedModelPath();

        if (File.Exists(modelPath) && await IsModelValidAsync(modelPath, cancellationToken))
        {
            return modelPath;
        }

        await _downloadGate.WaitAsync(cancellationToken);

        try
        {
            if (File.Exists(modelPath) && await IsModelValidAsync(modelPath, cancellationToken))
            {
                return modelPath;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
            await DownloadModelAsync(modelPath, cancellationToken);

            if (!await IsModelValidAsync(modelPath, cancellationToken))
            {
                TryDelete(modelPath);
                throw new InvalidOperationException("The embedded model download did not pass integrity validation.");
            }

            return modelPath;
        }
        finally
        {
            _downloadGate.Release();
        }
    }

    private async Task DownloadModelAsync(string modelPath, CancellationToken cancellationToken)
    {
        var tempPath = $"{modelPath}.download";
        TryDelete(tempPath);

        using var request = new HttpRequestMessage(HttpMethod.Get, _modelSpec.DownloadUri);
        request.Headers.UserAgent.ParseAdd("Vexor/0.1");

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        await using (var networkStream = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (var fileStream = File.Create(tempPath))
        {
            await networkStream.CopyToAsync(fileStream, cancellationToken);
        }

        if (File.Exists(modelPath))
        {
            TryDelete(modelPath);
        }

        File.Move(tempPath, modelPath, overwrite: true);
    }

    private async Task<bool> IsModelValidAsync(string modelPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(modelPath))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(_modelSpec.Sha256))
        {
            return true;
        }

        var hash = await ComputeSha256Async(modelPath, cancellationToken);
        return string.Equals(hash, _modelSpec.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> ComputeSha256Async(string filePath, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(filePath);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }

    private static void TryDelete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static string GetDefaultRootDirectory()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "Vexor");
    }
}
