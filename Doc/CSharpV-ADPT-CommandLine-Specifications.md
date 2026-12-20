# Assembly Documentation Parser Tool - Command Line Application - Specifications

This is the specification document for the command line application that is part of the Assembly Documentation Parser Tool (ADPT).

## Summary

This section is informative only. It provides some context.

The command line application is a console application for the x64 platforms supported by .NET 10 (Windows, Linux and macOS), distributed as a dotnet tool, and contains the minimum code that is necessary to let a user execute operations with the ADPT in a shell, or from other programs, using the ADPT library. That is, the command line tool is just an interface to the library.

## Architecture

The command line application uses the `McMaster.Extensions.CommandLineUtils` package to parse the command line arguments.

It also imports the ADPT library as a package, and once the arguments have been decoded, calls the library to perform the requested operations. The ADPT library references the ADPT pattern library, specified in [this document][adpt-pattern-spec], as a package dependency: the application uses it to load the pattern list, without importing it explicitly.

The application is distributed as a dotnet tool, see the [Packaging](#packaging) section. It can handle only one documentation file at a time, and performs each operation sequentially: it never makes concurrent calls to the library.

All classes representing objects manipulated by the ADPT are imported from the data model package, specified in [this document][data-model-spec].

The application uses version 8.0 of the library, whose API can be found in [the ADPT core library specification][adpt-core-spec], and version 1.0 of the pattern library, whose API can be found in [the ADPT pattern library specification][adpt-pattern-spec]. Since version 4.0, the library uses no list of known patterns unless the application gives one, see the [Pattern List](#pattern-list) section. Patterns are also independent of the position of the parameters in the method, and the messages sent by `PrintPatternsAsync` print them in canonical form: the same sentence written for different parameters is printed and counted as a single pattern.

Version 4.2 of the library supports the `<nothrow>` documentation element, which declares that a method throws no exception other than those of its preconditions, and sets the `NoThrow` member of its method contract (the `ThrowBehavior` member since version 7.0 of the library). The application needs no specific code for it: an invalid `<nothrow>` element, or one that contradicts the documentation or the code contract of its method, is a conversion error reported by the library like any other.

Version 5.0 of the library adds support for constructors, properties and indexers: the conditions of a primary constructor are converted from its method member, and the contracts of properties and indexers are written to the `Properties` member of each type contract, with one contract per accessor. It uses version 3.0 of the data model. The application needs no specific code for most of these changes, but some of them are visible to the user:
+ A property whose signature is not supported is skipped, and the library sends a message with `LogLevel.Warning`, as for a method. Like any other warning, it is not printed if `--quiet-warnings` is set.
+ The messages sent by `PrintStatsAsync` include a new one, `Number of properties`, printed after `Number of methods`, see the [Calling The Library](#calling-the-library) section.
+ The `DisplayAlteredMethods` member of the converter options is renamed `DisplayAlteredMembers`, and its messages also cover properties. The option that sets it is therefore named `--display-altered-members`, see the [Command Line Options](#command-line-options) section. It replaces `--display-altered-methods`, which is no longer accepted.
+ The code contract follows version 3.0 of the data model. The format of the code contract file therefore changes to version `2.0`, see the [Code Contract File Format](#code-contract-file-format) section. Version `1.0`, written by previous versions of the application, is abandoned: a file with this version is rejected, and its code contract must be migrated, or the file deleted so that a new one is created.

Version 5.1 of the library skips the methods and properties whose declaring type is not documented, and the marker types of extension blocks declared in a static class that is not documented, instead of reporting an error. It sends a message with `LogLevel.Warning` for each of them, which, like any other warning, is not printed if `--quiet-warnings` is set. The other members of the documentation file are converted, and the code contract of an undocumented type is kept unchanged, with the contracts of its skipped members. The application needs no specific code for this change: a documentation file that version 5.0 of the library converted is converted with the same result, and one that failed only because of an undocumented declaring type is now converted.

Version 6.0 of the library adds support for type invariants: the `<invariant>` elements of a type are converted to the `Invariants` member of its type contract. It uses version 4.0 of the data model. The application needs no specific code for most of these changes: an invalid `<invariant>` element is a conversion error reported by the library like any other. Some of them are visible to the user:
+ The `DisplayAlteredMembers` member of the converter options is renamed `DisplayAlteredContracts`, and its messages also cover types whose contract is added or whose invariants change, in the form `<namespace>.<type>.`. The option that sets it is therefore named `--display-altered-contracts`, see the [Command Line Options](#command-line-options) section. It replaces `--display-altered-members`, which is no longer accepted.
+ The code contract follows version 4.0 of the data model. The format of the code contract file therefore changes to version `2.1`, see the [Code Contract File Format](#code-contract-file-format) section. Version `2.0`, written by previous versions of the application, is still accepted until version 7.0 of the library: its code contract is deserialized by the library with no invariants, and the file is written back with version `2.1`.

Version 7.0 of the library accepts an `<inheritdoc>` element together with explicit contract elements, such as `<exception>`: the contract obtained from them completes the inherited contract. It uses version 7.0 of the data model, in which the `NoThrow` member of a member contract is replaced by `ThrowBehavior`. The application needs no specific code for the conversion itself, but the code contract file is affected:
+ The code contract follows version 7.0 of the data model. The format of the code contract file therefore changes to version `3.0`, see the [Code Contract File Format](#code-contract-file-format) section. Versions `2.0` and `2.1`, written by previous versions of the application, are abandoned: a file with one of these versions is rejected, and its code contract must be migrated, or the file deleted so that a new one is created. They are not accepted as is, since version 7.0 of the data model ignores their `NoThrow` members: a value set to `true` by hand would be silently lost.

Version 8.0 of the library moves the pattern lists to the pattern library, a separate package that the library references. The `PatternFile` and `PatternList` classes are now in the `CSharpV.Adpt.Pattern` namespace, with the same members and behavior. The pattern library also provides the default list, which the application embedded until then: the application now uses the default list of the pattern library, see the [Pattern List](#pattern-list) section. This list has the same entries as the one the application embedded, so the result of a conversion does not change, with or without `--patterns`.

The `Converter` instance (from the library) used to perform the conversion is an `IDisposable` object and must be disposed before the application exits.

### Packaging

The application is packaged as a dotnet tool, with `dotnet pack`, in two variants:

| Variant | Package ID | Built from | Command name |
| ------- | ---------- | ---------- | ------------ |
| Release | `C-Sharp-V.AdptCommand` | the `Release\|x64` configuration | `adpt` |
| Debug | `C-Sharp-V.AdptCommand-Debug` | the `Debug\|x64` configuration | `adpt-debug` |

Both variants are RID-specific tools for the x64 runtime identifiers supported by .NET 10: `win-x64`, `linux-x64`, `linux-musl-x64` and `osx-x64`. The ADPT library and data model assemblies are built for x64 only, so the arm64 runtime identifiers are not supported. Installing the tool on another platform, such as `linux-arm64`, fails, with a message from the .NET SDK that the platform is not supported. Each variant is therefore made of five packages, which are published together:
+ The package with the ID given above, which only declares the command name and the package to use for each supported platform.
+ One package for each runtime identifier, whose ID is the ID given above followed by a dot and the runtime identifier, such as `C-Sharp-V.AdptCommand.win-x64` or `C-Sharp-V.AdptCommand.linux-x64`. Each one contains the application and the assemblies it uses: those of the release variants of the ADPT library, ADPT pattern library and data model packages for the release variant, and those of their debug variants for the debug variant.

The release variant embeds the debugging information in the assembly of the application, so that the stack traces printed for an exception during the conversion (see the [Calling The Library](#calling-the-library) section) include file names and line numbers for the methods of the application. The debug variant includes the debugging information files of the application and of the ADPT library, ADPT pattern library and data model assemblies, and its stack traces include file names and line numbers for the methods of all of them.

A variant is installed either as a global tool, with `dotnet tool install --global <package ID>`, or as a local tool of a directory tree, with `dotnet tool install <package ID>` in a directory that has a tool manifest (created with `dotnet new tool-manifest`). The release variant is then started with `adpt <arguments>` as a global tool, or `dotnet adpt <arguments>` as a local tool. The debug variant is started the same way, with `adpt-debug` instead of `adpt`. Since their command names differ, both variants can be installed side by side, globally or in the same tool manifest.

The arguments and options are the same in both variants, and are specified in the [Command Line Options](#command-line-options) section.

## Exit Codes

The exit code is non-zero if an error occurred, as specified in the table below.

| Name | Code | Reason |
| ---- | ---- | ------ |
| `InvalidCommandLine` | 1 | Errors reported by the `McMaster.Extensions.CommandLineUtils` package. |
| `NoDocumentationFile` | 2 | The documentation file doesn't exist. |
| `CannotCreateContractFile` | 3 | The code contract file doesn't exist and cannot be created. |
| `ContractInitFailed` | 4 | The code contract file was created but its default content could not be written. |
| `FileOpenError` | 5 | Either the documentation file or the code contract file could not be opened, or the code contract file could not be read. |
| `ConversionError` | 6 | An error occurred in the library during the conversion process. This includes errors reading the input streams. |
| `WriteContractError` | 7 | An error occurred writing the code contract after a successful conversion. |
| `InvalidContractFormat` | 8 | The code contract file does not follow the [code contract file format](#code-contract-file-format), or its format version is not supported. |
| `Canceled` | 9 | The user pressed Ctrl+C, see the [Cancellation](#cancellation) section. |
| `PatternFileError` | 10 | The pattern list could not be loaded: the pattern file given with `--patterns` could not be read, is not a valid pattern file, or contains invalid entries, see the [Pattern List](#pattern-list) section. |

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
+ `--display-altered-contracts` (shortcut: `-a`): if set, displays the namespace, class and member signature on the console for each method, property or indexer when its contract is added to or modified in the code contract file, and the namespace and class for each type when its contract is added or its invariants are modified.
+ `--quiet-errors` (shortcut: `-q`): if set, messages printed to `stderr` are not displayed. This applies only to error messages printed after the command line is parsed. An invalid command line, such as one with an unknown option, is reported whether `--quiet-errors` is set or not.
+ `--quiet-warnings` (shortcut: `-w`): if set, messages with `LogLevel.Warning` are not displayed, whether `--verbose` is set or not. Messages of other levels, patterns, stats and altered contracts are displayed as without this option.
+ `--patterns <path>` (no shortcut): the path to a pattern file. If set, the pattern list read from this file replaces the default list, see the [Pattern List](#pattern-list) section.

## Displaying Messages

The library sends messages with a `LogLevel` defined in the `Microsoft.Extensions.Logging.Abstractions` package.

Each message, whether sent by the library or by the application itself, is printed verbatim, without any prefix, followed by a new line.

Messages with `LogLevel` less than `LogLevel.Error` are printed to the `stdout` channel. If `--verbose` is *not* used, only messages for which `LogLevel` is equal to or greater than `LogLevel.Information` are printed. If `--quiet-warnings` is used, messages with `LogLevel.Warning` are not printed, whether `--verbose` is used or not.

Messages with `LogLevel` equal to or greater than `LogLevel.Error` are printed to the `stderr` channel. Note: if `--quiet-errors` is used, and the command line is valid (see `--quiet-errors`), no error message is printed and the user must rely on the exit code to know if an error occurred.

## Calling The Library

The application works as follows:

+ The pattern list is loaded, as specified in the [Pattern List](#pattern-list) section. This is done first, so that an invalid pattern file does not leave a new code contract file behind.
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
    - `DisplayAlteredContracts`: `true` if `--display-altered-contracts` is specified, `false` otherwise.
    - `JsonOptions`: `null`, to use the default options.
    - `Patterns`: the pattern list loaded in the first step.
    - `Culture` is not set: the application uses the default value, the current culture.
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
+ Unless `--no-stats` was specified on the command line, the application calls the `PrintStatsAsync` method with the cancellation token, and awaits the returned task. The stats include the number of methods and, since version 5.0 of the library, the number of properties, including indexers. The messages are printed as sent by the library, see the [Displaying Messages](#displaying-messages) section.
+ The `Converter` instance is disposed.
+ The application exits with exit code `0`.

## Miscellaneous

### Help

The `--help` command line option displays help using the default behavior from the `McMaster.Extensions.CommandLineUtils` package.

The command name shown in the help is the command name of the variant, see the [Packaging](#packaging) section: `adpt` for the release variant, and `adpt-debug` for the debug variant.

### Assembly Version

When the application tries to obtain the version number of the assembly associated with the documentation file, it does so as follows:
+ The application looks for the assembly corresponding to the documentation file in the same directory. This is the file with the same name but with the `.dll` extension. On platforms where file names are case-sensitive, such as Linux, the assembly is found only if its name has the same case as the name of the documentation file, and its extension is `.dll` in lowercase.
+ It uses the `AssemblyName.GetAssemblyName` method on that file, and gets the `Version` member of the result.
+ The version is converted to a string, using `Version.ToString()`.
+ If any error occurs, or the version is `null`, the returned version is the empty string.

### Cancellation

The user can cancel the operation by pressing Ctrl+C:
+ The first Ctrl+C does not terminate the process. It requests cancellation of the cancellation token that the application passes to `PatternFile.LoadAsync`, `ConvertAsync`, `PrintPatternsAsync` and `PrintStatsAsync`, and the application then exits as described below.
+ A second Ctrl+C is not intercepted: it terminates the process immediately, as it would without this feature. Ctrl+Break is not intercepted either.
+ Only the library methods observe the cancellation. The other steps, such as checking files, opening streams and writing the code contract file, are not interrupted and complete as specified in the [Calling The Library](#calling-the-library) section.

When one of the library methods throws `OperationCanceledException`, or an exception derived from it, and cancellation was requested:
+ The error `Operation canceled.` is reported. The exception message and stack trace are not printed.
+ If the method is `PatternFile.LoadAsync`, the pattern file, if any, has already been closed, and no other file has been opened or created.
+ If the method is `ConvertAsync`, the application closes the documentation file stream and disposes of the code contract memory stream, and the code contract file is not modified.
+ If the method is `PrintPatternsAsync` or `PrintStatsAsync`, the code contract file has already been updated, and the remaining steps that print patterns or stats are skipped.
+ The `Converter` instance, if it was created, is disposed.
+ The application exits with code `Canceled`.

An `OperationCanceledException` thrown while cancellation was not requested is handled like any other exception.

### Code Contract File Format

The code contract file is a JSON document, called the envelope, that holds the serialized code contract and the version of the file format. The library only handles the serialized code contract: the application removes the envelope before calling the library, and adds it back when writing the result.

The envelope is a JSON object with exactly two properties, with case-sensitive names:
+ `FormatVersion`: a string, the version of the file format. The current version, and the only supported one, is `3.0`. It is compared to it using an ordinal comparison.
+ `Contract`: a JSON object, the code contract serialized as specified in version 7.0 of [the data model specification][data-model-spec].

For example, with the serialized code contract elided:

```
{
  "FormatVersion": "3.0",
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
+ `FormatVersion` is written first, with the value `3.0`, then `Contract`.
+ When updating an existing code contract file, the value of `Contract` is the serialized code contract, copied verbatim, without being deserialized and serialized again. Its own indentation is therefore the one chosen by the library.

Version `1.0` of the format, written by the versions of the application that used version 4.2 of the library or earlier, held a code contract that follows version 2.0 of the data model. It is abandoned and not accepted: a file with format version `1.0` is rejected with the error for an unsupported format version, and exit code `InvalidContractFormat`. The application does not migrate it.

Version `2.0` of the format, written by the versions of the application that used version 5.0 or 5.1 of the library, holds a code contract that follows version 3.0 of the data model. Version `2.1`, written by the versions that used version 6.0 of the library, holds a code contract that follows version 4.0 of the data model. Both are abandoned and not accepted: a file with format version `2.0` or `2.1` is rejected with the error for an unsupported format version, and exit code `InvalidContractFormat`. The application does not migrate them. Version 7.0 of the data model would deserialize their code contract, but would silently lose every `NoThrow` member set to `true`, including those written by hand, which the library cannot generate again.

To migrate a file with format version `2.0` or `2.1`, set `FormatVersion` to `3.0`, and in each member contract, replace `"NoThrow": true` with `"ThrowBehavior": "NoThrow"`, and remove `"NoThrow": false`. A file with format version `2.0` has no type invariants, which is valid in version `3.0`. A `NoThrow` member left in a file with format version `3.0` is not an error: it is ignored when the library deserializes the code contract, and is no longer in the file once it is written back. Only a `NoThrow` member set to `true` that is not migrated loses information.

A future version of the application that changes the file format will use a different format version, and specify which previous versions it accepts.

### Pattern List

The library converts an exception to a precondition only if its description matches a known pattern, from the pattern list given in `ConverterOptions.Patterns`. The application provides this list, either the default list of the pattern library or a list read from the file given with `--patterns`, a pattern file in the format specified in the [Pattern File Format][adpt-pattern-spec-pattern-file] section of the pattern library specification.

The default list is specified in the [Default List][adpt-pattern-spec-default-list] section of the pattern library specification. It includes the known patterns of version 3.0 of the library, renumbered in canonical form: with the default list, every exception converted by the versions of the application that used version 3.0 of the library is converted to the same condition. Since a user file has the same format, the default list can be improved in a future version of the pattern library, from a file provided by a user.

If `--patterns` is set, the list is loaded from that file, and the default list is not loaded:
+ The file is opened with read, shared access, its content is read in full, and the file is closed. If an error occurred opening or reading the file, the error `Unable to open file '{0}'.`, where `{0}` is the path given with `--patterns`, is reported and the application exits with code `PatternFileError`.
+ The application copies the content to a memory stream, calls `PatternFile.LoadAsync` with this stream and the cancellation token (see the [Cancellation](#cancellation) section), and awaits the returned task. If cancellation was requested and the method throws `OperationCanceledException`, or an exception derived from it, the operation is canceled as specified in the [Cancellation](#cancellation) section. If the method throws `JsonException`, the error `File '{0}' is not a valid pattern file: {1}`, where `{0}` is the path and `{1}` is the exception message, is reported and the application exits with code `PatternFileError`.
+ The application calls `PatternList.TryCreate` with the loaded content and a callback that reports each problem, verbatim, as an error. If the method returns `false`, the error `File '{0}' contains invalid patterns.`, where `{0}` is the path, is reported after the problems, and the application exits with code `PatternFileError`.

Otherwise, the application uses `PatternList.Default`, the default list of the pattern library. Reading this property never fails, and does not observe the cancellation token: the default list is part of the pattern library, and is read in a time short enough not to need it.

The loaded `PatternList` object is given to the converter in `ConverterOptions.Patterns`.

## Features that may be considered in the future

If developers have room to make some design choices, they can use this section as a guideline. Features described below are not to be available in the current version of the ADPT command line application.

### Multi-file mode

Instead of providing paths to files, there could be command line options to specify folders and whether to process subfolders recursively. The code contract file would then have the same name as the documentation file, but with the `.json` extension instead of `.xml`, and be read / created in a single directory (contrary to documentation files that can come from a tree of directories).

Opening streams, converting, closing streams and writing back the modified code contract would then be handled in a loop.

### Multi-threaded mode

In multi-file mode the loop to process files could launch several threads to perform multiple conversions in parallel. The application would wait for all threads to finish before it displays the patterns and stats.

[data-model-spec]: https://github.com/C-Sharp-V/DataModel/blob/master/Doc/DataModel-Specification.md
[adpt-core-spec]: https://github.com/C-Sharp-V/AdptCore/blob/master/Doc/ADPT-CoreLibrary-Specifications.md
[adpt-pattern-spec]: https://github.com/C-Sharp-V/AdptPattern/blob/master/Doc/ADPT-PatternLibrary-Specifications.md
[adpt-pattern-spec-pattern-file]: https://github.com/C-Sharp-V/AdptPattern/blob/master/Doc/ADPT-PatternLibrary-Specifications.md#pattern-file-format
[adpt-pattern-spec-default-list]: https://github.com/C-Sharp-V/AdptPattern/blob/master/Doc/ADPT-PatternLibrary-Specifications.md#default-list