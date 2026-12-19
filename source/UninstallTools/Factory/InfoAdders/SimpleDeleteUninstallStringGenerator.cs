/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Diagnostics;
using System.IO;

namespace UninstallTools.Factory.InfoAdders
{
    public class SimpleDeleteUninstallStringGenerator : IMissingInfoAdder
    {
        static SimpleDeleteUninstallStringGenerator()
        {
            try
            {
                UniversalUninstallerFilename = new FileInfo(
                    Path.Combine(UninstallToolsGlobalConfig.AssemblyLocation, "UniversalUninstaller.exe"));

                UniversalUninstallerIsAvailable = UniversalUninstallerFilename.Exists;
            }
            catch (Exception e)
            {
                Trace.WriteLine(e);

                UniversalUninstallerFilename = null;
                UniversalUninstallerIsAvailable = false;
            }
        }

        public static FileInfo UniversalUninstallerFilename { get; }
        public static bool UniversalUninstallerIsAvailable { get; }

        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            if (target.UninstallerKind != UninstallerType.SimpleDelete || !UniversalUninstallerIsAvailable
                || string.IsNullOrWhiteSpace(target.InstallLocation))
                return;

            // InstallLocation is normalized without a trailing separator. Adding one
            // here escapes the closing quote when Windows splits the arguments.
            var helper = UniversalUninstallerFilename.FullName;
            target.UninstallString ??= $"\"{helper}\" \"{target.InstallLocation}\"";
            target.QuietUninstallString ??= $"\"{helper}\" /Q \"{target.InstallLocation}\"";
        }

        public string[] RequiredValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.UninstallerKind),
            nameof(ApplicationUninstallerEntry.InstallLocation)
        };

        public bool RequiresAllValues { get; } = true;
        public bool AlwaysRun { get; } = false;

        public string[] CanProduceValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.UninstallString),
            nameof(ApplicationUninstallerEntry.QuietUninstallString)
        };

        public InfoAdderPriority Priority { get; } = InfoAdderPriority.RunDeadLast;
    }
}