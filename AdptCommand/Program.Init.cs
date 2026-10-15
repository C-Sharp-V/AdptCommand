namespace CSharpV.Adpt.Command;

using System.ComponentModel.DataAnnotations;
using McMaster.Extensions.CommandLineUtils;

/// <summary>
/// The ADPT command line application.
/// </summary>
[Command(Name = "adpt", Description = "Converts a documentation file to a code contract file.")]
[HelpOption]
internal partial class Program
{
    #region Init
    /// <summary>
    /// Program entry point.
    /// </summary>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    public static int Main(string[] arguments) => Run(PhysicalConsole.Singleton, arguments);

    /// <summary>
    /// Runs the application with the specified console.
    /// </summary>
    /// <param name="console">The console that receives the output of the application.</param>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    internal static int Run(IConsole console, string[] arguments)
        => CommandLineApplication.Execute<Program>(console, arguments);
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path to the documentation file.
    /// </summary>
    [Argument(0, Name = "documentation", Description = "The path to the documentation file.")]
    [Required]
    public string DocumentationPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the path to the code contract file.
    /// </summary>
    [Argument(1, Name = "contract", Description = "The path to the code contract file, created if it doesn't exist.")]
    [Required]
    public string ContractPath { get; init; } = string.Empty;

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
    /// Gets a value indicating whether altered methods are displayed. The default is <see langword="false"/>.
    /// </summary>
    [Option("-a|--display-altered-methods", CommandOptionType.NoValue, Description = "Displays each method whose description is modified in the code contract file.")]
    public bool IsDisplayAlteredMethods { get; init; }

    /// <summary>
    /// Gets a value indicating whether error messages are not displayed. The default is <see langword="false"/>.
    /// </summary>
    [Option("-q|--quiet-errors", CommandOptionType.NoValue, Description = "Does not display error messages printed after the command line is parsed.")]
    public bool IsQuietErrors { get; init; }
    #endregion
}
