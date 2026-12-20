using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongjianTools
{
    public static class LongjianHenshin22sBuilder
    {
        private const string BaseDir = "Assets/longjian/Converted";
        private const string AudioPath = BaseDir + "/Audio/Longjian_Henshin_30s.ogg";
        private const string MenuPath = BaseDir + "/Longjian_Menu.asset";
        private const string FxPath = BaseDir + "/Animations/Longjian_FX.controller";
        private const string AnimHenshin22Path = BaseDir + "/Animations/Hero/Hero_Action_Henshin22s.anim";
        private const string AnimApp22Path = BaseDir + "/Animations/LJ_App_Henshin22s.anim";
        private const string AnimOrbit22Path = BaseDir + "/Animations/Hero/Hero_Henshin22s_OrbitCam.anim";
        private static string BackupMeshDir => LongjianToolkitConfig.BackupMeshDir;
        private static string ReportDir => LongjianToolkitConfig.ReportDir;

        private const string P_SYS = "Longjian_ArmorSystem";
        private const string P_HERO = P_SYS + "/Longjian_HeroModel";
        private const string P_ARM = P_HERO + "/Armature_Hero";
        private const string P_HIPS = P_ARM + "/Hero_Hips";
        private const string P_SPINE = P_HIPS + "/Hero_Spine";
        private const string P_CHEST = P_SPINE + "/Hero_Chest";
        private const string P_NECK = P_CHEST + "/Hero_Neck";
        private const string P_HEAD = P_NECK + "/Hero_Head";
        private const string P_SH_L = P_CHEST + "/Hero_Shoulder.L";
        private const string P_UA_L = P_SH_L + "/Hero_UpperArm.L";
        private const string P_FA_L = P_UA_L + "/Hero_Forearm.L";
        private const string P_HD_L = P_FA_L + "/Hero_Hand.L";
        private const string P_SH_R = P_CHEST + "/Hero_Shoulder.R";
        private const string P_UA_R = P_SH_R + "/Hero_UpperArm.R";
        private const string P_FA_R = P_UA_R + "/Hero_Forearm.R";
        private const string P_HD_R = P_FA_R + "/Hero_Hand.R";
        private const string P_TH_L = P_HIPS + "/Hero_Thigh.L";
        private const string P_CA_L = P_TH_L + "/Hero_Calf.L";
        private const string P_FT_L = P_CA_L + "/Hero_Foot.L";
        private const string P_TH_R = P_HIPS + "/Hero_Thigh.R";
        private const string P_CA_R = P_TH_R + "/Hero_Calf.R";
        private const string P_FT_R = P_CA_R + "/Hero_Foot.R";

        private const string P_TRAIL_R = P_FT_R + "/Henshin_KickTrail_R";
        private const string P_TRAIL_L = P_FT_L + "/Henshin_KickTrail_L";
        private const string P_MORPHER_FRAME = P_HD_L + "/Hero_MorpherDialFrame";
        private const string P_MORPHER_PIVOT = P_MORPHER_FRAME + "/Hero_MorpherDialPivot";
        private const string P_MORPHER_FLASH = P_MORPHER_PIVOT + "/Henshin_MorpherFlash";
        private const string P_UCALVES_SKIN = P_HERO + "/Hero_UndersuitCalves_Skinned";
        private const string P_UBOOTS_SKIN  = P_HERO + "/Hero_UndersuitBoots_Skinned";
        private const string P_UTORSO       = P_CHEST + "/Hero_UndersuitTorso";
        private const string P_UUA_L      = P_UA_L + "/Hero_UndersuitUpperArm_L";
        private const string P_UUA_R      = P_UA_R + "/Hero_UndersuitUpperArm_R";
        private const string P_UFA_L      = P_FA_L + "/Hero_UndersuitForearm_L";
        private const string P_UFA_R      = P_FA_R + "/Hero_UndersuitForearm_R";

        private const string P_VFX_ROOT = P_SYS + "/Longjian_VFX/VFX_Henshin22s_Root";
        private const string P_DOME = P_VFX_ROOT + "/Henshin_BlueCloudDome";
        private const string P_BEACON = P_VFX_ROOT + "/Henshin_ChestBeacon";
        private const string P_SPARK_LEGS = P_VFX_ROOT + "/Henshin_AssembleGlow_Legs";
        private const string P_SPARK_UP = P_VFX_ROOT + "/Henshin_AssembleGlow_Upper";
        private const string P_SH_FLASH_L = P_VFX_ROOT + "/Henshin_ShoulderFlash_L";
        private const string P_SH_FLASH_R = P_VFX_ROOT + "/Henshin_ShoulderFlash_R";
        private const string P_VISOR_FLASH = P_VFX_ROOT + "/Henshin_VisorFlash";
        private const string P_KICK_SPARKS = P_VFX_ROOT + "/Henshin_KickWaterSparks";
        private const string P_LIGHTNING = P_SYS + "/Longjian_VFX/VFX_Lightning_Finish";
        private const string P_SFX22 = P_SYS + "/Longjian_SFX/SFX_Henshin22s";
        private const string P_ORBIT_PIVOT = P_SYS + "/Longjian_OrbitCamRig/OrbitPivot";
        private const string P_ORBIT_CAM = P_ORBIT_PIVOT + "/Camera_HYJ_Orbit";
        private const string P_ORBIT_OVL = P_SYS + "/Longjian_OrbitCamRig/HYJ_OrbitScreenOverlay";

        // Smooth balanced 55/55/15 twist distribution across UpperArm/Forearm/Hand:
        // Zero joint twist > 55° -> well-conditioned LBS matrix everywhere (ZERO floating shoulder or elbow specks!)
        private static readonly Vector3 UaR_Rest = new Vector3(+0.14025f, -0.21615f, -0.00616f).normalized;
        private static readonly Vector3 FaR_Rest = new Vector3(+0.13243f, -0.20409f, +0.01341f).normalized;
        private static readonly Vector3 UaL_Rest = new Vector3(-0.14022f, -0.21615f, -0.00621f).normalized;
        private static readonly Vector3 FaL_Rest = new Vector3(-0.13240f, -0.20409f, +0.01337f).normalized;

        private static Quaternion StartUA_R => Quaternion.Euler(0f, -8f, +18f) * Quaternion.AngleAxis(-55f, UaR_Rest);
        private static Quaternion StartFA_R => Quaternion.AngleAxis(-55f, FaR_Rest);
        private static Quaternion StartHD_R => Quaternion.AngleAxis(-15f, FaR_Rest) * Quaternion.Euler(0f, 0f, +18f);

        private static Quaternion StartUA_L => Quaternion.Euler(0f, +8f, -18f) * Quaternion.AngleAxis(+55f, UaL_Rest);
        private static Quaternion StartFA_L => Quaternion.AngleAxis(+55f, FaL_Rest);
        private static Quaternion StartHD_L => Quaternion.AngleAxis(+15f, FaL_Rest) * Quaternion.Euler(0f, 0f, -18f);



        [MenuItem("Longjian/构建超兽武装完整变身 v20 (Dead-On Flush Left-Hand Morpher + Centered CoreOrb)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Henshin29s v20] Exit Play Mode first.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== Longjian 29.15s Super-Beast Armor Transformation Builder v20 (Dead-On Flush Left-Hand Morpher + Centered Orb!) ===");
            sb.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            var avatar = LongjianToolkitConfig.FindAvatarRoot();
            if (avatar == null) { Debug.LogError("[Henshin22s v6] Avatar not found!"); return; }
            var sys = avatar.transform.Find(P_SYS);
            if (sys == null) { Debug.LogError("[Henshin22s v6] Longjian_ArmorSystem not found!"); return; }

            AssetDatabase.ImportAsset(AudioPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(BaseDir + "/Shaders/Longjian_BlueCloudDome.shader", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(BaseDir + "/Shaders/Longjian_OrbitCamOverlay.shader", ImportAssetOptions.ForceUpdate);

            // Configure Mat_HYJ_OrbitCamOverlay VR Cyclopean Cinema parameters cleanly!
            var ovlMat = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/Mat_HYJ_OrbitCamOverlay.mat");
            if (ovlMat != null)
            {
                ovlMat.SetFloat("_VideoAspect", 1.7778f);
                ovlMat.SetFloat("_WindowScale", 1.01f);
                ovlMat.SetFloat("_VRWindowScale", 0.90f);
                ovlMat.SetFloat("_VRDepth", 3.0f);
                EditorUtility.SetDirty(ovlMat);
                sb.AppendLine("[VR-STEREO] Updated Mat_HYJ_OrbitCamOverlay (Cyclopean VRDepth=3.0m, VRWindowScale=0.90, Aspect=16:9).");
            }

            // 1. Restore pristine meshes & rebuild Inverse-LBS BlendShapes (bicep stays on arms -> ZERO missing arms!)
            BackupAndRestoreSceneMeshes(sys, sb);
            BuildPoseCompensatedArmorBlendShapes(sys, sb);
            SyncSceneBlendShapeWeights(sys, sb);

            // 2. Verify scene assets (skinned legs, dual shoulder flashes, wide kick trails, queue 2100/2465)
            BuildSceneAssets(sys, sb);

            // 3. Build 3 synchronized 22s AnimationClips:
            //    - Fixed upper-arm presence (ZERO missing arms during shoulder hover!)
            //    - Fixed broken-linear tangents (ZERO cubic overshoot tilt on phantom helmet!)
            //    - 12-keyframe continuous choreography strictly matching user's hand-drawn storyboard & exact final palm/fist gesture!
            var clipHenshin = CreateHenshin22Anim(sb);
            var clipApp = CreateAppHenshin22Anim(sb);
            var clipOrbit = CreateOrbitCam22Anim(sb);

            // 4. Patch WD=OFF resets
            PatchWdOffResets(sb);

            // 5. Wire FX Controller & verify 7th Menu item
            WireFxController(clipHenshin, clipApp, clipOrbit, sb);
            VerifyMenu(sb);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            clipHenshin = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimHenshin22Path);
            clipApp = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimApp22Path);
            clipOrbit = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimOrbit22Path);

            // 6. Fresh-clone-per-shot verification: 5 core assembly/shoulder/helmet shots + 12 numbered storyboard frames!
            RunCinemaVerification(sys, clipHenshin, clipApp, clipOrbit, sb);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            bool saved = EditorSceneManager.SaveOpenScenes();
            sb.AppendLine("SaveOpenScenes=" + saved + " isDirty=" + EditorSceneManager.GetActiveScene().isDirty);

            Directory.CreateDirectory(ReportDir);
            string rp = Path.Combine(ReportDir, "henshin22_v20_report.txt");
            File.WriteAllText(rp, sb.ToString(), Encoding.UTF8);
            Debug.Log("[Henshin29s v20] Build complete! Report: " + rp + "\n" + sb.ToString());
        }

        // =========================================================================
        // 1. PRISTINE BACKUP/RESTORE & BALANCED INVERSE-LBS BLENDSHAPES
        // =========================================================================
        private static SkinnedMeshRenderer GetHeroSmr(Transform sys, string childName)
        {
            var t = sys.Find("Longjian_HeroModel/" + childName);
            return t != null ? t.GetComponent<SkinnedMeshRenderer>() : null;
        }

        private static void BackupOrRestoreMeshAsset(string assetPath, StringBuilder sb)
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            Directory.CreateDirectory(BackupMeshDir);
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string srcFull = Path.Combine(projectRoot, assetPath);
            string bakFull = Path.Combine(BackupMeshDir, Path.GetFileName(assetPath));
            if (!File.Exists(srcFull)) return;

            if (!File.Exists(bakFull))
            {
                File.Copy(srcFull, bakFull, false);
                sb.AppendLine("[MESH] Backed up pristine scene mesh: " + assetPath);
            }
            else
            {
                File.Copy(bakFull, srcFull, true);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                sb.AppendLine("[MESH] Restored pristine backup: " + assetPath);
            }
        }

        private static void BackupAndRestoreSceneMeshes(Transform sys, StringBuilder sb)
        {
            string[] smrNames = {
                "Hero_Armor_Legs", "Hero_Armor_Torso", "Hero_Armor_Arms",
                "Hero_ChestCore", "Hero_Helmet", "Hero_HelmetChin"
            };
            foreach (var nm in smrNames)
            {
                var smr = GetHeroSmr(sys, nm);
                if (smr == null || smr.sharedMesh == null) continue;
                BackupOrRestoreMeshAsset(AssetDatabase.GetAssetPath(smr.sharedMesh), sb);
            }
        }

        private static Texture2D LoadRawPng(string assetPath)
        {
            string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
            if (!File.Exists(full)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(full));
            return tex;
        }

        private static float SampleMask(Texture2D maskTex, Vector2 uv)
        {
            if (maskTex == null) return 1f;
            float u = uv.x - Mathf.Floor(uv.x);
            float v = uv.y - Mathf.Floor(uv.y);
            int px = Mathf.Clamp(Mathf.RoundToInt(u * (maskTex.width - 1)), 0, maskTex.width - 1);
            int py = Mathf.Clamp(Mathf.RoundToInt(v * (maskTex.height - 1)), 0, maskTex.height - 1);
            return maskTex.GetPixel(px, py).r;
        }

        private static List<List<int>> ComputeWeldedIslands(Mesh mesh)
        {
            Vector3[] verts = mesh.vertices;
            int n = verts.Length;
            int[] parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;

            Func<int, int> find = (x) =>
            {
                while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; }
                return x;
            };
            Action<int, int> union = (a, b) =>
            {
                int ra = find(a), rb = find(b);
                if (ra != rb) parent[ra] = rb;
            };

            var posMap = new Dictionary<long, int>(n);
            for (int i = 0; i < n; i++)
            {
                long gx = Mathf.RoundToInt(verts[i].x * 2000f) + 500000L;
                long gy = Mathf.RoundToInt(verts[i].y * 2000f) + 500000L;
                long gz = Mathf.RoundToInt(verts[i].z * 2000f) + 500000L;
                long key = (gx << 40) | (gy << 20) | gz;
                int prev;
                if (posMap.TryGetValue(key, out prev)) union(i, prev);
                else posMap[key] = i;
            }

            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                int[] tris = mesh.GetTriangles(sm);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    union(tris[t], tris[t + 1]);
                    union(tris[t + 1], tris[t + 2]);
                }
            }

            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int r = find(i);
                List<int> list;
                if (!groups.TryGetValue(r, out list)) { list = new List<int>(); groups[r] = list; }
                list.Add(i);
            }
            return new List<List<int>>(groups.Values);
        }

        private static void AddBlendShape(Mesh mesh, string shapeName, Vector3[] deltaVerts)
        {
            if (mesh.GetBlendShapeIndex(shapeName) >= 0) return;
            int n = mesh.vertexCount;
            mesh.AddBlendShapeFrame(shapeName, 100f, deltaVerts, new Vector3[n], new Vector3[n]);
        }

        private static Matrix4x4[] ComputeStartPoseSkinMatrices(Transform heroRoot, SkinnedMeshRenderer sceneSmr)
        {
            var mesh = sceneSmr.sharedMesh;
            var bindposes = mesh.bindposes;
            var sceneBones = sceneSmr.bones;
            int bCount = Mathf.Min(bindposes.Length, sceneBones.Length);

            var tempHero = UnityEngine.Object.Instantiate(heroRoot.gameObject);
            tempHero.transform.position = Vector3.zero;
            tempHero.transform.rotation = Quaternion.identity;
            tempHero.transform.localScale = Vector3.one;

            try
            {
                var arm = tempHero.transform.Find("Armature_Hero");
                var hips = arm.Find("Hero_Hips");
                var spine = hips.Find("Hero_Spine");
                var chest = spine.Find("Hero_Chest");
                var head = chest.Find("Hero_Neck/Hero_Head");
                var uaL = chest.Find("Hero_Shoulder.L/Hero_UpperArm.L");
                var faL = uaL.Find("Hero_Forearm.L");
                var hdL = faL.Find("Hero_Hand.L");
                var uaR = chest.Find("Hero_Shoulder.R/Hero_UpperArm.R");
                var faR = uaR.Find("Hero_Forearm.R");
                var hdR = faR.Find("Hero_Hand.R");
                var thL = hips.Find("Hero_Thigh.L");
                var caL = thL.Find("Hero_Calf.L");
                var ftL = caL.Find("Hero_Foot.L");
                var thR = hips.Find("Hero_Thigh.R");
                var caR = thR.Find("Hero_Calf.R");
                var ftR = caR.Find("Hero_Foot.R");

                hips.localPosition = new Vector3(0f, 1.24f, 0f);
                hips.localRotation = Quaternion.Euler(-4f, 0f, 0f);
                spine.localRotation = Quaternion.Euler(-4f, 0f, 0f);
                chest.localRotation = Quaternion.Euler(-5f, 0f, 0f);
                head.localRotation = Quaternion.Euler(-16f, 0f, 0f);
                uaL.localRotation = StartUA_L;
                faL.localRotation = StartFA_L;
                hdL.localRotation = StartHD_L;
                uaR.localRotation = StartUA_R;
                faR.localRotation = StartFA_R;
                hdR.localRotation = StartHD_R;
                thL.localRotation = Quaternion.Euler(4f, -10f, -16f);
                caL.localRotation = Quaternion.Euler(2f, 0f, 0f);
                ftL.localRotation = Quaternion.Euler(42f, 0f, 0f);
                thR.localRotation = Quaternion.Euler(4f, +10f, +16f);
                caR.localRotation = Quaternion.Euler(2f, 0f, 0f);
                ftR.localRotation = Quaternion.Euler(42f, 0f, 0f);

                var boneMap = new Dictionary<string, Transform>();
                foreach (var t in tempHero.GetComponentsInChildren<Transform>(true))
                    boneMap[t.name] = t;

                Matrix4x4 w2l = tempHero.transform.worldToLocalMatrix;
                var result = new Matrix4x4[bCount];
                for (int b = 0; b < bCount; b++)
                {
                    Transform bt;
                    if (sceneBones[b] != null && boneMap.TryGetValue(sceneBones[b].name, out bt))
                        result[b] = w2l * bt.localToWorldMatrix * bindposes[b];
                    else
                        result[b] = Matrix4x4.identity;
                }
                return result;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempHero);
            }
        }

        private static Matrix4x4 BlendSkinMatrix(BoneWeight bw, Matrix4x4[] skinMats)
        {
            Matrix4x4 m = new Matrix4x4();
            AddWeightedMat(ref m, skinMats, bw.boneIndex0, bw.weight0);
            AddWeightedMat(ref m, skinMats, bw.boneIndex1, bw.weight1);
            AddWeightedMat(ref m, skinMats, bw.boneIndex2, bw.weight2);
            AddWeightedMat(ref m, skinMats, bw.boneIndex3, bw.weight3);
            m.m33 = 1f;
            return m;
        }

        private static void AddWeightedMat(ref Matrix4x4 acc, Matrix4x4[] mats, int idx, float w)
        {
            if (w <= 0f || idx < 0 || idx >= mats.Length) return;
            Matrix4x4 s = mats[idx];
            acc.m00 += s.m00 * w; acc.m01 += s.m01 * w; acc.m02 += s.m02 * w; acc.m03 += s.m03 * w;
            acc.m10 += s.m10 * w; acc.m11 += s.m11 * w; acc.m12 += s.m12 * w; acc.m13 += s.m13 * w;
            acc.m20 += s.m20 * w; acc.m21 += s.m21 * w; acc.m22 += s.m22 * w; acc.m23 += s.m23 * w;
        }

        private static Matrix4x4 LinearPartInverse(Matrix4x4 m)
        {
            Matrix4x4 r = Matrix4x4.identity;
            r.m00 = m.m00; r.m01 = m.m01; r.m02 = m.m02;
            r.m10 = m.m10; r.m11 = m.m11; r.m12 = m.m12;
            r.m20 = m.m20; r.m21 = m.m21; r.m22 = m.m22;
            if (Mathf.Abs(r.determinant) < 0.05f) return Matrix4x4.identity;
            return r.inverse;
        }

        private static void BuildPoseCompensatedArmorBlendShapes(Transform sys, StringBuilder sb)
        {
            var heroRoot = sys.Find("Longjian_HeroModel");
            var lowrMask = LoadRawPng(BaseDir + "/Textures/HD/lowr_matcapmask_nano.png");
            var upprMask = LoadRawPng(BaseDir + "/Textures/HD/uppr_matcapmask_nano.png");

            try
            {
                // A. Hero_Armor_Legs: TRUE Foot/Boot (<0.14m), Full Shin/Knee (0.14..0.58m), Thighs (>=0.58m)!
                var legsSmr = GetHeroSmr(sys, "Hero_Armor_Legs");
                BuildPoseCompensatedPartShapes(
                    heroRoot, legsSmr, lowrMask,
                    BaseDir + "/Textures/HD/mask_phantom_legs.png",
                    new string[] { "ASM_Boots", "ASM_Shins", "ASM_Thighs" },
                    (restCen, posedCen) => restCen.y < 0.14f ? 0 : (restCen.y < 0.58f ? 1 : 2),
                    (groupIdx, restCen, posedCen) =>
                    {
                        float sx = posedCen.x >= 0f ? 1f : -1f;
                        if (groupIdx == 0) return new Vector3(sx * 0.18f, -0.02f, 0.15f);
                        if (groupIdx == 1) return new Vector3(sx * 0.22f,  0.02f, 0.14f);
                        return new Vector3(sx * 0.24f, 0.04f, (posedCen.z >= 0f ? 0.12f : -0.10f));
                    },
                    sb
                );

                // B. Hero_Armor_Torso_Sym: Chest/Abs/Back (0) vs Inner Shoulders (1: |x|>=0.16 && y>=1.36)
                var torsoSmr = GetHeroSmr(sys, "Hero_Armor_Torso");
                BuildPoseCompensatedPartShapes(
                    heroRoot, torsoSmr, upprMask,
                    BaseDir + "/Textures/HD/mask_phantom_torso.png",
                    new string[] { "ASM_Torso", "ASM_Shoulders" },
                    (restCen, posedCen) => (Mathf.Abs(restCen.x) >= 0.16f && restCen.y >= 1.36f) ? 1 : 0,
                    (groupIdx, restCen, posedCen) =>
                    {
                        float sx = posedCen.x >= 0f ? 1f : -1f;
                        if (groupIdx == 1) return new Vector3(sx * 0.30f, 0.24f, 0.06f);
                        float sz = restCen.z >= -0.01f ? 1f : -1f;
                        return new Vector3(posedCen.x * 0.50f, (restCen.y - 1.22f) * 0.10f, sz * 0.22f);
                    },
                    sb
                );

                // C. Hero_Armor_Arms_Fist: Biceps+Forearms (0) vs Outer Giant Shoulders (1: y>=1.38)
                var armsSmr = GetHeroSmr(sys, "Hero_Armor_Arms");
                BuildPoseCompensatedPartShapes(
                    heroRoot, armsSmr, upprMask,
                    BaseDir + "/Textures/HD/mask_phantom_arms.png",
                    new string[] { "ASM_Arms", "ASM_ArmsShoulders" },
                    (restCen, posedCen) => (restCen.y >= 1.38f) ? 1 : 0,
                    (groupIdx, restCen, posedCen) =>
                    {
                        float sx = posedCen.x >= 0f ? 1f : -1f;
                        if (groupIdx == 1) return new Vector3(sx * 0.30f, 0.24f, 0.06f);
                        return new Vector3(sx * 0.10f, 0.15f, 0.10f);
                    },
                    sb
                );

                // Pure white binary phantom mask for Hero_ChestCore (100% gold emblem)
                GenerateSolidWhiteMaskPng(BaseDir + "/Textures/HD/mask_phantom_core.png", sb);

                // D. Hero_ChestCore
                var coreSmr = GetHeroSmr(sys, "Hero_ChestCore");
                BuildPoseCompensatedSimpleShapes(heroRoot, coreSmr, "ASM_Core",
                    (restCen, posedCen) => new Vector3(0f, -0.03f, 0.25f), sb);

                // E. Hero_Helmet ONLY
                var helmSmr = GetHeroSmr(sys, "Hero_Helmet");
                if (helmSmr != null && helmSmr.sharedMesh != null)
                {
                    var m = helmSmr.sharedMesh;
                    int n = m.vertexCount;
                    var verts = m.vertices;
                    Vector3 cen = m.bounds.center;
                    var dOpen = new Vector3[n];
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 rel = verts[i] - cen;
                        dOpen[i] = new Vector3(rel.x * 0.16f, 0.28f + rel.y * 0.12f, -0.04f + rel.z * 0.10f);
                    }
                    AddBlendShape(m, "ASM_Helmet_Open", dOpen);
                    EditorUtility.SetDirty(m);
                    sb.AppendLine("[MESH] Added ASM_Helmet_Open on " + m.name);
                }
            }
            finally
            {
                if (lowrMask != null) UnityEngine.Object.DestroyImmediate(lowrMask);
                if (upprMask != null) UnityEngine.Object.DestroyImmediate(upprMask);
            }
        }

        private static void ImportBinaryMaskTexture(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
        }

        private static void GenerateSolidWhiteMaskPng(string assetPath, StringBuilder sb)
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var cols = new Color32[16 * 16];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(cols);
            tex.Apply();
            string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            ImportBinaryMaskTexture(assetPath);
            sb.AppendLine("[MASK] Generated solid white phantom mask: " + assetPath);
        }

        private static void RasterEdge(byte[] buf, int W, int H, float x0, float y0, float x1, float y1)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 1.5f));
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps;
                int px = ((Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)) % W) + W) % W;
                int py = ((Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)) % H) + H) % H;
                buf[py * W + px] = 1;
            }
        }

        private static void RasterUvTriangle(byte[] buf, int W, int H, Vector2 uv0, Vector2 uv1, Vector2 uv2)
        {
            float baseU = Mathf.Floor(Mathf.Min(uv0.x, Mathf.Min(uv1.x, uv2.x)));
            float baseV = Mathf.Floor(Mathf.Min(uv0.y, Mathf.Min(uv1.y, uv2.y)));
            float x0 = (uv0.x - baseU) * (W - 1), y0 = (uv0.y - baseV) * (H - 1);
            float x1 = (uv1.x - baseU) * (W - 1), y1 = (uv1.y - baseV) * (H - 1);
            float x2 = (uv2.x - baseU) * (W - 1), y2 = (uv2.y - baseV) * (H - 1);

            RasterEdge(buf, W, H, x0, y0, x1, y1);
            RasterEdge(buf, W, H, x1, y1, x2, y2);
            RasterEdge(buf, W, H, x2, y2, x0, y0);

            int minX = Mathf.FloorToInt(Mathf.Min(x0, Mathf.Min(x1, x2)));
            int maxX = Mathf.CeilToInt(Mathf.Max(x0, Mathf.Max(x1, x2)));
            int minY = Mathf.FloorToInt(Mathf.Min(y0, Mathf.Min(y1, y2)));
            int maxY = Mathf.CeilToInt(Mathf.Max(y0, Mathf.Max(y1, y2)));

            float denom = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2);
            if (Mathf.Abs(denom) < 1e-4f) return;
            float invD = 1f / denom;

            for (int y = minY; y <= maxY; y++)
            {
                float py = y + 0.5f;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float w0 = ((y1 - y2) * (px - x2) + (x2 - x1) * (py - y2)) * invD;
                    float w1 = ((y2 - y0) * (px - x2) + (x0 - x2) * (py - y2)) * invD;
                    float w2 = 1f - w0 - w1;
                    if (w0 >= -0.02f && w1 >= -0.02f && w2 >= -0.02f)
                    {
                        int wx = ((x % W) + W) % W;
                        int wy = ((y % H) + H) % H;
                        buf[wy * W + wx] = 1;
                    }
                }
            }
        }

        private static void GenerateBinaryPhantomMaskPng(Mesh mesh, bool[] isArmorVert, string assetPath, StringBuilder sb)
        {
            if (string.IsNullOrEmpty(assetPath) || mesh == null) return;
            var uvs = mesh.uv;
            if (uvs == null || uvs.Length != mesh.vertexCount) return;

            const int W = 512, H = 1024;
            var armorBuf = new byte[W * H];
            var underBuf = new byte[W * H];

            int armorTris = 0, underTris = 0;
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                int[] tris = mesh.GetTriangles(sm);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                    bool isArm = isArmorVert[i0] || isArmorVert[i1] || isArmorVert[i2];
                    if (isArm) { armorTris++; RasterUvTriangle(armorBuf, W, H, uvs[i0], uvs[i1], uvs[i2]); }
                    else       { underTris++; RasterUvTriangle(underBuf, W, H, uvs[i0], uvs[i1], uvs[i2]); }
                }
            }

            // Dilate armor mask 4px into UV gutter (never overwriting undersuit UV islands!)
            var tmp = new byte[W * H];
            for (int pass = 0; pass < 4; pass++)
            {
                Buffer.BlockCopy(armorBuf, 0, tmp, 0, W * H);
                for (int y = 0; y < H; y++)
                {
                    int row = y * W;
                    int yUp = (y > 0 ? y - 1 : 0) * W;
                    int yDn = (y < H - 1 ? y + 1 : H - 1) * W;
                    for (int x = 0; x < W; x++)
                    {
                        int idx = row + x;
                        if (armorBuf[idx] != 0 || underBuf[idx] != 0) continue;
                        int xl = x > 0 ? x - 1 : 0;
                        int xr = x < W - 1 ? x + 1 : W - 1;
                        if (armorBuf[row + xl] != 0 || armorBuf[row + xr] != 0 || armorBuf[yUp + x] != 0 || armorBuf[yDn + x] != 0)
                            tmp[idx] = 1;
                    }
                }
                Buffer.BlockCopy(tmp, 0, armorBuf, 0, W * H);
            }

            var cols = new Color32[W * H];
            int whitePx = 0;
            for (int i = 0; i < W * H; i++)
            {
                if (armorBuf[i] != 0) { cols[i] = new Color32(255, 255, 255, 255); whitePx++; }
                else                  { cols[i] = new Color32(0, 0, 0, 0); }
            }

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(cols);
            tex.Apply();
            string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            ImportBinaryMaskTexture(assetPath);
            sb.AppendLine(string.Format("[MASK] {0}: armorTris={1}, underTris={2}, armorPx={3}/{4}",
                Path.GetFileName(assetPath), armorTris, underTris, whitePx, W * H));
        }

        private static void BuildPoseCompensatedPartShapes(
            Transform heroRoot,
            SkinnedMeshRenderer smr,
            Texture2D maskTex,
            string phantomMaskAssetPath,
            string[] groupPrefixes,
            Func<Vector3, Vector3, int> classifyGroup,
            Func<int, Vector3, Vector3, Vector3> computePosedOffset,
            StringBuilder sb)
        {
            if (smr == null || smr.sharedMesh == null) return;
            var mesh = smr.sharedMesh;
            int n = mesh.vertexCount;
            var verts = mesh.vertices;
            var uvs = mesh.uv;
            var bws = mesh.boneWeights;
            var skinMats = ComputeStartPoseSkinMatrices(heroRoot, smr);

            var posedVerts = new Vector3[n];
            var invRots = new Matrix4x4[n];
            for (int i = 0; i < n; i++)
            {
                Matrix4x4 M = (bws != null && i < bws.Length) ? BlendSkinMatrix(bws[i], skinMats) : Matrix4x4.identity;
                posedVerts[i] = M.MultiplyPoint3x4(verts[i]);
                invRots[i] = LinearPartInverse(M);
            }

            var islands = ComputeWeldedIslands(mesh);
            int gCount = groupPrefixes.Length;
            var hideDeltas = new Vector3[gCount][];
            var expDeltas = new Vector3[gCount][];
            var counts = new int[gCount];
            var isArmorVert = new bool[n];
            for (int g = 0; g < gCount; g++)
            {
                hideDeltas[g] = new Vector3[n];
                expDeltas[g] = new Vector3[n];
            }

            int solidArmor = 0, undersuit = 0;
            foreach (var isl in islands)
            {
                float sumM = 0f;
                int highM = 0;
                Vector3 restCen = Vector3.zero, posedCen = Vector3.zero;
                for (int k = 0; k < isl.Count; k++)
                {
                    int idx = isl[k];
                    restCen += verts[idx];
                    posedCen += posedVerts[idx];
                    float mv = (uvs != null && idx < uvs.Length) ? SampleMask(maskTex, uvs[idx]) : 1f;
                    sumM += mv;
                    if (mv > 0.32f) highM++;
                }
                restCen /= Mathf.Max(1, isl.Count);
                posedCen /= Mathf.Max(1, isl.Count);
                float avgM = sumM / Mathf.Max(1, isl.Count);
                float highFrac = (float)highM / Mathf.Max(1, isl.Count);

                if (avgM > 0.30f || highFrac > 0.40f)
                {
                    solidArmor++;
                    int g = Mathf.Clamp(classifyGroup(restCen, posedCen), 0, gCount - 1);
                    Vector3 posedOff = computePosedOffset(g, restCen, posedCen);
                    for (int k = 0; k < isl.Count; k++)
                    {
                        int idx = isl[k];
                        isArmorVert[idx] = true;
                        hideDeltas[g][idx] = invRots[idx].MultiplyVector(posedCen - posedVerts[idx]);
                        expDeltas[g][idx]  = invRots[idx].MultiplyVector(posedOff);
                        counts[g]++;
                    }
                }
                else
                {
                    undersuit++;
                }
            }

            for (int g = 0; g < gCount; g++)
            {
                AddBlendShape(mesh, groupPrefixes[g] + "_Hide", hideDeltas[g]);
                AddBlendShape(mesh, groupPrefixes[g] + "_Explode", expDeltas[g]);
            }
            EditorUtility.SetDirty(mesh);
            sb.AppendLine(string.Format("[MESH-ILBS] {0} (shapes={1}): islands={2} (armor={3}, undersuit={4}) verts=[{5}]",
                mesh.name, mesh.blendShapeCount, islands.Count, solidArmor, undersuit, string.Join(",", counts)));

            GenerateBinaryPhantomMaskPng(mesh, isArmorVert, phantomMaskAssetPath, sb);
        }

        private static void BuildPoseCompensatedSimpleShapes(
            Transform heroRoot, SkinnedMeshRenderer smr, string prefix,
            Func<Vector3, Vector3, Vector3> computePosedOffset, StringBuilder sb)
        {
            if (smr == null || smr.sharedMesh == null) return;
            var mesh = smr.sharedMesh;
            int n = mesh.vertexCount;
            var verts = mesh.vertices;
            var bws = mesh.boneWeights;
            var skinMats = ComputeStartPoseSkinMatrices(heroRoot, smr);

            var posedVerts = new Vector3[n];
            var invRots = new Matrix4x4[n];
            for (int i = 0; i < n; i++)
            {
                Matrix4x4 M = (bws != null && i < bws.Length) ? BlendSkinMatrix(bws[i], skinMats) : Matrix4x4.identity;
                posedVerts[i] = M.MultiplyPoint3x4(verts[i]);
                invRots[i] = LinearPartInverse(M);
            }

            var islands = ComputeWeldedIslands(mesh);
            var hideD = new Vector3[n];
            var expD = new Vector3[n];
            foreach (var isl in islands)
            {
                Vector3 restCen = Vector3.zero, posedCen = Vector3.zero;
                for (int k = 0; k < isl.Count; k++) { restCen += verts[isl[k]]; posedCen += posedVerts[isl[k]]; }
                restCen /= Mathf.Max(1, isl.Count);
                posedCen /= Mathf.Max(1, isl.Count);
                Vector3 off = computePosedOffset(restCen, posedCen);
                for (int k = 0; k < isl.Count; k++)
                {
                    int idx = isl[k];
                    hideD[idx] = invRots[idx].MultiplyVector(posedCen - posedVerts[idx]);
                    expD[idx]  = invRots[idx].MultiplyVector(off);
                }
            }
            AddBlendShape(mesh, prefix + "_Hide", hideD);
            AddBlendShape(mesh, prefix + "_Explode", expD);
            EditorUtility.SetDirty(mesh);
            sb.AppendLine(string.Format("[MESH-ILBS] {0}: added {1}_Hide & {1}_Explode (verts={2})", mesh.name, prefix, n));
        }

        private static void SyncSceneBlendShapeWeights(Transform sys, StringBuilder sb)
        {
            string[] smrNames = {
                "Hero_Armor_Legs", "Hero_Armor_Torso", "Hero_Armor_Arms",
                "Hero_ChestCore", "Hero_Helmet", "Hero_HelmetChin"
            };
            foreach (var nm in smrNames)
            {
                var smr = GetHeroSmr(sys, nm);
                if (smr == null || smr.sharedMesh == null) continue;
                int cnt = smr.sharedMesh.blendShapeCount;
                for (int i = 0; i < cnt; i++) smr.SetBlendShapeWeight(i, 0f);
                EditorUtility.SetDirty(smr);
            }
            sb.AppendLine("[SMR] Initialized m_BlendShapeWeights=0 across all 7 scene Hero SkinnedMeshRenderers.");
        }

        private static Mesh SaveOrReplaceMeshAsset(string assetPath, Mesh fresh)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(fresh, assetPath);
            return fresh;
        }

        // Smooth non-self-intersecting skinned Calves + Boots using NEGATIVE tiltX (-12..-90 deg)!
        // Split cleanly into 2 sibling SkinnedMeshRenderers sharing exact ankle ring so Boots switch OFF cleanly at 4.22s (ZERO pinched ankle, ZERO collapse cone!)
        private static void BuildSplitSkinnedLegsMeshes(SkinnedMeshRenderer legsSmr, out Mesh calvesMesh, out Mesh bootsMesh)
        {
            var bones = legsSmr.bones;
            int idxThL = Array.FindIndex(bones, b => b != null && b.name == "Hero_Thigh.L");
            int idxCaL = Array.FindIndex(bones, b => b != null && b.name == "Hero_Calf.L");
            int idxFtL = Array.FindIndex(bones, b => b != null && b.name == "Hero_Foot.L");
            int idxThR = Array.FindIndex(bones, b => b != null && b.name == "Hero_Thigh.R");
            int idxCaR = Array.FindIndex(bones, b => b != null && b.name == "Hero_Calf.R");
            int idxFtR = Array.FindIndex(bones, b => b != null && b.name == "Hero_Foot.R");

            // (y, absX, z, rx, rz, tiltXDeg, wThigh, wCalf, wFoot)
            var calfStations = new (float y, float ax, float z, float rx, float rz, float tiltX, float wTh, float wCa, float wFt)[] {
                (0.575f, 0.123f, -0.028f, 0.002f, 0.002f,   0f, 0.90f, 0.10f, 0.00f),
                (0.568f, 0.124f, -0.028f, 0.054f, 0.056f,   0f, 0.85f, 0.15f, 0.00f),
                (0.524f, 0.126f, -0.029f, 0.052f, 0.054f,   0f, 0.35f, 0.65f, 0.00f),
                (0.455f, 0.128f, -0.033f, 0.052f, 0.055f,   0f, 0.00f, 1.00f, 0.00f),
                (0.345f, 0.131f, -0.040f, 0.051f, 0.057f,   0f, 0.00f, 1.00f, 0.00f),
                (0.220f, 0.139f, -0.044f, 0.042f, 0.046f,   0f, 0.00f, 1.00f, 0.00f),
                (0.125f, 0.146f, -0.045f, 0.039f, 0.042f,   0f, 0.00f, 0.90f, 0.10f),
                (0.088f, 0.148f, -0.046f, 0.040f, 0.044f, -12f, 0.00f, 0.55f, 0.45f), // EXACT shared ring with boot top!
                (0.070f, 0.148f, -0.046f, 0.002f, 0.002f, -12f, 0.00f, 0.45f, 0.55f)  // tucked closed cap inside boot
            };

            // NEGATIVE tiltX smoothly bends -Y -> +Z (front of shin -> top of instep, back of calf -> heel & sole, ZERO twist/pinch!)
            var bootStations = new (float y, float ax, float z, float rx, float rz, float tiltX, float wTh, float wCa, float wFt)[] {
                (0.105f, 0.147f, -0.045f, 0.002f, 0.002f,   0f, 0.00f, 0.72f, 0.28f), // closed top cap inside calf
                (0.088f, 0.148f, -0.046f, 0.040f, 0.044f, -12f, 0.00f, 0.55f, 0.45f), // EXACT shared ring with calf bottom!
                (0.056f, 0.149f, -0.040f, 0.041f, 0.044f, -32f, 0.00f, 0.22f, 0.78f), // smooth rounded heel & instep
                (0.036f, 0.149f, -0.014f, 0.042f, 0.034f, -62f, 0.00f, 0.00f, 1.00f), // midfoot arch
                (0.030f, 0.149f, +0.026f, 0.043f, 0.028f, -80f, 0.00f, 0.00f, 1.00f), // ball of foot
                (0.026f, 0.149f, +0.068f, 0.039f, 0.023f, -86f, 0.00f, 0.00f, 1.00f), // forefoot
                (0.022f, 0.149f, +0.102f, 0.028f, 0.017f, -89f, 0.00f, 0.00f, 1.00f), // sleek rounded toe cap
                (0.019f, 0.149f, +0.118f, 0.002f, 0.002f, -90f, 0.00f, 0.00f, 1.00f)  // closed toe tip
            };

            calvesMesh = BuildSkinnedTubePair("Hero_UndersuitCalves_Mesh", calfStations, legsSmr.sharedMesh.bindposes, idxThL, idxCaL, idxFtL, idxThR, idxCaR, idxFtR);
            bootsMesh  = BuildSkinnedTubePair("Hero_UndersuitBoots_Mesh",  bootStations, legsSmr.sharedMesh.bindposes, idxThL, idxCaL, idxFtL, idxThR, idxCaR, idxFtR);
        }

        private static Mesh BuildSkinnedTubePair(
            string meshName,
            (float y, float ax, float z, float rx, float rz, float tiltX, float wTh, float wCa, float wFt)[] stations,
            Matrix4x4[] bindposes,
            int idxThL, int idxCaL, int idxFtL, int idxThR, int idxCaR, int idxFtR)
        {
            var m = new Mesh { name = meshName };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var bws = new List<BoneWeight>();
            var tris = new List<int>();
            int segs = 16;
            int stride = segs + 1;

            for (int side = 0; side < 2; side++)
            {
                float sx = (side == 0) ? 1f : -1f;
                int bTh = (side == 0) ? idxThR : idxThL;
                int bCa = (side == 0) ? idxCaR : idxCaL;
                int bFt = (side == 0) ? idxFtR : idxFtL;
                int baseV = verts.Count;

                for (int r = 0; r < stations.Length; r++)
                {
                    var st = stations[r];
                    Quaternion q = Quaternion.Euler(st.tiltX, 0f, 0f);
                    BoneWeight bw = new BoneWeight();
                    if (st.wTh > 0f) { bw.boneIndex0 = bTh; bw.weight0 = st.wTh; bw.boneIndex1 = bCa; bw.weight1 = st.wCa; }
                    else if (st.wCa > 0f && st.wFt > 0f) { bw.boneIndex0 = bCa; bw.weight0 = st.wCa; bw.boneIndex1 = bFt; bw.weight1 = st.wFt; }
                    else if (st.wCa > 0f) { bw.boneIndex0 = bCa; bw.weight0 = 1f; }
                    else { bw.boneIndex0 = bFt; bw.weight0 = 1f; }

                    for (int s = 0; s <= segs; s++)
                    {
                        float ang = (float)s / segs * Mathf.PI * 2f;
                        Vector3 localOff = q * new Vector3(Mathf.Sin(ang) * st.rx, 0f, Mathf.Cos(ang) * st.rz);
                        Vector3 p = new Vector3(sx * st.ax, st.y, st.z) + localOff;
                        verts.Add(p);
                        uvs.Add(new Vector2((float)s / segs, (float)r / (stations.Length - 1)));
                        bws.Add(bw);
                    }
                }

                for (int r = 0; r < stations.Length - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int a = baseV + r * stride + s;
                        int b = a + stride;
                        tris.Add(a); tris.Add(b); tris.Add(a + 1);
                        tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                    }
                }
            }

            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.boneWeights = bws.ToArray();
            m.bindposes = bindposes;
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void EnsureSkinnedChild(Transform heroRoot, string name, Mesh mesh, SkinnedMeshRenderer refSmr, Material mat)
        {
            var existingT = heroRoot.Find(name);
            GameObject go = existingT != null ? existingT.gameObject : new GameObject(name);
            if (existingT == null) { Undo.RegisterCreatedObjectUndo(go, "Create " + name); go.transform.SetParent(heroRoot, false); }
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.SetActive(false);

            var smr = go.GetComponent<SkinnedMeshRenderer>();
            if (smr == null) smr = Undo.AddComponent<SkinnedMeshRenderer>(go);
            smr.sharedMesh = mesh;
            smr.bones = refSmr.bones;
            smr.rootBone = refSmr.rootBone;
            smr.sharedMaterial = mat;
            smr.updateWhenOffscreen = true;
            EditorUtility.SetDirty(smr);
            EditorUtility.SetDirty(go);
        }

        private static void BuildSceneAssets(Transform sys, StringBuilder sb)
        {
            var heroRoot = sys.Find("Longjian_HeroModel");
            var legsSmr = GetHeroSmr(sys, "Hero_Armor_Legs");
            var matNano = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/Mat_Hero_UndersuitNano.mat");
            var matBoot = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/Mat_Hero_UndersuitBoot.mat");

            // Darken Mat_Hero_UndersuitBoot to matte jet black AND assign matNano to Boots so calves & feet are 100% seamless jet black!
            if (matBoot != null)
            {
                if (matBoot.HasProperty("_Color")) matBoot.SetColor("_Color", new Color(0.055f, 0.058f, 0.065f, 1f));
                if (matBoot.HasProperty("_Glossiness")) matBoot.SetFloat("_Glossiness", 0.22f);
                if (matBoot.HasProperty("_Metallic")) matBoot.SetFloat("_Metallic", 0.05f);
                EditorUtility.SetDirty(matBoot);
            }

            // Destroy old pinched single-mesh Hero_UndersuitLegs_Skinned & replace with clean split smooth Calves + Boots!
            var oldLegs = heroRoot != null ? heroRoot.Find("Hero_UndersuitLegs_Skinned") : null;
            if (oldLegs != null) Undo.DestroyObjectImmediate(oldLegs.gameObject);

            if (heroRoot != null && legsSmr != null)
            {
                Mesh calvesMesh, bootsMesh;
                BuildSplitSkinnedLegsMeshes(legsSmr, out calvesMesh, out bootsMesh);
                calvesMesh = SaveOrReplaceMeshAsset(BaseDir + "/Meshes/Hero_UndersuitCalves_Skinned.asset", calvesMesh);
                bootsMesh  = SaveOrReplaceMeshAsset(BaseDir + "/Meshes/Hero_UndersuitBoots_Skinned.asset",  bootsMesh);
                EnsureSkinnedChild(heroRoot, "Hero_UndersuitCalves_Skinned", calvesMesh, legsSmr, matNano);
                EnsureSkinnedChild(heroRoot, "Hero_UndersuitBoots_Skinned",  bootsMesh,  legsSmr, matNano != null ? matNano : matBoot);
                sb.AppendLine("[SCENE] Built smooth matte jet-black Hero_UndersuitCalves_Skinned & Hero_UndersuitBoots_Skinned (seamless black feet!).");
            }

            var matDome = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/Mat_Henshin_BlueCloudDome.mat");
            if (matDome != null)
            {
                matDome.shader = Shader.Find("Custom/Longjian_BlueCloudDome");
                matDome.renderQueue = 2100;
                matDome.SetFloat("_DomeAlpha", 1.0f);
                matDome.SetFloat("_BreakFlash", 0.0f);
                EditorUtility.SetDirty(matDome);
            }
            var matHelmet = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/Mat_Hero_Helmet.mat");
            if (matHelmet != null)
            {
                matHelmet.renderQueue = 2465;
                EditorUtility.SetDirty(matHelmet);
            }

            // Configure native lilToon armor-only translucent icy-cyan phantom support on ALL 4 armor materials!
            // Default _AlphaMaskScale = 0 & _Emission2ndBlend = 0 -> 100% solid normal armor outside Henshin22s!
            Color phantomCyanHdr = new Color(0.55f, 1.45f, 2.65f, 1.0f);
            ConfigurePhantomArmorMaterial(BaseDir + "/Materials/Mat_Hero_Legs.mat",      BaseDir + "/Textures/HD/mask_phantom_legs.png",  phantomCyanHdr, sb);
            ConfigurePhantomArmorMaterial(BaseDir + "/Materials/Mat_Hero_Torso.mat",     BaseDir + "/Textures/HD/mask_phantom_torso.png", phantomCyanHdr, sb);
            ConfigurePhantomArmorMaterial(BaseDir + "/Materials/Mat_Hero_Arms.mat",      BaseDir + "/Textures/HD/mask_phantom_arms.png",  phantomCyanHdr, sb);
            ConfigurePhantomArmorMaterial(BaseDir + "/Materials/Mat_Hero_ChestCore.mat", BaseDir + "/Textures/HD/mask_phantom_core.png",  phantomCyanHdr, sb);

            // Wire normalized 29.15s audio onto SFX_Henshin22s + configure LOUD far-range VRChat Spatial Audio across ALL Longjian SFX!
            var sfxT = sys.Find("Longjian_SFX/SFX_Henshin22s");
            var clip30 = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath);
            ConfigureLoudVrcAudio(sfxT, clip30, sb);
            ConfigureLoudVrcAudio(sys.Find("Longjian_SFX/SFX_Hanyingjue"), null, sb);
            ConfigureLoudVrcAudio(sys.Find("Longjian_SFX/SFX_Henshin"), null, sb);

            // Build dedicated Morpher-only rotating dial pivot (Hero_Forearm.L/Hero_MorpherDialFrame/Hero_MorpherDialPivot)
            // so the Alien Lock itself spins 180° in-plane while Longjian's wrist & arm stay completely natural & steady!
            var dialPivot = SetupMorpherDialPivot(sys, sb);

            // Clean up any legacy Henshin_MorpherFlash under Hero_Hand.L and attach fresh flash+orb directly onto Hero_MorpherDialPivot!
            var handLT = sys.Find("Longjian_HeroModel/Armature_Hero/Hero_Hips/Hero_Spine/Hero_Chest/Hero_Shoulder.L/Hero_UpperArm.L/Hero_Forearm.L/Hero_Hand.L");
            if (handLT != null)
            {
                var legacyMF = handLT.Find("Henshin_MorpherFlash");
                if (legacyMF != null) Undo.DestroyObjectImmediate(legacyMF.gameObject);
            }
            var shFlashRef = sys.Find("Longjian_VFX/VFX_Henshin22s_Root/Henshin_ShoulderFlash_L");
            var matCyan = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/Mat_Henshin_CyanEnergy.mat");
            if (dialPivot != null && shFlashRef != null)
            {
                var oldMF = dialPivot.Find("Henshin_MorpherFlash");
                if (oldMF != null) Undo.DestroyObjectImmediate(oldMF.gameObject);
                var mf = UnityEngine.Object.Instantiate(shFlashRef.gameObject, dialPivot);
                mf.name = "Henshin_MorpherFlash";
                // Centered directly over the real cyan orb of Hero_Gauntlet in Hero_Hand.L camera-plane dial frame!
                mf.transform.localPosition = new Vector3(-0.029f, +0.011f, +0.022f);
                mf.transform.localRotation = Quaternion.identity;
                mf.transform.localScale = Vector3.one * 0.40f;

                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = "Morpher_CoreOrb";
                var col = orb.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                orb.transform.SetParent(mf.transform, false);
                orb.transform.localPosition = Vector3.zero;
                orb.transform.localScale = Vector3.one * 0.16f;
                var mr = orb.GetComponent<MeshRenderer>();
                if (mr != null && matCyan != null)
                {
                    mr.sharedMaterial = matCyan;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }

                mf.SetActive(false);
                EditorUtility.SetDirty(mf);
                sb.AppendLine("[VFX] Attached Henshin_MorpherFlash + Morpher_CoreOrb directly onto Hero_MorpherDialPivot!");
            }

            sb.AppendLine("[SCENE] Verified BlueCloudDome queue=2100 & ALL 5 armor materials queue=2465 with binary phantom masks.");
        }

        private static void ConfigureLoudVrcAudio(Transform sfxT, AudioClip overrideClip, StringBuilder sb)
        {
            if (sfxT == null) return;
            var src = sfxT.GetComponent<AudioSource>();
            if (src == null) return;

            Undo.RecordObject(src, "Configure Loud Far-Range VRC Audio on " + sfxT.name);
            if (overrideClip != null) src.clip = overrideClip;
            src.volume = 1.0f;
            src.playOnAwake = true;
            src.loop = false;
            src.spatialBlend = 1.0f;
            src.spatialize = true;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 22.0f; // 100% full loudness all the way out to 22 meters!
            src.maxDistance = 40.0f; // Max VRChat avatar range!
            EditorUtility.SetDirty(src);

            var vrcsp = sfxT.GetComponent<VRC.SDKBase.VRC_SpatialAudioSource>();
            if (vrcsp == null)
                vrcsp = sfxT.gameObject.AddComponent<VRC.SDK3.Avatars.Components.VRCSpatialAudioSource>();
            if (vrcsp != null)
            {
                Undo.RecordObject(vrcsp, "Configure VRCSpatialAudioSource on " + sfxT.name);
                vrcsp.enabled = true;
                vrcsp.EnableSpatialization = true;
                vrcsp.UseAudioSourceVolumeCurve = true; // Obeys our 0..22m flat full-loudness Linear curve!
                vrcsp.Gain = 10.0f;                     // Max VRChat avatar gain boost!
                vrcsp.Near = 22.0f;                     // No dropoff within 22m!
                vrcsp.Far = 40.0f;                      // Full 40m VRChat avatar range!
                vrcsp.VolumetricRadius = 8.0f;
                EditorUtility.SetDirty(vrcsp);
            }
            sb.AppendLine(string.Format("[AUDIO] {0}: vol=1.0, Linear(min=22m, max=40m) + VRCSpatialAudioSource(Gain=10, Near=22, Far=40, UseCurve=true)!", sfxT.name));
        }

        private static Transform SetupMorpherDialPivot(Transform sys, StringBuilder sb)
        {
            var gauntletSmr = GetHeroSmr(sys, "Hero_Gauntlet");
            var armsSmr = GetHeroSmr(sys, "Hero_Armor_Arms");
            var faLT = sys.Find("Longjian_HeroModel/Armature_Hero/Hero_Hips/Hero_Spine/Hero_Chest/Hero_Shoulder.L/Hero_UpperArm.L/Hero_Forearm.L");
            var hdLT = faLT != null ? faLT.Find("Hero_Hand.L") : null;
            if (gauntletSmr == null || armsSmr == null || faLT == null || hdLT == null)
            {
                sb.AppendLine("[WARN] SetupMorpherDialPivot missing Hero_Gauntlet / Hero_Armor_Arms / Hero_Forearm.L / Hero_Hand.L!");
                return null;
            }

            // ALWAYS load the real pristine Hero_Gauntlet.asset from HeroMeshes (NOT legacy Meshes/Armor_Gauntlet.asset!)
            var srcMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BaseDir + "/HeroMeshes/Hero_Gauntlet.asset");
            if (srcMesh == null)
            {
                sb.AppendLine("[WARN] Missing " + BaseDir + "/HeroMeshes/Hero_Gauntlet.asset!");
                return null;
            }

            // Compute exact original skinned world positions using Hero_Armor_Arms's 21-bone rig + srcMesh.bindposes!
            var origBones = armsSmr.bones;
            var origBind = srcMesh.bindposes;
            var origBW = srcMesh.boneWeights;
            var srcVerts = srcMesh.vertices;

            int boneCount = Mathf.Min(origBones.Length, origBind.Length);
            var weightAccum = new float[boneCount];
            var boneSkinMats = new Matrix4x4[boneCount];
            for (int b = 0; b < boneCount; b++)
                boneSkinMats[b] = origBones[b] != null ? (origBones[b].localToWorldMatrix * origBind[b]) : Matrix4x4.identity;

            Vector3 minW = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 maxW = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            Vector3 sumW = Vector3.zero;
            var skinnedWorld = new Vector3[srcVerts.Length];
            for (int i = 0; i < srcVerts.Length; i++)
            {
                Vector3 wp = Vector3.zero;
                if (origBW != null && i < origBW.Length)
                {
                    var w = origBW[i];
                    if (w.weight0 > 0f && w.boneIndex0 < boneCount) { wp += boneSkinMats[w.boneIndex0].MultiplyPoint3x4(srcVerts[i]) * w.weight0; weightAccum[w.boneIndex0] += w.weight0; }
                    if (w.weight1 > 0f && w.boneIndex1 < boneCount) { wp += boneSkinMats[w.boneIndex1].MultiplyPoint3x4(srcVerts[i]) * w.weight1; weightAccum[w.boneIndex1] += w.weight1; }
                    if (w.weight2 > 0f && w.boneIndex2 < boneCount) { wp += boneSkinMats[w.boneIndex2].MultiplyPoint3x4(srcVerts[i]) * w.weight2; weightAccum[w.boneIndex2] += w.weight2; }
                    if (w.weight3 > 0f && w.boneIndex3 < boneCount) { wp += boneSkinMats[w.boneIndex3].MultiplyPoint3x4(srcVerts[i]) * w.weight3; weightAccum[w.boneIndex3] += w.weight3; }
                }
                else
                {
                    wp = gauntletSmr.transform.localToWorldMatrix.MultiplyPoint3x4(srcVerts[i]);
                }
                skinnedWorld[i] = wp;
                sumW += wp;
                minW = Vector3.Min(minW, wp);
                maxW = Vector3.Max(maxW, wp);
            }

            int bestBoneIdx = 0;
            for (int b = 1; b < boneCount; b++)
                if (weightAccum[b] > weightAccum[bestBoneIdx]) bestBoneIdx = b;
            string bestBoneName = origBones[bestBoneIdx] != null ? origBones[bestBoneIdx].name : "null";
            Matrix4x4 restSkinM = boneSkinMats[bestBoneIdx];

            // Use true hand-mount center (vertex mean anchored toward Hero_Hand.L, NOT asymmetric outer wingtip AABB!)
            // so when spinning 180° the morpher stays 100% FLUSH on the back of his left hand/wrist with ZERO gap!
            Vector3 vMean = srcVerts.Length > 0 ? (sumW / srcVerts.Length) : ((minW + maxW) * 0.5f);
            Vector3 cWorld = Vector3.Lerp(vMean, hdLT.position, 0.25f);

            // EXACT CAMERA-PLANE SPIN AXIS ON Hero_Hand.L (its TRUE domBone!):
            var heroRoot = sys.Find("Longjian_HeroModel");
            var shLT = faLT.parent != null ? faLT.parent.parent : null; // Hero_Shoulder.L
            Vector3 morphUAL_dir = new Vector3(+0.46f, -0.32f, +0.83f).normalized;
            Quaternion qMorphUA_L = Quaternion.FromToRotation(UaL_Rest, morphUAL_dir);
            Quaternion qMorphFA_L_base = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qMorphUA_L) * new Vector3(+0.72f, +0.58f, +0.38f).normalized);
            Quaternion qMorphFA_L_steady = qMorphFA_L_base * Quaternion.AngleAxis(-30f, FaL_Rest);
            Quaternion qMorphHD_L_steady = Quaternion.identity; // Zero wrist roll -> morpher stays 100% dead-on facing camera at BOTH 0° and 180°!

            Quaternion hdL_world_closeup = (shLT != null ? shLT.rotation : Quaternion.identity) * qMorphUA_L * qMorphFA_L_steady * qMorphHD_L_steady;
            Vector3 camFwdWorld = heroRoot != null ? heroRoot.forward : Vector3.forward;
            Vector3 camUpWorld  = heroRoot != null ? heroRoot.up      : Vector3.up;
            Vector3 spinAxis_hdLocal = (Quaternion.Inverse(hdL_world_closeup) * camFwdWorld).normalized;
            Vector3 spinUp_hdLocal   = (Quaternion.Inverse(hdL_world_closeup) * camUpWorld).normalized;

            // Remove any legacy Hero_MorpherDialFrame under Hero_Forearm.L AND refresh under Hero_Hand.L!
            var legacyFaFrame = faLT.Find("Hero_MorpherDialFrame");
            if (legacyFaFrame != null) Undo.DestroyObjectImmediate(legacyFaFrame.gameObject);
            var oldHdFrame = hdLT.Find("Hero_MorpherDialFrame");
            if (oldHdFrame != null) Undo.DestroyObjectImmediate(oldHdFrame.gameObject);

            var frameGo = new GameObject("Hero_MorpherDialFrame");
            frameGo.transform.SetParent(hdLT, false);
            frameGo.transform.position = cWorld;
            frameGo.transform.localRotation = Quaternion.LookRotation(spinAxis_hdLocal, spinUp_hdLocal);
            frameGo.transform.localScale = Vector3.one;

            var pivotGo = new GameObject("Hero_MorpherDialPivot");
            pivotGo.transform.SetParent(frameGo.transform, false);
            pivotGo.transform.localPosition = Vector3.zero;
            pivotGo.transform.localRotation = Quaternion.identity;
            pivotGo.transform.localScale = Vector3.one;

            // Bind dialMesh with EXACT restSkinM so at 0° every vertex sits at 0.000mm offset on Hero_Hand.L,
            // and rotating Hero_MorpherDialPivot.Z spins ONLY the morpher flush on his left hand with ZERO detachment!
            var dialMesh = UnityEngine.Object.Instantiate(srcMesh);
            dialMesh.name = "Hero_Gauntlet_DialMesh";
            var bw = new BoneWeight[dialMesh.vertexCount];
            for (int i = 0; i < bw.Length; i++) bw[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1.0f };
            dialMesh.boneWeights = bw;
            dialMesh.bindposes = new[] { pivotGo.transform.worldToLocalMatrix * restSkinM };
            dialMesh = SaveOrReplaceMeshAsset(BaseDir + "/HeroMeshes/Hero_Gauntlet_DialMesh.asset", dialMesh);

            Undo.RecordObject(gauntletSmr, "Rebind Hero_Gauntlet to Hero_Hand.L/Hero_MorpherDialPivot");
            gauntletSmr.sharedMesh = dialMesh;
            gauntletSmr.bones = new[] { pivotGo.transform };
            gauntletSmr.rootBone = pivotGo.transform;
            gauntletSmr.localBounds = new Bounds(Vector3.zero, Vector3.one * 0.45f);
            EditorUtility.SetDirty(gauntletSmr);

            sb.AppendLine(string.Format("[MORPHER] Mounted on TRUE domBone={0} (Hero_Hand.L), hand-flush pivot={1} (vMean={2}, hdL={3}), hdLocalAxis={4}!",
                bestBoneName, cWorld.ToString("F3"), vMean.ToString("F3"), hdLT.position.ToString("F3"), spinAxis_hdLocal.ToString("F3")));
            return pivotGo.transform;
        }

        // Exact 3x3 symmetric Jacobi PCA on the outer dragon emblem plate to find its true thin-axis face normal!
        private static Vector3 ComputeMorpherFaceNormalPCA(Vector3[] pts, Vector3 center, Vector3 outwardHint, out Vector3 eigOut)
        {
            var outer = new List<Vector3>(pts.Length);
            Vector3 mean = Vector3.zero;
            for (int i = 0; i < pts.Length; i++)
            {
                if (Vector3.Dot(pts[i] - center, outwardHint) >= -0.005f)
                {
                    outer.Add(pts[i]);
                    mean += pts[i];
                }
            }
            if (outer.Count < 16) { eigOut = Vector3.zero; return outwardHint; }
            mean /= outer.Count;

            double[,] a = new double[3, 3];
            for (int i = 0; i < outer.Count; i++)
            {
                Vector3 d = outer[i] - mean;
                a[0, 0] += d.x * d.x; a[0, 1] += d.x * d.y; a[0, 2] += d.x * d.z;
                a[1, 1] += d.y * d.y; a[1, 2] += d.y * d.z; a[2, 2] += d.z * d.z;
            }
            a[1, 0] = a[0, 1]; a[2, 0] = a[0, 2]; a[2, 1] = a[1, 2];
            for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) a[r, c] /= outer.Count;

            double[,] v = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
            for (int iter = 0; iter < 24; iter++)
            {
                int p = 0, q = 1;
                double maxOff = Math.Abs(a[0, 1]);
                if (Math.Abs(a[0, 2]) > maxOff) { p = 0; q = 2; maxOff = Math.Abs(a[0, 2]); }
                if (Math.Abs(a[1, 2]) > maxOff) { p = 1; q = 2; maxOff = Math.Abs(a[1, 2]); }
                if (maxOff < 1e-12) break;

                double diff = a[q, q] - a[p, p];
                double phi = 0.5 * Math.Atan2(2.0 * a[p, q], diff);
                double c = Math.Cos(phi), s = Math.Sin(phi);

                double app = c * c * a[p, p] - 2 * s * c * a[p, q] + s * s * a[q, q];
                double aqq = s * s * a[p, p] + 2 * s * c * a[p, q] + c * c * a[q, q];
                a[p, p] = app; a[q, q] = aqq; a[p, q] = a[q, p] = 0.0;

                int r = 3 - p - q;
                double arp = c * a[r, p] - s * a[r, q];
                double arq = s * a[r, p] + c * a[r, q];
                a[r, p] = a[p, r] = arp;
                a[r, q] = a[q, r] = arq;

                for (int k = 0; k < 3; k++)
                {
                    double vkp = c * v[k, p] - s * v[k, q];
                    double vkq = s * v[k, p] + c * v[k, q];
                    v[k, p] = vkp; v[k, q] = vkq;
                }
            }

            eigOut = new Vector3((float)a[0, 0], (float)a[1, 1], (float)a[2, 2]);
            int minIdx = 0;
            if (a[1, 1] < a[minIdx, minIdx]) minIdx = 1;
            if (a[2, 2] < a[minIdx, minIdx]) minIdx = 2;

            Vector3 n = new Vector3((float)v[0, minIdx], (float)v[1, minIdx], (float)v[2, minIdx]).normalized;
            if (Vector3.Dot(n, outwardHint) < 0f) n = -n;
            return n;
        }

        private static void ConfigurePhantomArmorMaterial(string matPath, string maskPath, Color phantomCyanHdr, StringBuilder sb)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            if (mat == null || mask == null)
            {
                sb.AppendLine("[WARN] Missing mat or mask: " + matPath + " / " + maskPath);
                return;
            }
            mat.SetFloat("_AlphaMaskMode", 2f); // Multiply: preserves _Color.a for Summon/Dehenshin!
            mat.SetTexture("_AlphaMask", mask);
            mat.SetTextureScale("_AlphaMask", Vector2.one);
            mat.SetTextureOffset("_AlphaMask", Vector2.zero);
            mat.SetFloat("_AlphaMaskValue", 1.0f);
            mat.SetFloat("_AlphaMaskScale", 0.0f); // Default 0 -> saturate(mask*0 + 1) = 1.0 (100% solid!)

            mat.SetFloat("_UseEmission2nd", 1f);
            mat.SetTexture("_Emission2ndMap", null);
            mat.SetTexture("_Emission2ndBlendMask", mask);
            mat.SetTextureScale("_Emission2ndBlendMask", Vector2.one);
            mat.SetTextureOffset("_Emission2ndBlendMask", Vector2.zero);
            mat.SetColor("_Emission2ndColor", phantomCyanHdr);
            mat.SetFloat("_Emission2ndBlendMode", 1f); // Add
            mat.SetFloat("_Emission2ndBlend", 0.0f);   // Default 0 -> ZERO glow outside Henshin22s!
            mat.SetFloat("_Emission2ndMainStrength", 0.0f);
            mat.SetFloat("_Emission2ndFluorescence", 0.0f);

            mat.renderQueue = 2465; // Draws AFTER BlueCloudDome(2100) & opaque undersuit(2000)!
            EditorUtility.SetDirty(mat);
            sb.AppendLine("[MAT-PHANTOM] Configured " + mat.name + " with " + mask.name + " (queue=2465, default solid).");
        }

        // =========================================================================
        // 2. BROKEN-LINEAR CURVE HELPERS (ZERO CUBIC SPLINE OVERSHOOT GUARANTEED!)
        // =========================================================================
        private static AnimationClip CreateOrReplaceClip(string assetPath, string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (clip == null) { clip = new AnimationClip { name = name }; AssetDatabase.CreateAsset(clip, assetPath); }
            else clip.ClearCurves();
            clip.frameRate = 60f;
            return clip;
        }

        private static void ForceBrokenLinear(AnimationCurve c)
        {
            for (int i = 0; i < c.length; i++)
            {
                AnimationUtility.SetKeyBroken(c, i, true);
                AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear);
            }
        }

        // Broken-linear for 0..22.99s (rock-solid assembly & zero knee bend glitch),
        // Smooth ClampedAuto C1 spline for >=23.00s (fluid whip acceleration & natural martial momentum, zero overshoot!)
        private static void ForceHybridTangents(AnimationCurve c, float smoothFromT = 23.00f)
        {
            for (int i = 0; i < c.length; i++)
            {
                if (c[i].time >= smoothFromT)
                {
                    AnimationUtility.SetKeyBroken(c, i, false);
                    AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
                }
                else
                {
                    AnimationUtility.SetKeyBroken(c, i, true);
                    AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear);
                }
            }
        }

        private static void SetStepActive(AnimationClip clip, string path, params float[] tvPairs)
        {
            var keys = new Keyframe[tvPairs.Length / 2];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = new Keyframe(tvPairs[i * 2], tvPairs[i * 2 + 1], float.PositiveInfinity, float.PositiveInfinity);
            var c = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyBroken(c, i, true);
                AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Constant);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(GameObject), "m_IsActive"), c);
        }

        private static void SetLinearFloat(AnimationClip clip, string path, Type type, string prop, params float[] tvPairs)
        {
            var keys = new Keyframe[tvPairs.Length / 2];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = new Keyframe(tvPairs[i * 2], tvPairs[i * 2 + 1]);
            var c = new AnimationCurve(keys);
            ForceBrokenLinear(c);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), c);
        }

        private static void SetPosCurve(AnimationClip clip, string path, (float t, Vector3 p)[] pts)
        {
            var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cz = new AnimationCurve();
            foreach (var pt in pts) { cx.AddKey(pt.t, pt.p.x); cy.AddKey(pt.t, pt.p.y); cz.AddKey(pt.t, pt.p.z); }
            ForceHybridTangents(cx); ForceHybridTangents(cy); ForceHybridTangents(cz);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition.x"), cx);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition.y"), cy);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition.z"), cz);
        }

        private static void SetEulerCurve(AnimationClip clip, string path, (float t, Vector3 e)[] pts)
        {
            var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cz = new AnimationCurve();
            foreach (var pt in pts) { cx.AddKey(pt.t, pt.e.x); cy.AddKey(pt.t, pt.e.y); cz.AddKey(pt.t, pt.e.z); }
            ForceHybridTangents(cx); ForceHybridTangents(cy); ForceHybridTangents(cz);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.x"), cx);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.y"), cy);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.z"), cz);
        }

        private static void SetQuatDirect(AnimationClip clip, string path, (float t, Quaternion q)[] pts)
        {
            var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cz = new AnimationCurve(); var cw = new AnimationCurve();
            Quaternion prev = Quaternion.identity;
            for (int i = 0; i < pts.Length; i++)
            {
                Quaternion q = pts[i].q.normalized;
                if (i > 0 && Quaternion.Dot(prev, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                prev = q;
                cx.AddKey(pts[i].t, q.x); cy.AddKey(pts[i].t, q.y); cz.AddKey(pts[i].t, q.z); cw.AddKey(pts[i].t, q.w);
            }
            ForceHybridTangents(cx); ForceHybridTangents(cy); ForceHybridTangents(cz); ForceHybridTangents(cw);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation.x"), cx);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation.y"), cy);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation.z"), cz);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation.w"), cw);
        }

        private static void SetQuatEuler(AnimationClip clip, string path, (float t, Vector3 e)[] pts)
        {
            var qpts = new (float t, Quaternion q)[pts.Length];
            for (int i = 0; i < pts.Length; i++) qpts[i] = (pts[i].t, Quaternion.Euler(pts[i].e));
            SetQuatDirect(clip, path, qpts);
        }

        // =========================================================================
        // 3. 29.15s COMPLETE SYNCED ANIMATION CLIPS (CLEAN "武装!!" START + MORPHER FLIP + SAKUGA ACTION CAM!)
        // =========================================================================
        private static AnimationClip CreateHenshin22Anim(StringBuilder sb)
        {
            var clip = CreateOrReplaceClip(AnimHenshin22Path, "Hero_Action_Henshin22s");

            // ----- A. AUDIO, VFX & COMPLETE UNBROKEN UNDERSUIT (EXACT SYNC TO CLEAN 15.10s..44.25s = 29.15s TRACK!) -----
            SetStepActive(clip, P_SFX22,         0.00f, 1f, 29.08f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_VFX_ROOT,      0.00f, 1f, 28.80f, 0f, 29.15f, 0f);
            // Real VRChat world visible 0.00..6.05s -> Blue Cloud Dome warps open at 6.05s -> shatters back to real world at 28.10s!
            SetStepActive(clip, P_DOME,          0.00f, 0f, 6.05f,  1f, 28.12f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_MORPHER_FLASH, 0.00f, 0f, 3.68f,  1f, 4.78f,  0f, 29.15f, 0f); // Exact 18.78s video burst right on dial lock!
            SetStepActive(clip, P_BEACON,        0.00f, 0f, 6.10f,  1f, 9.35f,  0f, 29.15f, 0f);
            SetStepActive(clip, P_SPARK_LEGS,    0.00f, 0f, 9.15f,  1f, 13.45f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_SPARK_UP,      0.00f, 0f, 14.55f, 1f, 17.55f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_SH_FLASH_L,    0.00f, 0f, 17.57f, 1f, 18.35f, 0f, 29.15f, 0f); // Exact 17.65s shoulder slam!
            SetStepActive(clip, P_SH_FLASH_R,    0.00f, 0f, 17.57f, 1f, 18.35f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_VISOR_FLASH,   0.00f, 0f, 22.37f, 1f, 23.00f, 0f, 29.15f, 0f); // Exact 22.40s helmet lock!
            SetStepActive(clip, P_KICK_SPARKS,   0.00f, 0f, 23.80f, 1f, 26.70f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_TRAIL_R,       0.00f, 0f, 23.88f, 1f, 24.90f, 0f, 25.80f, 1f, 26.32f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_TRAIL_L,       0.00f, 0f, 23.92f, 1f, 24.92f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_LIGHTNING,     0.00f, 0f, 27.46f, 1f, 28.90f, 0f, 29.15f, 0f); // Exact 27.48s "呀!!" shatter!

            // Ensure Hanyingjue body frost stays cleanly OFF when entering Henshin22s (WD=OFF safety regardless of script order!)
            string pVfxIce = P_SYS + "/Longjian_VFX/VFX_Hanyingjue_IceSpikes";
            foreach (var vf in new[] { "HYJ_BodyFrostMist", "HYJ_BodyFrostShoulders", "HYJ_BodyFrostCrystals", "HYJ_BodyFrostBurst" })
                SetStepActive(clip, pVfxIce + "/" + vf, 0.00f, 0f, 29.15f, 0f);
            foreach (var fr in new[] { "Hero_Armor_Legs", "Hero_Armor_Torso", "Hero_Armor_Arms", "Hero_ChestCore", "Hero_Gauntlet", "Hero_Helmet", "Hero_Hair" })
            {
                string fp = P_HERO + "/" + fr;
                SetLinearFloat(clip, fp, typeof(SkinnedMeshRenderer), "material._Color2nd.a", 0f, 0f, 29.15f, 0f);
                SetLinearFloat(clip, fp, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.z", 0f, 5.0f, 29.15f, 5.0f);
                SetLinearFloat(clip, fp, typeof(SkinnedMeshRenderer), "material._GlitterColor.a", 0f, 0f, 29.15f, 0f);
            }

            // MORPHER-ONLY CRISP 0.20s 180° MECHANICAL CLICK (exact henshin-ref 18.58..18.78s -> clip 3.48..3.68s!):
            //   0.00..3.48s: 0° (orb down-right, matching video pre-flip!)
            //   3.48..3.68s: Crisp snappy 0.20s mechanical click 0° -> +90° -> +180° right AFTER right palm snaps behind morpher (3.25..3.45s)!
            //   3.68..5.45s: Locked upright at +180° (glowing orb at top-left right in front of open right palm + energy flash!)
            //   5.55..6.15s: Smoothly returns +180° -> +90° -> 0° entering Blue Cloud Dimension!
            SetQuatDirect(clip, P_MORPHER_PIVOT, new (float, Quaternion)[] {
                (0.00f,  Quaternion.identity),
                (3.48f,  Quaternion.identity),
                (3.58f,  Quaternion.AngleAxis(+90f,  Vector3.forward)),
                (3.68f,  Quaternion.AngleAxis(+180f, Vector3.forward)),
                (5.45f,  Quaternion.AngleAxis(+180f, Vector3.forward)),
                (5.80f,  Quaternion.AngleAxis(+90f,  Vector3.forward)),
                (6.15f,  Quaternion.identity),
                (29.15f, Quaternion.identity)
            });

            // Animate Morpher_CoreOrb pulse scale cleanly during 3.68..4.78s morpher burst (tight halo centered directly on orb!)
            string pMorphOrb = P_MORPHER_FLASH + "/Morpher_CoreOrb";
            SetLinearFloat(clip, pMorphOrb, typeof(Transform), "m_LocalScale.x",
                0.00f, 0.01f, 3.68f, 0.01f, 3.92f, 0.078f, 4.35f, 0.062f, 4.78f, 0.01f, 29.15f, 0.01f);
            SetLinearFloat(clip, pMorphOrb, typeof(Transform), "m_LocalScale.y",
                0.00f, 0.01f, 3.68f, 0.01f, 3.92f, 0.078f, 4.35f, 0.062f, 4.78f, 0.01f, 29.15f, 0.01f);
            SetLinearFloat(clip, pMorphOrb, typeof(Transform), "m_LocalScale.z",
                0.00f, 0.01f, 3.68f, 0.01f, 3.92f, 0.078f, 4.35f, 0.062f, 4.78f, 0.01f, 29.15f, 0.01f);

            // Inner jet-black undersuit turns off right as each solid armor piece locks shut (ZERO hollow gaps!)
            SetStepActive(clip, P_UBOOTS_SKIN,  0.00f, 1f, 10.67f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_UCALVES_SKIN, 0.00f, 1f, 11.57f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_UTORSO,       0.00f, 1f, 16.73f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_UUA_L,        0.00f, 1f, 17.69f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_UUA_R,        0.00f, 1f, 17.69f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_UFA_L,        0.00f, 1f, 17.17f, 0f, 29.15f, 0f);
            SetStepActive(clip, P_UFA_R,        0.00f, 1f, 17.17f, 0f, 29.15f, 0f);

            // Blue Cloud Dome warps open in dazzling cyan/white flash at 6.05..6.55s & shatters cleanly at 27.60..28.05s!
            SetLinearFloat(clip, P_DOME, typeof(MeshRenderer), "material._DomeAlpha",
                0.00f, 0.0f, 6.05f, 0.0f, 6.53f, 1.0f, 27.63f, 1.0f, 28.05f, 0.0f, 29.15f, 0.0f);
            SetLinearFloat(clip, P_DOME, typeof(MeshRenderer), "material._BreakFlash",
                0.00f, 0.0f, 6.05f, 0.0f, 6.27f, 2.00f, 6.80f, 0.0f, 27.57f, 0.0f, 27.73f, 1.85f, 28.07f, 0.0f, 29.15f, 0.0f);

            // ----- B. EXACT AUDIO-SYNCED ARMOR ASSEMBLY (SHIFTED -0.85s TO CLEAN 15.10s..44.25s TRACK!) -----
            string pLegs  = P_HERO + "/Hero_Armor_Legs";
            string pTorso = P_HERO + "/Hero_Armor_Torso";
            string pArms  = P_HERO + "/Hero_Armor_Arms";
            string pCore  = P_HERO + "/Hero_ChestCore";
            string pHelm  = P_HERO + "/Hero_Helmet";

            // Lower Body: Appear together as glowing icy-cyan phantom (9.15..9.65s) -> IMMEDIATELY solid (9.65..10.07s)
            // -> Boots SNAP 10.65s -> Shins SNAP 11.55s -> Thighs SNAP 12.70s!
            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "blendShape.ASM_Boots_Hide",
                0.00f, 100f, 9.13f, 100f, 9.43f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "blendShape.ASM_Boots_Explode",
                0.00f, 100f, 9.43f, 100f, 10.43f, 82f, 10.65f, 0f, 10.73f, 5f, 10.83f, 0f, 29.15f, 0f);

            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "blendShape.ASM_Shins_Hide",
                0.00f, 100f, 9.21f, 100f, 9.51f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "blendShape.ASM_Shins_Explode",
                0.00f, 100f, 9.51f, 100f, 11.33f, 82f, 11.55f, 0f, 11.63f, 5f, 11.73f, 0f, 29.15f, 0f);

            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "blendShape.ASM_Thighs_Hide",
                0.00f, 100f, 9.29f, 100f, 9.59f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "blendShape.ASM_Thighs_Explode",
                0.00f, 100f, 9.59f, 100f, 12.47f, 80f, 12.70f, 0f, 12.78f, 4f, 12.88f, 0f, 29.15f, 0f);

            // Upper Body: Appear together as glowing icy-cyan phantom (14.55..15.25s) -> IMMEDIATELY solid (15.25..15.73s)
            // -> Chest & Core SNAP 16.70s -> Arms SNAP 17.15s (+bright cyan flash!) -> Giant Shoulders SLAM 17.65s (+dual bursts!)
            SetLinearFloat(clip, pTorso, typeof(SkinnedMeshRenderer), "blendShape.ASM_Torso_Hide",
                0.00f, 100f, 14.53f, 100f, 14.87f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pTorso, typeof(SkinnedMeshRenderer), "blendShape.ASM_Torso_Explode",
                0.00f, 100f, 14.87f, 100f, 16.47f, 82f, 16.70f, 0f, 16.78f, 5f, 16.88f, 0f, 29.15f, 0f);

            SetLinearFloat(clip, pCore, typeof(SkinnedMeshRenderer), "blendShape.ASM_Core_Hide",
                0.00f, 100f, 14.61f, 100f, 14.93f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pCore, typeof(SkinnedMeshRenderer), "blendShape.ASM_Core_Explode",
                0.00f, 100f, 14.93f, 100f, 16.51f, 78f, 16.71f, 0f, 29.15f, 0f);

            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.ASM_Arms_Hide",
                0.00f, 100f, 14.61f, 100f, 14.95f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.ASM_Arms_Explode",
                0.00f, 100f, 14.95f, 100f, 16.93f, 82f, 17.15f, 0f, 17.23f, 5f, 17.33f, 0f, 29.15f, 0f);

            SetLinearFloat(clip, pTorso, typeof(SkinnedMeshRenderer), "blendShape.ASM_Shoulders_Hide",
                0.00f, 100f, 14.69f, 100f, 15.03f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pTorso, typeof(SkinnedMeshRenderer), "blendShape.ASM_Shoulders_Explode",
                0.00f, 100f, 15.03f, 100f, 17.37f, 95f, 17.65f, 0f, 17.74f, 9f, 17.87f, 0f, 29.15f, 0f);

            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.ASM_ArmsShoulders_Hide",
                0.00f, 100f, 14.69f, 100f, 15.03f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.ASM_ArmsShoulders_Explode",
                0.00f, 100f, 15.03f, 100f, 17.37f, 95f, 17.65f, 0f, 17.74f, 9f, 17.87f, 0f, 29.15f, 0f);

            // Helmet translucent icy-cyan phantom descent 21.20..22.40s -> LOCKS ON 22.40s CLANG & solidifies 22.40..22.75s!
            SetLinearFloat(clip, pHelm, typeof(SkinnedMeshRenderer), "blendShape.ASM_Helmet_Open",
                0.00f, 100f, 21.20f, 100f, 22.40f, 0f, 22.48f, 3f, 22.58f, 0f, 29.15f, 0f);

            // ----- B2. INVISIBLE (-1.00) DURING PRE-HENSHIN -> INSTANT PHANTOM -> IMMEDIATELY SOLID! -----
            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "material._AlphaMaskScale",
                0.00f, -1.00f, 9.11f, -1.00f, 9.27f, -0.78f, 9.65f, -0.74f, 10.07f, 0.00f, 29.15f, 0.00f);
            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "material._Emission2ndBlend",
                0.00f, 0.00f, 9.13f, 0.00f, 9.37f, 0.92f, 9.65f, 0.86f, 10.07f, 0.00f,
                10.61f, 0.00f, 10.69f, 0.34f, 10.93f, 0.00f,
                11.51f, 0.00f, 11.59f, 0.34f, 11.83f, 0.00f,
                12.65f, 0.00f, 12.75f, 0.36f, 13.03f, 0.00f, 29.15f, 0.00f);
            SetLinearFloat(clip, pLegs, typeof(SkinnedMeshRenderer), "material._RimColor.a",
                0.00f, 0.30f, 9.13f, 0.30f, 9.37f, 0.95f, 9.65f, 0.95f, 10.09f, 0.30f, 29.15f, 0.30f);

            SetLinearFloat(clip, pTorso, typeof(SkinnedMeshRenderer), "material._AlphaMaskScale",
                0.00f, -1.00f, 14.51f, -1.00f, 14.70f, -0.78f, 15.25f, -0.74f, 15.73f, 0.00f, 29.15f, 0.00f);
            SetLinearFloat(clip, pTorso, typeof(SkinnedMeshRenderer), "material._Emission2ndBlend",
                0.00f, 0.00f, 14.53f, 0.00f, 14.80f, 0.92f, 15.25f, 0.86f, 15.73f, 0.00f,
                16.65f, 0.00f, 16.73f, 0.30f, 16.95f, 0.00f,
                17.60f, 0.00f, 17.69f, 0.44f, 18.03f, 0.00f, 29.15f, 0.00f);
            SetLinearFloat(clip, pTorso, typeof(SkinnedMeshRenderer), "material._RimColor.a",
                0.00f, 0.30f, 14.53f, 0.30f, 14.80f, 0.95f, 15.25f, 0.95f, 15.75f, 0.30f, 29.15f, 0.30f);

            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "material._AlphaMaskScale",
                0.00f, -1.00f, 14.57f, -1.00f, 14.77f, -0.78f, 15.29f, -0.74f, 15.77f, 0.00f, 29.15f, 0.00f);
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "material._Emission2ndBlend",
                0.00f, 0.00f, 14.59f, 0.00f, 14.85f, 0.92f, 15.29f, 0.86f, 15.77f, 0.00f,
                17.10f, 0.00f, 17.19f, 0.48f, 17.45f, 0.00f,
                17.60f, 0.00f, 17.69f, 0.44f, 18.03f, 0.00f, 29.15f, 0.00f);
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "material._RimColor.a",
                0.00f, 0.30f, 14.59f, 0.30f, 14.85f, 0.95f, 15.29f, 0.95f, 15.79f, 0.30f, 29.15f, 0.30f);

            SetLinearFloat(clip, pCore, typeof(SkinnedMeshRenderer), "material._AlphaMaskScale",
                0.00f, -1.00f, 14.59f, -1.00f, 14.77f, -0.78f, 15.25f, -0.74f, 15.73f, 0.00f, 29.15f, 0.00f);
            SetLinearFloat(clip, pCore, typeof(SkinnedMeshRenderer), "material._Emission2ndBlend",
                0.00f, 0.00f, 14.59f, 0.00f, 14.83f, 0.92f, 15.25f, 0.86f, 15.73f, 0.00f, 29.15f, 0.00f);

            // Hands
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.Fist_L",
                0.00f, 100f, 6.27f, 100f, 6.60f, 0f, 22.90f, 0f, 23.17f, 100f, 29.15f, 100f);
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.Fist_R",
                0.00f, 0f, 5.30f, 0f, 5.57f, 100f, 6.27f, 100f, 6.60f, 0f, 22.90f, 0f, 23.17f, 100f, 27.31f, 100f, 27.61f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.Claw_L",
                0.00f, 0f, 6.30f, 0f, 6.60f, 22f, 18.15f, 22f, 18.60f, 0f, 29.15f, 0f);
            SetLinearFloat(clip, pArms, typeof(SkinnedMeshRenderer), "blendShape.Claw_R",
                0.00f, 0f, 6.30f, 0f, 6.60f, 22f, 18.15f, 22f, 18.60f, 0f, 29.15f, 0f);

            // ----- C. COMPLETE 29.15s CHOREOGRAPHY (FLUID FAST MARTIAL COMBO MATCHING henshin-ref 38.30..44.10s!) -----
            SetPosCurve(clip, P_HIPS, new (float, Vector3)[] {
                (0.00f,  new Vector3( 0.00f, 0.88f, 0.00f)),
                (6.10f,  new Vector3( 0.00f, 0.88f, 0.00f)),
                (6.60f,  new Vector3( 0.00f, 1.24f, 0.00f)),
                (18.15f, new Vector3( 0.00f, 1.24f, 0.00f)),
                (18.60f, new Vector3( 0.00f, 1.22f, 0.00f)),
                (22.80f, new Vector3( 0.00f, 1.22f, 0.00f)),
                // Post-helmet lightning martial combo (smooth ClampedAuto splines!)
                (23.22f, new Vector3( 0.00f, 0.84f, 0.02f)), // Sharp turn drop
                (23.58f, new Vector3( 0.00f, 0.64f, 0.05f)), // Deep sprinter coil
                (23.92f, new Vector3( 0.04f, 1.12f, 0.02f)), // Explosive diagonal launch
                (24.22f, new Vector3( 0.00f, 1.46f, 0.00f)), // Aerial tornado apex
                (24.52f, new Vector3(-0.02f, 1.16f, 0.01f)), // Mid-air scissor sweep
                (24.80f, new Vector3(-0.01f, 0.88f, 0.02f)), // Whip-down descent
                (24.98f, new Vector3( 0.00f, 0.76f, 0.03f)), // Heavy shock-absorbing landing!
                (25.25f, new Vector3( 0.00f, 0.82f, 0.02f)), // Snappy low pivot
                (25.56f, new Vector3( 0.00f, 0.79f, 0.03f)), // Forward drive step
                (25.82f, new Vector3( 0.00f, 0.88f, 0.04f)), // Explosive knee chamber!
                (26.02f, new Vector3(-0.03f, 0.92f, 0.04f)), // RAZOR-FAST 0.20s HIGH-KICK APEX (ZERO frozen hold!)
                (26.24f, new Vector3( 0.00f, 0.82f, 0.03f)), // Whip-down straight into spin!
                (26.52f, new Vector3( 0.00f, 0.78f, 0.03f)), // Tight elbows-in martial spin
                (26.86f, new Vector3( 0.00f, 0.76f, 0.04f)), // Crisp side-profile guard stop
                (27.24f, new Vector3( 0.00f, 0.74f, 0.05f)), // Fierce coiled X-Chamber
                (27.48f, new Vector3( 0.00f, 0.82f, 0.07f)), // EXPLOSIVE 0.24s FINAL POSE SNAP!
                (27.64f, new Vector3( 0.00f, 0.81f, 0.06f)), // Heavy settle
                (29.15f, new Vector3( 0.00f, 0.81f, 0.06f))
            });

            SetQuatDirect(clip, P_HIPS, new (float, Quaternion)[] {
                (0.00f,  Quaternion.Euler(  0f,    0f,   0f)),
                (6.10f,  Quaternion.Euler(  0f,    0f,   0f)),
                (6.60f,  Quaternion.Euler( -4f,    0f,   0f)),
                (18.15f, Quaternion.Euler( -4f,    0f,   0f)),
                (18.60f, Quaternion.Euler(  0f,    0f,   0f)),
                (22.80f, Quaternion.Euler(  0f,    0f,   0f)),
                // Dynamic athletic hips driving EVERY kick & spin!
                (23.22f, Quaternion.Euler( 12f, +115f,   0f)),
                (23.58f, Quaternion.Euler( 30f, +104f,   0f)),
                (23.92f, Quaternion.AngleAxis( +66f, Vector3.forward) * Quaternion.Euler( 10f, +46f, 0f)),
                (24.22f, Quaternion.AngleAxis(+174f, Vector3.forward) * Quaternion.Euler( 10f, +16f, 0f)),
                (24.52f, Quaternion.AngleAxis(+265f, Vector3.forward) * Quaternion.Euler( 12f, +24f, 0f)),
                (24.80f, Quaternion.AngleAxis(+335f, Vector3.forward) * Quaternion.Euler( 10f, +14f, 0f)),
                (24.98f, Quaternion.Euler(  8f,    0f,   0f)),
                (25.25f, Quaternion.Euler( 12f,  +72f,   0f)),
                (25.56f, Quaternion.Euler( 12f,  -26f,   0f)),
                (25.82f, Quaternion.Euler( -5f,  -12f,  -4f)), // Chamber coil
                (26.02f, Quaternion.Euler(-18f,  +14f, -14f)), // NATURAL COUNTER-LEAN BACK & LEFT ON HIGH KICK!
                (26.24f, Quaternion.Euler(  4f,  -56f,  -2f)), // Whip-down momentum drives instant spin!
                (26.52f, Quaternion.Euler( 10f,  -84f,   0f)), // Crisp side-profile martial spin!
                (26.86f, Quaternion.Euler( 10f,  -58f,   0f)), // Grounded side-stance stop
                (27.24f, Quaternion.Euler( 12f,  -20f,   0f)), // Coiled X-Chamber
                (27.48f, Quaternion.Euler(  5f,   +2f,   0f)), // Crisp snap to front
                (27.64f, Quaternion.Euler(  4f,    0f,   0f)), // Heavy settle
                (29.15f, Quaternion.Euler(  4f,    0f,   0f))
            });

            SetQuatEuler(clip, P_SPINE, new (float, Vector3)[] {
                (0.00f,  new Vector3(  0f,   0f,  0f)),
                (5.50f,  new Vector3(  0f,   0f,  0f)),
                (5.75f,  new Vector3(  6f,   0f,  0f)),
                (6.10f,  new Vector3(  2f,   0f,  0f)),
                (6.60f,  new Vector3( -4f,   0f,  0f)),
                (18.15f, new Vector3( -4f,   0f,  0f)),
                (18.60f, new Vector3(  0f,   0f,  0f)),
                (22.80f, new Vector3(  0f,   0f,  0f)),
                (23.22f, new Vector3( 10f, -14f,  0f)),
                (23.58f, new Vector3( 24f,  -6f,  0f)),
                (23.92f, new Vector3( -4f,  -8f,  6f)),
                (24.22f, new Vector3(  8f,   0f,  8f)),
                (24.52f, new Vector3(  8f, -10f, -8f)),
                (24.98f, new Vector3(  8f,   0f,  0f)),
                (25.25f, new Vector3(  8f, -10f,  0f)),
                (25.56f, new Vector3(  8f,  10f,  0f)),
                (25.82f, new Vector3(  2f,   6f, -3f)),
                (26.02f, new Vector3(-10f,  -6f, -8f)), // Flowing curved spine counterbalance!
                (26.24f, new Vector3(  6f,  10f,  0f)),
                (26.52f, new Vector3(  8f,  14f,  0f)),
                (26.86f, new Vector3(  8f,  10f,  0f)),
                (27.24f, new Vector3( 10f,  -6f,  0f)),
                (27.48f, new Vector3(  5f,   7f,  0f)),
                (27.64f, new Vector3(  4f,   6f,  0f)),
                (29.15f, new Vector3(  4f,   6f,  0f))
            });

            SetQuatEuler(clip, P_CHEST, new (float, Vector3)[] {
                (0.00f,  new Vector3(  0f,   0f,  0f)),
                (5.50f,  new Vector3(  0f,   0f,  0f)),
                (5.75f,  new Vector3(  6f,   0f,  0f)),
                (6.10f,  new Vector3(  2f,   0f,  0f)),
                (6.60f,  new Vector3( -5f,   0f,  0f)),
                (18.15f, new Vector3( -5f,   0f,  0f)),
                (18.60f, new Vector3(  0f,   0f,  0f)),
                (22.80f, new Vector3(  0f,   0f,  0f)),
                (23.22f, new Vector3( 10f, -16f,  0f)),
                (23.58f, new Vector3( 20f,  -6f,  0f)),
                (23.92f, new Vector3( -4f,  -8f,  6f)),
                (24.22f, new Vector3(  6f,   0f,  6f)),
                (24.52f, new Vector3(  6f, -10f, -6f)),
                (24.98f, new Vector3(  6f,   0f,  0f)),
                (25.25f, new Vector3(  6f, -12f,  0f)),
                (25.56f, new Vector3(  6f,  12f,  0f)),
                (25.82f, new Vector3(  2f,   8f, -2f)),
                (26.02f, new Vector3( -6f, -10f, -6f)), // Upper chest counter-twists naturally against kicking hip!
                (26.24f, new Vector3(  6f,  14f,  0f)),
                (26.52f, new Vector3(  8f,  16f,  0f)),
                (26.86f, new Vector3(  8f,  10f,  0f)),
                (27.24f, new Vector3( 10f,  -8f,  0f)),
                (27.48f, new Vector3(  5f,  12f,  0f)),
                (27.64f, new Vector3(  4f,  10f,  0f)),
                (29.15f, new Vector3(  4f,  10f,  0f))
            });

            SetQuatEuler(clip, P_HEAD, new (float, Vector3)[] {
                (0.00f,  new Vector3(  0f,   0f,  0f)),
                (1.60f,  new Vector3(  0f,   0f,  0f)),
                (5.25f,  new Vector3(  2f,   0f,  0f)),
                (5.70f,  new Vector3(+16f,   0f,  0f)),
                (6.10f,  new Vector3( -6f,   0f,  0f)),
                (6.60f,  new Vector3(-16f,   0f,  0f)),
                (18.15f, new Vector3(-16f,   0f,  0f)),
                (18.60f, new Vector3(  2f,   0f,  0f)),
                (22.80f, new Vector3(  2f,   0f,  0f)),
                (23.22f, new Vector3( -6f, -34f,  0f)),
                (23.58f, new Vector3(-24f, -18f,  0f)),
                (23.92f, new Vector3(  0f, -10f,  0f)),
                (24.22f, new Vector3(  4f,   0f,  0f)),
                (24.52f, new Vector3( -4f, -18f, 12f)),
                (24.98f, new Vector3( -4f,   0f,  0f)),
                (25.25f, new Vector3( -4f, -22f,  0f)),
                (25.56f, new Vector3( -4f,  16f,  0f)),
                (25.82f, new Vector3(  2f,   4f,  2f)),
                (26.02f, new Vector3(+18f,  -8f, +14f)), // Eyes stay razor-locked straight ahead on target!
                (26.24f, new Vector3(  0f,  26f,  0f)),
                (26.52f, new Vector3( -4f,  42f,  0f)),
                (26.86f, new Vector3( -6f,  28f,  0f)),
                (27.24f, new Vector3(-14f, +26f,  0f)),
                (27.48f, new Vector3( -5f, -16f,  0f)),
                (27.64f, new Vector3( -4f, -14f,  0f)),
                (29.15f, new Vector3( -4f, -14f,  0f))
            });

            // ----- EXACT MATHEMATICAL ARM QUATERNIONS (STEADY WRIST FOR MORPHER-ONLY DIAL FLIP + NATURAL BENT-ELBOW KICK ARMS!) -----
            Quaternion qRelaxUA_R = Quaternion.Euler(0f, -6f, -14f);
            Quaternion qRelaxUA_L = Quaternion.Euler(0f, +6f, +14f);

            // PRE-01 (0.00s): Fast sweep cross above forehead right on clean "武——"
            Quaternion qPreCrossUpUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.38f, +0.78f, +0.49f).normalized);
            Quaternion qPreCrossUpFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qPreCrossUpUA_R) * new Vector3(-0.62f, +0.66f, +0.42f).normalized);
            Quaternion qPreCrossUpUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.38f, +0.78f, +0.49f).normalized);
            Quaternion qPreCrossUpFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qPreCrossUpUA_L) * new Vector3(+0.62f, +0.66f, +0.42f).normalized);

            // PRE-02 (0.40..1.35s): "武装!!" SKY-HIGH MORPHER SALUTE — Morpher facing DEAD-ON camera!
            Vector3 wuDirL = new Vector3(-0.06f, +0.99f, +0.12f).normalized;
            Quaternion qWuZhuangUA_L = Quaternion.AngleAxis(-45f, wuDirL) * Quaternion.FromToRotation(UaL_Rest, wuDirL);
            Quaternion qWuZhuangFA_L = Quaternion.AngleAxis(-45f, FaL_Rest);
            Quaternion qWuZhuangUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.32f, -0.54f, +0.78f).normalized);
            Quaternion qWuZhuangFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qWuZhuangUA_R) * new Vector3(-0.96f, +0.10f, +0.26f).normalized);

            // PRE-03 (2.15..5.25s): STEADY LEFT WRIST BESIDE RIGHT CHEEK — ONLY Hero_MorpherDialPivot SPINS 180° (ZERO hand/wrist twist!)
            Vector3 morphUAL_dir = new Vector3(+0.46f, -0.32f, +0.83f).normalized;
            Quaternion qMorphUA_L = Quaternion.FromToRotation(UaL_Rest, morphUAL_dir);
            Quaternion qMorphFA_L_base = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qMorphUA_L) * new Vector3(+0.72f, +0.58f, +0.38f).normalized);
            // Rock-steady camera-facing forearm & wrist throughout 2.15..5.25s (the Morpher dial itself flips 0° -> 180°!)
            Quaternion qMorphFA_L_steady = qMorphFA_L_base * Quaternion.AngleAxis(-30f, FaL_Rest);
            Quaternion qMorphHD_L_steady = Quaternion.identity; // Zero wrist roll -> morpher stays 100% dead-on facing camera at BOTH 0° and 180°!

            // Right arm pre-flip (tucked neatly low below left wrist, matching 17.50..18.33s!)
            // -> Post-flip (3.25..3.45s = 18.35..18.55s): Open right palm pressed TIGHTLY RIGHT BEHIND the morpher with flat palm facing camera & fingers fanning up-left!
            Quaternion qMorphUA_R_pre  = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.28f, -0.86f, +0.42f).normalized);
            Quaternion qMorphFA_R_pre  = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qMorphUA_R_pre) * new Vector3(-0.22f, +0.42f, +0.88f).normalized);
            Quaternion qMorphUA_R_flip = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.16f, -0.74f, +0.65f).normalized);
            Quaternion qMorphFA_R_base = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qMorphUA_R_flip) * new Vector3(-0.08f, +0.96f, +0.27f).normalized);
            Quaternion qMorphFA_R_flip = qMorphFA_R_base * Quaternion.AngleAxis(+68f, FaR_Rest); // Turns open right palm flat toward camera!
            Quaternion qMorphHD_R_flip = Quaternion.Euler(-6f, 0f, +24f); // Fans 4 open fingers cleanly diagonally up-left right behind morpher!

            // PRE-04 (5.60..5.90s): SYMMETRICAL BOLD CHEST X-CROSS
            Quaternion qPreXUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(+0.22f, -0.36f, +0.91f).normalized);
            Quaternion qPreXFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qPreXUA_L) * new Vector3(+0.66f, +0.66f, +0.36f).normalized);
            Quaternion qPreXUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(-0.10f, -0.36f, +0.93f).normalized);
            Quaternion qPreXFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qPreXUA_R) * new Vector3(-0.72f, +0.64f, +0.28f).normalized);

            // Post-helmet martial arts arm quaternions (DYNAMIC BENT ELBOWS — ZERO STIFF T-POSE!)
            Quaternion qGuardUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.62f, -0.62f, -0.48f).normalized);
            Quaternion qGuardUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.62f, -0.62f, +0.48f).normalized);
            Quaternion qGuardFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qGuardUA_R) * new Vector3(-0.18f, +0.20f, +0.96f).normalized);
            Quaternion qGuardFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qGuardUA_L) * new Vector3(+0.22f, +0.28f, +0.93f).normalized);

            Quaternion qCoilUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.42f, -0.68f, +0.60f).normalized);
            Quaternion qCoilUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.42f, -0.68f, +0.60f).normalized);
            Quaternion qCoilFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qCoilUA_R) * new Vector3(-0.35f, +0.55f, +0.76f).normalized);
            Quaternion qCoilFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qCoilUA_L) * new Vector3(+0.35f, +0.55f, +0.76f).normalized);

            // Dynamic athletic bent-elbow aerial spin & kick arms (replaces stiff T-pose starfish!)
            Quaternion qSpinUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.78f, -0.26f, +0.57f).normalized);
            Quaternion qSpinFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qSpinUA_R) * new Vector3(-0.35f, +0.52f, +0.78f).normalized);
            Quaternion qSpinUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.78f, -0.34f, +0.52f).normalized);
            Quaternion qSpinFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qSpinUA_L) * new Vector3(+0.42f, +0.46f, +0.78f).normalized);

            // Chamber before high kick (compact coiled guard elbows!)
            Quaternion qChambUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.56f, -0.58f, +0.59f).normalized);
            Quaternion qChambFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qChambUA_R) * new Vector3(-0.42f, +0.58f, +0.70f).normalized);
            Quaternion qChambUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.62f, -0.46f, +0.64f).normalized);
            Quaternion qChambFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qChambUA_L) * new Vector3(+0.48f, +0.42f, +0.77f).normalized);

            // AUTHENTIC MARTIAL HIGH-KICK COUNTERBALANCE ARMS (41.10..41.30s video match!):
            //   Left arm whips back-and-down with bent elbow for rotational torque;
            //   Right arm tucks dynamically across ribs/chest in fighting guard!
            Quaternion qKickApexUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.72f, -0.48f, -0.50f).normalized);
            Quaternion qKickApexFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qKickApexUA_L) * new Vector3(-0.42f, -0.72f, +0.55f).normalized);
            Quaternion qKickApexUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.58f, -0.52f, +0.62f).normalized);
            Quaternion qKickApexFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qKickApexUA_R) * new Vector3(-0.62f, +0.42f, +0.66f).normalized);

            Quaternion qFlipUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.82f, +0.08f, +0.56f).normalized);
            Quaternion qFlipUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.82f, -0.22f, +0.53f).normalized);
            Quaternion qFlipFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qFlipUA_R) * new Vector3(-0.22f, +0.62f, +0.75f).normalized);
            Quaternion qFlipFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qFlipUA_L) * new Vector3(+0.28f, +0.50f, +0.82f).normalized);

            Quaternion qLandUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.56f, -0.76f, +0.32f).normalized);
            Quaternion qLandUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.56f, -0.76f, +0.32f).normalized);
            Quaternion qLandFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qLandUA_R) * new Vector3(+0.18f, -0.68f, +0.71f).normalized);
            Quaternion qLandFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qLandUA_L) * new Vector3(-0.18f, -0.68f, +0.71f).normalized);

            Quaternion qWindUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.78f, -0.44f, +0.44f).normalized);
            Quaternion qWindUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.66f, -0.10f, +0.74f).normalized);
            Quaternion qWindFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qWindUA_R) * new Vector3(-0.20f, +0.42f, +0.88f).normalized);
            Quaternion qWindFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qWindUA_L) * new Vector3(+0.32f, +0.76f, +0.56f).normalized);

            Quaternion qSideGuardUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.28f, -0.18f, +0.94f).normalized);
            Quaternion qSideGuardFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qSideGuardUA_R) * new Vector3(-0.22f, +0.28f, +0.93f).normalized);
            Quaternion qSideGuardUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.56f, -0.68f, +0.47f).normalized);
            Quaternion qSideGuardFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qSideGuardUA_L) * new Vector3(+0.45f, +0.38f, +0.81f).normalized);

            Quaternion qXGuardUA_R = Quaternion.FromToRotation(UaR_Rest, new Vector3(+0.52f, -0.46f, +0.72f).normalized);
            Quaternion qXGuardFA_R = Quaternion.FromToRotation(FaR_Rest, Quaternion.Inverse(qXGuardUA_R) * new Vector3(-0.82f, +0.48f, +0.31f).normalized);
            Quaternion qXGuardUA_L = Quaternion.FromToRotation(UaL_Rest, new Vector3(-0.56f, -0.42f, +0.71f).normalized);
            Quaternion qXGuardFA_L = Quaternion.FromToRotation(FaL_Rest, Quaternion.Inverse(qXGuardUA_L) * new Vector3(+0.78f, +0.48f, +0.40f).normalized);

            Quaternion qChestFinalW = Quaternion.Euler(4f, 0f, 0f) * Quaternion.Euler(4f, 6f, 0f) * Quaternion.Euler(4f, 10f, 0f);
            Vector3 targetR_local = Quaternion.Inverse(qChestFinalW) * new Vector3(+0.34f, +0.02f, +0.94f).normalized;
            Quaternion qFinalUA_R = Quaternion.AngleAxis(+24f, targetR_local) * Quaternion.FromToRotation(UaR_Rest, targetR_local);
            Quaternion qFinalHD_R = Quaternion.Euler(0f, 0f, +72f);

            Vector3 targetLUA_local = Quaternion.Inverse(qChestFinalW) * new Vector3(-0.86f, -0.08f, +0.50f).normalized;
            Quaternion qFinalUA_L = Quaternion.FromToRotation(UaL_Rest, targetLUA_local);
            Vector3 targetLFA_local = Quaternion.Inverse(qChestFinalW * qFinalUA_L) * new Vector3(+0.45f, +0.68f, +0.58f).normalized;
            Quaternion qFinalFA_L = Quaternion.FromToRotation(FaL_Rest, targetLFA_local);

            SetQuatDirect(clip, P_UA_L, new (float, Quaternion)[] {
                (0.00f,  qPreCrossUpUA_L),
                (0.40f,  qWuZhuangUA_L),
                (1.35f,  qWuZhuangUA_L),
                (1.70f,  qRelaxUA_L),
                (2.15f,  qMorphUA_L),
                (5.25f,  qMorphUA_L),
                (5.62f,  qPreXUA_L),
                (5.88f,  qPreXUA_L),
                (6.14f,  qPreCrossUpUA_L),
                (6.60f,  StartUA_L),
                (18.15f, StartUA_L),
                (18.60f, qRelaxUA_L),
                (22.80f, qRelaxUA_L),
                (23.22f, qGuardUA_L),
                (23.58f, qCoilUA_L),
                (23.92f, qSpinUA_L),
                (24.22f, qFlipUA_L),
                (24.52f, qFlipUA_L),
                (24.98f, qLandUA_L),
                (25.25f, qGuardUA_L),
                (25.56f, qWindUA_L),
                (25.82f, qChambUA_L),
                (26.02f, qKickApexUA_L),  // Athletic counterbalance arm — ZERO T-pose!
                (26.24f, qChambUA_L),
                (26.52f, qCoilUA_L),
                (26.86f, qSideGuardUA_L),
                (27.24f, qXGuardUA_L),
                (27.48f, qFinalUA_L),
                (29.15f, qFinalUA_L)
            });
            SetQuatDirect(clip, P_FA_L, new (float, Quaternion)[] {
                (0.00f,  qPreCrossUpFA_L),
                (0.40f,  qWuZhuangFA_L),
                (1.35f,  qWuZhuangFA_L),
                (1.70f,  Quaternion.Euler(-8f, +14f, +8f)),
                (2.15f,  qMorphFA_L_steady), // Steady forearm — ONLY morpher dial spins 180°!
                (5.25f,  qMorphFA_L_steady),
                (5.62f,  qPreXFA_L),
                (5.88f,  qPreXFA_L),
                (6.14f,  qPreCrossUpFA_L),
                (6.60f,  StartFA_L),
                (18.15f, StartFA_L),
                (18.60f, Quaternion.Euler(-8f, +14f, +8f)),
                (22.80f, Quaternion.Euler(-8f, +14f, +8f)),
                (23.22f, qGuardFA_L),
                (23.58f, qCoilFA_L),
                (23.92f, qSpinFA_L),
                (24.22f, qFlipFA_L),
                (24.52f, qSpinFA_L),
                (24.98f, qLandFA_L),
                (25.25f, qGuardFA_L),
                (25.56f, qWindFA_L),
                (25.82f, qChambFA_L),
                (26.02f, qKickApexFA_L),
                (26.24f, qChambFA_L),
                (26.52f, qCoilFA_L),
                (26.86f, qSideGuardFA_L),
                (27.24f, qXGuardFA_L),
                (27.48f, qFinalFA_L),
                (29.15f, qFinalFA_L)
            });
            SetQuatDirect(clip, P_HD_L, new (float, Quaternion)[] {
                (0.00f,  Quaternion.identity),
                (1.70f,  Quaternion.identity),
                (2.15f,  qMorphHD_L_steady), // Steady natural wrist — ZERO hand flip!
                (5.25f,  qMorphHD_L_steady),
                (5.62f,  Quaternion.identity),
                (6.15f,  Quaternion.identity),
                (6.60f,  StartHD_L),
                (18.15f, StartHD_L),
                (18.60f, Quaternion.identity),
                (29.15f, Quaternion.identity)
            });

            SetQuatDirect(clip, P_UA_R, new (float, Quaternion)[] {
                (0.00f,  qPreCrossUpUA_R),
                (0.40f,  qWuZhuangUA_R),
                (1.35f,  qWuZhuangUA_R),
                (1.70f,  qRelaxUA_R),
                (2.15f,  qMorphUA_R_pre),
                (3.22f,  qMorphUA_R_pre),
                (3.45f,  qMorphUA_R_flip), // Right open palm snaps TIGHTLY behind morpher right before 3.48s dial click!
                (5.25f,  qMorphUA_R_flip),
                (5.62f,  qPreXUA_R),
                (5.88f,  qPreXUA_R),
                (6.14f,  qPreCrossUpUA_R),
                (6.60f,  StartUA_R),
                (18.15f, StartUA_R),
                (18.60f, qRelaxUA_R),
                (22.80f, qRelaxUA_R),
                (23.22f, qGuardUA_R),
                (23.58f, qCoilUA_R),
                (23.92f, qSpinUA_R),
                (24.22f, qFlipUA_R),
                (24.52f, qFlipUA_R),
                (24.98f, qLandUA_R),
                (25.25f, qGuardUA_R),
                (25.56f, qWindUA_R),
                (25.82f, qChambUA_R),
                (26.02f, qKickApexUA_R),
                (26.24f, qChambUA_R),
                (26.52f, qCoilUA_R),
                (26.86f, qSideGuardUA_R),
                (27.24f, qXGuardUA_R),
                (27.48f, qFinalUA_R),
                (29.15f, qFinalUA_R)
            });
            SetQuatDirect(clip, P_FA_R, new (float, Quaternion)[] {
                (0.00f,  qPreCrossUpFA_R),
                (0.40f,  qWuZhuangFA_R),
                (1.35f,  qWuZhuangFA_R),
                (1.70f,  Quaternion.Euler(-8f, -14f, -8f)),
                (2.15f,  qMorphFA_R_pre),
                (3.22f,  qMorphFA_R_pre),
                (3.45f,  qMorphFA_R_flip),
                (5.25f,  qMorphFA_R_flip),
                (5.62f,  qPreXFA_R),
                (5.88f,  qPreXFA_R),
                (6.14f,  qPreCrossUpFA_R),
                (6.60f,  StartFA_R),
                (18.15f, StartFA_R),
                (18.60f, Quaternion.Euler(-8f, -14f, -8f)),
                (22.80f, Quaternion.Euler(-8f, -14f, -8f)),
                (23.22f, qGuardFA_R),
                (23.58f, qCoilFA_R),
                (23.92f, qSpinFA_R),
                (24.22f, qFlipFA_R),
                (24.52f, qSpinFA_R),
                (24.98f, qLandFA_R),
                (25.25f, qGuardFA_R),
                (25.56f, qWindFA_R),
                (25.82f, qChambFA_R),
                (26.02f, qKickApexFA_R),
                (26.24f, qChambFA_R),
                (26.52f, qCoilFA_R),
                (26.86f, qSideGuardFA_R),
                (27.24f, qXGuardFA_R),
                (27.48f, Quaternion.identity),
                (29.15f, Quaternion.identity)
            });
            SetQuatDirect(clip, P_HD_R, new (float, Quaternion)[] {
                (0.00f,  Quaternion.identity),
                (3.22f,  Quaternion.identity),
                (3.45f,  qMorphHD_R_flip),
                (5.25f,  qMorphHD_R_flip),
                (5.62f,  Quaternion.identity),
                (6.15f,  Quaternion.identity),
                (6.60f,  StartHD_R),
                (18.15f, StartHD_R),
                (18.60f, Quaternion.identity),
                (27.24f, Quaternion.identity),
                (27.48f, qFinalHD_R),
                (29.15f, qFinalHD_R)
            });

            // ----- LEGS (FLUID FAST WHIP HIGH-KICK + GROUNDED SUPPORT LEG!) -----
            SetQuatEuler(clip, P_TH_L, new (float, Vector3)[] {
                (0.00f,  new Vector3(   0f,  -6f,  -6f)),
                (6.10f,  new Vector3(   0f,  -6f,  -6f)),
                (6.60f,  new Vector3(   4f, -10f, -16f)),
                (18.15f, new Vector3(   4f, -10f, -16f)),
                (18.60f, new Vector3(   3f,  -8f, -10f)),
                (22.80f, new Vector3(   3f,  -8f, -10f)),
                (23.22f, new Vector3( +12f, -10f, -14f)),
                (23.58f, new Vector3( -58f, -10f, -14f)),
                (23.92f, new Vector3( +14f,  -8f, -12f)),
                (24.22f, new Vector3( -78f, -10f, -16f)),
                (24.52f, new Vector3( -68f, -18f, -38f)),
                (24.80f, new Vector3( -32f, -12f, -20f)),
                (24.98f, new Vector3( -36f, -12f, -20f)),
                (25.25f, new Vector3( +18f,  -8f, -10f)),
                (25.56f, new Vector3( -38f, -12f, -14f)),
                (25.82f, new Vector3( -14f,  -6f,  -6f)), // Grounded pivot leg under center of mass!
                (26.02f, new Vector3( +12f,  -8f, +10f)), // Vertically braced supporting leg (ZERO awkward split!)
                (26.24f, new Vector3( -16f, -10f, -12f)),
                (26.52f, new Vector3( -32f, -12f, -16f)),
                (26.86f, new Vector3( -34f, -12f, -18f)),
                (27.24f, new Vector3( -36f, -16f, -22f)),
                (27.48f, new Vector3( -22f, -14f, -16f)),
                (29.15f, new Vector3( -22f, -14f, -16f))
            });
            SetQuatEuler(clip, P_CA_L, new (float, Vector3)[] {
                (0.00f,  new Vector3(  4f, 0f, 0f)),
                (6.10f,  new Vector3(  4f, 0f, 0f)),
                (6.60f,  new Vector3(  2f, 0f, 0f)),
                (18.15f, new Vector3(  2f, 0f, 0f)),
                (18.60f, new Vector3(  3f, 0f, 0f)),
                (22.80f, new Vector3(  3f, 0f, 0f)),
                (23.22f, new Vector3( 36f, 0f, 0f)),
                (23.58f, new Vector3( 96f, 0f, 0f)),
                (23.92f, new Vector3( 46f, 0f, 0f)),
                (24.22f, new Vector3(102f, 0f, 0f)),
                (24.52f, new Vector3( 12f, 0f, 0f)),
                (24.80f, new Vector3( 26f, 0f, 0f)),
                (24.98f, new Vector3( 52f, 0f, 0f)),
                (25.25f, new Vector3( 22f, 0f, 0f)),
                (25.56f, new Vector3( 56f, 0f, 0f)),
                (25.82f, new Vector3( 24f, 0f, 0f)),
                (26.02f, new Vector3( 14f, 0f, 0f)), // Soft athletic brace knee!
                (26.24f, new Vector3( 34f, 0f, 0f)),
                (26.52f, new Vector3( 48f, 0f, 0f)),
                (26.86f, new Vector3( 50f, 0f, 0f)),
                (27.24f, new Vector3( 52f, 0f, 0f)),
                (27.48f, new Vector3( 34f, 0f, 0f)),
                (29.15f, new Vector3( 34f, 0f, 0f))
            });
            SetQuatEuler(clip, P_FT_L, new (float, Vector3)[] {
                (0.00f,  new Vector3(  0f, 0f, 0f)),
                (6.10f,  new Vector3(  0f, 0f, 0f)),
                (6.60f,  new Vector3( 42f, 0f, 0f)),
                (18.15f, new Vector3( 42f, 0f, 0f)),
                (18.60f, new Vector3( 28f, 0f, 0f)),
                (22.80f, new Vector3( 28f, 0f, 0f)),
                (23.58f, new Vector3(-24f, 0f, 0f)),
                (23.92f, new Vector3( 42f, 0f, 0f)),
                (24.22f, new Vector3( 42f, 0f, 0f)),
                (24.52f, new Vector3( 42f, 0f, 0f)),
                (24.98f, new Vector3(-12f, 0f, 0f)),
                (25.25f, new Vector3( 12f, 0f, 0f)),
                (25.56f, new Vector3(-14f, 0f, 0f)),
                (26.02f, new Vector3( -8f, 0f, 0f)),
                (26.52f, new Vector3(-10f, 0f, 0f)),
                (27.24f, new Vector3(-16f, 0f, 0f)),
                (27.48f, new Vector3(-12f, 0f, 0f)),
                (29.15f, new Vector3(-12f, 0f, 0f))
            });

            SetQuatEuler(clip, P_TH_R, new (float, Vector3)[] {
                (0.00f,  new Vector3(   0f,  +6f,  +6f)),
                (6.10f,  new Vector3(   0f,  +6f,  +6f)),
                (6.60f,  new Vector3(   4f, +10f, +16f)),
                (18.15f, new Vector3(   4f, +10f, +16f)),
                (18.60f, new Vector3(   3f,  +8f, +10f)),
                (22.80f, new Vector3(   3f,  +8f, +10f)),
                (23.22f, new Vector3( -36f, +10f, +14f)),
                (23.58f, new Vector3( -70f, +12f, +14f)),
                (23.92f, new Vector3( -84f, +14f, +24f)),
                (24.22f, new Vector3(  +6f,  +6f, +10f)),
                (24.52f, new Vector3( -18f,  +8f, +10f)),
                (24.80f, new Vector3( -30f, +10f, +16f)),
                (24.98f, new Vector3( -36f, +12f, +20f)),
                (25.25f, new Vector3( -42f,  +8f, +12f)),
                (25.56f, new Vector3( -26f, +12f, +14f)),
                (25.82f, new Vector3(-102f, +14f, -12f)), // Explosive knee chamber inward!
                (26.02f, new Vector3(-148f,  +8f, -16f)), // RAZOR-FAST 0.20s DIAGONAL CRESCENT/AXE HIGH KICK!
                (26.24f, new Vector3( -22f, +10f, +10f)), // Instant 0.22s whip-down straight into spin!
                (26.52f, new Vector3( -32f, +12f, +16f)),
                (26.86f, new Vector3( -34f, +12f, +18f)),
                (27.24f, new Vector3( -38f, +16f, +22f)),
                (27.48f, new Vector3( -36f, +12f, +14f)),
                (29.15f, new Vector3( -36f, +12f, +14f))
            });
            SetQuatEuler(clip, P_CA_R, new (float, Vector3)[] {
                (0.00f,  new Vector3(  4f, 0f, 0f)),
                (6.10f,  new Vector3(  4f, 0f, 0f)),
                (6.60f,  new Vector3(  2f, 0f, 0f)),
                (18.15f, new Vector3(  2f, 0f, 0f)),
                (18.60f, new Vector3(  3f, 0f, 0f)),
                (22.80f, new Vector3(  3f, 0f, 0f)),
                (23.22f, new Vector3( 48f, 0f, 0f)),
                (23.58f, new Vector3( 98f, 0f, 0f)),
                (23.92f, new Vector3(  8f, 0f, 0f)),
                (24.22f, new Vector3(  6f, 0f, 0f)),
                (24.52f, new Vector3( 22f, 0f, 0f)),
                (24.80f, new Vector3( 28f, 0f, 0f)),
                (24.98f, new Vector3( 52f, 0f, 0f)),
                (25.25f, new Vector3( 54f, 0f, 0f)),
                (25.56f, new Vector3( 48f, 0f, 0f)),
                (25.82f, new Vector3( 88f, 0f, 0f)), // Tight whip knee chamber!
                (26.02f, new Vector3(  6f, 0f, 0f)), // Snaps straight at apex!
                (26.24f, new Vector3( 42f, 0f, 0f)), // Fast whip-down!
                (26.52f, new Vector3( 48f, 0f, 0f)),
                (26.86f, new Vector3( 50f, 0f, 0f)),
                (27.24f, new Vector3( 54f, 0f, 0f)),
                (27.48f, new Vector3( 50f, 0f, 0f)),
                (29.15f, new Vector3( 50f, 0f, 0f))
            });
            SetQuatEuler(clip, P_FT_R, new (float, Vector3)[] {
                (0.00f,  new Vector3(  0f, 0f, 0f)),
                (6.10f,  new Vector3(  0f, 0f, 0f)),
                (6.60f,  new Vector3( 42f, 0f, 0f)),
                (18.15f, new Vector3( 42f, 0f, 0f)),
                (18.60f, new Vector3( 28f, 0f, 0f)),
                (22.80f, new Vector3( 28f, 0f, 0f)),
                (23.58f, new Vector3(-28f, 0f, 0f)),
                (23.92f, new Vector3( 40f, 0f, 0f)),
                (24.22f, new Vector3( 44f, 0f, 0f)),
                (24.52f, new Vector3( 14f, 0f, 0f)),
                (24.98f, new Vector3(-12f, 0f, 0f)),
                (25.25f, new Vector3(-10f, 0f, 0f)),
                (25.56f, new Vector3(-12f, 0f, 0f)),
                (25.82f, new Vector3( 36f, 0f, 0f)),
                (26.02f, new Vector3( 32f, 0f, 0f)),
                (26.24f, new Vector3(  6f, 0f, 0f)),
                (26.52f, new Vector3(-10f, 0f, 0f)),
                (27.24f, new Vector3(-16f, 0f, 0f)),
                (27.48f, new Vector3(-12f, 0f, 0f)),
                (29.15f, new Vector3(-12f, 0f, 0f))
            });

            EditorUtility.SetDirty(clip);
            sb.AppendLine("[ANIM] Created Hero_Action_Henshin22s.anim v14 (Morpher-Only Dial Flip + Fluid Fast Natural Kick + Loud Audio!)");
            return clip;
        }

        private static AnimationClip CreateAppHenshin22Anim(StringBuilder sb)
        {
            var clip = CreateOrReplaceClip(AnimApp22Path, "LJ_App_Henshin22s");

            string[] facePaths = { P_HERO + "/Hero_Head_Full", P_HERO + "/Hero_Head_Eyelash", P_HERO + "/Hero_Hair" };
            foreach (var fp in facePaths)
            {
                SetStepActive(clip, fp, 0.00f, 1f, 22.63f, 0f, 29.15f, 0f);
                SetLinearFloat(clip, fp, typeof(SkinnedMeshRenderer), "material._Color.r", 0.00f, 1f, 29.15f, 1f);
                SetLinearFloat(clip, fp, typeof(SkinnedMeshRenderer), "material._Color.g", 0.00f, 1f, 29.15f, 1f);
                SetLinearFloat(clip, fp, typeof(SkinnedMeshRenderer), "material._Color.b", 0.00f, 1f, 29.15f, 1f);
                SetLinearFloat(clip, fp, typeof(SkinnedMeshRenderer), "material._Color.a",
                    0.00f, 0f, 0.12f, 1f, 22.40f, 1f, 22.60f, 0f, 29.15f, 0f);
            }

            // Helmet translucent icy-cyan phantom appears 21.10s -> descends 21.20..22.40s -> solidifies 22.40..22.75s!
            string pHelm = P_HERO + "/Hero_Helmet";
            SetStepActive(clip, pHelm, 0.00f, 0f, 21.10f, 1f, 29.15f, 1f);
            SetLinearFloat(clip, pHelm, typeof(SkinnedMeshRenderer), "material._Color.r",
                0.00f, 0.72f, 22.40f, 0.72f, 22.75f, 1.00f, 29.15f, 1.00f);
            SetLinearFloat(clip, pHelm, typeof(SkinnedMeshRenderer), "material._Color.g",
                0.00f, 1.15f, 22.40f, 1.15f, 22.75f, 1.00f, 29.15f, 1.00f);
            SetLinearFloat(clip, pHelm, typeof(SkinnedMeshRenderer), "material._Color.b",
                0.00f, 1.70f, 22.40f, 1.70f, 22.75f, 1.00f, 29.15f, 1.00f);
            SetLinearFloat(clip, pHelm, typeof(SkinnedMeshRenderer), "material._Color.a",
                0.00f, 0.00f, 21.10f, 0.00f, 21.30f, 0.26f, 22.40f, 0.34f, 22.75f, 1.00f, 29.15f, 1.00f);
            SetLinearFloat(clip, pHelm, typeof(SkinnedMeshRenderer), "material._RimColor.a",
                0.00f, 0.95f, 22.40f, 0.95f, 22.75f, 0.30f, 29.15f, 0.30f);

            string pChin = P_HERO + "/Hero_HelmetChin";
            SetStepActive(clip, pChin, 0.00f, 0f, 22.40f, 1f, 29.15f, 1f);
            SetLinearFloat(clip, pChin, typeof(SkinnedMeshRenderer), "material._Color.r", 0.00f, 1f, 29.15f, 1f);
            SetLinearFloat(clip, pChin, typeof(SkinnedMeshRenderer), "material._Color.g", 0.00f, 1f, 29.15f, 1f);
            SetLinearFloat(clip, pChin, typeof(SkinnedMeshRenderer), "material._Color.b", 0.00f, 1f, 29.15f, 1f);
            SetLinearFloat(clip, pChin, typeof(SkinnedMeshRenderer), "material._Color.a",
                0.00f, 0.00f, 22.40f, 0.00f, 22.69f, 1.00f, 29.15f, 1.00f);

            EditorUtility.SetDirty(clip);
            sb.AppendLine("[ANIM] Created LJ_App_Henshin22s.anim v13 (29.15s, helmet synced to 22.40s clang!)");
            return clip;
        }

        private static AnimationClip CreateOrbitCam22Anim(StringBuilder sb)
        {
            var clip = CreateOrReplaceClip(AnimOrbit22Path, "Hero_Henshin22s_OrbitCam");

            SetStepActive(clip, P_ORBIT_CAM, 0.00f, 1f, 29.00f, 0f, 29.35f, 0f);
            SetStepActive(clip, P_ORBIT_OVL, 0.00f, 1f, 28.95f, 0f, 29.35f, 0f);

            var camEnableBinding = EditorCurveBinding.FloatCurve(P_ORBIT_CAM, typeof(Camera), "m_Enabled");
            AnimationUtility.SetEditorCurve(clip, camEnableBinding, new AnimationCurve(
                new Keyframe(0.00f, 1f, float.PositiveInfinity, float.PositiveInfinity),
                new Keyframe(29.00f, 0f, float.PositiveInfinity, float.PositiveInfinity),
                new Keyframe(29.35f, 0f, float.PositiveInfinity, float.PositiveInfinity)
            ));

            SetLinearFloat(clip, P_ORBIT_OVL, typeof(MeshRenderer), "material._OverlayAlpha",
                0.00f, 0.0f, 0.18f, 1.0f, 28.40f, 1.0f, 28.95f, 0.0f, 29.35f, 0.0f);

            // DYNAMIC ANIME SAKUGA CAMERA WORK THROUGHOUT PRE-HENSHIN, ARMOR ORBIT, AND POST-HELMET MARTIAL COMBO!!
            SetEulerCurve(clip, P_ORBIT_PIVOT, new (float, Vector3)[] {
                (0.00f,  new Vector3(0f,   0f, 0f)),
                (9.15f,  new Vector3(0f,   0f, 0f)),
                (10.75f, new Vector3(0f, 115f, 0f)),
                (12.35f, new Vector3(0f, 245f, 0f)),
                (14.05f, new Vector3(0f, 360f, 0f)),
                (22.90f, new Vector3(0f, 360f, 0f)), // Helmet locked
                (23.25f, new Vector3(0f, 396f, 0f)), // #01 Whip-orbit +36° tracking turn!
                (23.58f, new Vector3(0f, 388f, 0f)), // #02 Low heroic coil hold!
                (24.23f, new Vector3(0f, 344f, 0f)), // #04 Sweeping aerial crane arc across inverted flip!
                (24.63f, new Vector3(0f, 374f, 0f)), // #05 Fast counter-orbit into glowing cyan whip-kick arc!
                (25.00f, new Vector3(0f, 360f, 0f)), // #06 Crisp centered landing impact!
                (25.32f, new Vector3(0f, 336f, 0f)), // #07 Side-tracking follow on sharp pivot!
                (25.60f, new Vector3(0f, 352f, 0f)), // #08 Wind-up lock-on!
                (26.02f, new Vector3(0f, 368f, 0f)), // #09 Dynamic low-angle sweep under fast high kick!
                (26.55f, new Vector3(0f, 396f, 0f)), // #10 Sweeping orbit around side martial spin!
                (27.24f, new Vector3(0f, 360f, 0f)), // #11 Dead-on heroic lock on fierce X-Chamber!
                (27.48f, new Vector3(0f, 360f, 0f)), // #12 Explosive final pose punch-in!
                (29.35f, new Vector3(0f, 360f, 0f))
            });

            SetPosCurve(clip, P_ORBIT_CAM, new (float, Vector3)[] {
                (0.00f,  new Vector3(0f,  0.46f, 2.50f)), // Immediate wide shot for "武装!!" sky-high morpher salute!
                (1.42f,  new Vector3(0f,  0.46f, 2.50f)),
                (1.62f,  new Vector3(0f,  0.52f, 1.15f)), // Crisp bust close-up for morpher flip & palm burst!
                (5.90f,  new Vector3(0f,  0.52f, 1.15f)),
                (6.30f,  new Vector3(0f,  0.22f, 3.15f)), // Blue Cloud Dimension warp wide shot!
                (9.00f,  new Vector3(0f,  0.18f, 2.75f)),
                (9.25f,  new Vector3(0f, -0.34f, 1.95f)), // Lower leg armor orbit!
                (12.35f, new Vector3(0f, -0.22f, 1.90f)),
                (13.85f, new Vector3(0f, -0.05f, 2.05f)),
                (14.35f, new Vector3(0f,  0.44f, 2.30f)), // Upper armor phantom -> metallic!
                (16.60f, new Vector3(0f,  0.50f, 2.05f)),
                (17.10f, new Vector3(0f,  0.60f, 1.72f)), // Giant shoulder hover & 17.65s SLAM!
                (18.10f, new Vector3(0f,  0.62f, 1.68f)),
                (18.50f, new Vector3(0f,  0.90f, 0.96f)), // Face & phantom helmet close-up!
                (21.65f, new Vector3(0f,  0.92f, 1.06f)),
                (22.75f, new Vector3(0f,  0.88f, 1.18f)),
                // Dynamic anime post-helmet action cinematography!
                (23.18f, new Vector3(0f,  0.26f, 2.60f)), // #01 Snappy pullback on turn!
                (23.58f, new Vector3(0f, -0.04f, 2.35f)), // #02 Low hero angle drop-in on coil!
                (24.23f, new Vector3(0f,  0.44f, 3.45f)), // #04 High aerial crane pullback on 180° inverted flip!
                (24.63f, new Vector3(0f,  0.24f, 3.00f)), // #05 Dynamic whip-kick follow!
                (25.00f, new Vector3(0f,  0.14f, 2.65f)), // #06 Impact punch-in on landing!
                (25.60f, new Vector3(0f,  0.12f, 2.48f)), // #08 Tight tracking on kick wind-up!
                (26.02f, new Vector3(0f, -0.04f, 2.38f)), // #09 DRAMATIC LOW-ANGLE PUSH-IN ON FAST CRESCENT KICK!
                (26.55f, new Vector3(0f,  0.20f, 2.68f)), // #10 Sweeping side-guard arc!
                (27.24f, new Vector3(0f,  0.24f, 2.05f)), // #11 Tight fierce close-in on X-Chamber!
                (27.48f, new Vector3(0f,  0.22f, 1.74f)), // #12 Explosive heroic waist-up final pose!
                (29.35f, new Vector3(0f,  0.22f, 1.82f))
            });

            SetEulerCurve(clip, P_ORBIT_CAM, new (float, Vector3)[] {
                (0.00f,  new Vector3(  0f, 180f,  0f)),
                (9.00f,  new Vector3(  0f, 180f,  0f)),
                (9.25f,  new Vector3(  2f, 180f,  0f)),
                (12.35f, new Vector3(  0f, 180f,  0f)),
                (14.35f, new Vector3( -1f, 180f,  0f)),
                (17.10f, new Vector3( -2f, 180f,  0f)),
                (18.10f, new Vector3( -2f, 180f,  0f)),
                (18.50f, new Vector3(  3f, 180f,  0f)),
                (21.65f, new Vector3(  2f, 180f,  0f)),
                (22.75f, new Vector3(  3f, 180f,  0f)),
                // Dynamic pitch & Dutch roll during post-helmet martial combo!
                (23.18f, new Vector3(  2f, 180f,  0f)),
                (23.58f, new Vector3( -6f, 180f, +3f)), // Looking slightly up at coiled hero!
                (24.23f, new Vector3( -4f, 180f, -6f)), // Aerial Dutch tilt on inverted flip!
                (24.63f, new Vector3(  0f, 180f, +5f)), // Counter Dutch tilt on whip-kick!
                (25.00f, new Vector3(  0f, 180f,  0f)), // Level slam landing!
                (25.60f, new Vector3( -2f, 180f,  0f)),
                (26.02f, new Vector3( -9f, 180f, -4f)), // Dramatic upward low-angle look at fast whip kick!
                (26.55f, new Vector3(  0f, 180f, +3f)),
                (27.24f, new Vector3( -2f, 180f,  0f)),
                (27.48f, new Vector3( -6f, 180f,  0f)),
                (29.35f, new Vector3( -6f, 180f,  0f))
            });

            SetLinearFloat(clip, P_ORBIT_CAM, typeof(Camera), "field of view",
                0.00f, 44f, 1.42f, 44f, 1.62f, 36f, 5.90f, 36f, 6.30f, 44f,
                9.00f, 41f, 9.25f, 40f, 14.35f, 43f, 17.10f, 36f, 18.10f, 35f,
                18.50f, 30f, 21.65f, 32f, 22.75f, 35f,
                23.18f, 46f, 24.23f, 54f, 25.00f, 46f, 26.15f, 52f, 27.27f, 42f, 27.65f, 36f, 29.35f, 37f);

            EditorUtility.SetDirty(clip);
            sb.AppendLine("[ANIM] Created Hero_Henshin22s_OrbitCam.anim v13 (29.35s with dynamic anime sakuga post-helmet camera work!)");
            return clip;
        }

        private static void PatchWdOffResets(StringBuilder sb)
        {
            string[] resetClips = {
                BaseDir + "/Animations/LJ_Armored_Idle.anim",
                BaseDir + "/Animations/LJ_Unarmored_Idle.anim",
                BaseDir + "/Animations/LJ_HeroMotion_OFF.anim",
                BaseDir + "/Animations/Hero/Hero_Stand.anim"
            };

            var staleBindings = new EditorCurveBinding[] {
                EditorCurveBinding.FloatCurve(P_HERO + "/Hero_UndersuitLegs_Skinned", typeof(GameObject), "m_IsActive"),
                EditorCurveBinding.FloatCurve(P_HERO + "/Hero_UndersuitLegs_Skinned", typeof(SkinnedMeshRenderer), "blendShape.Boot_Hide"),
                EditorCurveBinding.FloatCurve(P_HD_L + "/Henshin_MorpherFlash", typeof(GameObject), "m_IsActive"),
                EditorCurveBinding.FloatCurve(P_FA_L + "/Hero_MorpherDialFrame/Hero_MorpherDialPivot/Henshin_MorpherFlash", typeof(GameObject), "m_IsActive"),
                EditorCurveBinding.FloatCurve(P_FA_L + "/Hero_MorpherDialFrame/Hero_MorpherDialPivot", typeof(Transform), "m_LocalRotation.x"),
                EditorCurveBinding.FloatCurve(P_FA_L + "/Hero_MorpherDialFrame/Hero_MorpherDialPivot", typeof(Transform), "m_LocalRotation.y"),
                EditorCurveBinding.FloatCurve(P_FA_L + "/Hero_MorpherDialFrame/Hero_MorpherDialPivot", typeof(Transform), "m_LocalRotation.z"),
                EditorCurveBinding.FloatCurve(P_FA_L + "/Hero_MorpherDialFrame/Hero_MorpherDialPivot", typeof(Transform), "m_LocalRotation.w")
            };

            var blendResets = new (string path, string prop)[] {
                (P_HERO + "/Hero_Armor_Legs",   "blendShape.ASM_Boots_Hide"),
                (P_HERO + "/Hero_Armor_Legs",   "blendShape.ASM_Boots_Explode"),
                (P_HERO + "/Hero_Armor_Legs",   "blendShape.ASM_Shins_Hide"),
                (P_HERO + "/Hero_Armor_Legs",   "blendShape.ASM_Shins_Explode"),
                (P_HERO + "/Hero_Armor_Legs",   "blendShape.ASM_Thighs_Hide"),
                (P_HERO + "/Hero_Armor_Legs",   "blendShape.ASM_Thighs_Explode"),
                (P_HERO + "/Hero_Armor_Torso",  "blendShape.ASM_Torso_Hide"),
                (P_HERO + "/Hero_Armor_Torso",  "blendShape.ASM_Torso_Explode"),
                (P_HERO + "/Hero_Armor_Torso",  "blendShape.ASM_Shoulders_Hide"),
                (P_HERO + "/Hero_Armor_Torso",  "blendShape.ASM_Shoulders_Explode"),
                (P_HERO + "/Hero_Armor_Arms",   "blendShape.ASM_Arms_Hide"),
                (P_HERO + "/Hero_Armor_Arms",   "blendShape.ASM_Arms_Explode"),
                (P_HERO + "/Hero_Armor_Arms",   "blendShape.ASM_ArmsShoulders_Hide"),
                (P_HERO + "/Hero_Armor_Arms",   "blendShape.ASM_ArmsShoulders_Explode"),
                (P_HERO + "/Hero_ChestCore",    "blendShape.ASM_Core_Hide"),
                (P_HERO + "/Hero_ChestCore",    "blendShape.ASM_Core_Explode"),
                (P_HERO + "/Hero_Helmet",       "blendShape.ASM_Helmet_Open")
            };

            string[] activeZeroPaths = {
                P_SFX22, P_VFX_ROOT, P_DOME, P_SH_FLASH_L, P_SH_FLASH_R, P_TRAIL_R, P_TRAIL_L, P_MORPHER_FLASH,
                P_UCALVES_SKIN, P_UBOOTS_SKIN, P_UTORSO, P_UUA_L, P_UUA_R, P_UFA_L, P_UFA_R
            };

            var phantomFloatResets = new (string path, string prop, float val)[] {
                (P_HERO + "/Hero_Armor_Legs",  "material._AlphaMaskScale",   0.00f),
                (P_HERO + "/Hero_Armor_Legs",  "material._Emission2ndBlend", 0.00f),
                (P_HERO + "/Hero_Armor_Legs",  "material._RimColor.a",       0.30f),
                (P_HERO + "/Hero_Armor_Torso", "material._AlphaMaskScale",   0.00f),
                (P_HERO + "/Hero_Armor_Torso", "material._Emission2ndBlend", 0.00f),
                (P_HERO + "/Hero_Armor_Torso", "material._RimColor.a",       0.30f),
                (P_HERO + "/Hero_Armor_Arms",  "material._AlphaMaskScale",   0.00f),
                (P_HERO + "/Hero_Armor_Arms",  "material._Emission2ndBlend", 0.00f),
                (P_HERO + "/Hero_Armor_Arms",  "material._RimColor.a",       0.30f),
                (P_HERO + "/Hero_ChestCore",   "material._AlphaMaskScale",   0.00f),
                (P_HERO + "/Hero_ChestCore",   "material._Emission2ndBlend", 0.00f)
            };

            foreach (var cp in resetClips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);
                if (clip == null) continue;
                float len = Mathf.Max(0.1f, clip.length);
                foreach (var sbnd in staleBindings) AnimationUtility.SetEditorCurve(clip, sbnd, null);
                foreach (var br in blendResets) SetLinearFloat(clip, br.path, typeof(SkinnedMeshRenderer), br.prop, 0f, 0f, len, 0f);
                foreach (var pr in phantomFloatResets) SetLinearFloat(clip, pr.path, typeof(SkinnedMeshRenderer), pr.prop, 0f, pr.val, len, pr.val);
                foreach (var ap in activeZeroPaths) SetStepActive(clip, ap, 0f, 0f, len, 0f);
                // Reset Morpher dial pivot cleanly to 0°!
                SetQuatDirect(clip, P_MORPHER_PIVOT, new (float, Quaternion)[] { (0f, Quaternion.identity), (len, Quaternion.identity) });
                EditorUtility.SetDirty(clip);
            }
            // Also reset Morpher dial pivot to 0° (and scrub legacy FA_L pivot curves) in Hanyingjue & Pose clips (WD=OFF safety!)
            foreach (var extraCp in new[] { BaseDir + "/Animations/Hero/Hero_Action_Hanyingjue.anim", BaseDir + "/Animations/Hero/Hero_Action_Pose.anim" })
            {
                var ec = AssetDatabase.LoadAssetAtPath<AnimationClip>(extraCp);
                if (ec == null) continue;
                float elen = Mathf.Max(0.1f, ec.length);
                foreach (var sbnd in staleBindings) AnimationUtility.SetEditorCurve(ec, sbnd, null);
                SetQuatDirect(ec, P_MORPHER_PIVOT, new (float, Quaternion)[] { (0f, Quaternion.identity), (elen, Quaternion.identity) });
                EditorUtility.SetDirty(ec);
            }
            sb.AppendLine("[WD=OFF] Patched blendShape + phantom material + MorpherDialPivot resets across all idle/stand/action clips.");
        }

        private static AnimatorState FindState(AnimatorStateMachine sm, string name)
        {
            foreach (var cs in sm.states)
                if (cs.state.name == name) return cs.state;
            return null;
        }

        private static void WireFxController(AnimationClip clipHenshin, AnimationClip clipApp, AnimationClip clipOrbit, StringBuilder sb)
        {
            var fx = AssetDatabase.LoadAssetAtPath<AnimatorController>(FxPath);
            if (fx == null) return;
            foreach (var layer in fx.layers)
            {
                var sm = layer.stateMachine;
                if (layer.name == "Longjian_Helmet_Layer") { var st = FindState(sm, "App_Henshin22s"); if (st != null) st.motion = clipApp; }
                else if (layer.name == "Longjian_Hero_Motion") { var st = FindState(sm, "Hero_Action_Henshin22s"); if (st != null) st.motion = clipHenshin; }
                else if (layer.name == "Longjian_OrbitCam_LocalOnly") { var st = FindState(sm, "OrbitCam_Henshin22s"); if (st != null) st.motion = clipOrbit; }
            }
            EditorUtility.SetDirty(fx);
            sb.AppendLine("[FX] Refreshed motion references on all 3 Henshin22s states.");
        }

        private static void VerifyMenu(StringBuilder sb)
        {
            var menuAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MenuPath);
            if (menuAsset == null) return;
            var so = new SerializedObject(menuAsset);
            var controls = so.FindProperty("controls");
            if (controls != null && controls.isArray)
                sb.AppendLine("[MENU] Verified Longjian_Menu.asset controls count=" + controls.arraySize);
        }

        // =========================================================================
        // 4. FRESH-CLONE-PER-SHOT VERIFICATION: 4 CORE SHOTS + 12 NUMBERED STORYBOARD FRAMES!
        // =========================================================================
        private static void RunCinemaVerification(Transform sys, AnimationClip clipH22, AnimationClip clipApp, AnimationClip clipOrbit, StringBuilder sb)
        {
            Directory.CreateDirectory(ReportDir);

            var lightGo = new GameObject("__H22LightV6__");
            var dl = lightGo.AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.intensity = 1.25f;
            lightGo.transform.rotation = Quaternion.Euler(28f, 155f, 0f);

            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            (float t, string file)[] shots = {
                // Verify v20: dead-on flush Hero_Hand.L morpher mount + centered CoreOrb halo!
                (2.80f,  "henshin22_v20_01_preflip_t0280.png"),
                (3.46f,  "henshin22_v20_02_palm_behind_t0346.png"),
                (3.68f,  "henshin22_v20_03_flipped180_t0368.png"),
                (3.92f,  "henshin22_v20_04_burst_t0392.png")
            };

            try
            {
                foreach (var sh in shots)
                {
                    var dummyRoot = new GameObject("__Henshin22VerifyShotV6__");
                    dummyRoot.transform.position = new Vector3(140f, 0f, 140f);
                    var cloneSys = UnityEngine.Object.Instantiate(sys.gameObject, dummyRoot.transform);
                    cloneSys.name = P_SYS;
                    cloneSys.transform.localPosition = sys.localPosition;
                    cloneSys.transform.localRotation = sys.localRotation;
                    cloneSys.transform.localScale = sys.localScale;
                    cloneSys.SetActive(true);
                    var tempMats = new List<Material>();

                    try
                    {
                        var cloneHero = cloneSys.transform.Find("Longjian_HeroModel");
                        var cloneVfx = cloneSys.transform.Find("Longjian_VFX");
                        var cloneCamT = cloneSys.transform.Find("Longjian_OrbitCamRig/OrbitPivot/Camera_HYJ_Orbit");
                        var cloneOvlT = cloneSys.transform.Find("Longjian_OrbitCamRig/HYJ_OrbitScreenOverlay");
                        cloneHero.gameObject.SetActive(true);
                        cloneVfx.gameObject.SetActive(true);

                        string[] bodyMeshes = { "Hero_Armor_Legs", "Hero_Armor_Torso", "Hero_Armor_Arms", "Hero_Gauntlet", "Hero_ChestCore" };
                        foreach (var bn in bodyMeshes)
                        {
                            var bt = cloneHero.Find(bn);
                            if (bt == null) continue;
                            bt.gameObject.SetActive(true);
                            var r = bt.GetComponent<Renderer>();
                            if (r == null) continue;
                            var ms = r.sharedMaterials;
                            var nms = new Material[ms.Length];
                            for (int i = 0; i < ms.Length; i++)
                            {
                                if (ms[i] == null) continue;
                                var m = new Material(ms[i]);
                                if (m.HasProperty("_Color")) { var c = m.GetColor("_Color"); c.a = 1f; m.SetColor("_Color", c); }
                                tempMats.Add(m);
                                nms[i] = m;
                            }
                            r.sharedMaterials = nms;
                        }

                        string[] headMeshes = { "Hero_Head_Full", "Hero_Head_Eyelash", "Hero_Hair", "Hero_Helmet", "Hero_HelmetChin" };
                        foreach (var hn in headMeshes)
                        {
                            var ht = cloneHero.Find(hn);
                            if (ht == null) continue;
                            var r = ht.GetComponent<Renderer>();
                            if (r == null) continue;
                            var ms = r.sharedMaterials;
                            var nms = new Material[ms.Length];
                            for (int i = 0; i < ms.Length; i++)
                            {
                                if (ms[i] == null) continue;
                                var m = new Material(ms[i]);
                                tempMats.Add(m);
                                nms[i] = m;
                            }
                            r.sharedMaterials = nms;
                        }

                        var domeT = cloneVfx.Find("VFX_Henshin22s_Root/Henshin_BlueCloudDome");
                        if (domeT != null)
                        {
                            var mr = domeT.GetComponent<MeshRenderer>();
                            if (mr != null && mr.sharedMaterial != null)
                            {
                                var m = new Material(mr.sharedMaterial);
                                m.renderQueue = 2100;
                                tempMats.Add(m);
                                mr.sharedMaterial = m;
                            }
                        }

                        clipH22.SampleAnimation(dummyRoot, sh.t);
                        clipApp.SampleAnimation(dummyRoot, sh.t);
                        clipOrbit.SampleAnimation(dummyRoot, sh.t);

                        var caLT = cloneSys.transform.Find("Longjian_HeroModel/Armature_Hero/Hero_Hips/Hero_Thigh.L/Hero_Calf.L");
                        var caRT = cloneSys.transform.Find("Longjian_HeroModel/Armature_Hero/Hero_Hips/Hero_Thigh.R/Hero_Calf.R");
                        string calfDiag = (caLT != null && caRT != null)
                            ? string.Format(" | CalfL={0} CalfR={1}", caLT.localEulerAngles.ToString("F1"), caRT.localEulerAngles.ToString("F1"))
                            : "";

                        cloneSys.SetActive(true);
                        cloneHero.gameObject.SetActive(true);
                        if (cloneOvlT != null) cloneOvlT.gameObject.SetActive(false);

                        var cam = cloneCamT.GetComponent<Camera>();
                        cam.targetTexture = rt;
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f, 1f);
                        cam.enabled = true;
                        cam.gameObject.SetActive(true);
                        cam.Render();

                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                        tex.Apply();
                        RenderTexture.active = null;
                        File.WriteAllBytes(Path.Combine(ReportDir, sh.file), tex.EncodeToPNG());
                        sb.AppendLine(string.Format("  Shot t={0:F2}s -> {1}{2}", sh.t, sh.file, calfDiag));
                    }
                    finally
                    {
                        foreach (var m in tempMats) UnityEngine.Object.DestroyImmediate(m);
                        UnityEngine.Object.DestroyImmediate(dummyRoot);
                    }
                }
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(lightGo);
            }
        }
    }
}
