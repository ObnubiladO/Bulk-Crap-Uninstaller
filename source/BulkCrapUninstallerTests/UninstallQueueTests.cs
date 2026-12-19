using System;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Functions.Tools;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests;

[TestClass]
public class UninstallQueueTests
{
    [TestMethod]
    public void RestorePointCancellationStopsTheUninstall()
    {
        Assert.IsFalse(SystemRestore.MayProceed(MessageBoxes.PressedButton.Cancel, () => throw new InvalidOperationException()));
        Assert.IsTrue(SystemRestore.MayProceed(MessageBoxes.PressedButton.No, () => throw new InvalidOperationException()));
        Assert.IsFalse(SystemRestore.MayProceed(MessageBoxes.PressedButton.Yes, () => false));
        Assert.IsTrue(SystemRestore.MayProceed(MessageBoxes.PressedButton.Yes, () => true));
    }

    [TestMethod]
    public void CancellingAnEntirelyPausedQueueFinishesWithoutStartingAnything()
    {
        var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry(), false, UninstallStatus.Waiting);
        entry.Pause();
        using var task = new BulkUninstallTask([entry], new BulkUninstallConfiguration(false, false, true, false, false));
        task.Start();
        task.Aborted = true;
        Assert.IsTrue(SpinWait.SpinUntil(() => task.Finished, TimeSpan.FromSeconds(4)));
        Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);
        Assert.IsTrue(entry.Finished);
        Assert.IsFalse(entry.IsRunning);
    }
}
