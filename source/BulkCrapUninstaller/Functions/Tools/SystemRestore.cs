/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Windows.Forms;
using BulkCrapUninstaller.Properties;
using Klocman.Forms;
using Klocman.IO;

namespace BulkCrapUninstaller.Functions.Tools
{
    internal static class SystemRestore
    {
        /// <summary>
        /// Currently running system restore number
        /// </summary>
        private static long _currentRestoreId = long.MinValue;

        /// <summary>
        ///     Ask the user to begin system restore and do so if he accepts. Returns false if user decides to cancel the
        ///     operation.
        /// </summary>
        /// <param name="count">How many items are being uninstalled</param>
        /// <param name="displayMessage">If user should be asked to create the restore point. If false, always create</param>
        /// <param name="owner">Window to show on top of</param>
        public static bool BeginSysRestore(int count, bool displayMessage = true, Form owner = null)
        {
            if (!SysRestore.SysRestoreAvailable()) return true;

            // If a restore is already running, do not start another one
            if (_currentRestoreId != long.MinValue) return true;

            var choice = displayMessage ? MessageBoxes.SysRestoreBeginQuestion() : MessageBoxes.PressedButton.Yes;
            return MayProceed(choice, () =>
            {
                var error = LoadingDialog.ShowDialog(owner, Localisable.LoadingDialogTitleCreatingRestorePoint, x =>
                {
                    var result = SysRestore.StartRestore(MessageBoxes.GetSystemRestoreDescription(count), out var id);
                    if (result != 0 || id <= 0)
                        throw new IOException(Localisable.SysRestoreGenericError);
                    _currentRestoreId = id;
                });

                return error == null ||
                       MessageBoxes.SysRestoreContinueAfterError(error.Message) == MessageBoxes.PressedButton.Yes;
            });
        }

        internal static bool MayProceed(MessageBoxes.PressedButton choice, Func<bool> createOrConfirm) =>
            choice == MessageBoxes.PressedButton.No ||
            (choice == MessageBoxes.PressedButton.Yes && createOrConfirm());

        public static void CancelSysRestore()
        {
            try
            {
                if (_currentRestoreId != long.MinValue)
                    SysRestore.CancelRestore(_currentRestoreId);
            }
            catch (Exception ex) { Console.WriteLine(ex); }
            finally { _currentRestoreId = long.MinValue; }
        }

        public static void EndSysRestore()
        {
            try
            {
                if (_currentRestoreId != long.MinValue)
                    SysRestore.EndRestore(_currentRestoreId);
            }
            catch (Exception ex) { Console.WriteLine(ex); }
            finally { _currentRestoreId = long.MinValue; }
        }
    }
}