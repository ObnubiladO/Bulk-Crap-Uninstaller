using System;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests;

[TestClass]
public class UninstallQueueTests
{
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
