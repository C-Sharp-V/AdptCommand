# Assembly Documentation Parser Tool

[![Build status](https://ci.appveyor.com/api/projects/status/qeoabfx7evquny16?svg=true)](https://ci.appveyor.com/project/dlebansais/adptcommand)
[![codecov](https://codecov.io/gh/C-Sharp-V/AdptCommand/graph/badge.svg?token=GC5RP1ESAF)](https://codecov.io/gh/C-Sharp-V/AdptCommand)
[![CodeFactor](https://www.codefactor.io/repository/github/c-sharp-v/adptcommand/badge)](https://www.codefactor.io/repository/github/c-sharp-v/adptcommand)
[![Mutation testing badge](https://img.shields.io/endpoint?style=flat&url=https%3A%2F%2Fbadge-api.stryker-mutator.io%2Fgithub.com%2FC-Sharp-V%2FAdptCommand%2Fmaster)](https://dashboard.stryker-mutator.io/reports/github.com/C-Sharp-V/AdptCommand/master)
[![NuGet](https://img.shields.io/nuget/v/C-Sharp-V.AdptCommand.svg)](https://www.nuget.org/packages/C-Sharp-V.AdptCommand)

The ADPT is an application that reads and parses the documentation of .NET assemblies to extract relevant information about what methods, constructors and properties expect as input parameters. This information is obtained by parsing the `<param>` and `<exception>` documentation tags, and three custom tags: `<precondition>`, `<postcondition>` and `<nothrow>`. The purpose is to guess the method's code contract — the method's preconditions in particular, and whether it throws exceptions other than those of its preconditions.

The result is merged in a code contract file that contains more information about contracts for each method and property, to update their precondition and postcondition sections.

## Setup

Install the tool with `dotnet`:

```text
dotnet tool install -g C-Sharp-V.AdptCommand
```

You can then invoke the tool using the following command: `adpt`.

```text
Usage: adpt [options] <documentation> <contract>

Arguments:
  documentation                   The path to the documentation file.
  contract                        The path to the code contract file, created if it doesn't exist.

Options:
  -?|-h|--help                    Show help information.
  -v|--verbose                    Prints messages of all levels.
  --max-pattern-to-display        The maximum number of patterns to display.
                                  Default value is: 10.
  -n|--no-stats                   Disables the display of stats.
  -a|--display-altered-contracts  Displays each type, method, property or indexer whose contract is added to or modified
                                  in the code contract file.
  -q|--quiet-errors               Does not display error messages.
  -w|--quiet-warnings             Does not display warning messages.
  --patterns <path>               The path to a pattern file that replaces the default list of patterns.
```
