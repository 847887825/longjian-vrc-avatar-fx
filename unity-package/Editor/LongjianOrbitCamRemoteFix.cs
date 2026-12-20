using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongjianTools
{
    public static class LongjianOrbitCamRemoteFix
    {
        private const string OrbitPlayPath = "Assets/longjian/Converted/Animations/Hero/Hero_HYJ_OrbitCam_31s.anim";
        private const string OrbitOffPath = "Assets/longjian/Converted/Animations/Hero/LJ_OrbitCam_OFF.anim";
        private const string CamAnimRelPath = "Longjian_ArmorSystem/Longjian_OrbitCamRig/OrbitPivot/Camera_HYJ_Orbit";
        private static string ReportDir => LongjianToolkitConfig.ReportDir;



        [MenuItem("Longjian/修复多人环绕镜头黑屏 (Fix Remote OrbitCam Black Screen)")]
        public static void ApplyFixAndVerify()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[LongjianOrbitCamFix] Please exit Play Mode first.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== Longjian Remote OrbitCam Anti-Black-Screen Fix ===");
            sb.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            // 1. Add explicit Camera.m_Enabled curve to Hero_HYJ_OrbitCam_31s.anim
            //    VRChat disables ALL Camera components on remote avatars at load time;
            //    animating Camera.m_Enabled = 1 explicitly re-enables it for Friends / Show Avatar!
            var playClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(OrbitPlayPath);
            if (playClip != null)
            {
                Undo.RecordObject(playClip, "Add Camera.m_Enabled to OrbitCam Play");
                float stopT = Mathf.Max(38.20f, playClip.length);
                float offT = stopT - 0.65f; // 37.55s (matches Camera_HYJ_Orbit m_IsActive OFF!)

                var camEnableBinding = EditorCurveBinding.FloatCurve(CamAnimRelPath, typeof(Camera), "m_Enabled");
                var camEnableCurve = new AnimationCurve(
                    new Keyframe(0.00f, 1.0f, float.PositiveInfinity, float.PositiveInfinity),
                    new Keyframe(offT,  0.0f, float.PositiveInfinity, float.PositiveInfinity),
                    new Keyframe(stopT, 0.0f, float.PositiveInfinity, float.PositiveInfinity)
                );
                AnimationUtility.SetEditorCurve(playClip, camEnableBinding, camEnableCurve);
                EditorUtility.SetDirty(playClip);
                sb.AppendLine(string.Format("[OK] Hero_HYJ_OrbitCam_31s.anim: added Camera.m_Enabled (0.00:1 -> {0:F2}:0 -> {1:F2}:0)", offT, stopT));
            }

            // 2. Add explicit Camera.m_Enabled = 0 to LJ_OrbitCam_OFF.anim (WD=OFF clean default!)
            var offClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(OrbitOffPath);
            if (offClip != null)
            {
                Undo.RecordObject(offClip, "Add Camera.m_Enabled=0 to OrbitCam OFF");
                var camEnableBinding = EditorCurveBinding.FloatCurve(CamAnimRelPath, typeof(Camera), "m_Enabled");
                var camOffCurve = new AnimationCurve(
                    new Keyframe(0.00f, 0.0f, float.PositiveInfinity, float.PositiveInfinity),
                    new Keyframe(0.10f, 0.0f, float.PositiveInfinity, float.PositiveInfinity)
                );
                AnimationUtility.SetEditorCurve(offClip, camEnableBinding, camOffCurve);
                EditorUtility.SetDirty(offClip);
                sb.AppendLine("[OK] LJ_OrbitCam_OFF.anim: added Camera.m_Enabled = 0 (WD=OFF safe)");
            }

            // 3. Configure Camera_HYJ_Orbit cleanly for Desktop + VR remote clients
            var avatar = LongjianToolkitConfig.FindAvatarRoot();
            if (avatar == null)
            {
                Debug.LogError("[LongjianOrbitCamFix] Avatar not found.");
                return;
            }
            var camT = avatar.transform.Find(CamAnimRelPath);
            var overlayT = avatar.transform.Find("Longjian_ArmorSystem/Longjian_OrbitCamRig/HYJ_OrbitScreenOverlay");

            Camera orbitCam = null;
            if (camT != null)
            {
                orbitCam = camT.GetComponent<Camera>();
                if (orbitCam != null)
                {
                    Undo.RecordObject(orbitCam, "Configure Camera_HYJ_Orbit for remote & VR");
                    orbitCam.enabled = false; // Default OFF; Animator explicitly flips 0 -> 1 -> 0!
                    orbitCam.stereoTargetEye = StereoTargetEyeMask.None; // Clean 2D RenderTexture on both Desktop & VR!
                    orbitCam.backgroundColor = new Color(0.03f, 0.06f, 0.12f, 1.0f); // Live RT always outputs alpha=1.0 & non-zero luma
                    EditorUtility.SetDirty(orbitCam);
                    sb.AppendLine("[OK] Camera_HYJ_Orbit: enabled=false (default), stereoTargetEye=None, bgColor=(0.03,0.06,0.12,1.0), cullingMask=0x" + orbitCam.cullingMask.ToString("X8"));
                }
            }

            // 4. Verify Longjian_OrbitCamOverlay shader compiles with zero errors + check overlay mesh bounds
            var shader = Shader.Find("Custom/Longjian_OrbitCamOverlay");
            bool shaderHasErr = shader == null || ShaderUtil.ShaderHasError(shader);
            sb.AppendLine("[CHECK] Shader Custom/Longjian_OrbitCamOverlay found=" + (shader != null) + " hasError=" + shaderHasErr);

            if (overlayT != null)
            {
                var mf = overlayT.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    sb.AppendLine("[CHECK] HYJ_OrbitScreenOverlay mesh bounds=" + mf.sharedMesh.bounds.ToString("F2"));
                }
            }

            // 5. Runtime-equivalent test of the shader's anti-black-screen discard guard!
            TestOverlayGuard(orbitCam, overlayT, sb);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            bool saved = EditorSceneManager.SaveOpenScenes();
            sb.AppendLine("SaveOpenScenes=" + saved + " isDirty=" + EditorSceneManager.GetActiveScene().isDirty);


            Directory.CreateDirectory(ReportDir);
            string reportPath = Path.Combine(ReportDir, "orbitcam_remote_fix_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("[LongjianOrbitCamFix] Completed! Report: " + reportPath + "\n" + sb.ToString());
        }

        private static void TestOverlayGuard(Camera orbitCam, Transform overlayT, StringBuilder sb)
        {
            if (orbitCam == null || overlayT == null) return;
            var mr = overlayT.GetComponent<MeshRenderer>();
            if (mr == null || mr.sharedMaterial == null) return;

            var testRt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGBHalf);
            testRt.Create();
            var viewRt = new RenderTexture(256, 256, 24);
            var readTex = new Texture2D(256, 256, TextureFormat.RGB24, false);
            var matCopy = new Material(mr.sharedMaterial);
            var camGo = new GameObject("__TestViewerCam__");
            var quadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);

            try
            {
                // Place test viewer & overlay quad isolated at (150, 0, 150)
                camGo.transform.position = new Vector3(150f, 1.5f, 153f);
                camGo.transform.LookAt(new Vector3(150f, 1.5f, 150f));
                var vcam = camGo.AddComponent<Camera>();
                vcam.clearFlags = CameraClearFlags.SolidColor;
                vcam.backgroundColor = new Color(0.20f, 0.80f, 0.30f, 1.0f); // Bright green = untouched viewer world!
                vcam.targetTexture = viewRt;

                quadGo.transform.position = new Vector3(150f, 1.5f, 150f);
                quadGo.transform.localScale = Vector3.one * 5f;
                var qmr = quadGo.GetComponent<MeshRenderer>();
                matCopy.SetTexture("_MainTex", testRt);
                matCopy.SetFloat("_OverlayAlpha", 1.0f);
                matCopy.SetFloat("_MaxDistance", 12.0f);
                matCopy.SetFloat("_FadeRange", 2.0f);
                qmr.sharedMaterial = matCopy;

                // CASE A: Unrendered black RT (0,0,0,0) -> simulating Stranger whose client stripped Camera!
                RenderTexture.active = testRt;
                GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
                RenderTexture.active = null;

                vcam.Render();
                RenderTexture.active = viewRt;
                readTex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                readTex.Apply();
                RenderTexture.active = null;
                Color centerA = readTex.GetPixel(128, 128);
                bool strangerSafe = (centerA.g > 0.65f && centerA.r < 0.35f); // Bright green background visible -> NOT BLACK!
                sb.AppendLine(string.Format("[TEST A - Stripped/Black RT (Stranger)] centerPixel={0} -> antiBlackScreenPass={1}", centerA.ToString("F2"), strangerSafe));

                // CASE B: Live rendered RT (blue icy frame alpha=1) -> simulating Friend / Local!
                RenderTexture.active = testRt;
                GL.Clear(true, true, new Color(0.15f, 0.45f, 0.90f, 1.0f));
                RenderTexture.active = null;

                vcam.Render();
                RenderTexture.active = viewRt;
                readTex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                readTex.Apply();
                RenderTexture.active = null;
                Color centerB = readTex.GetPixel(128, 128);
                bool friendOrbitWorks = (centerB.b > 0.70f && centerB.g < 0.60f); // Live blue RT shown full-screen!
                sb.AppendLine(string.Format("[TEST B - Live Rendered RT (Local/Friend)] centerPixel={0} -> liveOrbitPass={1}", centerB.ToString("F2"), friendOrbitWorks));
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(quadGo);
                UnityEngine.Object.DestroyImmediate(matCopy);
                UnityEngine.Object.DestroyImmediate(readTex);
                UnityEngine.Object.DestroyImmediate(viewRt);
                UnityEngine.Object.DestroyImmediate(testRt);
            }
        }
    }
}
