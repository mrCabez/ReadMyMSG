using ReadMyMsg.Tools;

var check = args.Contains("--check");
var root = FindRoot(AppContext.BaseDirectory) ?? FindRoot(Environment.CurrentDirectory)
           ?? throw new InvalidOperationException("ReadMyMSG.slnx not found: run from inside the repository.");
var src = Path.Combine(root, "src");
var locales = Path.Combine(src, "ReadMyMsg.Core", "Locales");
var potPath = Path.Combine(locales, "readmymsg.pot");

var entries = StringExtractor.Extract(src);
var current = File.Exists(potPath) ? File.ReadAllText(potPath).Replace("\r\n", "\n") : "";
PoWriter.KeepNotes(entries, current);
var pot = PoWriter.WritePot(entries);
if (check)
{
    if (current == pot)
    {
        Console.WriteLine($"Template up to date: {entries.Count} texts.");
        return 0;
    }
    Console.Error.WriteLine("The translation template is out of date: run  dotnet run --project tools/UpdatePot");
    return 1;
}

Directory.CreateDirectory(locales);
File.WriteAllText(potPath, pot);
Console.WriteLine($"{Path.GetRelativePath(root, potPath)}: {entries.Count} texts");
foreach (var po in Directory.GetFiles(locales, "*.po").Order(StringComparer.Ordinal))
{
    File.WriteAllText(po, PoWriter.Merge(File.ReadAllText(po), entries));
    Console.WriteLine($"{Path.GetRelativePath(root, po)}: merged");
}
return 0;

static string? FindRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "ReadMyMSG.slnx"))) return dir.FullName;
    return null;
}
