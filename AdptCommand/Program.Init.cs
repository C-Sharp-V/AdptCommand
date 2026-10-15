namespace CSharpV.Adpt.Command;

using McMaster.Extensions.CommandLineUtils;

/// <summary>
/// The ADPT command line application.
/// </summary>
internal partial class Program
{
    /// <summary>
    /// Program entry point.
    /// </summary>
    /// <param name="arguments">Command-line arguments.</param>
    /// <returns>The exit code: zero if no error occurred; otherwise, the code of the error.</returns>
    public static int Main(string[] arguments) => Run(PhysicalConsole.Singleton, arguments);
}
