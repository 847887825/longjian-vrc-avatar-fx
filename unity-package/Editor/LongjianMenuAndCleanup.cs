using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongjianTools
{
    public static class LongjianMenuAndCleanup
    {
        private const string MenuPath = "Assets/longjian/Converted/Longjian_Menu.asset";
        private const string FxPath = "Assets/longjian/Converted/Animations/Longjian_FX.controller";
        private static string ReportDir => LongjianToolkitConfig.ReportDir;



        [MenuItem("Longjian/清理音效开关与龙莹异能锁 (Remove SFX Toggle & Morpher)")]
        public static void ApplyCleanup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[LongjianCleanup] Please exit Play Mode first.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== Longjian Cleanup: Remove SFX Toggle & Morpher ===");
            sb.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            // 1. Remove "音效开关" (Longjian_SFX) & "龙莹异能锁" (Longjian_Morpher) from Longjian_Menu.asset
            var menuAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MenuPath);
            if (menuAsset != null)
            {
                Undo.RecordObject(menuAsset, "Remove SFX & Morpher from Longjian_Menu");
                var so = new SerializedObject(menuAsset);
                var controls = so.FindProperty("controls");
                if (controls != null && controls.isArray)
                {
                    for (int i = controls.arraySize - 1; i >= 0; i--)
                    {
                        var elem = controls.GetArrayElementAtIndex(i);
                        var nameProp = elem.FindPropertyRelative("name");
                        var paramNameProp = elem.FindPropertyRelative("parameter.name");
                        string cname = nameProp != null ? nameProp.stringValue : "";
                        string pname = paramNameProp != null ? paramNameProp.stringValue : "";
                        if (pname == "Longjian_SFX" || pname == "Longjian_Morpher" || cname.Contains("音效") || cname.Contains("异能锁"))
                        {
                            controls.DeleteArrayElementAtIndex(i);
                            sb.AppendLine(string.Format("[MENU] Removed item: name='{0}' param='{1}'", cname, pname));
                        }
                    }
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(menuAsset);
                    sb.AppendLine("[MENU] Remaining controls count=" + controls.arraySize);
                    for (int i = 0; i < controls.arraySize; i++)
                    {
                        var elem = controls.GetArrayElementAtIndex(i);
                        sb.AppendLine("  - " + elem.FindPropertyRelative("name").stringValue + " (" + elem.FindPropertyRelative("parameter.name").stringValue + ")");
                    }
                }
            }

            // 2. Remove Longjian_SFX_Mute, Longjian_Morpher_Toggle, Longjian_Touch_Trigger layers & params from Longjian_FX.controller
            var fx = AssetDatabase.LoadAssetAtPath<AnimatorController>(FxPath);
            if (fx != null)
            {
                Undo.RecordObject(fx, "Clean SFX/Morpher/Touch layers from Longjian_FX");
                for (int i = fx.layers.Length - 1; i >= 0; i--)
                {
                    string lname = fx.layers[i].name;
                    if (lname == "Longjian_SFX_Mute" || lname == "Longjian_Morpher_Toggle" || lname == "Longjian_Touch_Trigger")
                    {
                        fx.RemoveLayer(i);
                        sb.AppendLine("[FX] Removed layer: " + lname);
                    }
                }
                for (int i = fx.parameters.Length - 1; i >= 0; i--)
                {
                    string pname = fx.parameters[i].name;
                    if (pname == "Longjian_SFX" || pname == "Longjian_Morpher" || pname == "Longjian_Touch")
                    {
                        fx.RemoveParameter(i);
                        sb.AppendLine("[FX] Removed parameter: " + pname);
                    }
                }
                EditorUtility.SetDirty(fx);
                sb.AppendLine("[FX] Remaining layers=" + fx.layers.Length + ", params=" + fx.parameters.Length);
            }

            // 3. Strip stale Morpher curves from Idle / Henshin / Dehenshin animation clips so ZERO missing-path warnings remain
            string[] animPaths = {
                "Assets/longjian/Converted/Animations/LJ_Armored_Idle.anim",
                "Assets/longjian/Converted/Animations/LJ_Unarmored_Idle.anim",
                "Assets/longjian/Converted/Animations/LJ_Henshin_Sequence.anim",
                "Assets/longjian/Converted/Animations/LJ_Dehenshin_Sequence.anim"
            };
            foreach (var ap in animPaths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ap);
                if (clip == null) continue;
                int removed = 0;
                foreach (var b in AnimationUtility.GetCurveBindings(clip))
                {
                    if (b.path.Contains("Longjian_Morpher_Mount") || b.path.Contains("Morpher"))
                    {
                        AnimationUtility.SetEditorCurve(clip, b, null);
                        removed++;
                    }
                }
                if (removed > 0)
                {
                    EditorUtility.SetDirty(clip);
                    sb.AppendLine(string.Format("[ANIM] Stripped {0} Morpher curves from {1}", removed, clip.name));
                }
            }

            // 4. Scene updates: remove Longjian_Morpher_Mount, unmute all AudioSources permanently, prune ModularAvatarParameters
            var avatar = LongjianToolkitConfig.FindAvatarRoot();
            if (avatar != null)
            {
                var sys = avatar.transform.Find("Longjian_ArmorSystem");
                if (sys != null)
                {
                    // 4a. Destroy Longjian_Morpher_Mount (wrist morpher + contact receiver + bone proxy)
                    var morpherT = sys.Find("Longjian_Morpher_Mount");
                    if (morpherT != null)
                    {
                        Undo.DestroyObjectImmediate(morpherT.gameObject);
                        sb.AppendLine("[SCENE] Destroyed Longjian_ArmorSystem/Longjian_Morpher_Mount (wrist morpher removed)");
                    }

                    // 4b. Guarantee all AudioSources under Longjian_SFX are permanently unmuted
                    var sfxRoot = sys.Find("Longjian_SFX");
                    if (sfxRoot != null)
                    {
                        foreach (var src in sfxRoot.GetComponentsInChildren<AudioSource>(true))
                        {
                            Undo.RecordObject(src, "Ensure SFX unmuted");
                            src.mute = false;
                            src.enabled = true;
                            EditorUtility.SetDirty(src);
                            sb.AppendLine("[SFX] Permanently unmuted: " + src.name + " (vol=" + src.volume.ToString("F2") + ")");
                        }
                    }

                    // 4c. Remove Longjian_SFX, Longjian_Morpher, Longjian_Touch from ModularAvatarParameters component
                    foreach (var comp in sys.GetComponents<Component>())
                    {
                        if (comp == null || comp.GetType().Name != "ModularAvatarParameters") continue;
                        Undo.RecordObject(comp, "Remove SFX/Morpher/Touch from ModularAvatarParameters");
                        var so = new SerializedObject(comp);
                        var arr = so.FindProperty("parameters");
                        if (arr != null && arr.isArray)
                        {
                            for (int i = arr.arraySize - 1; i >= 0; i--)
                            {
                                var elem = arr.GetArrayElementAtIndex(i);
                                var nProp = elem.FindPropertyRelative("nameOrPrefix");
                                string pn = nProp != null ? nProp.stringValue : "";
                                if (pn == "Longjian_SFX" || pn == "Longjian_Morpher" || pn == "Longjian_Touch")
                                {
                                    arr.DeleteArrayElementAtIndex(i);
                                    sb.AppendLine("[MA_PARAMS] Removed parameter: " + pn);
                                }
                            }
                            so.ApplyModifiedProperties();
                            EditorUtility.SetDirty(comp);
                        }
                    }
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            bool saved = EditorSceneManager.SaveOpenScenes();
            sb.AppendLine("SaveOpenScenes=" + saved + " isDirty=" + EditorSceneManager.GetActiveScene().isDirty);


            Directory.CreateDirectory(ReportDir);
            string reportPath = Path.Combine(ReportDir, "menu_cleanup_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("[LongjianCleanup] Completed! Report: " + reportPath + "\n" + sb.ToString());
        }
    }
}
