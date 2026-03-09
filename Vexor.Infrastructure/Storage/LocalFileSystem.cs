using Vexor.Abstractions;

namespace Vexor.Execution;

public sealed class LocalFileSystem : IFileSystem
{
    public bool FileExists(string path)
    {
        return File.Exists(path);
    }
}
