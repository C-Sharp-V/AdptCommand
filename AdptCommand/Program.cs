namespace CSharpV.Adpt.Command;

using System;
using System.IO;
using CSharpV.Adpt.Core;
using McMaster.Extensions.CommandLineUtils;

/// <content>
/// Contains the execution of the application.
/// </content>
internal partial class Program
{
    /// <summary>
    /// Executes the application after the command line has been parsed.
    /// </summary>
    /// <param name="console">The console that receives the output of the application.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    internal int OnExecute(IConsole console)
    {
        MessagePrinter Printer = new(console, IsVerbose, IsQuietErrors);
        return (int)Execute(Printer);
    }

    private ExitCode Execute(MessagePrinter printer)
    {
        if (!File.Exists(DocumentationPath))
        {
            printer.PrintError($"File '{DocumentationPath}' does not exist.");
            return ExitCode.NoDocumentationFile;
        }

        bool IsContractCreated = !File.Exists(ContractPath);
        string Version = string.Empty;

        return IsContractCreated && !TryCreateContractFile(printer, out Version, out ExitCode CreationCode)
            ? CreationCode
            : ConvertAndUpdate(printer, Version, IsContractCreated);
    }

    // Both files are read in full, then closed, before the conversion.
    private ExitCode ConvertAndUpdate(MessagePrinter printer, string version, bool isContractCreated)
    {
        if (!TryReadFile(printer, DocumentationPath, out byte[] DocumentationContent) ||
            !TryReadFile(printer, ContractPath, out byte[] ContractContent))
        {
            return ExitCode.FileOpenError;
        }

        if (!TryExtractContract(printer, ContractContent, out byte[] ContractBytes, out ExitCode FormatCode))
            return FormatCode;

        string Version = isContractCreated ? version : AssemblyVersionReader.Read(DocumentationPath);
        ConverterOptions Options = new() { Version = Version, DisplayAlteredMethods = IsDisplayAlteredMethods };

        using MemoryStream DocumentationStream = new(DocumentationContent, writable: false);
        using MemoryStream ContractStream = new(ContractBytes, writable: false);
        using Converter Converter = ConverterFactory.Create(DocumentationStream, ContractStream, Options, printer.Print);

        if (!TryConvert(Converter, printer))
            return ExitCode.ConversionError;

        if (!TryUpdateContractFile(Converter.CodeContractOutputStream))
        {
            printer.PrintError($"Unable to write file '{ContractPath}'.");
            return ExitCode.WriteContractError;
        }

        Converter.PrintPatterns(MaxPatternToDisplay);

        if (!IsNoStats)
            Converter.PrintStats();

        return ExitCode.Success;
    }

    // The specification requires every exception thrown during the conversion to be caught and reported.
    // An OutOfMemoryException is not a conversion failure: it propagates.
    private static bool TryConvert(Converter converter, MessagePrinter printer)
    {
        try
        {
            return converter.Convert();
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            printer.PrintException(args);
            return false;
        }
    }
}
