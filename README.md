# Assembly Documentation Parser Tool

The ADPT is an application that reads and parses the documentation of .NET assemblies to extract relevant information about what methods expect as input parameters. This information is obtained by parsing the `<param>` and `<exception>` documentation tags. The purpose is to guess the method's code contract -- the method's preconditions in particular.

The result is merged in a code contract file that contains more information about contracts for each methods, to update their precondition sections.
