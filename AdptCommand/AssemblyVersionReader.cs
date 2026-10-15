namespace CSharpV.Adpt.Command;

using System;
using System.IO;
using System.Reflection;

/// <summary>
/// Reads the version of the assembly associated with a documentation file.
/// </summary>
internal static class AssemblyVersionReader
{
    /// <summary>
    /// Reads the version of the assembly with the same name as the documentation file and the <c>.dll</c> extension, in the same directory.
    /// </summary>
    /// <param name="documentationPath">The path to the documentation file.</param>
    /// <returns>The assembly version, or the empty string if it cannot be read.</returns>
    // The specification requires all errors to be ignored. An OutOfMemoryException is not a read error: it propagates.
    internal static string Read(string documentationPath)
    {
        try
        {
            return AssemblyName.GetAssemblyName(Path.ChangeExtension(documentationPath, ".dll")).Version?.ToString() ?? string.Empty;
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            return string.Empty;
        }
    }
}
