using Vexor.Abstractions;

namespace Vexor.Tests.TestDoubles;

internal sealed class FakeFileSystem : IFileSystem
{
    private readonly HashSet<string> _existingFiles;

    public FakeFileSystem(params string[] existingFiles)
    {
        _existingFiles = new HashSet<string>(existingFiles, StringComparer.OrdinalIgnoreCase);
    }

    public bool FileExists(string path)
    {
        return _existingFiles.Contains(path);
    }
}
