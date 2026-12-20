using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongjianTools
{
    public static class LongjianHanyingjue38sUpgrade
    {
        private const string AudioHyjPath = "Assets/longjian/Converted/Audio/Longjian_Hanyingjue_37s.ogg";
        private const string HyjAnimPath = "Assets/longjian/Converted/Animations/Hero/Hero_Action_Hanyingjue.anim";
        private const string OrbitAnimPath = "Assets/longjian/Converted/Animations/Hero/Hero_HYJ_OrbitCam_31s.anim";
        private const string CamAnimRelPath = "Longjian_ArmorSystem/Longjian_OrbitCamRig/OrbitPivot/Camera_HYJ_Orbit";
        private static string BackupDir => LongjianToolkitConfig.BackupAnimDir;
        private static string ReportDir => LongjianToolkitConfig.ReportDir;

        // Monotonic piecewise-linear anchors: original 30s -> crisp 37.15s (reference-clip-hyj 00:00:18.85..00:00:56.00)
        //   0.00 ->  0.00  Instant "嘿!" (0.05s) + chest flash (0.33s) — ZERO dead-air delay!
        //   2.46 ->  2.35  "哈啊!" -> Ice erupts from ground (exact 2.35s!)
        //  11.00 -> 10.15  SHOUT "寒——影——决!!" (10.25s "寒", 11.05s "影", 11.85-13.05s "决!!")
        //  14.00 -> 13.70  HUGE ICE SHATTER + "喝啊!!" explosion (exact 13.70s!)
        //  23.15 -> 23.25  Climax roar "喝啊啊啊!!" begins -> hands snap forward
        //  23.55 -> 23.70  Full double-claw forward lunge locked -> FULL-ROOM BARRAGE FIRES
        //  27.45 -> 32.55  Sustained 8.85s full-room ice volley completes cleanly
        //  30.00 -> 37.15  Graceful heroic recovery + frost dissipation finishes at 37.15s
        //  30.20 -> 37.35  OrbitCam clean tail
        private static readonly float[] OldAnchors = { 0.00f, 2.46f, 11.00f, 14.00f, 23.15f, 23.55f, 27.45f, 30.00f, 30.20f };
        private static readonly float[] NewAnchors = { 0.00f, 2.35f, 10.15f, 13.70f, 23.25f, 23.70f, 32.55f, 37.15f, 37.35f };



        [MenuItem("Longjian/同步寒影决00:19起手37.15秒含台词版 (Sync HYJ 37.15s)")]
        public static void Apply3715UpgradeAndVerify()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[LongjianHYJ37] Please exit Play Mode first.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== Longjian Hanyingjue 37.15s (hyj-ref 00:18.85-00:56.00) Upgrade ===");
            sb.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            // 1. Reimport crisp 37.15s Longjian_Hanyingjue_37s.ogg and assign to SFX_Hanyingjue
            AssetDatabase.ImportAsset(AudioHyjPath, ImportAssetOptions.ForceUpdate);
            var clipHyj = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioHyjPath);
            if (clipHyj == null)
            {
                Debug.LogError("[LongjianHYJ37] Failed to load " + AudioHyjPath);
                return;
            }
            sb.AppendLine(string.Format("[OK] AudioClip loaded: {0}, length={1:F3}s, channels={2}, freq={3}",
                clipHyj.name, clipHyj.length, clipHyj.channels, clipHyj.frequency));

            var avatar = LongjianToolkitConfig.FindAvatarRoot();
            if (avatar == null)
            {
                Debug.LogError("[LongjianHYJ37] Avatar <AvatarRoot> not found.");
                return;
            }
            var sys = avatar.transform.Find("Longjian_ArmorSystem");
            var sfxT = sys != null ? sys.Find("Longjian_SFX/SFX_Hanyingjue") : null;
            if (sfxT != null)
            {
                var audioSrc = sfxT.GetComponent<AudioSource>();
                if (audioSrc != null)
                {
                    Undo.RecordObject(audioSrc, "Assign 37.15s Hanyingjue AudioClip");
                    audioSrc.clip = clipHyj;
                    audioSrc.volume = 1.0f;
                    audioSrc.playOnAwake = true;
                    audioSrc.loop = false;
                    audioSrc.minDistance = 8f;
                    audioSrc.maxDistance = 65f;
                    EditorUtility.SetDirty(audioSrc);
                    sb.AppendLine("[OK] SFX_Hanyingjue assigned to Longjian_Hanyingjue_37s.ogg (vol=1.0, 37.15s)");
                }
            }

            // 2. Restore clean 30s backup clips before remapping so timings are 100% exact without double-warp!
            string bakHyj = Path.Combine(BackupDir, "Hero_Action_Hanyingjue_30s.anim");
            string bakOrbit = Path.Combine(BackupDir, "Hero_HYJ_OrbitCam_31s_orig.anim");
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            if (File.Exists(bakHyj) && File.Exists(bakOrbit))
            {
                File.Copy(bakHyj, Path.Combine(projectRoot, HyjAnimPath), true);
                File.Copy(bakOrbit, Path.Combine(projectRoot, OrbitAnimPath), true);
                AssetDatabase.ImportAsset(HyjAnimPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(OrbitAnimPath, ImportAssetOptions.ForceUpdate);
                sb.AppendLine("[OK] Restored pristine 30s backups cleanly prior to 37.15s remap.");
            }
            else
            {
                sb.AppendLine("[WARN] 30s backup files not found; aborting remap to prevent double-warp.");
                return;
            }

            // 3. Remap Hero_Action_Hanyingjue.anim (30.00s -> 37.15s)
            var hyjClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HyjAnimPath);
            if (hyjClip != null)
            {
                int curveCount = RemapAnimationClip(hyjClip, true, sb);
                EditorUtility.SetDirty(hyjClip);
                sb.AppendLine(string.Format("[OK] Remapped Hero_Action_Hanyingjue.anim: {0} curves, new length={1:F2}s", curveCount, hyjClip.length));
            }

            // 4. Remap Hero_HYJ_OrbitCam_31s.anim (30.20s -> 37.35s) AND keep remote Camera.m_Enabled fix!
            var orbitClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(OrbitAnimPath);
            if (orbitClip != null)
            {
                int curveCount = RemapAnimationClip(orbitClip, false, sb);
                float stopT = Mathf.Max(37.35f, orbitClip.length);
                float offT = stopT - 0.65f; // 36.70s
                var camEnableBinding = EditorCurveBinding.FloatCurve(CamAnimRelPath, typeof(Camera), "m_Enabled");
                var camEnableCurve = new AnimationCurve(
                    new Keyframe(0.00f, 1.0f, float.PositiveInfinity, float.PositiveInfinity),
                    new Keyframe(offT,  0.0f, float.PositiveInfinity, float.PositiveInfinity),
                    new Keyframe(stopT, 0.0f, float.PositiveInfinity, float.PositiveInfinity)
                );
                AnimationUtility.SetEditorCurve(orbitClip, camEnableBinding, camEnableCurve);
                EditorUtility.SetDirty(orbitClip);
                sb.AppendLine(string.Format("[OK] Remapped Hero_HYJ_OrbitCam_31s.anim: {0} curves, new length={1:F2}s + Camera.m_Enabled (0.00:1 -> {2:F2}:0)", curveCount, orbitClip.length, offT));
            }

            // 5. Save assets & scene cleanly
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            bool saved = EditorSceneManager.SaveOpenScenes();
            sb.AppendLine("SaveOpenScenes=" + saved + " isDirty=" + EditorSceneManager.GetActiveScene().isDirty);


            Directory.CreateDirectory(ReportDir);
            string reportPath = Path.Combine(ReportDir, "hyj3715_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("[LongjianHYJ37] Completed! Report saved to: " + reportPath + "\n" + sb.ToString());
        }

        private static float MapTime(float tOld)
        {
            if (tOld <= OldAnchors[0]) return NewAnchors[0];
            int last = OldAnchors.Length - 1;
            if (tOld >= OldAnchors[last]) return NewAnchors[last] + (tOld - OldAnchors[last]);

            for (int i = 0; i < last; i++)
            {
                if (tOld <= OldAnchors[i + 1])
                {
                    float u = (tOld - OldAnchors[i]) / (OldAnchors[i + 1] - OldAnchors[i]);
                    return Mathf.Lerp(NewAnchors[i], NewAnchors[i + 1], u);
                }
            }
            return tOld;
        }

        private static float GetSlope(float tOld, bool incoming)
        {
            int last = OldAnchors.Length - 1;
            int seg = 0;
            for (int i = 0; i < last; i++)
            {
                if (incoming)
                {
                    if (tOld <= OldAnchors[i + 1] + 1e-5f) { seg = i; break; }
                }
                else
                {
                    if (tOld < OldAnchors[i + 1] - 1e-5f) { seg = i; break; }
                }
                seg = i;
            }
            return (NewAnchors[seg + 1] - NewAnchors[seg]) / (OldAnchors[seg + 1] - OldAnchors[seg]);
        }

        private static int RemapAnimationClip(AnimationClip clip, bool isMainHyj, StringBuilder sb)
        {
            Undo.RecordObject(clip, "Remap " + clip.name + " to 37.15s");
            var bindings = AnimationUtility.GetCurveBindings(clip);

            foreach (var b in bindings)
            {
                var oldCurve = AnimationUtility.GetEditorCurve(clip, b);
                if (oldCurve == null) continue;

                if (isMainHyj && b.path.EndsWith("SFX_Hanyingjue") && b.propertyName == "m_IsActive")
                {
                    var sfxCurve = new AnimationCurve(
                        new Keyframe(0.00f, 1.0f, float.PositiveInfinity, float.PositiveInfinity),
                        new Keyframe(37.05f, 0.0f, float.PositiveInfinity, float.PositiveInfinity),
                        new Keyframe(37.15f, 0.0f, float.PositiveInfinity, float.PositiveInfinity)
                    );
                    AnimationUtility.SetEditorCurve(clip, b, sfxCurve);
                    sb.AppendLine("  [SFX Curve] SFX_Hanyingjue -> (0.00:1) (37.05:0) (37.15:0)");
                    continue;
                }

                var keys = oldCurve.keys;
                var newKeys = new Keyframe[keys.Length];
                for (int i = 0; i < keys.Length; i++)
                {
                    var k = keys[i];
                    float newT = MapTime(k.time);
                    float sIn = GetSlope(k.time, true);
                    float sOut = GetSlope(k.time, false);

                    float inTan = (float.IsInfinity(k.inTangent) || float.IsNaN(k.inTangent)) ? k.inTangent : (k.inTangent / sIn);
                    float outTan = (float.IsInfinity(k.outTangent) || float.IsNaN(k.outTangent)) ? k.outTangent : (k.outTangent / sOut);

                    var nk = new Keyframe(newT, k.value, inTan, outTan);
                    nk.weightedMode = k.weightedMode;
                    nk.inWeight = k.inWeight;
                    nk.outWeight = k.outWeight;
                    newKeys[i] = nk;
                }

                var newCurve = new AnimationCurve(newKeys);
                newCurve.preWrapMode = oldCurve.preWrapMode;
                newCurve.postWrapMode = oldCurve.postWrapMode;
                AnimationUtility.SetEditorCurve(clip, b, newCurve);

                if (isMainHyj && b.propertyName == "m_IsActive" && b.path.Contains("Longjian_VFX"))
                {
                    string ks = "";
                    for (int i = 0; i < newKeys.Length; i++)
                        ks += string.Format("({0:F2}:{1:F0}) ", newKeys[i].time, newKeys[i].value);
                    sb.AppendLine("  [VFX] " + b.path.Replace("Longjian_ArmorSystem/Longjian_VFX/", "") + " : " + ks);
                }
            }

            return bindings.Length;
        }
    }
}
