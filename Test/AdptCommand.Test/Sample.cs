namespace CSharpV.Adpt.Command.Test;

using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CSharpV.Models;

internal static class Sample
{
    public const string AssemblyName = "TestAssembly";
    public const string DocumentationFileName = $"{AssemblyName}.xml";
    public const string AssemblyFileName = $"{AssemblyName}.dll";
    public const string ContractFileName = $"{AssemblyName}.json";
    public const string FormatVersion = "2.1";
    public const string PreviousFormatVersion = "2.0";
    public const string ValidDocumentation = $"""<?xml version="1.0"?><doc><assembly><name>{AssemblyName}</name></assembly><members></members></doc>""";
    public const string NoAssemblyNameDocumentation = """<?xml version="1.0"?><doc><assembly></assembly><members></members></doc>""";
    public const string NotXmlDocumentation = "This is not XML.";
    public const string NoAssemblyNameError = "The <assembly> element must contain exactly one <name> element, with a name and no child element.";
    public const string EmptyContract = $$"""{"Hash":"","Name":"{{AssemblyName}}","Version":"","Namespaces":[]}""";
    public const string ValidEnvelope = $$"""{"FormatVersion":"{{FormatVersion}}","Contract":{{EmptyContract}}}""";

    public static UTF8Encoding Utf8NoBom { get; } = new(encoderShouldEmitUTF8Identifier: false);

    public static string[] EmptyStats { get; } =
    [
        "Number of methods: 0.",
        "Number of properties: 0.",
        "Number of patterns converted: 0.",
        "Number of patterns not converted: 0.",
        "Number of methods for which at least one pattern was converted: 0.",
        "Number of methods for which all patterns were converted: 0.",
    ];

    public static string ApplicationVersion => typeof(Program).Assembly.GetName().Version?.ToString() ?? string.Empty;

    public static string Wrap(string contract)
        => $$"""{"FormatVersion":"{{FormatVersion}}","Contract":{{contract}}}""";

    public static string Lines(params IEnumerable<string> lines)
        => string.Concat(lines.Select(p => $"{p}{Environment.NewLine}"));

    public static void CopyApplicationAssembly(TestFolder folder, string fileName)
        => File.Copy(typeof(Program).Assembly.Location, folder.GetPath(fileName));

    public static string ComputeHash(byte[] content)
        => Base64Url.EncodeToString(SHA256.HashData(content));

    public static string ReadFormatVersion(string envelope)
    {
        using JsonDocument Document = JsonDocument.Parse(envelope);
        return Document.RootElement.GetProperty("FormatVersion").GetString() ?? string.Empty;
    }

    public static string ReadContractText(string envelope)
    {
        using JsonDocument Document = JsonDocument.Parse(envelope);
        return Document.RootElement.GetProperty("Contract").GetRawText();
    }

    public static AssemblyContract ReadContract(string envelope)
        => JsonSerializer.Deserialize(ReadContractText(envelope), DataModelJsonContext.Default.AssemblyContract) ?? AssemblyContract.Empty;

    public static string SerializeContract(AssemblyContract contract)
        => JsonSerializer.Serialize(contract, DataModelJsonContext.Default.AssemblyContract);
}
