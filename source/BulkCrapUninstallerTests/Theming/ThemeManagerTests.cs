using System.Windows.Forms;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Theming;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Theming
{
    [TestClass]
    public class ThemeManagerTests
    {
        [TestMethod]
        public void VirtualAndRightToLeftListsKeepNativeDrawing()
        {
            using var list = new NativeObjectListView { View = View.Details };
            Assert.IsTrue(list.UsesSimpleLayout());
            list.VirtualMode = true;
            Assert.IsFalse(list.UsesSimpleLayout());
            list.VirtualMode = false;
            list.RightToLeft = RightToLeft.Yes;
            Assert.IsFalse(list.UsesSimpleLayout());
            list.RightToLeft = RightToLeft.No;
            list.RightToLeftLayout = true;
            Assert.IsFalse(list.UsesSimpleLayout());
        }

        [TestMethod]
        public void RichGroupCaptionsKeepNativeDrawing()
        {
            Assert.IsTrue(NativeObjectListView.HasPlainCaption(new OLVGroup("Plain")));
            foreach (var group in new[]
            {
                new OLVGroup { Task = "Action" }, new OLVGroup { Subtitle = "Text" },
                new OLVGroup { ExtendedImage = 0 }, new OLVGroup { TitleImage = 1 },
                new OLVGroup { Footer = "Footer" }, new OLVGroup { TopDescription = "Top" },
                new OLVGroup { BottomDescription = "Bottom" }, new OLVGroup { SubsetTitle = "Subset" },
                new OLVGroup { HeaderAlignment = HorizontalAlignment.Right }
            })
                Assert.IsFalse(NativeObjectListView.HasPlainCaption(group));
        }

        [TestMethod]
        [DataRow(false, false, false)]
        [DataRow(false, true, false)]
        [DataRow(true, false, true)]
        [DataRow(true, true, false)]
        public void ShouldEnableDarkModeUsesPreferenceAndContrastOverride(
            bool preference, bool highContrast, bool expected)
        {
            Assert.AreEqual(expected, ThemeManager.ShouldEnableDarkMode(preference, highContrast));
        }
    }
}
