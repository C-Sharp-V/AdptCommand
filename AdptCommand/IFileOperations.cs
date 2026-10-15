namespace CSharpV.Adpt.Command;

using System.IO;

/// <summary>
/// Provides the operations of the application on files.
/// </summary>
internal interface IFileOperations
{
    /// <summary>
    /// Determines whether a file exists.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <returns><see langword="true"/> if the file exists; otherwise, <see langword="false"/>.</returns>
    bool Exists(string path);

    /// <summary>
    /// Reads the content of a file, opened with read, shared access.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <returns>The file content.</returns>
    byte[] ReadAllBytes(string path);

    /// <summary>
    /// Opens a file for writing, with no shared access.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="mode">The mode used to open the file.</param>
    /// <returns>The stream to write to.</returns>
    Stream OpenWrite(string path, FileMode mode);

    /// <summary>
    /// Moves a file, replacing the destination file if it exists.
    /// </summary>
    /// <param name="sourcePath">The path of the file to move.</param>
    /// <param name="destinationPath">The new path of the file.</param>
    void Move(string sourcePath, string destinationPath);

    /// <summary>
    /// Deletes a file.
    /// </summary>
    /// <param name="path">The file path.</param>
    void Delete(string path);
}
