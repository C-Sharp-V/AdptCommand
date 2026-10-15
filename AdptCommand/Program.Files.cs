namespace CSharpV.Adpt.Command;

using System;
using System.IO;
using CSharpV.Models;

/// <content>
/// Contains the operations on the documentation and code contract files.
/// </content>
/// <remarks>
/// The specification treats any failure to access a file as an error to report, whatever its cause.
/// An <see cref="OutOfMemoryException"/> is not a file error: it propagates.
/// </remarks>
internal partial class Program
{
    private bool TryCreateContractFile(MessagePrinter printer, out string version, out ExitCode code)
    {
        version = string.Empty;

        if (!TryWriteFile(ContractPath, FileMode.CreateNew, p => { }))
        {
            printer.PrintError($"Unable to create file '{ContractPath}'.");
            code = ExitCode.CannotCreateContractFile;
            return false;
        }

        version = AssemblyVersionReader.Read(DocumentationPath);
        AssemblyContract Contract = AssemblyContract.Empty with { Name = Path.GetFileNameWithoutExtension(DocumentationPath), Version = version };

        if (!TryWriteFile(ContractPath, FileMode.Truncate, p => ContractEnvelope.Write(p, Contract)))
        {
            TryDeleteFile(ContractPath);
            printer.PrintError("Unable to initialize the default contract.");
            code = ExitCode.ContractInitFailed;
            return false;
        }

        code = ExitCode.Success;
        return true;
    }

    // File.ReadAllBytes opens the file with read, shared access.
    private static bool TryReadFile(MessagePrinter printer, string path, out byte[] content)
    {
        try
        {
            content = File.ReadAllBytes(path);
            return true;
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            printer.PrintError($"Unable to open file '{path}'.");
            content = [];
            return false;
        }
    }

    private bool TryExtractContract(MessagePrinter printer, byte[] content, out byte[] contract, out ExitCode code)
    {
        if (!ContractEnvelope.TryRead(content, out string FormatVersion, out contract))
        {
            printer.PrintError($"File '{ContractPath}' is not a valid code contract file.");
            code = ExitCode.InvalidContractFormat;
            return false;
        }

        if (!string.Equals(FormatVersion, ContractEnvelope.CurrentFormatVersion, StringComparison.Ordinal))
        {
            printer.PrintError($"File '{ContractPath}' has unsupported format version '{FormatVersion}'.");
            code = ExitCode.InvalidContractFormat;
            return false;
        }

        code = ExitCode.Success;
        return true;
    }

    private bool TryUpdateContractFile(Stream output)
    {
        using MemoryStream Copy = new();
        output.Position = 0;
        output.CopyTo(Copy);
        byte[] ContractBytes = Copy.ToArray();

        string FullContractPath = Path.GetFullPath(ContractPath);
        string TemporaryPath = Path.Combine(Path.GetDirectoryName(FullContractPath) ?? string.Empty, $"{Path.GetFileName(FullContractPath)}.{Path.GetRandomFileName()}.tmp");

        if (TryWriteFile(TemporaryPath, FileMode.CreateNew, p => ContractEnvelope.Write(p, ContractBytes)) &&
            TryReplaceFile(TemporaryPath, FullContractPath))
        {
            return true;
        }

        TryDeleteFile(TemporaryPath);
        return false;
    }

    private static bool TryWriteFile(string path, FileMode mode, Action<Stream> write)
    {
        try
        {
            using FileStream Stream = new(path, mode, FileAccess.Write, FileShare.None);
            write(Stream);
            return true;
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            return false;
        }
    }

    private static bool TryReplaceFile(string sourcePath, string destinationPath)
    {
        try
        {
            File.Move(sourcePath, destinationPath, overwrite: true);
            return true;
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            // The specification requires errors to be ignored.
        }
    }
}
