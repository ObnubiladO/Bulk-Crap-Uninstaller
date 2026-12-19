using System;
using BulkCrapUninstaller.Functions.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Functions;

[TestClass]
public class UpdateGrabberTests
{
    private const string Tags = "https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/releases/tag/";

    [TestMethod]
    public void ReadsForkVersion() =>
        Assert.AreEqual(new Version(6, 3, 10), UpdateGrabber.ParseRelease(Tags + "bcu-dark-v6.3.10"));

    [TestMethod]
    [DataRow(null)]
    [DataRow("https://example.com/releases/tag/bcu-dark-v6.4.0")]
    [DataRow(Tags + "v6.4")]
    [DataRow(Tags + "bcu-dark-v6.4.0-rc1")]
    [DataRow(Tags + "bcu-dark-v6.4.0.1")]
    public void RejectsUnrelatedTags(string url) => Assert.IsNull(UpdateGrabber.ParseRelease(url));
}
