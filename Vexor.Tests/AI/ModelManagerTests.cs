using System.Security.Cryptography;
using System.Text;
using Vexor.AI;
using Vexor.Tests.TestDoubles;

namespace Vexor.Tests;

public sealed class ModelManagerTests
{
    [Fact]
    public async Task EnsureModelAsync_ReturnsExistingValidatedModelPath()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();

        var resolvedPath = await harness.ModelManager.EnsureModelAsync();

        Assert.Equal(harness.ModelPath, resolvedPath);
        Assert.True(await harness.ModelManager.IsModelAvailableAsync());
        Assert.Equal(0, harness.Handler.CallCount);
    }

    [Fact]
    public async Task EnsureModelAsync_DownloadsModelWhenMissing()
    {
        var bytes = Encoding.UTF8.GetBytes("downloaded-model");
        var sha256 = Convert.ToHexString(SHA256.HashData(bytes));

        using var harness = ModelManagerTestHarness.CreateMissingModel(bytes, sha256);

        var resolvedPath = await harness.ModelManager.EnsureModelAsync();

        Assert.Equal(harness.ModelPath, resolvedPath);
        Assert.True(File.Exists(harness.ModelPath));
        Assert.Equal(1, harness.Handler.CallCount);
        var fileBytes = await File.ReadAllBytesAsync(harness.ModelPath);
        Assert.Equal(bytes, fileBytes);
    }

    [Fact]
    public async Task EnsureModelAsync_RejectsCorruptDownloads()
    {
        var bytes = Encoding.UTF8.GetBytes("corrupt-model");
        var expectedSha = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("different")));

        using var harness = ModelManagerTestHarness.CreateMissingModel(bytes, expectedSha);

        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.ModelManager.EnsureModelAsync());
        Assert.False(File.Exists(harness.ModelPath));
    }
}
