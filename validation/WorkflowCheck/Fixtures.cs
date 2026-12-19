using System.Reflection;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

internal static class Fixtures
{
    internal static ApplicationUninstallerEntry[] Apps() => new[] { "Editor", "Player", "Plugin" }.Select(name => new ApplicationUninstallerEntry
    {
        DisplayName = name + " (fixture)", Publisher = "BCU visual check", DisplayVersion = "1.0", IsValid = true,
        InstallLocation = Path.Combine(AppContext.BaseDirectory, "nonexistent-fixtures", name == "Plugin" ? "Editor" : name)
    }).ToArray();
    internal static IJunkResult[] Junk() => new IJunkResult[] { new JunkFixture("Editor cache", 6), new JunkFixture("Player settings", 3),
        new JunkFixture("Shared plugin", 1), new JunkFixture("Unknown association", null), new JunkFixture("Shared vendor key", -3) };

    private sealed class JunkFixture : IJunkResult
    {
        private readonly string _name;
        public ConfidenceCollection Confidence { get; }
        public IJunkCreator Source => null;
        public ApplicationUninstallerEntry Application { get; } = new() { DisplayName = "Visual check fixture" };
        internal JunkFixture(string name, int? score)
        {
            _name = name;
            Confidence = (ConfidenceCollection)Activator.CreateInstance(typeof(ConfidenceCollection), true)!;
            if (score.HasValue)
            {
                var add = typeof(ConfidenceCollection).GetMethod("Add", Program.PrivateInstance, null, new[] { typeof(ConfidenceRecord) }, null)!;
                add.Invoke(Confidence, new object[] { new ConfidenceRecord(6, "Synthetic matching application name") });
                add.Invoke(Confidence, new object[] { new ConfidenceRecord(score.Value - 6, "Synthetic shared-owner caution") });
            }
        }
        public string GetDisplayName() => _name;
        public string ToLongString() => _name + " | " + Confidence.GetConfidence();
        public void Open() => throw new InvalidOperationException();
        public void Backup(string directory) => throw new InvalidOperationException("Inert fixture cannot back up.");
        public void Delete() => throw new InvalidOperationException("Inert fixture cannot delete.");
    }
}
