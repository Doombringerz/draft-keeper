using System.Drawing.Imaging;
using DraftKeeper;

// Copy image: the picture lands on the clipboard, nothing new is saved.
//   dotnet run --project tests\ImageCopyTest
// Uses its own data folder and overwrites the clipboard.
internal static class Program
{
    private static int _failed;

    private static void Check(string label, bool ok)
    {
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {label}");
        if (!ok) _failed++;
    }

    [STAThread]
    private static int Main()
    {
        var data = Path.Combine(Path.GetTempPath(), "draftkeeper-copytest-" + Guid.NewGuid().ToString("n"));
        Directory.CreateDirectory(data);
        Environment.SetEnvironmentVariable("DRAFTKEEPER_DATA", data);
        try
        {
            var store = new ImageStore(TimeSpan.FromHours(24)) { Enabled = true };
            using (var src = new Bitmap(37, 23))
            {
                using (var g = Graphics.FromImage(src)) g.Clear(Color.OrangeRed);
                Clipboard.SetImage(src);
            }

            store.Poll();
            var notes = store.All();
            Check("a copied screenshot is saved once", notes.Count == 1);
            var note = notes[0];
            var files = () => Directory.GetFiles(Path.Combine(data, "images")).Length;
            var before = files();

            Clipboard.Clear();
            Check("clipboard emptied first", !Clipboard.ContainsImage());

            Check("CopyToClipboard reports success", store.CopyToClipboard(note.Id));
            Check("clipboard holds an image", Clipboard.ContainsImage());
            using (var back = Clipboard.GetImage())
                Check($"image size matches ({note.Width}x{note.Height})", back is not null && back.Width == note.Width && back.Height == note.Height);
            Check("PNG format is offered too", Clipboard.ContainsData("PNG"));

            store.Poll();
            Check("Poll does not save the copy again", store.All().Count == 1);
            Check("no new file written", files() == before);
            Check("unknown id fails cleanly", !store.CopyToClipboard("nope"));
        }
        finally
        {
            try { Directory.Delete(data, true); } catch { }
        }
        Console.WriteLine(_failed == 0 ? "all checks passed" : "FAILURES ABOVE");
        return _failed == 0 ? 0 : 1;
    }
}
