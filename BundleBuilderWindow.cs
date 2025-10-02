using System.IO;
using UnityEngine;

namespace UnityEditor
{
    public sealed class BundleBuilderWindow : EditorWindow
    {
        private readonly BundleBuilder _bundleBuilder = new BundleBuilder();
        private Vector2 _scrollPosition;

        [MenuItem("Tools/AssetBundle/Open Builder Window")]
        public static void ShowWindow()
        {
            BundleBuilderWindow window = GetWindow<BundleBuilderWindow>("Bundle Builder");
            window.minSize = new Vector2(400, 500);
            window.Show();
        }

        public void OnEnable()
        {
            string defaultPath = BundleBuilder.BuilderSettings.GetDefaultConfigPath();
            if (File.Exists(defaultPath))
            {
                _bundleBuilder.Settings.LoadFromFile(defaultPath);
                Debug.Log($"[BundleBuilder] Auto-loaded configuration from: {defaultPath}");
            }
        }

        public void OnGUI()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            GUILayout.Space(10);
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("AssetBundle Builder", titleStyle);
            GUILayout.Space(10);

            DrawSeparator();

            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            GUILayout.Space(5);

            GUILayout.BeginHorizontal();
            _bundleBuilder.Settings.AssetDirectory = EditorGUILayout.TextField(
                new GUIContent("Asset Directory", "The directory of the assets to be packaged"),
                _bundleBuilder.Settings.AssetDirectory
            );

            if (GUILayout.Button("Select", GUILayout.Width(50)))
            {
                string selectedPath = EditorUtility.OpenFolderPanel(
                    "Select Asset Directory",
                    Application.dataPath,
                    string.Empty
                );

                if (!string.IsNullOrEmpty(selectedPath))
                {
                    selectedPath = selectedPath.Replace('\\', '/');
                    string dataPath = Application.dataPath.Replace('\\', '/');

                    if (selectedPath.StartsWith(dataPath))
                    {
                        _bundleBuilder.Settings.AssetDirectory = "Assets" + selectedPath.Substring(dataPath.Length);
                    }
                    else
                    {
                        EditorUtility.DisplayDialog(
                            "Invalid Path",
                            "You must select a folder inside the Assets directory.\n\n" +
                            "AssetBundle can only pack assets managed by Unity's AssetDatabase.",
                            "OK"
                        );
                    }
                }
            }
            GUILayout.EndHorizontal();

            EditorGUILayout.LabelField(
                "Asset Path:",
                GetPrivacyPath(_bundleBuilder.Settings.AssetDirectory, 2),
                EditorStyles.helpBox
            );

            GUILayout.Space(5);

            _bundleBuilder.Settings.UseStreamingAssets = EditorGUILayout.Toggle(
                new GUIContent("Use StreamingAssets", "Whether to output to StreamingAssets"),
                _bundleBuilder.Settings.UseStreamingAssets
            );

            GUILayout.BeginHorizontal();
            _bundleBuilder.Settings.OutputDirectory = EditorGUILayout.TextField(
               new GUIContent("Output Directory", "The output directory name or absolute path"),
                _bundleBuilder.Settings.OutputDirectory
            );

            if (GUILayout.Button("Select", GUILayout.Width(50)))
            {
                string defaultPath = _bundleBuilder.Settings.UseStreamingAssets
                    ? Application.streamingAssetsPath
                    : Application.dataPath;

                string outputDirectory = EditorUtility.OpenFolderPanel(
                    "Select Output Directory",
                    defaultPath,
                    string.Empty
                );

                if (!string.IsNullOrEmpty(outputDirectory))
                {
                    _bundleBuilder.Settings.OutputDirectory = outputDirectory;
                    _bundleBuilder.Settings.UseStreamingAssets = false;
                }
            }
            GUILayout.EndHorizontal();

            EditorGUILayout.LabelField(
                "Output Path:",
                GetPrivacyPath(_bundleBuilder.Settings.GetOutputPath(), 2),
                EditorStyles.helpBox
            );

            GUILayout.Space(5);

            _bundleBuilder.Settings.PathSeparator = EditorGUILayout.TextField(
               new GUIContent("Path Separator", "The path separator replacement character"),
                _bundleBuilder.Settings.PathSeparator
           );

