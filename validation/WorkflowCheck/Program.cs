using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Forms;
using Klocman.IO;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Finders.Drive;
using UninstallTools.Uninstaller;

internal static class Program
{
    internal const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Assembly Bcu = typeof(JunkRemoveWindow).Assembly;
    private static int _checks;

    private static T Field<T>(object target, string name) =>
        (T)target.GetType().GetField(name, PrivateInstance)!.GetValue(target)!;
    private static void Invoke(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, PrivateInstance)!.Invoke(target, args);
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        _checks++;
    }

    private static void WaitFor(Func<bool> done, string description, int seconds = 12)
    {
        var time = Stopwatch.StartNew();
        do
        {
            Application.DoEvents();
            Thread.Sleep(15);
            if (done()) return;
        } while (time.Elapsed.TotalSeconds < seconds);
        throw new TimeoutException(description);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 2 && args[0] == "--child") return Child(args[1]);

            AssemblyLoadContext.Default.Resolving += (context, name) =>
            {
                var path = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
                return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
            };
            if (args.Length == 1 && args[0] is "contrast" or "contrast-start")
                return CheckContrast(args[0] == "contrast-start");
            if (args.Length != 1 || args[0] is not ("dark" or "light")) return 2;
            if (!File.Exists("WorkflowCheck.dll") || !File.Exists("BCUninstaller.dll") ||
                File.Exists("BCUDark.settings") || !Path.GetFileName(Environment.CurrentDirectory).StartsWith("workflow-"))
                throw new InvalidOperationException("Run in a fresh workflow-* package copy.");
            Run(args[0] == "dark");
            Console.WriteLine($"PASS {args[0]} checks={_checks}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ContrastState
    {
        public uint Size;
        public uint Flags;
        public IntPtr Scheme;
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint size, ref ContrastState state, uint change);

    private static int CheckContrast(bool launchUnderContrast)
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
            throw new InvalidOperationException("Requires an isolated Windows runner");
        Application.EnableVisualStyles();
        var manager = Bcu.GetType("BulkCrapUninstaller.Theming.ThemeManager")!;
        manager.GetMethod("Initialize", Static)!.Invoke(null, [true]);
        bool Dark() => (bool)manager.GetProperty("IsEnabled", Static)!.GetValue(null)!;
        using var owner = new Form { ShowInTaskbar = false, Opacity = 0 };
        owner.Show();
        using var dialog = Klocman.Forms.CustomMessageBox.Show(owner,
            new Klocman.Forms.CmbBasicSettings("Fixture", "Heading", "Explanation", null, "Close"));
        var heading = Field<Label>(dialog, "label1");
        if (launchUnderContrast)
        {
            Check(SystemInformation.HighContrast && !Dark(), "Contrast must override dark preference at startup");
            Check(heading.ForeColor.ToArgb() == SystemColors.WindowText.ToArgb(), "Contrast heading at startup");
            return 0;
        }
        Check(!SystemInformation.HighContrast && Dark(), "Expected an ordinary runner desktop");
        var state = new ContrastState { Size = (uint)Marshal.SizeOf<ContrastState>() };
        Check(SystemParametersInfo(0x42, state.Size, ref state, 0), "Read contrast flags");
        var original = state.Flags;
        void Set(uint flags)
        {
            state.Flags = flags;
            state.Scheme = IntPtr.Zero;
            if (!SystemParametersInfo(0x43, state.Size, ref state, 2))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
        try
        {
            Set(original | 1);
            WaitFor(() => SystemInformation.HighContrast && !Dark(), "Live contrast activation");
            Check(heading.ForeColor.ToArgb() == SystemColors.WindowText.ToArgb(), "Live heading foreground");
            using var child = Process.Start(new ProcessStartInfo("dotnet", "WorkflowCheck.dll contrast-start")
                { UseShellExecute = false, CreateNoWindow = true })!;
            WaitFor(() => child.HasExited, "Contrast startup process", 30);
            Check(child.ExitCode == 0, "Contrast startup");
        }
        finally
        {
            Set(original);
        }
        WaitFor(() => !SystemInformation.HighContrast && Dark(), "Dark mode recovery");
        Console.WriteLine("PASS contrast startup, live transition, heading and recovery");
        return 0;
    }

    private static int Child(string mode)
    {
        if (mode is not ("loud" or "quiet" or "retry" or "terminate" or "cancel" or "process")) return 2;
        var marker = Path.Combine(AppContext.BaseDirectory, mode + ".fixture");
        var first = !File.Exists(marker);
        File.AppendAllText(marker, Environment.ProcessId + Environment.NewLine);
        Thread.Sleep(mode switch { "process" => 20000, "terminate" => 12000, "retry" => 300, _ => 1700 });
        return mode == "cancel" ? 1 : mode == "retry" && first ? 42 : 0;
    }

    private static void Run(bool dark)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var app = typeof(BulkCrapUninstaller.Program);
        app.GetProperty("IsInstalled")!.SetValue(null, false);
        app.GetMethod("PrepareSettings", Static)!.Invoke(null, null);
        var settings = Bcu.GetType("BulkCrapUninstaller.Properties.Settings")!.GetProperty("Default", Static)!.GetValue(null)!;
        void Set(string name, object value) => settings.GetType().GetProperty(name)!.SetValue(settings, value);
        bool Preference() => (bool)settings.GetType().GetProperty("WindowUseDarkMode")!.GetValue(settings)!;
        Check(Preference(), "New profiles should default to dark");
        Set("WindowUseDarkMode", dark);
        Set("MiscVersion", BulkCrapUninstaller.Program.AssemblyVersion.ToString());
        Set("UninstallPreventShutdown", true);
        Set("AdvancedSimulate", true);
        Set("MiscCheckForUpdates", false);
        Bcu.GetType("BulkCrapUninstaller.Theming.ThemeManager")!.GetMethod("Initialize", Static)!.Invoke(null, [dark]);
        Check(Application.IsDarkModeEnabled == (dark && !SystemInformation.HighContrast), "Theme at startup");
        using var owner = new Form { ShowInTaskbar = false, Opacity = 0 };
        owner.Show();
        Bcu.GetType("BulkCrapUninstaller.Functions.MessageBoxes")!.GetProperty("DefaultOwner", Static)!.SetValue(null, owner);
        using (var form = new SettingsWindow())
        {
            var toggle = Field<CheckBox>(form, "checkBoxDarkMode");
            form.Show(owner);
            for (var parent = toggle.Parent; parent != null; parent = parent.Parent)
                if (parent is TabPage page) Field<TabControl>(form, "tabControl").SelectedTab = page;
            Check(toggle.Visible && toggle.CanSelect && toggle.TabStop, "Keyboard reachable");
            Check(toggle.Checked == dark && toggle.Enabled && toggle.Text.Length > 0, "Settings toggle");
            toggle.Checked = !dark;
            Check(Preference() != dark, "Changed preference");
            settings.GetType().GetMethod("Save")!.Invoke(settings, null);
            Set("WindowUseDarkMode", dark);
            settings.GetType().GetMethod("Reload")!.Invoke(settings, null);
            Check(Preference() != dark && File.Exists("BCUDark.settings"), "Saved preference");
            Check(Application.IsDarkModeEnabled == (dark && !SystemInformation.HighContrast), "Restart only");
            form.Close();
        }
        Console.WriteLine($"Toggle OK, DPI={owner.DeviceDpi}");
        Translations(owner);
        Wizard(owner);
        Leftovers(owner);
        Progress(owner);
        Workers();
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true") RegistryBackup();
        Stress(owner);
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
        {
            Set("MiscFirstRun", false);
            Set("MiscFeedbackNagNeverShow", true);
            Set("MiscUserRatings", false);
            Set("WindowUseDarkMode", dark);
            Set("Language", "en-US");
            BulkCrapUninstaller.CultureConfigurator.SetupCulture();
            Check(Thread.CurrentThread.CurrentUICulture.Name == "en-US", "Configured UI culture");
            using var main = (Form)Activator.CreateInstance(Bcu.GetType("BulkCrapUninstaller.Forms.MainWindow")!, true)!;
            var updater = Field<object>(main, "_listView");
            var list = Field<ObjectListView>(main, "uninstallerObjectListView");
            main.Show();
            WaitFor(() => (bool)updater.GetType().GetProperty("FirstRefreshCompleted")!.GetValue(updater)! && list.Enabled,
                "Main inventory", 300);
            var all = (IEnumerable<ApplicationUninstallerEntry>)updater.GetType().GetProperty("AllUninstallers")!.GetValue(updater)!;
            var names = all.Select(x => x.DisplayName).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Check(names.Length > 0, "Empty inventory");
            File.WriteAllLines("inventory.txt", names);
            Console.WriteLine($"Inventory size {names.Length}, visible {list.GetItemCount()}");
            main.Close();
        }
    }

    private static void RegistryBackup()
    {
        var path = @"Software\BCUDark-Test-" + Guid.NewGuid().ToString("N");
        var root = Microsoft.Win32.Registry.CurrentUser;
        var app = new ApplicationUninstallerEntry { DisplayName = "Disposable", RegistryPath = @"HKEY_CURRENT_USER\" + path };
        using (var key = root.CreateSubKey(path)) key.SetValue("Marker", "OnlyThisFixture");
        try
        {
            var finder = new UninstallTools.Junk.Finders.Registry.UninstallerKeySearcher();
            var entry = finder.FindJunk(app).First();
            Check(entry.GetDisplayName() == app.RegistryPath, "Reg key discovery");
            entry.Backup(Environment.CurrentDirectory);
            var backup = Directory.GetFiles("Disposable", "*.reg").Single();
            Check(File.ReadAllText(backup).Contains("OnlyThisFixture"), "Exported marker");
            entry.Delete();
            Check(!app.RegKeyStillExists(), "Removed only the fixture key");
            try
            {
                entry.Backup(Environment.CurrentDirectory);
                throw new InvalidOperationException("Missing key was silently accepted");
            }
            catch (IOException) { }
        }
        finally
        {
            root.DeleteSubKeyTree(path, false);
        }
    }

    [DllImport("user32.dll")]
    private static extern int GetGuiResources(IntPtr process, int flags);

    private static void Stress(Form owner)
    {
        using var process = Process.GetCurrentProcess();
        int Handles()
        {
            Application.DoEvents();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            return GetGuiResources(process.Handle, 0);
        }
        var entries = Enumerable.Range(1, 2000).Select(i => new BulkUninstallEntry(
            new ApplicationUninstallerEntry { DisplayName = "Fixture " + i }, false, UninstallStatus.Waiting)).ToArray();
        var references = new List<WeakReference>();
        int start = 0;
        long memory = 0;
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < 12; i++)
        {
            using (var form = new Form { ShowInTaskbar = false, Opacity = 0 })
            {
                using var confirmation = new UninstallConfirmation { Dock = DockStyle.Fill };
                references.Add(new WeakReference(confirmation));
                form.Controls.Add(confirmation);
                form.Show(owner);
                for (int j = 0; j < 3; j++) confirmation.SetRelatedApps(entries);
                Check(confirmation.GetResults().Count() == entries.Length, "Inventory refresh");
                Application.DoEvents();
                form.Close();
            }
            if (i == 1)
            {
                start = Handles();
                memory = GC.GetTotalMemory(true);
            }
        }
        int end = Handles();
        Console.WriteLine($"2000 rows x 36 refreshes, GDI {start}->{end}, elapsed {sw.Elapsed}");
        Check(end - start < 40, "GDI growth");
        var retained = GC.GetTotalMemory(true) - memory;
        Console.WriteLine($"Managed bytes retained after warmup: {retained}");
        Console.WriteLine($"Retained views: {references.Count(x => x.IsAlive)}");
        Check(references.Count(x => x.IsAlive) <= 1, "Disposed views retained");
        Check(retained < 16 * 1024 * 1024, "Unexpected managed memory growth");

    }

    private static void Translations(Form owner)
    {
        var original = Thread.CurrentThread.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "de-DE", "fr-FR", "pl-PL", "ar-EG", "zh-Hans" })
            {
                Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
                using var form = new SettingsWindow();
                if (culture == "ar-EG")
                {
                    form.RightToLeft = RightToLeft.Yes;
                    form.RightToLeftLayout = true;
                }
                form.Show(owner);
                Field<TabControl>(form, "tabControl").SelectedTab = Field<TabPage>(form, "tabPageInterface");
                var box = Field<CheckBox>(form, "checkBoxDarkMode");
                Check(box.Visible && box.Text.Length > 0 && !box.Text.StartsWith("Use dark mode"), culture + " toggle");
                Check(box.AccessibilityObject.Name == box.Text && box.Focus() && box.Focused, culture + " accessible name and focus");
                Check(box.Size.Width <= box.Parent.ClientSize.Width, culture + " toggle width");
                form.Close();
            }
        }
        finally { Thread.CurrentThread.CurrentUICulture = original; }
    }

    private static void Wizard(Form owner)
    {
        using var wizard = new BeginUninstallTaskWizard();
        var apps = Fixtures.Apps();
        for (var i = 0; i < apps.Length; i++) apps[i].EstimatedSize = new FileSize(1024L << i);
        var dir = Directory.CreateDirectory("process-target");
        foreach (var f in new[] { "WorkflowCheck.exe", "WorkflowCheck.dll", "WorkflowCheck.runtimeconfig.json", "WorkflowCheck.deps.json" })
            File.Copy(f, Path.Combine(dir.FullName, f));
        apps[0].InstallLocation = apps[2].InstallLocation = dir.FullName;
        using var child = Process.Start(new ProcessStartInfo(Path.Combine(dir.FullName, "WorkflowCheck.exe"), "--child process")
            { UseShellExecute = false, CreateNoWindow = true })!;
        try
        {
            WaitFor(() => File.Exists("process-target/process.fixture"), "Inert process not ready");
            wizard.Initialize(apps.Take(2).ToArray(), apps, true);
            wizard.Show(owner);
            Application.DoEvents();
            var tabs = Field<TabControl>(wizard, "tabControl1");
            void Page(int index) => Check(tabs.SelectedIndex == index, $"Expected page {index}, got {tabs.SelectedIndex}");
            void Next() => Field<Button>(wizard, "buttonNext").PerformClick();
            void Back() => Field<Button>(wizard, "buttonPrev").PerformClick();
            Page(0);
            var related = Field<RelatedUninstallerAdder>(wizard, "relatedUninstallerAdder1");
            var relatedList = Field<ObjectListView>(related, "objectListView1");
            Check(!related.GetResults().Any(), "Related off by default");
            Field<OLVColumn>(related, "olvColumnEnabled").AspectPutter(relatedList.GetModelObject(0), true);
            Check(related.GetResults().Single() == apps[2], "Related selection");
            Next();
            Page(1);
            var confirmation = Field<UninstallConfirmation>(wizard, "uninstallConfirmation1");
            var list = Field<ObjectListView>(confirmation, "objectListView1");
            Check(list.GetItemCount() == 3, "All targets");
            var exclude = list.Objects.Cast<object>().Single(x =>
                (string)Field<OLVColumn>(confirmation, "olvColumnName").AspectGetter(x) == apps[1].DisplayName);
            Field<OLVColumn>(confirmation, "olvColumnEnabled").AspectPutter(exclude, false);
            Invoke(confirmation, "buttonSort_Click", null, EventArgs.Empty);
            Next();
            Page(2);
            Next();
            Page(3);
            Next();
            Page(4);
            Check(Field<Label>(wizard, "labelTotalSize").Text == new FileSize(5120).ToString(), "Summary total");
            Check(!Field<Label>(wizard, "labelApps").Text.Contains(apps[1].DisplayName), "Summary exclusions");
            Back();
            Back();
            Page(2);
            Back();
            Page(1);
            Check(confirmation.GetResults().Count() == 2, "Back preserves exclusions");
            Next();
            Next();
            Next();
            Page(4);
            Field<Button>(wizard, "button2").PerformClick();
            Check(wizard.Results.Count == 2 && wizard.Results.All(x => x.UninstallerEntry != apps[1]), "Wizard output");
            Console.WriteLine("Wizard OK");
        }
        finally
        {
            if (!child.HasExited) child.Kill();
            child.WaitForExit();
        }
    }

    private static void Dismiss(Action show)
    {
        using var timer = new System.Windows.Forms.Timer { Interval = 75 };
        bool dismissed = false;
        timer.Tick += (_, _) =>
        {
            var dialog = Application.OpenForms.OfType<Klocman.Forms.CustomMessageBox>().FirstOrDefault();
            if (dialog == null) return;
            timer.Stop();
            dismissed = true;
            Field<Button>(dialog, "buttonRight").PerformClick();
        };
        timer.Start();
        show();
        Check(dismissed, "Expected confirmation or details");
    }

    private static void Leftovers(Form owner)
    {
        var junk = Fixtures.Junk();
        using var form = new JunkRemoveWindow(junk);
        form.Show(owner);
        var list = Field<ObjectListView>(form, "objectListViewMain");
        Check(Field<OLVColumn>(form, "olvColumnSafety").Width == Math.Round(103 * list.DeviceDpi / 96d), "Confidence column DPI");
        var hide = Field<CheckBox>(form, "checkBoxHideLowConfidence");
        hide.Checked = false;
        Check(list.GetItemCount() == junk.Length, "Unfiltered leftovers");
        foreach (var level in new[] { ConfidenceLevel.VeryGood, ConfidenceLevel.Good, ConfidenceLevel.Questionable })
        {
            Invoke(form, "SelectUpTo", level);
            Check(form.SelectedJunk.ToHashSet().SetEquals(junk.Where(x => x.Confidence.GetConfidence() >= level)), "Threshold " + level);
        }
        hide.Checked = true;
        Check(list.GetItemCount() < junk.Length && form.SelectedJunk.All(x => x.Confidence.GetRawConfidence() >= 0), "Low confidence filter");
        hide.Checked = false;
        Dismiss(() => Invoke(form, "checkBoxHideLowConfidence_Click", hide, EventArgs.Empty));
        Check(hide.Checked, "Cancelling the warning keeps low-confidence entries hidden");
        if (Application.IsDarkModeEnabled) Dismiss(() => Invoke(form, "DisplayDetails", junk[0]));
        try
        {
            Dismiss(() => Invoke(form, "RunBackup", Environment.CurrentDirectory));
            throw new InvalidOperationException("Failed backup did not cancel");
        }
        catch (TargetInvocationException ex) when (ex.InnerException is OperationCanceledException)
        {
            Check(!form.IsDisposed, "Failed backup keeps review open");
        }
        form.Close();
        using (var low = new JunkRemoveWindow([junk.Last()]))
        {
            low.Show(owner);
            var filter = Field<CheckBox>(low, "checkBoxHideLowConfidence");
            Check(filter.Checked && filter.Enabled, "Can review all-low results");
            low.Close();
        }
        var target = Directory.CreateDirectory("DisposableApp");
        var app = new ApplicationUninstallerEntry { DisplayName = target.Name, InstallLocation = target.FullName };
        var scanner = new InstallLocationScanner();
        scanner.Setup([app]);
        Check(scanner.FindJunk(app).Single().GetDisplayName() == target.FullName, "Junk location discovery");
        Console.WriteLine("Leftovers OK");
    }

    private static BulkUninstallTask Queue(BulkUninstallEntry[] entries, bool simulate = true) =>
        (BulkUninstallTask)Activator.CreateInstance(typeof(BulkUninstallTask), PrivateInstance, null,
            [entries, new BulkUninstallConfiguration(false, !simulate, simulate, false, !simulate)], null)!;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool ShutdownBlockReasonQuery(IntPtr hwnd, System.Text.StringBuilder reason, ref uint length);

    private static void Progress(Form owner)
    {
        for (int i = 0; i < 3; i++)
        {
            using var form = (Form)Activator.CreateInstance(Bcu.GetType("BulkCrapUninstaller.Forms.UninstallProgressWindow")!, true)!;
            var entries = Enum.GetValues<UninstallStatus>().Select(x => new BulkUninstallEntry(
                new ApplicationUninstallerEntry { DisplayName = x.ToString() }, false, x)).ToArray();
            using var queue = Queue(entries);
            form.GetType().GetField("_status", PrivateInstance)!.SetValue(form, queue);
            Field<CheckBox>(form, "checkBoxFinishSleep").Checked = false;
            form.Show(owner);
            var early = new FormClosingEventArgs(CloseReason.UserClosing, false);
            if (Field<BulkUninstallTask>(form, "_currentTargetStatus") == null)
            {
                Invoke(form, "UninstallProgressWindow_FormClosing", form, early);
                Check(early.Cancel && !queue.Finished, "Queue protected before OnShown");
            }
            WaitFor(() => Field<BulkUninstallTask>(form, "_currentTargetStatus") == queue, "Progress OnShown");
            var reason = new System.Text.StringBuilder(256);
            uint length = 256;
            Check(ShutdownBlockReasonQuery(form.Handle, reason, ref length) && reason.Length > 0, "Shutdown block registered");
            var shutdown = new FormClosingEventArgs(CloseReason.WindowsShutDown, false);
            Invoke(form, "UninstallProgressWindow_FormClosing", form, shutdown);
            Check(shutdown.Cancel && !queue.Finished, "Shutdown cancellation keeps task active");
            var list = Field<ObjectListView>(form, "objectListView1");
            var bar = Field<ProgressBar>(form, "progressBar1");
            WaitFor(() => list.GetItemCount() == entries.Length && bar.Value > 0, "Status rows");
            Check(Field<OLVColumn>(form, "olvColumnStatus").Width == Math.Round(105 * list.DeviceDpi / 96d), "Status column DPI");
            list.ShowGroups = true;
            list.BuildGroups();
            Check(list.Groups.Count > 1, "Status groups");
            list.SelectedObject = entries[0];
            var old = bar.Handle;
            bar.Style = ProgressBarStyle.Marquee;
            Invoke(form, "currentTargetStatus_OnCurrentTaskChanged", form, EventArgs.Empty);
            WaitFor(() => bar.Style == ProgressBarStyle.Continuous, "Progress refresh");
            Check(old != bar.Handle && list.SelectedObject == entries[0], "Selection after update");
            var icon = Field<PictureBox>(form, "pictureBox1").Image;
            foreach (var e in entries.Where(x => x.CurrentStatus is UninstallStatus.Uninstalling or UninstallStatus.Waiting))
                e.IsSilentPossible = true;
            Invoke(form, "OnTaskUpdated");
            var away = Field<Form>(form, "_walkAwayBox");
            Check(away != null && !form.Enabled, "Walk-away notice");
            typeof(BulkUninstallTask).GetField("_finished", PrivateInstance)!.SetValue(queue, true);
            Invoke(form, "currentTargetStatus_OnCurrentTaskChanged", form, EventArgs.Empty);
            WaitFor(() => bar.Value == bar.Maximum && form.Enabled, "Completion");
            Check(!ReferenceEquals(icon, Field<PictureBox>(form, "pictureBox1").Image), "Completion icon");
            form.Close();
        }
        Console.WriteLine("Progress OK");
    }

    private static void Workers()
    {
        UninstallToolsGlobalConfig.UseQuietUninstallDaemon = false;
        // A framework-dependent test apphost beside the self-contained runtime
        // tries to use its private hostfxr. Run children in their own directory.
        var childRoot = Path.Combine(AppContext.BaseDirectory, "process-target");
        string Marker(string mode) => Path.Combine(childRoot, mode + ".fixture");
        BulkUninstallEntry Make(string name, UninstallerType kind, bool quiet = true)
        {
            var command = $"\"{Path.Combine(childRoot, "WorkflowCheck.exe")}\" --child ";
            return new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                DisplayName = name, Publisher = name, IsValid = true, UninstallerKind = kind,
                UninstallString = command + "loud", QuietUninstallString = quiet ? command + name : null
            }, quiet, UninstallStatus.Waiting);
        }
        var a = Make("quiet", UninstallerType.SimpleDelete);
        var b = Make("loud", UninstallerType.InnoSetup, false);
        b.UninstallerEntry.QuietUninstallString = a.UninstallerEntry.QuietUninstallString;
        using (var queue = Queue([a, b], false))
        {
            queue.ConcurrentUninstallerCount = 2;
            queue.Start();
            WaitFor(() => a.IsRunning && b.IsRunning, "Parallel workers");
            WaitFor(() => queue.Finished, "Quiet and loud");
            Check(a.CurrentStatus == UninstallStatus.Completed && b.CurrentStatus == UninstallStatus.Completed &&
                File.Exists(Marker("quiet")) && File.Exists(Marker("loud")), $"Quiet/loud exit {a.CurrentError} {b.CurrentError}");
        }
        var retry = Make("retry", UninstallerType.SimpleDelete);
        var cancel = Make("cancel", UninstallerType.SimpleDelete);
        var skip = Make("skip", UninstallerType.SimpleDelete);
        skip.SkipWaiting(false);
        var terminate = Make("terminate", UninstallerType.SimpleDelete);
        using var last = Queue([retry, cancel, skip, terminate], false);
        last.Start();
        WaitFor(() => File.Exists(Marker("terminate")) && File.ReadAllText(Marker("terminate")).Trim().Length > 0, "Start terminate child", 25);
        terminate.SkipWaiting(true);
        WaitFor(() => last.Finished, "Finish queue", 15);
        Check(retry.CurrentError == null && retry.CurrentStatus == UninstallStatus.Completed &&
            File.ReadAllLines(Marker("retry")).Length == 2, "Single successful retry");
        Check(new[] { skip, cancel, terminate }.All(x => x.CurrentStatus == UninstallStatus.Skipped), "Skip/cancel/terminate");
        Check(!File.Exists(Marker("skip")), "Skipped process never started");
        Console.WriteLine("Workers OK");
    }
}
