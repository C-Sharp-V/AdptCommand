namespace CSharpV.Adpt.Command;

using System;
using System.Diagnostics;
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
            Version? AssemblyVersion = AssemblyName.GetAssemblyName(Path.ChangeExtension(documentationPath, ".dll")).Version;
            Debug.Assert(AssemblyVersion is not null, "An assembly name read from a file always has a version: the manifest stores it as four fixed numbers, 0.0.0.0 if none was specified.");

            return AssemblyVersion.ToString();
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            return string.Empty;
        }
    }
}
