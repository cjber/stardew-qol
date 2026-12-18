using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

public class NoSaveFilesTests
{
    // A Stardew save slot is a folder named <Farmer>_<id> holding a file of the same name and SaveGameInfo,
    // each with an optional _old backup beside it.
    private const long MaxScanBytes = 50L * 1024 * 1024;

    private static readonly Regex SlotName = new(@"^.+_\d+$");

    [Fact]
    public void NoGameSaveIsTracked()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, ".git")) && !Directory.Exists(Path.Combine(root, ".git")))
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("repository root not found");

        using Process git = Process.Start(new ProcessStartInfo("git", "-c core.quotePath=false ls-files -z")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        string[] tracked = git.StandardOutput.ReadToEnd().Split('\0', StringSplitOptions.RemoveEmptyEntries);
        string error = git.StandardError.ReadToEnd();
        git.WaitForExit();

        Assert.True(git.ExitCode == 0, $"git ls-files failed: {error}");
        Assert.NotEmpty(tracked);
        Assert.DoesNotContain(tracked, IsSaveFile);

        // A renamed save is still a save: look at the start of every reasonably small tracked file.
        string[] saves = tracked.Where(path => HasSaveXmlRoot(Path.Combine(root, path))).ToArray();
        Assert.Empty(saves);
    }

    [Theory]
    [InlineData("<SaveGame xmlns:xsi=\"x\"><player/></SaveGame>", true)]
    [InlineData("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<SaveGame>", true)]
    [InlineData("\ufeff<?xml version=\"1.0\"?>\r\n  <Farmer>", true)]
    [InlineData("<Farmer><name>x</name></Farmer>", true)]
    [InlineData("<?xml version=\"1.0\"?><Project Sdk=\"Microsoft.NET.Sdk\">", false)]
    [InlineData("<Farmhouse/>", false)]
    [InlineData("{ \"SaveGame\": 1 }", false)]
    [InlineData("", false)]
    public void RecognisesSaveXml(string head, bool expected) =>
        Assert.Equal(expected, StartsWithSaveRoot(Encoding.UTF8.GetBytes(head)));

    private static bool HasSaveXmlRoot(string file)
    {
        FileInfo info = new(file);
        if (!info.Exists || info.Length > MaxScanBytes)
            return false;
        byte[] head = new byte[512];
        using FileStream stream = info.OpenRead();
        int read = stream.Read(head, 0, head.Length);
        return StartsWithSaveRoot(head.AsSpan(0, read).ToArray());
    }

    private static bool StartsWithSaveRoot(byte[] head)
    {
        string text = Encoding.UTF8.GetString(head).TrimStart('\ufeff', ' ', '\t', '\r', '\n');
        if (text.StartsWith("<?xml", StringComparison.Ordinal))
        {
            int end = text.IndexOf("?>", StringComparison.Ordinal);
            if (end < 0)
                return false;
            text = text[(end + 2)..].TrimStart();
        }
        return Regex.IsMatch(text, @"^<(SaveGame|Farmer)(?=[\s>/])");
    }

    [Theory]
    [InlineData("Saves/Alex_123456789/Alex_123456789", true)]
    [InlineData("Saves/Alex_123456789/Alex_123456789_old", true)]
    [InlineData("x/Alex_1/SaveGameInfo", true)]
    [InlineData("x/Alex_1/SaveGameInfo_old", true)]
    [InlineData("Saves/J\u00f6e_7/J\u00f6e_7", true)]
    [InlineData("tests/fixtures/save/a", true)]
    [InlineData("assets/Factory.png", false)]
    [InlineData("docs/docs", false)]
    [InlineData("README.md", false)]
    public void RecognisesSaveFiles(string path, bool expected) => Assert.Equal(expected, IsSaveFile(path));

    private static bool IsSaveFile(string path)
    {
        string name = StripBackup(Path.GetFileName(path));
        string parent = Path.GetFileName(Path.GetDirectoryName(path) ?? "");
        return path.StartsWith("tests/fixtures/save", StringComparison.Ordinal)
            || name == "SaveGameInfo"
            || (name == parent && SlotName.IsMatch(name));
    }

    private static string StripBackup(string name) => name.EndsWith("_old", StringComparison.Ordinal) ? name[..^4] : name;
}
