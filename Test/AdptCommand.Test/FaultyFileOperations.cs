namespace CSharpV.Adpt.Command.Test;

using System;
using System.IO;

internal sealed class FaultyFileOperations : IFileOperations
{
    #region Properties
    public Func<string, FileMode, bool> IsOpenWriteFailing { get; init; } = (p, mode) => false;

    public Func<string, bool> IsMoveFailing { get; init; } = p => false;

    public Func<string, bool> IsDeleteFailing { get; init; } = p => false;
    #endregion

    public bool Exists(string path)
        => PhysicalFileOperations.Instance.Exists(path);

    public byte[] ReadAllBytes(string path)
        => PhysicalFileOperations.Instance.ReadAllBytes(path);

    public Stream OpenWrite(string path, FileMode mode)
        => IsOpenWriteFailing(path, mode) ? throw new IOException("Simulated open failure.") : PhysicalFileOperations.Instance.OpenWrite(path, mode);

    public void Move(string sourcePath, string destinationPath)
    {
        if (IsMoveFailing(sourcePath))
            throw new IOException("Simulated move failure.");

        PhysicalFileOperations.Instance.Move(sourcePath, destinationPath);
    }

    public void Delete(string path)
    {
        if (IsDeleteFailing(path))
            throw new IOException("Simulated delete failure.");

        PhysicalFileOperations.Instance.Delete(path);
    }
}
