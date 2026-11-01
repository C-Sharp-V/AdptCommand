namespace CSharpV.Adpt.Command;

/// <summary>
/// Defines the exit codes of the application.
/// </summary>
internal enum ExitCode
{
    /// <summary>
    /// No error occurred.
    /// </summary>
    Success = 0,

    /// <summary>
    /// The command line is invalid, as reported by the <c>McMaster.Extensions.CommandLineUtils</c> package.
    /// </summary>
    InvalidCommandLine = 1,

    /// <summary>
    /// The documentation file doesn't exist.
    /// </summary>
    NoDocumentationFile = 2,

    /// <summary>
    /// The code contract file doesn't exist and cannot be created.
    /// </summary>
    CannotCreateContractFile = 3,

    /// <summary>
    /// The code contract file was created but its default content could not be written.
    /// </summary>
    ContractInitFailed = 4,

    /// <summary>
    /// Either the documentation file or the code contract file could not be opened, or the code contract file could not be read.
    /// </summary>
    FileOpenError = 5,

    /// <summary>
    /// An error occurred in the library during the conversion process.
    /// </summary>
    ConversionError = 6,

    /// <summary>
    /// An error occurred writing the code contract after a successful conversion.
    /// </summary>
    WriteContractError = 7,

    /// <summary>
    /// The code contract file does not follow the code contract file format, or its format version is not supported.
    /// </summary>
    InvalidContractFormat = 8,

    /// <summary>
    /// The user pressed Ctrl+C.
    /// </summary>
    Canceled = 9,

    /// <summary>
    /// The pattern list could not be loaded: the pattern file could not be read, is not a valid pattern file, or contains invalid entries.
    /// </summary>
    PatternFileError = 10,
}
