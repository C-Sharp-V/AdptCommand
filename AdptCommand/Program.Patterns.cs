namespace CSharpV.Adpt.Command;

using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Adpt.Pattern;

/// <content>
/// Contains the loading of the pattern list.
/// </content>
internal partial class Program
{
    private async Task<PatternList?> LoadPatternsAsync(MessagePrinter printer, CancellationToken cancellationToken)
        => PatternsPath is null
            ? PatternList.Default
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