            _bundleBuilder.Settings.VariantName = EditorGUILayout.TextField(
               new GUIContent("Variant Name", "The variant name of the AssetBundle"),
                _bundleBuilder.Settings.VariantName
           );

            _bundleBuilder.Settings.CatalogFileName = EditorGUILayout.TextField(
               new GUIContent("Catalog File Name", "The resource list file name"),
                _bundleBuilder.Settings.CatalogFileName
           );

            GUILayout.Space(5);

            _bundleBuilder.Settings.BuildOptions = (BuildAssetBundleOptions)EditorGUILayout.EnumFlagsField(
               new GUIContent("Build Options", "The build options of the AssetBundle"),
                _bundleBuilder.Settings.BuildOptions
           );

            GUILayout.Space(10);
            DrawSeparator();

            EditorGUILayout.LabelField("Operations", EditorStyles.boldLabel);
            GUILayout.Space(5);

            if (GUILayout.Button("Remove Bundle Names", GUILayout.Height(30)))
            {
                _bundleBuilder.RemoveBundleNames();
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Clear Asset Labels", GUILayout.Height(30)))
            {
                _bundleBuilder.ClearAssetLabels();
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Set Asset Labels", GUILayout.Height(30)))
            {
                _bundleBuilder.SetAssetLabels();
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Build Bundles", GUILayout.Height(30)))
            {
                _bundleBuilder.BuildBundles();
            }

            GUILayout.Space(10);
            DrawSeparator();

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };

            GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
            if (GUILayout.Button("Start Build Pipeline", buttonStyle, GUILayout.Height(50)))
            {
                _bundleBuilder.StartBuildPipeline();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);

            EditorGUILayout.HelpBox(
                "Build Pipeline will execute in order:\n" +
                "1. Remove Bundle Names\n" +
                "2. Set Asset Labels\n" +
                "3. Build Bundles",
                MessageType.Info
            );

            GUILayout.Space(10);
            DrawSeparator();

            EditorGUILayout.LabelField("Configuration", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "Config File:",
                GetPrivacyPath(BundleBuilder.BuilderSettings.GetDefaultConfigPath(), 2),
                EditorStyles.helpBox
            );
            GUILayout.Space(5);

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Save Config"))
            {
                string defaultPath = BundleBuilder.BuilderSettings.GetDefaultConfigPath();
                _bundleBuilder.Settings.SaveToFile(defaultPath);
                AssetDatabase.Refresh();
                Debug.Log($"[BundleBuilder] Configuration saved to: {defaultPath}");
            }

            if (GUILayout.Button("Load Config"))
            {
                string defaultPath = BundleBuilder.BuilderSettings.GetDefaultConfigPath();
                if (File.Exists(defaultPath))
                {
                    _bundleBuilder.Settings.LoadFromFile(defaultPath);
                    Repaint();
                    Debug.Log($"[BundleBuilder] Configuration loaded from: {defaultPath}");
                }
                else
                {
                    EditorUtility.DisplayDialog(
                        "File Not Found",
                        $"Default configuration file not found:\n{defaultPath}",
                        "OK"
                    );
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Draw a separator between sections
        /// </summary>
        private void DrawSeparator()
        {
            GUILayout.Space(5);
            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.5f));
            GUILayout.Space(5);
        }

        /// <summary>
        /// Get a privacy path to be displayed
        /// </summary>
        /// <param name="fullPath">The full path to be displayed</param>
        /// <param name="keepLevels">The number of levels to keep</param>
        /// <returns>The privacy path to be displayed</returns>
        private string GetPrivacyPath(string fullPath, int keepLevels = 2)
        {
            if (string.IsNullOrEmpty(fullPath))
                return string.Empty;

            fullPath = fullPath.Replace('\\', '/');

            if (fullPath.StartsWith("Assets/"))
            {
                return fullPath;
            }

            string[] parts = fullPath.Split('/');

            if (parts.Length <= keepLevels + 1)
            {
                return fullPath;
            }

            string drive = parts[0];
            string[] lastParts = new string[keepLevels];
            for (int i = 0; i < keepLevels; i++)
            {
                lastParts[i] = parts[parts.Length - keepLevels + i];
            }
            string lastPath = string.Join("/", lastParts);

            return $"{drive}/.../{lastPath}";
        }
    }
}
