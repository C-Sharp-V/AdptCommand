namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

internal sealed class TestFolder : IDisposable
{
    #region Properties
    public string Root { get; } = CreateRoot();
    #endregion

    public string GetPath(string fileName)
        => Path.Combine(Root, fileName);

    public string WriteText(string fileName, string content)
    {
        string FilePath = GetPath(fileName);
        File.WriteAllText(FilePath, content, Sample.Utf8NoBom);
        return FilePath;
    }

    public string WriteBytes(string fileName, byte[] content)
    {
        string FilePath = GetPath(fileName);
        File.WriteAllBytes(FilePath, content);
        return FilePath;
    }

    public string ReadText(string fileName)
        => File.ReadAllText(GetPath(fileName), Sample.Utf8NoBom);

    public byte[] ReadBytes(string fileName)
        => File.ReadAllBytes(GetPath(fileName));

    public bool Exists(string fileName)
        => File.Exists(GetPath(fileName));

    public string[] GetFileNames()
    {
        List<string> NameList = [.. Directory.GetFiles(Root).Select(p => Path.GetFileName(p))];
        NameList.Sort(StringComparer.Ordinal);
        return [.. NameList];
    }

    public void Dispose()
    {
        foreach (string FilePath in Directory.GetFiles(Root, "*", SearchOption.AllDirectories))
            File.SetAttributes(FilePath, FileAttributes.Normal);

        Directory.Delete(Root, recursive: true);
    }

    private static string CreateRoot()
    {
        string RootPath = Path.Combine(Path.GetTempPath(), "AdptCommand.Test", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(RootPath);
        return RootPath;
    }
}
