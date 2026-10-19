namespace CSharpV.Adpt.Command.Test;

using System.IO;

internal static class TestDataLoader
{
    public const string RealisticDocumentation = "Realistic.xml";
    public const string RealisticContract = "Realistic.contract.json";
    public const string RealisticExpected = "Realistic.expected.json";
    public const string ExtensionsDocumentation = "Extensions.xml";
    public const string ExtensionsExpected = "Extensions.expected.json";

    public static string LoadText(string name)
    {
        using Stream Resource = typeof(TestDataLoader).Assembly.GetManifestResourceStream($"TestData.{name}")
                                ?? throw new FileNotFoundException($"Embedded test data '{name}' not found.", name);
        using StreamReader Reader = new(Resource, Sample.Utf8NoBom);

        return Reader.ReadToEnd();
    }
}
