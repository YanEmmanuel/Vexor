using System.Text;
using LLama;
using LLama.Common;
using LLama.Native;
using LLama.Sampling;
using Vexor.Abstractions;

namespace Vexor.AI;

public sealed class LlamaSharpTextGenerator : IEmbeddedTextGenerator, IDisposable
{
    static LlamaSharpTextGenerator()
    {
        NativeLibraryConfig.All.WithLogCallback(static (_, _) => { });
    }

    private readonly SemaphoreSlim _loadGate = new(1, 1);
    private LLamaWeights? _weights;
    private ModelParams? _modelParams;
    private string? _loadedModelPath;

    public async Task<string> GenerateAsync(string modelPath, string prompt, CancellationToken cancellationToken = default)
    {
        var weights = await GetWeightsAsync(modelPath, cancellationToken);
        var executor = new StatelessExecutor(weights, _modelParams!);
        var inferenceParams = new InferenceParams
        {
            MaxTokens = 256,
            AntiPrompts = ["<|im_end|>"],
            SamplingPipeline = new DefaultSamplingPipeline
            {
                Temperature = 0.1f,
                Seed = 1337
            }
        };

        var builder = new StringBuilder();

        await foreach (var chunk in executor.InferAsync(prompt, inferenceParams, cancellationToken))
        {
            builder.Append(chunk);
        }

        return builder.ToString();
    }

    public void Dispose()
    {
        _weights?.Dispose();
        _loadGate.Dispose();
    }

    private async Task<LLamaWeights> GetWeightsAsync(string modelPath, CancellationToken cancellationToken)
    {
        if (_weights is not null && string.Equals(_loadedModelPath, modelPath, StringComparison.Ordinal))
        {
            return _weights;
        }

        await _loadGate.WaitAsync(cancellationToken);

        try
        {
            if (_weights is not null && string.Equals(_loadedModelPath, modelPath, StringComparison.Ordinal))
            {
                return _weights;
            }

            _weights?.Dispose();
            _modelParams = new ModelParams(modelPath)
            {
                ContextSize = 2048,
                GpuLayerCount = 0
            };
            _weights = LLamaWeights.LoadFromFile(_modelParams);
            _loadedModelPath = modelPath;
            return _weights;
        }
        finally
        {
            _loadGate.Release();
        }
    }
}
