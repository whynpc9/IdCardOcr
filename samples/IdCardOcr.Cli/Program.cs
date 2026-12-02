using System.Diagnostics;
using System.Text;
using IdCardOcr;
using IdCardOcr.Models;

Console.OutputEncoding = Encoding.UTF8;
bool small = args.Contains("--small");
bool hybrid = args.Contains("--hybrid");
string[] files = [.. args.Where(a => !a.StartsWith("--", StringComparison.Ordinal))];
if (files.Length == 0 || (small && hybrid))
{
    Console.Error.WriteLine("usage: idcard-ocr [--small | --hybrid] <image>...");
    return 2;
}

IdCardOcrModel model = hybrid ? IdCardOcrModel.Combine(TinyModel.Default, SmallModel.Default)
    : small ? SmallModel.Default : TinyModel.Default;
var load = Stopwatch.StartNew();
using var reader = new IdCardReader(model);
Console.WriteLine($"model: {model.Name}, loaded in {load.ElapsedMilliseconds} ms");

foreach (string file in files)
{
    IdCardOcrResult r = reader.ReadFile(file);
    Console.WriteLine($"\n== {Path.GetFileName(file)}  side={r.Side}  {r.Elapsed.TotalMilliseconds:F0} ms");
    foreach (TextLine line in r.Lines) Console.WriteLine($"  {line.Confidence:F3}  {line.Text}");
    if (r.Front is { } f) Console.WriteLine($"  -> {f}");
    if (r.Back is { } b) Console.WriteLine($"  -> {b}");
}
return 0;
