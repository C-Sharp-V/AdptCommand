namespace CSharpV.Adpt.Command;

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Adpt.Core;
using CSharpV.Adpt.Pattern;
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
    /// <param name="cancellationToken">The token canceled when the user presses Ctrl+C.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    internal async Task<int> OnExecuteAsync(IConsole console, CancellationToken cancellationToken)
    {
        MessagePrinter Printer = new(console, IsVerbose, IsQuietErrors, IsQuietWarnings);
        return (int)await ExecuteAsync(Printer, cancellationToken).ConfigureAwait(false);
    }

    private async Task<ExitCode> ExecuteAsync(MessagePrinter printer, CancellationToken cancellationToken)
    {
        try
        {
            // The pattern list is loaded first, so that an invalid pattern file does not leave a new code contract file behind.
            PatternList? Patterns = await LoadPatternsAsync(printer, cancellationToken).ConfigureAwait(false);

            return Patterns is null
                ? ExitCode.PatternFileError
                : await CheckFilesAndConvertAsync(printer, Patterns, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException args) when (IsCancellation(args, cancellationToken))
        {
            printer.PrintError("Operation canceled.");
            return ExitCode.Canceled;
        }
    }

    private async Task<ExitCode> CheckFilesAndConvertAsync(MessagePrinter printer, PatternList patterns, CancellationToken cancellationToken)
    {
        if (!files.Exists(DocumentationPath))
        {
            printer.PrintError($"File '{DocumentationPath}' does not exist.");
            return ExitCode.NoDocumentationFile;
        }

        return files.Exists(ContractPath) || TryCreateContractFile(printer, out ExitCode CreationCode)
            ? await ConvertAndUpdateAsync(printer, patterns, cancellationToken).ConfigureAwait(false)
            : CreationCode;
    }

    // Both files are read in full, then closed, before the conversion.
    private async Task<ExitCode> ConvertAndUpdateAsync(MessagePrinter printer, PatternList patterns, CancellationToken cancellationToken)
    {
        if (!TryReadFile(printer, DocumentationPath, out byte[] DocumentationContent) ||
            !TryReadFile(printer, ContractPath, out byte[] ContractContent))
        {
            return ExitCode.FileOpenError;
        }

        if (!TryExtractContract(printer, ContractContent, out byte[] ContractBytes, out ExitCode FormatCode))
            return FormatCode;

        string Version = AssemblyVersionReader.Read(DocumentationPath);
        ConverterOptions Options = new() { Version = Version, DisplayAlteredContracts = IsDisplayAlteredContracts, Patterns = patterns };

        using MemoryStream DocumentationStream = new(DocumentationContent);
        using MemoryStream ContractStream = new(ContractBytes);
        using Converter Converter = ConverterFactory.Create(DocumentationStream, ContractStream, Options, printer.PrintAsync);

        if (!await TryConvertAsync(Converter, printer, cancellationToken).ConfigureAwait(false))
            return ExitCode.ConversionError;

        if (!TryUpdateContractFile(Converter.CodeContractOutputStream))
        {
            printer.PrintError($"Unable to write file '{ContractPath}'.");
            return ExitCode.WriteContractError;
        }

        await Converter.PrintPatternsAsync(MaxPatternToDisplay, cancellationToken).ConfigureAwait(false);

        if (!IsNoStats)
            await Converter.PrintStatsAsync(cancellationToken).ConfigureAwait(false);

        return ExitCode.Success;
    }

    // The specification requires every exception thrown during the conversion to be caught and reported, except a cancellation.
    // An OutOfMemoryException is not a conversion failure: it propagates.
    private static async Task<bool> TryConvertAsync(Converter converter, MessagePrinter printer, CancellationToken cancellationToken)
    {
        try
        {
            return await converter.ConvertAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception args) when (args is not OutOfMemoryException)
        {
            if (IsCancellation(args, cancellationToken))
            {
                throw;
            }
            else
            {
                printer.PrintException(args);
                return false;
            }
        }
    }

    private static bool IsCancellation(Exception exception, CancellationToken cancellationToken)
        => exception is OperationCanceledException && cancellationToken.IsCancellationRequested;
}
