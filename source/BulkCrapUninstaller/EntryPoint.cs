/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using Klocman;
using Klocman.Extensions;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.Tools;
using UninstallTools.Dialogs;

namespace BulkCrapUninstaller
{
    internal static class EntryPoint
    {
        private const string MutexName = @"Global\BCUDark-singleinstance";
        private static bool _restartRequested;

        [STAThread]
        public static void Main(string[] args)
        {
            Application.ThreadException += (_, e) => PremadeDialogs.GenericError(e.Exception);

            using (LogWriter.StartLogging())
            {
                try
                {
                    Directory.SetCurrentDirectory(Program.AssemblyLocation.FullName);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                }

                Application.SetCompatibleTextRenderingDefault(false);
                Application.EnableVisualStyles();

                using var mutex = new Mutex(true, MutexName, out var createdNew);
                if (!createdNew)
                {
                    HandleBeingSecondInstance();
                    return;
                }

                try
                {
                    SetupDependancies();
                    Theming.ThemeManager.Initialize(Properties.Settings.Default.WindowUseDarkMode);

                    if(Properties.Settings.Default.WindowDpiAware)
                        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

                    var startupMgr = args.Contains("/startupmanager", StringComparison.OrdinalIgnoreCase) || 
                                     args.Contains("/sm", StringComparison.OrdinalIgnoreCase);

                    if (startupMgr)
                        Application.Run(StartupManagerWindow.ShowManagerWindow());
                    else
                        Application.Run(new MainWindow());
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }

            // The UI thread has returned from Application.Run. Settings and logs
            // have finished saving and the single-instance handle is closed.
            if (_restartRequested) Relaunch();
        }

        public static void Restart()
        {
            if (_restartRequested || Application.OpenForms.OfType<UninstallProgressWindow>().Any()) return;
            var closing = new System.ComponentModel.CancelEventArgs();
            Application.Exit(closing);
            _restartRequested = !closing.Cancel;
        }

        private static void Relaunch()
        {
            try
            {
                var assemblyPath = Assembly.GetAssembly(typeof(EntryPoint))!.Location;
                var executablePath = Path.ChangeExtension(assemblyPath, ".exe");
                var restartInfo = new ProcessStartInfo
                {
                    FileName = executablePath,
                    WorkingDirectory = Program.AssemblyLocation.FullName,
                    UseShellExecute = false
                };

                foreach (var argument in Environment.GetCommandLineArgs().Skip(1))
                    restartInfo.ArgumentList.Add(argument);

                Process.Start(restartInfo);
            }
            catch (Exception ex)
            {
                PremadeDialogs.GenericError(ex);
            }
        }



        private static void HandleBeingSecondInstance()
        {
            try
            {
                var location = Assembly.GetAssembly(typeof(EntryPoint))!.Location;
                if (location.EndsWith(".dll")) location = location.Substring(0, location.Length - 3) + "exe";
                var otherBcu = Process.GetProcesses().FirstOrDefault(x =>
                {
                    try
                    {
                        return x.Id != Environment.ProcessId && x.MainWindowHandle != IntPtr.Zero
                            && string.Equals(x.MainModule!.FileName, location, StringComparison.OrdinalIgnoreCase);
                    }
                    catch
                    {
                        return false;
                    }
                });
                var mainWind = otherBcu?.MainWindowHandle;
                if (mainWind != null)
                {
                    try
                    {
                        NativeMethods.SetForegroundWindow(mainWind.Value);
                    }
                    catch (Exception ex)
                    {
                        PremadeDialogs.GenericError(ex);
                    }
                }
                else
                {
                    CustomMessageBox.ShowDialog(null, new CmbBasicSettings("BCU Dark is already running", "BCU Dark is already running", "You can start only one instance of BCU Dark. Close previous instances and try again. If you don't see the BCU Dark window or it's not responding, try closing it with Task Manager.", DrawingTools.ExtractAssociatedIcon(location), "OK"));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        private static class NativeMethods
        {
            [DllImport("user32.dll")]
            public static extern bool SetForegroundWindow(IntPtr hwnd);
        }

        private static void SetupDependancies()
        {
            // Order is semi-important, prepare settings should go first.
            Program.PrepareSettings();
            CultureConfigurator.SetupCulture();
            //try
            //{
            //    UpdateSystem.ProcessPendingUpdates();
            //}
            //catch (Exception ex)
            //{
            //    PremadeDialogs.GenericError(ex);
            //}
        }
    }
}
