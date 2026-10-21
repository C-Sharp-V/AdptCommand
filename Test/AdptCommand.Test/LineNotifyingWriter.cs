namespace CSharpV.Adpt.Command.Test;

using System;
using System.Globalization;
using System.IO;

internal sealed class LineNotifyingWriter(Action<string> lineWritten) : StringWriter(CultureInfo.InvariantCulture)
{
    public override void WriteLine(string? value)
    {
        base.WriteLine(value);
        lineWritten(value ?? string.Empty);
    }
}
