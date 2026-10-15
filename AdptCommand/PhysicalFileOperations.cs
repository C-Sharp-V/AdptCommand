namespace CSharpV.Adpt.Command;

using System.IO;

/// <summary>
/// Provides the operations of the application on the files of the file system.
/// </summary>
internal sealed class PhysicalFileOperations : IFileOperations
{
    #region Init
    /// <summary>
    /// Gets the single instance.
    /// </summary>
    public static PhysicalFileOperations Instance { get; } = new();

    private PhysicalFileOperations()
    {
    }
    #endregion

    /// <inheritdoc/>
    public bool Exists(string path)
        => File.Exists(path);

    /// <inheritdoc/>
    public byte[] ReadAllBytes(string path)
        => File.ReadAllBytes(path);

    /// <inheritdoc/>
    public Stream OpenWrite(string path, FileMode mode)
        => new FileStream(path, mode, FileAccess.Write, FileShare.None);

    /// <inheritdoc/>
    public void Move(string sourcePath, string destinationPath)
        => File.Move(sourcePath, destinationPath, overwrite: true);

    /// <inheritdoc/>
    public void Delete(string path)
        => File.Delete(path);
}
