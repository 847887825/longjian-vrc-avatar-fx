using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongjianTools
{
    /// <summary>
    /// Centralized, zero-hardcode configuration for the Longjian VRC Avatar FX Toolkit.
    /// Automatically discovers the active Avatar root containing "Longjian_ArmorSystem"
    /// and stores reports/backups strictly inside the local Unity project's Temp/Library folders.
    /// </summary>
    public static class LongjianToolkitConfig
    {
        private const string PrefAvatarName = "LongjianFX_AvatarRootName";
        private const string PrefBaseDir = "LongjianFX_BaseDir";
        private const string PrefSystemRoot = "LongjianFX_SystemRootName";

        public const string DefaultBaseDir = "Assets/longjian/Converted";
        public const string DefaultSystemRootName = "Longjian_ArmorSystem";

        public static string AvatarRootName
        {
            get => EditorPrefs.GetString(PrefAvatarName, string.Empty);
            set => EditorPrefs.SetString(PrefAvatarName, value ?? string.Empty);
        }

        public static string BaseDir
        {
            get => EditorPrefs.GetString(PrefBaseDir, DefaultBaseDir);
            set => EditorPrefs.SetString(PrefBaseDir, string.IsNullOrWhiteSpace(value) ? DefaultBaseDir : value.TrimEnd('/'));
        }

        public static string SystemRootName
        {
            get => EditorPrefs.GetString(PrefSystemRoot, DefaultSystemRootName);
            set => EditorPrefs.SetString(PrefSystemRoot, string.IsNullOrWhiteSpace(value) ? DefaultSystemRootName : value.Trim());
        }

        public static string ProjectRoot => Path.GetDirectoryName(Application.dataPath) ?? Directory.GetCurrentDirectory();

        public static string ReportDir => Path.Combine(ProjectRoot, "Temp", "LongjianFX_Reports");

        public static string BackupMeshDir => Path.Combine(ProjectRoot, "Library", "LongjianFX_Backups", "Meshes");

        public static string BackupAnimDir => Path.Combine(ProjectRoot, "Library", "LongjianFX_Backups", "Animations");

        /// <summary>
        /// Locates the target avatar GameObject in the active scene:
        /// 1) Explicit EditorPrefs AvatarRootName if set,
        /// 2) Selected object or its root if it contains Longjian_ArmorSystem,
        /// 3) First root GameObject in the active scene containing Longjian_ArmorSystem.
        /// </summary>
        public static GameObject FindAvatarRoot(string logTag = "[LongjianFX]")
        {
            string configured = AvatarRootName;
            if (!string.IsNullOrWhiteSpace(configured))
            {
                var named = GameObject.Find(configured);
                if (named != null) return named;
            }

            if (Selection.activeGameObject != null)
            {
                Transform root = Selection.activeGameObject.transform.root;
                if (root != null && root.Find(SystemRootName) != null)
                    return root.gameObject;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                foreach (var rootGo in scene.GetRootGameObjects())
                {
                    if (rootGo.transform.Find(SystemRootName) != null)
                        return rootGo;
                }
            }

            Debug.LogError(
                $"{logTag} Could not locate an Avatar root containing '{SystemRootName}' in the active scene. " +
                "Select your Avatar root in the Hierarchy or configure it via 'Longjian/Toolkit Settings...'.");
            return null;
        }
    }

    /// <summary>
    /// Simple Unity Editor window to configure avatar root name and asset paths without editing C# source.
    /// </summary>
    public sealed class LongjianToolkitSettingsWindow : EditorWindow
    {
        private string _avatarName;
        private string _baseDir;
        private string _systemRoot;

        [MenuItem("Longjian/Toolkit Settings... (配置工具路径与模型根节点)", priority = 1)]
        public static void ShowWindow()
        {
            var win = GetWindow<LongjianToolkitSettingsWindow>("Longjian FX Settings");
            win.minSize = new Vector2(420f, 190f);
            win.Show();
        }

        private void OnEnable()
        {
            _avatarName = LongjianToolkitConfig.AvatarRootName;
            _baseDir = LongjianToolkitConfig.BaseDir;
            _systemRoot = LongjianToolkitConfig.SystemRootName;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Longjian VRC Avatar FX Toolkit — Project Settings", EditorStyles.boldLabel);
            EditorGUILayout.Space(4f);
            EditorGUILayout.HelpBox(
                "Leave 'Avatar Root Name' blank to auto-detect any active-scene Avatar containing the System Root child.",
                MessageType.Info);

            _avatarName = EditorGUILayout.TextField("Avatar Root Name (Optional)", _avatarName);
            _systemRoot = EditorGUILayout.TextField("FX System Child Name", _systemRoot);
            _baseDir = EditorGUILayout.TextField("Converted Assets Dir", _baseDir);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Reports Output:", LongjianToolkitConfig.ReportDir, EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Backups Dir:", LongjianToolkitConfig.BackupMeshDir, EditorStyles.miniLabel);

            EditorGUILayout.Space(8f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Settings"))
            {
                LongjianToolkitConfig.AvatarRootName = _avatarName;
                LongjianToolkitConfig.SystemRootName = _systemRoot;
                LongjianToolkitConfig.BaseDir = _baseDir;
                Debug.Log("[LongjianFX] Saved toolkit settings.");
            }
            if (GUILayout.Button("Test Auto-Detect"))
            {
                var go = LongjianToolkitConfig.FindAvatarRoot();
                if (go != null)
                {
                    Selection.activeGameObject = go;
                    Debug.Log("[LongjianFX] Detected Avatar Root: " + go.name, go);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }
}
