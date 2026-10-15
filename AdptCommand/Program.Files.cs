namespace CSharpV.Adpt.Command;

using System;
using System.Diagnostics;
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
    private bool TryCreateContractFile(MessagePrinter printer, out ExitCode code)
    {
        if (!TryWriteFile(ContractPath, FileMode.CreateNew, p => { }))
        {
            printer.PrintError($"Unable to create file '{ContractPath}'.");
            code = ExitCode.CannotCreateContractFile;
            return false;
        }

        string Version = AssemblyVersionReader.Read(DocumentationPath);
        AssemblyContract Contract = AssemblyContract.Empty with { Name = Path.GetFileNameWithoutExtension(DocumentationPath), Version = Version };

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

    private bool TryReadFile(MessagePrinter printer, string path, out byte[] content)
    {
        try
        {
            content = files.ReadAllBytes(path);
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
            Debug.Assert(FormatVersion.Length == 0, "When returning false TryRead also return the empty string in FormatVersion.");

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

        // A suffix to the contract file name keeps the temporary file in the same directory.
        string TemporaryPath = $"{ContractPath}.{Path.GetRandomFileName()}.tmp";

        if (TryWriteFile(TemporaryPath, FileMode.CreateNew, p => ContractEnvelope.Write(p, ContractBytes)) &&
            TryReplaceFile(TemporaryPath, ContractPath))
        {
            return true;
        }

        TryDeleteFile(TemporaryPath);
        return false;
    }

    private bool TryWriteFile(string path, FileMode mode, Action<Stream> write)
    {
        try
        {
            using Stream Stream = files.OpenWrite(path, mode);
            write(Stream);
            return true;
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            return false;
        }
    }

    private bool TryReplaceFile(string sourcePath, string destinationPath)
    {
        try
        {
            files.Move(sourcePath, destinationPath);
            return true;
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            return false;
        }
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            files.Delete(path);
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            // The specification requires errors to be ignored.
        }
    }
}
