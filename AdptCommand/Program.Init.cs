namespace CSharpV.Adpt.Command;

using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using McMaster.Extensions.CommandLineUtils;

/// <summary>
/// The ADPT command line application.
/// </summary>
/// <param name="files">The operations of the application on files.</param>
[Command(Name = CommandName, Description = "Converts a documentation file to a code contract file, or merges it into an existing one to update method preconditions and postconditions.")]
[HelpOption]
internal partial class Program(IFileOperations files)
{
    /// <summary>
    /// The name of the command, as installed by the tool package of this configuration.
    /// </summary>
#if DEBUG
    internal const string CommandName = "adpt-debug";
#else
    internal const string CommandName = "adpt";
#endif

    #region Init
    /// <summary>
    /// Program entry point.
    /// </summary>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    public static Task<int> Main(string[] arguments) => RunAsync(PhysicalConsole.Singleton, arguments);

    /// <summary>
    /// Runs the application with the specified console, on the files of the file system.
    /// </summary>
    /// <param name="console">The console that receives the output of the application, and Ctrl+C.</param>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    internal static Task<int> RunAsync(IConsole console, string[] arguments)
        => RunAsync(console, PhysicalFileOperations.Instance, arguments);

    /// <summary>
    /// Runs the application with the specified console and file operations.
    /// </summary>
    /// <param name="console">The console that receives the output of the application, and Ctrl+C.</param>
    /// <param name="files">The operations of the application on files.</param>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    internal static async Task<int> RunAsync(IConsole console, IFileOperations files, string[] arguments)
    {
        using CommandLineApplication<Program> Application = new(console);
        using CancelKeyHandler CancelKey = new(console);
        _ = Application.Conventions.UseDefaultConventions().UseConstructorInjection(new ApplicationServices(files));

        try
        {
            return await Application.ExecuteAsync(arguments, CancelKey.Token).ConfigureAwait(false);
        }
        catch (CommandParsingException args)
        {
            PrintParsingError(console, args);
            return (int)ExitCode.InvalidCommandLine;
        }
    }

    // This is what CommandLineApplication.Execute<T> does, which cannot be used with additional services for constructor injection.
    private static void PrintParsingError(IConsole console, CommandParsingException exception)
    {
        console.Error.WriteLine(exception.Message);

        if (exception is UnrecognizedCommandParsingException Unrecognized && Unrecognized.NearestMatches.FirstOrDefault() is string NearestMatch)
        {
            console.Error.WriteLine();
            console.Error.WriteLine("Did you mean this?");
            console.Error.WriteLine($"    {NearestMatch}");
        }
    }
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path to the documentation file.
    /// </summary>
    [Argument(0, Name = "documentation", Description = "The path to the documentation file.")]
    [Required]
    public required string DocumentationPath { get; init; }

    /// <summary>
    /// Gets the path to the code contract file.
    /// </summary>
    [Argument(1, Name = "contract", Description = "The path to the code contract file, created if it doesn't exist.")]
    [Required]
    public required string ContractPath { get; init; }

    /// <summary>
    /// Gets a value indicating whether messages of all levels are printed. The default is <see langword="false"/>.
    /// </summary>
    [Option("-v|--verbose", CommandOptionType.NoValue, Description = "Prints messages of all levels.")]
    public bool IsVerbose { get; init; }

    /// <summary>
    /// Gets the maximum number of patterns to display. The default is 10.
    /// </summary>
    [Option("--max-pattern-to-display", CommandOptionType.SingleValue, Description = "The maximum number of patterns to display.")]
    [Range(0, int.MaxValue, ErrorMessage = "Invalid Max Pattern value.")]
    public int MaxPatternToDisplay { get; init; } = 10;

    /// <summary>
    /// Gets a value indicating whether the display of stats is disabled. The default is <see langword="false"/>.
    /// </summary>
    [Option("-n|--no-stats", CommandOptionType.NoValue, Description = "Disables the display of stats.")]
    public bool IsNoStats { get; init; }

    /// <summary>
    /// Gets a value indicating whether altered contracts are displayed. The default is <see langword="false"/>.
    /// </summary>
    [Option("-a|--display-altered-contracts", CommandOptionType.NoValue, Description = "Displays each type, method, property or indexer whose contract is added to or modified in the code contract file.")]
    public bool IsDisplayAlteredContracts { get; init; }

    /// <summary>
    /// Gets a value indicating whether error messages are not displayed. The default is <see langword="false"/>.
    /// </summary>
    [Option("-q|--quiet-errors", CommandOptionType.NoValue, Description = "Does not display error messages.")]
    public bool IsQuietErrors { get; init; }

    /// <summary>
    /// Gets a value indicating whether warning messages are not displayed. The default is <see langword="false"/>.
    /// </summary>
    [Option("-w|--quiet-warnings", CommandOptionType.NoValue, Description = "Does not display warning messages.")]
    public bool IsQuietWarnings { get; init; }

    /// <summary>
    /// Gets the path to the pattern file that replaces the default pattern list. The default is <see langword="null"/>, to use the default list.
    /// </summary>
    [Option("--patterns <path>", CommandOptionType.SingleValue, Description = "The path to a pattern file that replaces the default list of patterns.")]
    public string? PatternsPath { get; init; }
    #endregion
}
