# Assembly Documentation Parser Tool

The ADPT is an application that reads and parses the documentation of .NET assemblies to extract relevant information about what methods, constructors and properties expect as input parameters. This information is obtained by parsing the `<param>` and `<exception>` documentation tags, and three custom tags: `<precondition>`, `<postcondition>` and `<nothrow>`. The purpose is to guess the method's code contract — the method's preconditions in particular, and whether it throws exceptions other than those of its preconditions.

The result is merged in a code contract file that contains more information about contracts for each method and property, to update their precondition and postcondition sections.

## Setup

Install the tool with `dotnet`:

```text
dotnet tool install -g C-Sharp-V.AdptCommand
```

You can then invoke the tool using the following command: `adpt`.
