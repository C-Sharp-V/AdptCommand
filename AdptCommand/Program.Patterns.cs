namespace CSharpV.Adpt.Command;

using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Adpt.Core;

/// <content>
/// Contains the loading of the pattern list.
/// </content>
internal partial class Program
{
    /// <summary>
    /// The name of the embedded resource that contains the default pattern list.
    /// </summary>
    internal const string DefaultPatternResourceName = "DefaultPatterns.json";

    /// <summary>
    /// Loads the default pattern list, from the embedded resource of the application.
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The pattern list.</returns>
    /// <exception cref="OperationCanceledException">Cancellation is requested.</exception>
    // The resource is part of the application, and a test checks that it loads without problems.
    internal static async Task<PatternList> LoadDefaultPatternsAsync(CancellationToken cancellationToken)
    {
        using Stream? Resource = typeof(Program).Assembly.GetManifestResourceStream(DefaultPatternResourceName);
        Debug.Assert(Resource is not null, "The default pattern list is an embedded resource of the application.");

        PatternFile Content = await PatternFile.LoadAsync(Resource, cancellationToken).ConfigureAwait(false);
        bool IsValid = PatternList.TryCreate(Content, p => { }, out PatternList Patterns);
        Debug.Assert(IsValid, "The default pattern list has no problem.");

        return Patterns;
    }

    private async Task<PatternList?> LoadPatternsAsync(MessagePrinter printer, CancellationToken cancellationToken)
        => PatternsPath is null
            ? await LoadDefaultPatternsAsync(cancellationToken).ConfigureAwait(false)
            : await LoadPatternFileAsync(printer, PatternsPath, cancellationToken).ConfigureAwait(false);

    private async Task<PatternList?> LoadPatternFileAsync(MessagePrinter printer, string path, CancellationToken cancellationToken)
    {
        if (!TryReadFile(printer, path, out byte[] FileContent))
            return null;

        using MemoryStream Stream = new(FileContent);
        PatternFile Content;

        try
        {
            Content = await PatternFile.LoadAsync(Stream, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException args)
        {
            printer.PrintError($"File '{path}' is not a valid pattern file: {args.Message}");
            return null;
        }

        if (!PatternList.TryCreate(Content, printer.PrintError, out PatternList Patterns))
        {
            printer.PrintError($"File '{path}' contains invalid patterns.");
            return null;
        }

        return Patterns;
    }
}
