# Assembly Documentation Parser Tool - Command Line Application - Specifications

This is the specification document for the command line application that is part of the Assembly Documentation Parser Tool (ADPT).

## Summary

This section is informative only. It provides some context.

The command line application is a console application for Windows, and contains the minimum code that is necessary to let a user execute operations with the ADPT in a shell, or from other programs, using the ADPT library. That is, the command line tool is just an interface to the library.

## Architecture

The command line application uses the `McMaster.Extensions.CommandLineUtils` package to parse the command line arguments.

It also imports the ADPT library as a package, and once the arguments have been decoded, calls the library to perform the requested operations.

The application comes as a set of files with no installer. It can handle only one documentation file at a time, and performs each operation sequentially: it never makes concurrent calls to the library.

All classes representing objects manipulated by the ADPT are imported from the data model package, specified in [this document][data-model-spec].

The application uses version 3.0 of the library, whose API can be found in [the ADPT core library specification][adpt-core-spec].

The `Converter` instance (from the library) used to perform the conversion is an `IDisposable` object and must be disposed before the application exits.

## Exit Codes

The exit code is non-zero if an error occurred, as specified in the table below.

| Name | Code | Reason |
| ---- | ---- | ------ |
| `InvalidCommandLine` | 1 | Errors reported by the `McMaster.Extensions.CommandLineUtils` package. |
| `NoDocumentationFile` | -1 | The documentation file doesn't exist. |
| `CannotCreateContractFile` | -2 | The code contract file doesn't exist and cannot be created. |
| `ContractInitFailed` | -3 | The code contract file was created but its default content could not be written. |
| `FileOpenError` | -4 | Either the documentation file or the code contract file could not be opened, or the code contract file could not be read. |
| `ConversionError` | -5 | An error occurred in the library during the conversion process. This includes errors reading the input streams. |
| `WriteContractError` | -6 | An error occurred writing the code contract after a successful conversion. |
| `InvalidContractFormat` | -7 | The code contract file does not follow the [code contract file format](#code-contract-file-format), or its format version is not supported. |
| `Canceled` | -8 | The user pressed Ctrl+C, see the [Cancellation](#cancellation) section. |

If no error occurred, the exit code is zero.

## Command Line Options

Two positional arguments, in this order:
+ The path to a documentation file. The file must exist, see the [Calling The Library](#calling-the-library) section.
+ The path to a code contract file. The file may not exist but it must be possible to create it, see the [Calling The Library](#calling-the-library) section.

Both are required: if one is missing, the error is reported by the `McMaster.Extensions.CommandLineUtils` package (exit code `InvalidCommandLine`).

Optional arguments:
+ `--verbose` (shortcut: `-v`): if set, prints messages of all levels, see [Displaying Messages](#displaying-messages).
+ `--max-pattern-to-display` (no shortcut): the maximum number of patterns to display on the console, the default value is 10. Values that are not a number or are less than zero are rejected by the `McMaster.Extensions.CommandLineUtils` package (exit code `InvalidCommandLine`). In that case, the error message to use for values that are not a number is the standard message from the package, and for negative values is `Invalid Max Pattern value.`. If the value is 0, no pattern is displayed.
+ `--no-stats` (shortcut: `-n`): if set, disables the display of stats.
+ `--display-altered-methods` (shortcut: `-a`): if set, displays the namespace, class and method signature on the console for each method when its description is modified in the code contract file.
+ `--quiet-errors` (shortcut: `-q`): if set, messages printed to `stderr` are not displayed. This applies only to error messages printed after the command line is parsed. An invalid command line, such as one with an unknown option, is reported whether `--quiet-errors` is set or not.
+ `--quiet-warnings` (shortcut: `-w`): if set, messages with `LogLevel.Warning` are not displayed, whether `--verbose` is set or not. Messages of other levels, patterns, stats and altered methods are displayed as without this option.

## Displaying Messages

The library sends messages with a `LogLevel` defined in the `Microsoft.Extensions.Logging.Abstractions` package.

Each message, whether sent by the library or by the application itself, is printed verbatim, without any prefix, followed by a new line.

Messages with `LogLevel` less than `LogLevel.Error` are printed to the `stdout` channel. If `--verbose` is *not* used, only messages for which `LogLevel` is equal to or greater than `LogLevel.Information` are printed. If `--quiet-warnings` is used, messages with `LogLevel.Warning` are not printed, whether `--verbose` is used or not.

Messages with `LogLevel` equal to or greater than `LogLevel.Error` are printed to the `stderr` channel. Note: if `--quiet-errors` is used, and the command line is valid (see `--quiet-errors`), no error message is printed and the user must rely on the exit code to know if an error occurred.

## Calling The Library

The application works as follows:

+ Files are checked.
  * The application checks for the existence of the documentation file. If it doesn't exist, the error `File '{0}' does not exist.`, where `{0}` is the file path, is reported on the console and the application exits with code `NoDocumentationFile`.
  * The application checks for the existence of the code contract file. If it doesn't exist, the application attempts to create an empty file on that path. If the file cannot be created the error `Unable to create file '{0}'.`, where `{0}` is the file path, is reported on the console and the application exits with code `CannotCreateContractFile`. If the file can be created, the application fills it:
    - The default content is an empty `AssemblyContract` with empty `Hash` and `Namespaces`.
    - `Name` is set to the name of the documentation file without extension.
    - The application gets the assembly version (see the [Assembly Version](#assembly-version) section).
    - The application writes to the file an envelope with the current format version, whose contract is the object serialized with the data model serializer, `DataModelJsonContext.Default.AssemblyContract`, into the same JSON writer as the envelope (see the [Code Contract File Format](#code-contract-file-format) section). The whole file is therefore indented in the same way. The file is then closed.
  * If an error occurred while filling the file the application tries to delete the file, ignoring errors, reports an error with message `Unable to initialize the default contract.` and exits with code `ContractInitFailed`.
+ Streams are opened.
  * The documentation file is opened with read, shared access.
  * The code contract file is opened with read, shared access, its content is read in full, and the file is closed.
  * If an error occurred opening either file or reading the code contract file, the error `Unable to open file '{0}'.`, where `{0}` is the path of the file that caused the error, is reported and the application exits with code `FileOpenError`.
  * The application reads the envelope from the code contract file content (see the [Code Contract File Format](#code-contract-file-format) section):
    - If the content is not a valid envelope, the error `File '{0}' is not a valid code contract file.`, where `{0}` is the code contract file path, is reported and the application exits with code `InvalidContractFormat`.
    - If the format version is not supported, the error `File '{0}' has unsupported format version '{1}'.`, where `{0}` is the code contract file path and `{1}` is the format version read from the file, is reported and the application exits with code `InvalidContractFormat`.
    - Otherwise, the application copies the value of the `Contract` property, verbatim, to a memory stream and sets the position of that stream to the beginning. This is the code contract stream passed to the library.
  * If the code contract file already existed, the application gets the assembly version (see the [Assembly Version](#assembly-version) section).
+ An instance of the `Converter` class is created using method `ConverterFactory.Create` of the library.
  * The class is initialized with the documentation file stream, the code contract memory stream, and in the converter options:
    - `Version`: the assembly version, obtained either when the code contract file was created or when streams were opened.
    - `DisplayAlteredMethods`: `true` if `--display-altered-methods` is specified, `false` otherwise.
    - `JsonOptions`: `null`, to use the default options.
+ The application calls the `ConvertAsync` method, passing the cancellation token (see the [Cancellation](#cancellation) section), and awaits the returned task. If the method throws `OperationCanceledException`, or an exception derived from it, and cancellation was requested, the conversion is canceled as specified in the [Cancellation](#cancellation) section. Otherwise, the conversion fails if the method returns `false` or throws an exception. Exceptions are caught and reported as follows:
  * If `--verbose` is specified, both the exception message and the stack trace are printed on `stdout`.
  * Otherwise if `--quiet-errors` is *not* specified, they are printed on `stderr`.
  * Otherwise nothing is printed.
  * Once caught and handled, the exception is treated as if `ConvertAsync` returned `false`.
  * Note: since `--quiet-errors` only applies to `stderr`, if both `--verbose` and `--quiet-errors` are specified the exception message and stack trace are still printed on `stdout`.
+ The application closes the documentation file stream and disposes of the code contract memory stream.
+ If the conversion failed:
  * The `Converter` instance is disposed.
  * The application exits with code `ConversionError`.
+ If the conversion succeeded the application updates the code contract file:
  * It creates a temporary file in the same directory.
  * It sets the position of the `CodeContractOutputStream` property to the beginning of the stream, and writes to the temporary file an envelope with the current format version, whose contract is the content of `CodeContractOutputStream`, copied verbatim (see the [Code Contract File Format](#code-contract-file-format) section). It then closes the file.
  * If no error occurred, it replaces the original file with the temporary file in a single operation (`File.Move` with `overwrite: true`).
  * If an error occurred at any step, it tries to delete the temporary file, ignoring errors.
+ If writing the code contract failed:
  * The error `Unable to write file '{0}'.`, where `{0}` is the code contract file path, is reported.
  * The `Converter` instance is disposed.
  * The application exits with code `WriteContractError`.
+ Otherwise, the application calls the `PrintPatternsAsync` method using the value in `--max-pattern-to-display` (or the default, if not provided) and the cancellation token, and awaits the returned task.
+ Unless `--no-stats` was specified on the command line, the application calls the `PrintStatsAsync` method with the cancellation token, and awaits the returned task.
+ The `Converter` instance is disposed.
+ The application exits with exit code `0`.

## Miscellaneous

### Help

The `--help` command line option displays help using the default behavior from the `McMaster.Extensions.CommandLineUtils` package.

### Assembly Version

When the application tries to obtain the version number of the assembly associated with the documentation file, it does so as follows:
+ The application looks for the assembly corresponding to the documentation file in the same directory. This is the file with the same name but with the `.dll` extension.
+ It uses the `AssemblyName.GetAssemblyName` method on that file, and gets the `Version` member of the result.
+ The version is converted to a string, using `Version.ToString()`.
+ If any error occurs, or the version is `null`, the returned version is the empty string.

### Cancellation

The user can cancel the operation by pressing Ctrl+C:
+ The first Ctrl+C does not terminate the process. It requests cancellation of the cancellation token that the application passes to `ConvertAsync`, `PrintPatternsAsync` and `PrintStatsAsync`, and the application then exits as described below.
+ A second Ctrl+C is not intercepted: it terminates the process immediately, as it would without this feature. Ctrl+Break is not intercepted either.
+ Only the library methods observe the cancellation. The other steps, such as checking files, opening streams and writing the code contract file, are not interrupted and complete as specified in the [Calling The Library](#calling-the-library) section.

When one of the library methods throws `OperationCanceledException`, or an exception derived from it, and cancellation was requested:
+ The error `Operation canceled.` is reported. The exception message and stack trace are not printed.
+ If the method is `ConvertAsync`, the application closes the documentation file stream and disposes of the code contract memory stream, and the code contract file is not modified.
+ If the method is `PrintPatternsAsync` or `PrintStatsAsync`, the code contract file has already been updated, and the remaining steps that print patterns or stats are skipped.
+ The `Converter` instance is disposed.
+ The application exits with code `Canceled`.

An `OperationCanceledException` thrown while cancellation was not requested is handled like any other exception.

### Code Contract File Format

The code contract file is a JSON document, called the envelope, that holds the serialized code contract and the version of the file format. The library only handles the serialized code contract: the application removes the envelope before calling the library, and adds it back when writing the result.

The envelope is a JSON object with exactly two properties, with case-sensitive names:
+ `FormatVersion`: a string, the version of the file format. The current and only supported version is `1.0`. It is compared to `1.0` using an ordinal comparison.
+ `Contract`: a JSON object, the code contract serialized as specified in [the data model specification][data-model-spec].

For example, with the serialized code contract elided:

```
{
  "FormatVersion": "1.0",
  "Contract": { ... }
}
```

When reading an envelope:
+ The content is UTF-8 encoded. A UTF-8 byte order mark at the beginning of the content is accepted and ignored.
+ The content is not a valid envelope if it is not valid JSON as defined by RFC 8259 (comments, trailing commas and any content after the envelope are not allowed), if it is not a JSON object, if `FormatVersion` is missing or not a string, if `Contract` is missing or not a JSON object, if a property appears more than once, or if the object has any other property. The order of the two properties does not matter.
+ The format version is checked only when the content is a valid envelope.
+ The value of `Contract` is extracted as the original bytes of the file, without being deserialized and serialized again.

When writing an envelope:
+ The content is UTF-8 encoded, without a byte order mark.
+ The envelope is indented with two spaces, and the file does not end with a new line.
+ `FormatVersion` is written first, with the value `1.0`, then `Contract`.
+ When updating an existing code contract file, the value of `Contract` is the serialized code contract, copied verbatim, without being deserialized and serialized again. Its own indentation is therefore the one chosen by the library.

A future version of the application that changes the file format will use a different format version, and specify which previous versions it accepts.

## Features that may be considered in the future

If developers have room to make some design choices, they can use this section as a guideline. Features described below are not to be available in the current version of the ADPT command line application.

### Multi-file mode

Instead of providing paths to files, there could be command line options to specify folders and whether to process subfolders recursively. The code contract file would then have the same name as the documentation file, but with the `.json` extension instead of `.xml`, and be read / created in a single directory (contrary to documentation files that can come from a tree of directories).

Opening streams, converting, closing streams and writing back the modified code contract would then be handled in a loop.

### Multi-threaded mode

In multi-file mode the loop to process files could launch several threads to perform multiple conversions in parallel. The application would wait for all threads to finish before it displays the patterns and stats.

### Dotnet tool

Instead of being a standalone EXE file, the application could be packaged as a dotnet tool, to be started with `adpt <options>` when installed as a global tool, or `dotnet adpt <options>` when installed as a local tool.

[data-model-spec]: https://github.com/C-Sharp-V/DataModel/blob/master/Doc/DataModel-Specification.md
[adpt-core-spec]: https://github.com/C-Sharp-V/AdptCore/blob/master/Doc/ADPT-CoreLibrary-Specifications.md