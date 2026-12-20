using System.Text.Json;
using System.Xml;
using BrightIdeasSoftware;

internal static class Program
{
    private static readonly List<string> Checks = new();
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
        Checks.Add(name);
    }

    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(args.Contains("--dpi-unaware") ? HighDpiMode.DpiUnaware : HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using var owner = new Form { ShowInTaskbar = false, Opacity = 0, ClientSize = new Size(1600, 500) };
        using var list = MakeList();
        owner.Controls.Add(list);
        _ = owner.Handle; _ = list.Handle;
        var nativeDpi = list.DeviceDpi;
        int At(int width, int dpi) => (int)Math.Round(width * dpi / 96d);
        Check(list.AllColumns[0].Width == At(103, nativeDpi), "Initial fixed width scales to actual control DPI");
        Check(list.AllColumns[1].Width == At(41, nativeDpi), "Initially hidden column scales too");
        Check(list.AllColumns[2].MinimumWidth == At(80, nativeDpi) && list.AllColumns[2].MaximumWidth == At(80, nativeDpi), "Locked-column limits scale without old-limit clamping");
        Check(list.AllColumns[2].Width == At(80, nativeDpi), "Locked column keeps its scaled width");
        list.Recreate();
        Check(list.AllColumns[0].Width == At(103, nativeDpi), "Handle recreation does not scale twice");

        var currentDpi = nativeDpi;
        void Move(int dpi) { list.MoveDpi(currentDpi, dpi); currentDpi = dpi; }
        Move(192);
        list.AllColumns[0].Width = 333; // Simulate the native header's final user width.
        list.AllColumns[1].Width = 111; // Programmatic resize while hidden.
        for (int i = 0; i < 10; i++)
            foreach (var dpi in new[] { 120, 144, 96, 192 }) Move(dpi);
        Check(list.AllColumns[0].Width == 333, "Ten fractional DPI round trips preserve an odd manual width without drift");
        Check(list.AllColumns[1].Width == 111, "Hidden manually changed width survives DPI round trips");
        Move(120);
        list.AllColumns[0].Width = 177;
        Move(192); Move(120);
        Check(list.AllColumns[0].Width == 177, "Resize at 125 percent replaces the previous logical width");
        var expectedWidth = list.AllColumns[0].Width;
        Move(120);
        Check(list.AllColumns[0].Width == expectedWidth, "Duplicate DPI notification is idempotent");
        list.AllColumns[1].IsVisible = true;
        list.RebuildColumns();
        Check(list.AllColumns[1].Width == (int)Math.Round(111d * 120 / 192), "Showing a previously hidden column preserves its scaled width");
        Check(list.AllColumns[3].Width == Math.Max(0, list.ClientSize.Width - list.AllColumns.Take(3).Sum(c => c.Width)), "Fill column uses remaining client width");

        // Saving at 120 and restoring at actual startup DPI must not multiply twice.
        var saved = list.SaveState();
        using var restored = MakeList();
        Check(!restored.IsHandleCreated, "Restore test starts before the native handle exists");
        Check(restored.RestoreState(saved), "DPI-tagged state restores before explicit handle access");
        owner.Controls.Add(restored);
        _ = restored.Handle;
        var restoreWidth = (int)Math.Round(expectedWidth * nativeDpi / 120d);
        Check(restored.AllColumns[0].Width == restoreWidth, "Saved width converts from saved DPI to destination DPI");
        restored.Recreate(); restored.RestoreState(saved);
        Check(restored.AllColumns[0].Width == restoreWidth, "Repeated restore and handle recreation do not double scale");

        // Old XML has no DPI metadata. Its pixels are deliberately not reinterpreted.
        var xml = new XmlDocument();
        using (var stream = new MemoryStream(saved)) xml.Load(stream);
        var dpiNode = xml.DocumentElement!.SelectSingleNode("ColumnDpi")!;
        Check(dpiNode.InnerText == "120", "State records the DPI of its pixel widths");
        xml.DocumentElement.RemoveChild(dpiNode);
        using var legacyBytes = new MemoryStream(); xml.Save(legacyBytes);
        Check(restored.RestoreState(legacyBytes.ToArray()), "Legacy XML without DPI remains readable");
        Check(restored.AllColumns[0].Width == expectedWidth, "Legacy width remains unchanged in device pixels");

        using var virtualList = new DpiList { VirtualMode = true, View = View.Details };
        var virtualColumn = new OLVColumn("Virtual", "Name") { Width = 90 };
        virtualList.AllColumns.Add(virtualColumn); virtualList.Columns.Add(virtualColumn);
        owner.Controls.Add(virtualList); _ = virtualList.Handle;
        virtualList.MoveDpi(nativeDpi, 144);
        Check(virtualColumn.Width == 135, "Empty virtual list scales without enumerator or item errors");

        using var delayed = new DpiList { View = View.Details };
        ((System.ComponentModel.ISupportInitialize)delayed).BeginInit();
        owner.Controls.Add(delayed); _ = delayed.Handle;
        var delayedColumn = new OLVColumn("Designer", "Name") { Width = 103 };
        delayed.AllColumns.Add(delayedColumn); delayed.Columns.Add(delayedColumn);
        ((System.ComponentModel.ISupportInitialize)delayed).EndInit();
        Check(delayedColumn.Width == At(103, nativeDpi), "Handle created during designer initialization defers column scaling until EndInit");

        using var dynamicList = new DpiList { View = View.Details };
        owner.Controls.Add(dynamicList); _ = dynamicList.Handle;
        var dynamicColumn = new OLVColumn("Runtime", "Name") { Width = 200 };
        dynamicList.AllColumns.Add(dynamicColumn); dynamicList.Columns.Add(dynamicColumn);
        dynamicList.MoveDpi(nativeDpi, 96);
        Check(dynamicColumn.Width == (int)Math.Round(200d * 96 / nativeDpi), "Runtime column added after creation uses current device-pixel units");

        Console.WriteLine(JsonSerializer.Serialize(new { passed = Checks.Count, Checks, nativeDpi,
            framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            library = typeof(ObjectListView).Assembly.Location,
            transitionCoverage = "Protected DPI callback driver; no physical monitor movement" }));
    }

    private static DpiList MakeList()
    {
        var list = new DpiList { Size = new Size(1200, 220), View = View.Details, ShowGroups = false };
        var columns = new[]
        {
            new OLVColumn("Confidence", "Name") { Width = 103 },
            new OLVColumn("Hidden", "Name") { Width = 41, IsVisible = false },
            new OLVColumn("Locked", "Name") { Width = 80, MinimumWidth = 80, MaximumWidth = 80 },
            new OLVColumn("Fill", "Name") { Width = 70, FillsFreeSpace = true }
        };
        list.AllColumns.AddRange(columns);
        list.Columns.AddRange(columns.Where(c => c.IsVisible).ToArray());
        return list;
    }

    private sealed class DpiList : ObjectListView
    {
        internal void MoveDpi(int from, int to) => RescaleConstantsForDpi(from, to);
        internal void Recreate() => RecreateHandle();
    }
}
