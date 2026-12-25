using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TND.Common
{
    public abstract class PostBuildLibraryCopyBase : IPostprocessBuildWithReport
    {
        protected abstract string LibraryName { get; }
        protected abstract string LibraryTitle { get; }
        protected abstract string ThisPackageName { get; }
        protected abstract string ThisPackageTitle { get; }

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            // Only copy library for Windows builds
            if (report.summary.platform != BuildTarget.StandaloneWindows64)
                return;

            // Look up the location of the library file that we want to copy
#if UNITY_2023_1_OR_NEWER
            var thisPackageInfo = UnityEditor.PackageManager.PackageInfo.FindForPackageName(ThisPackageName);
#else
            var registeredPackages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            var thisPackageInfo = registeredPackages.FirstOrDefault(pi => pi.name == ThisPackageName);
#endif
            if (thisPackageInfo == null)
            {
                Debug.LogWarning($"Cannot find installation info for {ThisPackageTitle} package.");
                return;
            }

            string libraryPath = Path.Combine(thisPackageInfo.assetPath, "Plugins", LibraryName);
            if (!File.Exists(libraryPath))
            {
                Debug.LogWarning($"Cannot find {LibraryTitle} library file in {ThisPackageTitle} package directory.");
                return;
            }

            List<string> destinations = new();

            // Look up where the library file needs to get copied to
            string outputPath = report.summary.outputPath;
            if (File.Exists(Path.ChangeExtension(outputPath, ".sln")))
            {
                // Visual Studio solution build; we need to copy the library to multiple build configuration paths
                string basePath = Path.GetDirectoryName(outputPath);
                string binPath = Path.Combine(basePath, "build", "bin", "x64");
                if (!Directory.Exists(binPath))
                {
                    Debug.LogWarning("Cannot find build output directory: " + binPath);
                    return;
                }

                destinations.Add(Path.Combine(binPath, "Debug"));
                destinations.Add(Path.Combine(binPath, "Release"));
                destinations.Add(Path.Combine(binPath, "Master"));
                destinations.Add(Path.Combine(binPath, "MasterWithLTCG"));
            }
            else
            {
                // Regular standalone build with a single executable as output
                if (File.Exists(outputPath))
                {
                    outputPath = Path.GetDirectoryName(outputPath);
                }

                if (!Directory.Exists(outputPath))
                {
                    Debug.LogWarning("Cannot find build output directory: " + outputPath);
                    return;
                }

                destinations.Add(outputPath);
            }

            try
            {
                Debug.Log($"Copying {LibraryTitle} library file to build output directory... ");
                foreach (string destination in destinations)
                {
                    if (!Directory.Exists(destination))
                        continue;

                    File.Copy(libraryPath, Path.Combine(destination, LibraryName), true);
                }
            }
            catch (IOException ex)
            {
                Debug.LogError($"Exception while trying to copy {LibraryTitle} library file: " + ex.Message);
            }
        }
    }
}