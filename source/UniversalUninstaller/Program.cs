using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using UniversalUninstaller.Properties;

namespace UniversalUninstaller
{
    internal static class Program
    {
        private static bool _quietMode;

        /// <summary>
        /// The main entry point for the application.
        /// args:
        /// Exe.exe [/q] [/dark] DirPath
        /// /q - quiet
        /// return codes:
        /// 0 - ok
        /// 1 - Installation aborted by user (cancel button)
        /// 11 - invalid arguments
        /// 161 - failed to delete
        /// </summary>
        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var args = Environment.GetCommandLineArgs().Skip(1).ToList();

#if NET10_0_OR_GREATER
            var useDarkMode = args.RemoveAll(x => x.Equals("/dark", StringComparison.OrdinalIgnoreCase)) > 0;
            Application.SetColorMode(useDarkMode && !SystemInformation.HighContrast
                ? SystemColorMode.Dark : SystemColorMode.Classic);
#endif

            if (args.Any(x => x.Equals("/q", StringComparison.OrdinalIgnoreCase)))
                _quietMode = true;

            if (args.Count != (_quietMode ? 2 : 1))
            {
                ShowInvalidArgsBox();
                return 11;
            }

            var strings = args.Where(x => !x.StartsWith("/", StringComparison.Ordinal)).ToList();
            if (strings.Count != 1)
            {
                ShowInvalidArgsBox();
                return 11;
            }

            DirectoryInfo dir;
            try
            {
                // Older cached commands ended in a single backslash before
                // the closing quote, which Windows passes as a literal quote.
                var path = strings.Single().TrimEnd('"');
                if (!Path.IsPathFullyQualified(path) || path.Contains('"'))
                    throw new ArgumentException("Expected an absolute directory path.");
                dir = new DirectoryInfo(path);
                if (dir.Parent == null)
                    throw new ArgumentException("A drive or share root cannot be removed.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                ShowInvalidArgsBox();
                return 11;
            }

            if (!_quietMode)
            {
                using var uninstallWindow = new UninstallSelection(dir);
                Application.Run(uninstallWindow);
                if (uninstallWindow.WasCancelled)
                    return 1;
                if (uninstallWindow.DeleteFailed)
                    return 161;
            }
            else
            {
                try
                {
                    DeleteItems(new[] {dir});
                }
                catch (Exception exception)
                {
                    Console.WriteLine(exception);
                    Klocman.LogWriter.WriteMessageToLog(exception.ToString());
                    return 161;
                }
            }

            return 0;
        }

        public static void DeleteItems(IEnumerable<FileSystemInfo> it)
        {
            foreach (var fileSystemInfo in it)
            {
                if (fileSystemInfo is DirectoryInfo di)
                {
                    RecursiveDelete(di);
                }
                else
                {
                    ClearReadOnlyFlag(fileSystemInfo);
                    fileSystemInfo.Delete();
                }
            }
        }

        public static void RecursiveDelete(DirectoryInfo baseDir)
        {
            baseDir.Refresh();
            if (!baseDir.Exists) return;

            // Remove junctions and directory links themselves. Never enumerate
            // through them into an unrelated directory.
            if ((baseDir.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                baseDir.Delete();
                return;
            }

            DeleteItems(baseDir.GetFileSystemInfos());
            ClearReadOnlyFlag(baseDir);
            // Antivirus and other processes can briefly hold deleted files open.
            // A new or locked file must cause a failure instead of an endless wait.
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    baseDir.Delete();
                    return;
                }
                catch (IOException ex) when ((ex.HResult & 0xffff) == 145 && attempt < 10)
                {
                    Thread.Sleep(100);
                }
            }
        }

        /// <summary>
        /// FileSystemInfo.Delete throws access denied if file or dir is read only.
        /// </summary>
        private static void ClearReadOnlyFlag(FileSystemInfo info)
        {
            if ((info.Attributes & FileAttributes.ReparsePoint) == 0)
                info.Attributes &= ~FileAttributes.ReadOnly;
        }

        private static void ShowInvalidArgsBox()
        {
            if (_quietMode) return;

            MessageBox.Show(Localisation.Program_ShowInvalidArgsBox_Message,
                Localisation.Program_ShowInvalidArgsBox_Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}