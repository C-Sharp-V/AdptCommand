namespace CSharpV.Adpt.Command;

using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using CSharpV.Models;

/// <summary>
/// Reads and writes the envelope of a code contract file, which holds the serialized code contract and the version of the file format.
/// </summary>
internal static class ContractEnvelope
{
    /// <summary>
    /// The current version of the file format, written in every envelope.
    /// </summary>
    internal const string CurrentFormatVersion = "2.1";

    /// <summary>
    /// The previous version of the file format, still accepted when reading an envelope.
    /// </summary>
    internal const string PreviousFormatVersion = "2.0";

    /// <summary>
    /// Checks whether a format version read from an envelope is supported.
    /// </summary>
    /// <param name="formatVersion">The format version.</param>
    /// <returns><see langword="true"/> if <paramref name="formatVersion"/> is the current or the previous format version, using an ordinal comparison; otherwise, <see langword="false"/>.</returns>
    internal static bool IsSupportedFormatVersion(string formatVersion)
        => string.Equals(formatVersion, CurrentFormatVersion, StringComparison.Ordinal) ||
           string.Equals(formatVersion, PreviousFormatVersion, StringComparison.Ordinal);

    /// <summary>
    /// Reads an envelope.
    /// </summary>
    /// <param name="content">The content of the code contract file, with or without a UTF-8 byte order mark.</param>
    /// <param name="formatVersion">The format version read from the envelope, not checked, if the content is a valid envelope.</param>
    /// <param name="contract">The original bytes of the serialized code contract, if the content is a valid envelope.</param>
    /// <returns><see langword="true"/> if the content is a valid envelope; otherwise, <see langword="false"/>.</returns>
    internal static bool TryRead(ReadOnlySpan<byte> content, out string formatVersion, out byte[] contract)
    {
        ReadOnlySpan<byte> Json = content.StartsWith(Utf8ByteOrderMark) ? content[Utf8ByteOrderMark.Length..] : content;

        try
        {
            return TryReadEnvelope(Json, out formatVersion, out contract);
        }
        catch (JsonException)
        {
            formatVersion = string.Empty;
            contract = [];
            return false;
        }
    }

    /// <summary>
    /// Writes an envelope with the current format version, and a code contract serialized into the same writer.
    /// </summary>
    /// <param name="stream">The stream that receives the envelope.</param>
    /// <param name="contract">The code contract.</param>
    internal static void Write(Stream stream, AssemblyContract contract)
    {
        using Utf8JsonWriter Writer = CreateWriter(stream);

        WriteStart(Writer);
        JsonSerializer.Serialize(Writer, contract, DataModelJsonContext.Default.AssemblyContract);
        WriteEnd(Writer);
    }

    /// <summary>
    /// Writes an envelope with the current format version, and a serialized code contract copied verbatim.
    /// </summary>
    /// <param name="stream">The stream that receives the envelope.</param>
    /// <param name="contract">The serialized code contract.</param>
    internal static void Write(Stream stream, ReadOnlySpan<byte> contract)
    {
        using Utf8JsonWriter Writer = CreateWriter(stream);

        WriteStart(Writer);
        Writer.WriteRawValue(contract);
        WriteEnd(Writer);
    }

    private static bool TryReadEnvelope(ReadOnlySpan<byte> json, out string formatVersion, out byte[] contract)
    {
        Utf8JsonReader Reader = new(json);

        bool IsStartObject = Reader.Read() & Reader.TokenType == JsonTokenType.StartObject;
        if (IsStartObject)
        {
            string? FoundVersion = null;
            byte[]? FoundContract = null;

            TryReadProperties(ref Reader, json, ref FoundVersion, ref FoundContract);

            if (!Reader.Read() && FoundVersion is not null && FoundContract is not null)
            {
                formatVersion = FoundVersion;
                contract = FoundContract;
                return true;
            }
        }

        formatVersion = string.Empty;
        contract = [];
        return false;
    }

    private static void TryReadProperties(ref Utf8JsonReader reader, ReadOnlySpan<byte> json, ref string? formatVersion, ref byte[]? contract)
    {
        ReadToken(ref reader);

        while (reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals(FormatVersionName))
            {
                if (formatVersion is not null || !ReadValue(ref reader, JsonTokenType.String))
                    return;

                string? Value = reader.GetString();
                Debug.Assert(Value is not null, "GetString returns null only for a null token, and the token was checked to be a string.");

                formatVersion = Value;
            }
            else if (reader.ValueTextEquals(ContractName))
            {
                if (contract is not null || !ReadValue(ref reader, JsonTokenType.StartObject))
                    return;

                int Start = (int)reader.TokenStartIndex;
                reader.Skip();
                contract = json[Start..(int)reader.BytesConsumed].ToArray();
            }

            ReadToken(ref reader);
        }
    }

    private static bool ReadValue(ref Utf8JsonReader reader, JsonTokenType expectedType)
    {
        ReadToken(ref reader);
        return reader.TokenType == expectedType;
    }

    private static void ReadToken(ref Utf8JsonReader reader)
    {
        bool HasToken = reader.Read();
        Debug.Assert(HasToken, "Inside an object, Read throws a JsonException at the end of the input instead of returning false, because the reader is given the final block.");
    }

    private static Utf8JsonWriter CreateWriter(Stream stream)
        => new(stream, new JsonWriterOptions { Indented = true });

    private static void WriteStart(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteString(FormatVersionName, CurrentFormatVersion);
        writer.WritePropertyName(ContractName);
    }

    private static void WriteEnd(Utf8JsonWriter writer)
        => writer.WriteEndObject();

    private static ReadOnlySpan<byte> Utf8ByteOrderMark => [0xEF, 0xBB, 0xBF];

    private static ReadOnlySpan<byte> FormatVersionName => "FormatVersion"u8;

    private static ReadOnlySpan<byte> ContractName => "Contract"u8;
}
