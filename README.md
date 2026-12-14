# Assembly Documentation Parser Tool

[![Build status](https://ci.appveyor.com/api/projects/status/qeoabfx7evquny16?svg=true)](https://ci.appveyor.com/project/dlebansais/adptcommand)
[![codecov](https://codecov.io/gh/C-Sharp-V/AdptCommand/graph/badge.svg?token=GC5RP1ESAF)](https://codecov.io/gh/C-Sharp-V/AdptCommand)
[![CodeFactor](https://www.codefactor.io/repository/github/c-sharp-v/adptcommand/badge)](https://www.codefactor.io/repository/github/c-sharp-v/adptcommand)
[![Mutation testing badge](https://img.shields.io/endpoint?style=flat&url=https%3A%2F%2Fbadge-api.stryker-mutator.io%2Fgithub.com%2FC-Sharp-V%2FAdptCommand%2Fmaster)](https://dashboard.stryker-mutator.io/reports/github.com/C-Sharp-V/AdptCommand/master)
[![NuGet](https://img.shields.io/nuget/v/C-Sharp-V.AdptCommand.svg)](https://www.nuget.org/packages/C-Sharp-V.AdptCommand)

The ADPT is an application that reads and parses the documentation of .NET assemblies to extract relevant information about what methods, constructors and properties expect as input parameters. This information is obtained by parsing the `<param>` and `<exception>` documentation tags, and three custom tags: `<precondition>`, `<postcondition>` and `<nothrow>`. The purpose is to guess the method's code contract — the method's preconditions in particular, and whether it throws exceptions other than those of its preconditions.

The result is merged in a code contract file that contains more information about contracts for each method and property, to update their precondition and postcondition sections.
