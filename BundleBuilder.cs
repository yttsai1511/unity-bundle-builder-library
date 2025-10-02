using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace UnityEditor
{
    public sealed partial class BundleBuilder
    {
        public sealed class BuilderSettings
        {
            public string AssetDirectory = "Assets/AssetBundles";

            public bool UseStreamingAssets = true;

            public string OutputDirectory = "AssetBundles";

            public string[] ExcludeDirectories = { "Packages" };

            public string[] ExcludeExtensions = { ".cs" };

            public string PathSeparator = "$";

            public string VariantName = "bundle";

            public string CatalogFileName = "catalog.txt";

            public BuildAssetBundleOptions BuildOptions = BuildAssetBundleOptions.None;

            /// <summary>
            /// Get the complete output path
            /// </summary>
            public string GetOutputPath()
            {
                if (UseStreamingAssets)
                {
                    string path = Path.Combine(Application.streamingAssetsPath, OutputDirectory);
                    return Path.GetFullPath(path);
                }
                else
                {
                    if (Path.IsPathRooted(OutputDirectory))
                    {
                        return OutputDirectory;
                    }
                    else
                    {
                        string path = Path.Combine(Application.dataPath, "..", OutputDirectory);
                        return Path.GetFullPath(path);
                    }
                }
            }

            /// <summary>
            /// Save configuration to file
            /// </summary>
            public void SaveToFile(string path)
            {
                string json = JsonUtility.ToJson(this, true);
                File.WriteAllText(path, json);
            }

            /// <summary>
            /// Load configuration from file
            /// </summary>
            public void LoadFromFile(string path)
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    JsonUtility.FromJsonOverwrite(json, this);
                }
            }

            /// <summary>
            /// Get default configuration file path
            /// </summary>
            public static string GetDefaultConfigPath()
            {
                string path = Path.Combine(Application.dataPath, "BundleBuilderSettings.json");
                return Path.GetFullPath(path);
            }
        }

        public readonly BuilderSettings Settings = new BuilderSettings();

        /// <summary>
        /// Remove all registered AssetBundle names (quick operation, resource labels retained)
        /// </summary>
        public void RemoveBundleNames()
        {
            string[] bundleNames = AssetDatabase.GetAllAssetBundleNames();

            foreach (string name in bundleNames)
            {
                AssetDatabase.RemoveAssetBundleName(name, true);
            }

            AssetDatabase.RemoveUnusedAssetBundleNames();
            AssetDatabase.Refresh();

            Debug.Log($"[BundleBuilder] Removed {bundleNames.Length} bundle names.");
        }

        /// <summary>
        /// Clear all asset bundle labels (complete cleanup, including names)
        /// </summary>
        public void ClearAssetLabels()
        {
            string[] bundleNames = AssetDatabase.GetAllAssetBundleNames();
            int clearedCount = 0;

            foreach (string bundleName in bundleNames)
            {
                string[] assetPaths = AssetDatabase.GetAssetPathsFromAssetBundle(bundleName);
                foreach (string assetPath in assetPaths)
                {
                    AssetImporter importer = AssetImporter.GetAtPath(assetPath);
                    if (importer != null)
                    {
                        importer.SetAssetBundleNameAndVariant(null, null);
                        clearedCount++;
                    }
                }
                AssetDatabase.RemoveAssetBundleName(bundleName, true);
            }

            AssetDatabase.RemoveUnusedAssetBundleNames();
            AssetDatabase.Refresh();

            Debug.Log($"[BundleBuilder] Cleared {clearedCount} asset labels from {bundleNames.Length} bundles.");
        }

        /// <summary>
        /// Set the AssetBundle label for the resources
        /// </summary>
        /// <returns>The list of labeled resource paths</returns>
        public List<string> SetAssetLabels()
        {
            string[] allAssetPaths = AssetDatabase.GetAllAssetPaths();
            List<string> catalog = new List<string>();

            foreach (string assetPath in allAssetPaths)
            {
                if (catalog.Contains(assetPath))
                {
                    continue;
                }

                if (!assetPath.StartsWith(Settings.AssetDirectory))
                {
                    continue;
                }

                if (IsExcludedDirectory(assetPath))
                {
                    continue;
                }

                if (IsExcludedExtension(assetPath))
                {
                    continue;
                }

                if (Directory.Exists(assetPath))
                {
                    continue;
                }

                string assetLabel = GenerateLabel(assetPath);
                AssetImporter importer = AssetImporter.GetAtPath(assetPath);
                if (importer != null)
                {
                    importer.SetAssetBundleNameAndVariant(assetLabel, Settings.VariantName);
                    catalog.Add(assetPath);
                    Debug.Log($"[BundleBuilder] Set label: {assetLabel}");
                }

                string[] dependencies = AssetDatabase.GetDependencies(assetPath);
                foreach (string dependency in dependencies)
                {
                    if (catalog.Contains(dependency))
                    {
                        continue;
                    }

                    if (IsExcludedDirectory(dependency) || IsExcludedExtension(dependency))
                    {
                        continue;
                    }

                    string dependencyLabel = GenerateLabel(dependency);
                    AssetImporter dependencyImporter = AssetImporter.GetAtPath(dependency);
                    if (dependencyImporter != null)
                    {
                        dependencyImporter.SetAssetBundleNameAndVariant(dependencyLabel, Settings.VariantName);
                        catalog.Add(dependency);
                        Debug.Log($"[BundleBuilder] Set dependency label: {dependencyLabel}");
                    }
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"[BundleBuilder] Set labels for {catalog.Count} assets.");

            return catalog;
        }

        /// <summary>
        /// Build AssetBundles
        /// </summary>
        /// <param name="catalog">The resource list (optional, used to generate catalog file)</param>
        public void BuildBundles(List<string> catalog = null)
        {
            string outputPath = Settings.GetOutputPath();

            if (!Directory.Exists(outputPath))
            {
                Directory.CreateDirectory(outputPath);
            }

            BuildPipeline.BuildAssetBundles(
                outputPath,
                Settings.BuildOptions,
                EditorUserBuildSettings.activeBuildTarget
            );

            if (catalog != null && catalog.Count > 0)
            {
                string catalogPath = Path.Combine(outputPath, Settings.CatalogFileName);
                File.WriteAllText(catalogPath, string.Join("\n", catalog));
                Debug.Log($"[BundleBuilder] Catalog saved to: {catalogPath}");
            }

            AssetDatabase.Refresh();
            Debug.Log($"[BundleBuilder] AssetBundles built to: {outputPath}");
        }

        /// <summary>
        /// Start the build pipeline
        /// </summary>
        public void StartBuildPipeline()
        {
            Debug.Log("[BundleBuilder] Starting build pipeline...");

            RemoveBundleNames();
            List<string> catalog = SetAssetLabels();
            BuildBundles(catalog);

            Debug.Log("[BundleBuilder] Build pipeline completed!");
        }

        /// <summary>
        /// Generate AssetBundle label name
        /// </summary>
        private string GenerateLabel(string assetPath)
        {
            return assetPath.Replace("/", Settings.PathSeparator);
        }

        /// <summary>
        /// Determine if it is an excluded directory
        /// </summary>
        private bool IsExcludedDirectory(string path)
        {
            foreach (string excludeDir in Settings.ExcludeDirectories)
            {
                if (path.StartsWith(excludeDir))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Determine if it is an excluded file extension
        /// </summary>
        private bool IsExcludedExtension(string path)
        {
            foreach (string ext in Settings.ExcludeExtensions)
            {
                if (path.EndsWith(ext))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
