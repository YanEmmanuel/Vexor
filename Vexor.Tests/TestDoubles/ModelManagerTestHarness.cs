using System.Security.Cryptography;
using System.Text;
using Vexor.AI;

namespace Vexor.Tests.TestDoubles;

internal sealed class ModelManagerTestHarness : IDisposable
{
    private ModelManagerTestHarness(
        string rootDirectory,
        string modelPath,
        StubHttpMessageHandler handler,
        HttpClient httpClient,
        ModelManager modelManager)
    {
        RootDirectory = rootDirectory;
        ModelPath = modelPath;
        Handler = handler;
        HttpClient = httpClient;
        ModelManager = modelManager;
    }

    public string RootDirectory { get; }

    public string ModelPath { get; }

    public StubHttpMessageHandler Handler { get; }

    public HttpClient HttpClient { get; }

    public ModelManager ModelManager { get; }

    public static ModelManagerTestHarness CreateExistingModel()
    {
        var bytes = Encoding.UTF8.GetBytes("existing-model");
        var sha256 = Convert.ToHexString(SHA256.HashData(bytes));
        return Create(bytes, sha256, createOnDisk: true);
    }

    public static ModelManagerTestHarness CreateMissingModel(byte[] downloadedBytes, string sha256)
    {
        return Create(downloadedBytes, sha256, createOnDisk: false);
    }

    public void Dispose()
    {
        HttpClient.Dispose();
        if (Directory.Exists(RootDirectory))
        {
            Directory.Delete(RootDirectory, recursive: true);
        }
    }

    private static ModelManagerTestHarness Create(byte[] downloadedBytes, string sha256, bool createOnDisk)
    {
        var rootDirectory = Path.Combine(Path.GetTempPath(), "vexor-tests", Guid.NewGuid().ToString("N"));
        var spec = new EmbeddedModelSpec
        {
            Id = "test-model",
            Version = "test-v1",
            FileName = "model.gguf",
            DownloadUri = new Uri("https://example.com/model.gguf"),
            Sha256 = sha256
        };

        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(downloadedBytes)
        });
        var httpClient = new HttpClient(handler);
        var modelManager = new ModelManager(httpClient, spec, rootDirectory);
        var modelPath = modelManager.GetResolvedModelPath();

        if (createOnDisk)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
            File.WriteAllBytes(modelPath, downloadedBytes);
        }

        return new ModelManagerTestHarness(rootDirectory, modelPath, handler, httpClient, modelManager);
    }
}
