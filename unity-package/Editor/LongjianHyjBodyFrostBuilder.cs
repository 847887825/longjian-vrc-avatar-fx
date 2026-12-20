using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongjianTools
{
    public static class LongjianHyjBodyFrostBuilder
    {
        private const string BaseDir = "Assets/longjian/Converted";
        private const string HyjAnimPath = BaseDir + "/Animations/Hero/Hero_Action_Hanyingjue.anim";
        private const string FrostTexPath = BaseDir + "/Textures/HD/hyj_body_frost_tex.png";
        private const string FrostNoisePath = BaseDir + "/Textures/HD/hyj_body_frost_noise.png";
        private const string CryoMistMatPath = BaseDir + "/Materials/Mat_HYJ_CryoMist.mat";
        private const string SnowFlakeMatPath = BaseDir + "/Materials/Mat_HYJ_SnowFlake.mat";
        private const string FaceMatPath = BaseDir + "/Materials/Mat_Hero_Face.mat";
        private static string ReportDir => LongjianToolkitConfig.ReportDir;

        private const string P_SYS = "Longjian_ArmorSystem";
        private const string P_HERO = P_SYS + "/Longjian_HeroModel";
        private const string P_VFX_ICE = P_SYS + "/Longjian_VFX/VFX_Hanyingjue_IceSpikes";

        // Exclude Hero_HelmetChin because it shares Mat_Hero_Face — keep face skin 100% pure & untouched!
        private static readonly string[] FrostRendererNames =
        {
            "Hero_Armor_Legs",
            "Hero_Armor_Torso",
            "Hero_Armor_Arms",
            "Hero_ChestCore",
            "Hero_Gauntlet",
            "Hero_Helmet",
            "Hero_Hair"
        };

        private static readonly string[] NewFrostVfxNames =
        {
            "HYJ_BodyFrostMist",
            "HYJ_BodyFrostShoulders",
            "HYJ_BodyFrostCrystals",
            "HYJ_BodyFrostBurst"
        };

        private static readonly string[] ResetClipPaths =
        {
            BaseDir + "/Animations/LJ_Armored_Idle.anim",
            BaseDir + "/Animations/LJ_Unarmored_Idle.anim",
            BaseDir + "/Animations/LJ_HeroMotion_OFF.anim",
            BaseDir + "/Animations/Hero/Hero_Stand.anim",
            BaseDir + "/Animations/Hero/Hero_Walk.anim",
            BaseDir + "/Animations/Hero/Hero_Run.anim",
            BaseDir + "/Animations/Hero/Hero_Action_Pose.anim",
            BaseDir + "/Animations/Hero/Hero_Action_Henshin22s.anim"
        };



        [MenuItem("Longjian/添加寒影决全身寒霜特效 v2 (Slow Pure-White Frost v2)")]
        public static void BuildBodyFrostAndVerify()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[LongjianBodyFrost] Please exit Play Mode first.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== Longjian Hanyingjue Full-Body Frost v2 (Slow 5.35s Creep + Pure Natural White Hoarfrost, ZERO Blue Glow!) ===");
            sb.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            var avatar = LongjianToolkitConfig.FindAvatarRoot();
            if (avatar == null)
            {
                Debug.LogError("[LongjianBodyFrost] Avatar <AvatarRoot> not found.");
                return;
            }

            var sys = avatar.transform.Find(P_SYS);
            var heroRoot = avatar.transform.Find(P_HERO);
            var vfxIce = avatar.transform.Find(P_VFX_ICE);
            if (sys == null || heroRoot == null || vfxIce == null)
            {
                Debug.LogError("[LongjianBodyFrost] Required hierarchy missing.");
                return;
            }

            // 0. Ensure Mat_Hero_Face is 100% clean (undo v1 accidental Hero_HelmetChin touch!)
            var faceMat = AssetDatabase.LoadAssetAtPath<Material>(FaceMatPath);
            if (faceMat != null)
            {
                Undo.RecordObject(faceMat, "Clean Mat_Hero_Face");
                faceMat.SetFloat("_UseMain2ndTex", 0f);
                faceMat.SetTexture("_Main2ndTex", null);
                faceMat.SetTexture("_Main2ndDissolveNoiseMask", null);
                faceMat.SetColor("_Color2nd", new Color(1f, 1f, 1f, 0f));
                faceMat.SetVector("_Main2ndDissolveParams", new Vector4(0f, 0f, 0.5f, 0.1f));
                faceMat.SetColor("_Main2ndDissolveColor", Color.black);
                faceMat.SetFloat("_UseGlitter", 0f);
                faceMat.SetColor("_GlitterColor", new Color(1f, 1f, 1f, 0f));
                EditorUtility.SetDirty(faceMat);
                sb.AppendLine("  [CLEAN] Restored Mat_Hero_Face cleanly (UseMain2nd=0, UseGlitter=0).");
            }

            // 1. Generate fine powdery natural snow-white hoarfrost & organic frost creep noise
            GeneratePowderyHoarfrostTexture(FrostTexPath, sb);
            GenerateFrostNoiseTexture(FrostNoisePath, sb);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var frostTex = ConfigureTextureImport(FrostTexPath, true);
            var frostNoise = ConfigureTextureImport(FrostNoisePath, false);
            if (frostTex == null || frostNoise == null)
            {
                Debug.LogError("[LongjianBodyFrost] Failed to import frost textures.");
                return;
            }

            // 2. Configure pure natural white hoarfrost + subtle white micro-glitter (ZERO blue dissolve glow!)
            var rendererInfos = new List<RendererFrostInfo>();
            var configuredMats = new HashSet<Material>();

            foreach (var rName in FrostRendererNames)
            {
                var t = heroRoot.Find(rName);
                if (t == null) continue;
                var smr = t.GetComponent<SkinnedMeshRenderer>();
                if (smr == null || smr.sharedMaterial == null) continue;

                Vector3 localUpDir = smr.transform.InverseTransformDirection(heroRoot.up).normalized;
                Vector3 dissolveDirOS = -localUpDir;

                Vector3 p0 = smr.transform.InverseTransformPoint(heroRoot.TransformPoint(new Vector3(0f, 0f, 0f)));
                Vector3 p1 = smr.transform.InverseTransformPoint(heroRoot.TransformPoint(new Vector3(0f, 1f, 0f)));
                float dotAt0 = Vector3.Dot(p0, dissolveDirOS);
                float unitsPerMeter = Mathf.Abs(Vector3.Dot(p1, dissolveDirOS) - dotAt0);
                if (unitsPerMeter < 1e-4f) unitsPerMeter = 1f;

                float maxAlpha = 0.84f;
                Vector2 tiling = new Vector2(4.2f, 4.2f);
                if (rName == "Hero_Hair")
                {
                    maxAlpha = 0.72f;
                    tiling = new Vector2(2.8f, 2.8f);
                }
                else if (rName == "Hero_ChestCore")
                {
                    maxAlpha = 0.62f;
                    tiling = new Vector2(2.4f, 2.4f);
                }
                else if (rName == "Hero_Helmet" || rName == "Hero_Gauntlet")
                {
                    maxAlpha = 0.82f;
                    tiling = new Vector2(3.2f, 3.2f);
                }

                rendererInfos.Add(new RendererFrostInfo
                {
                    name = rName,
                    relPath = P_HERO + "/" + rName,
                    smr = smr,
                    mat = smr.sharedMaterial,
                    dissolveDirOS = dissolveDirOS,
                    dotAtFloor = dotAt0,
                    unitsPerMeter = unitsPerMeter,
                    maxFrostAlpha = maxAlpha
                });

                if (!configuredMats.Contains(smr.sharedMaterial))
                {
                    ConfigureFrostMaterial(smr.sharedMaterial, frostTex, frostNoise, tiling, dissolveDirOS, dotAt0, unitsPerMeter, sb);
                    configuredMats.Add(smr.sharedMaterial);
                }
            }

            // 3. Rebuild 4 subtle, slow, pure-white body frost particle systems (ZERO neon cyan orbs!)
            BuildBodyFrostVfx(vfxIce, sb);

            // 4. Patch Hero_Action_Hanyingjue.anim (37.15s) — slow natural creep 8.15s -> 13.50s, clean burst-off 13.68s -> 14.20s
            var hyjClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HyjAnimPath);
            if (hyjClip == null)
            {
                Debug.LogError("[LongjianBodyFrost] Could not load " + HyjAnimPath);
                return;
            }
            PatchHanyingjueFrostCurves(hyjClip, rendererInfos, sb);

            // 5. Patch WD=OFF frost resets cleanly (and remove any stale v1 Hero_HelmetChin frost curves)
            PatchResetClips(rendererInfos, sb);

            // 6. Save assets & scene
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            bool saved = EditorSceneManager.SaveOpenScenes();
            sb.AppendLine("[SAVE] SaveOpenScenes=" + saved + " isDirty=" + EditorSceneManager.GetActiveScene().isDirty);

            // 7. Capture 6 fresh-clone-per-shot verification renders across slow creep progression!
            RenderVerificationShots(avatar, hyjClip, sb);


            Directory.CreateDirectory(ReportDir);
            string reportPath = Path.Combine(ReportDir, "hyj_frost_v2_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("[LongjianBodyFrost] v2 Completed! Report: " + reportPath + "\n" + sb.ToString());
        }

        private class RendererFrostInfo
        {
            public string name;
            public string relPath;
            public SkinnedMeshRenderer smr;
            public Material mat;
            public Vector3 dissolveDirOS;
            public float dotAtFloor;
            public float unitsPerMeter;
            public float maxFrostAlpha;

            public float HeightToThreshold(float hMeters) => dotAtFloor - hMeters * unitsPerMeter;
            public float IdleThreshold() => dotAtFloor + 5.0f * unitsPerMeter;
            public float BorderWidth() => 0.015f * unitsPerMeter; // Minimal soft edge, ZERO glowing band!
        }

        private static void ConfigureFrostMaterial(
            Material mat,
            Texture2D frostTex,
            Texture2D frostNoise,
            Vector2 frostTiling,
            Vector3 dissolveDirOS,
            float dotAtFloor,
            float unitsPerMeter,
            StringBuilder sb)
        {
            Undo.RecordObject(mat, "Configure HYJ Slow White Frost on " + mat.name);

            mat.SetFloat("_UseMain2ndTex", 1f);
            mat.SetTexture("_Main2ndTex", frostTex);
            mat.SetTextureScale("_Main2ndTex", frostTiling);
            mat.SetTextureOffset("_Main2ndTex", Vector2.zero);
            mat.SetFloat("_Main2ndTex_UVMode", 0f);
            mat.SetFloat("_Main2ndTexBlendMode", 0f);
            mat.SetFloat("_Main2ndTexAlphaMode", 0f);
            mat.SetFloat("_Main2ndEnableLighting", 0.86f); // Natural physical lighting on frosty rime (no artificial glow!)
            mat.SetFloat("_Main2ndTexIsDecal", 0f);
            mat.SetColor("_Color2nd", new Color(0.95f, 0.97f, 0.99f, 0.00f)); // Pure frosty snow-white, default alpha=0!

            float idleThreshold = dotAtFloor + 5.0f * unitsPerMeter;
            float borderW = 0.015f * unitsPerMeter;
            mat.SetVector("_Main2ndDissolveParams", new Vector4(3f, 1f, idleThreshold, borderW));
            mat.SetVector("_Main2ndDissolvePos", new Vector4(dissolveDirOS.x, dissolveDirOS.y, dissolveDirOS.z, 0f));
            mat.SetTexture("_Main2ndDissolveNoiseMask", frostNoise);
            mat.SetTextureScale("_Main2ndDissolveNoiseMask", new Vector2(4.0f, 4.0f));
            mat.SetTextureOffset("_Main2ndDissolveNoiseMask", Vector2.zero);
            mat.SetFloat("_Main2ndDissolveNoiseStrength", 0.14f * unitsPerMeter); // Crisp gradual organic freeze edge!
            // ZERO blue/cyan dissolve emission!! Pure black = zero added glow!
            mat.SetColor("_Main2ndDissolveColor", new Color(0f, 0f, 0f, 0f));

            // Subtle natural white frost micro-glint (NOT blue neon!)
            mat.SetFloat("_UseGlitter", 1f);
            mat.SetFloat("_GlitterUVMode", 0f);
            mat.SetColor("_GlitterColor", new Color(0.97f, 0.98f, 1.00f, 0.00f));
            mat.SetFloat("_GlitterMainStrength", 0.0f);
            mat.SetFloat("_GlitterNormalStrength", 0.90f);
            mat.SetFloat("_GlitterScaleRandomize", 0.50f);
            mat.SetVector("_GlitterParams1", new Vector4(260f, 260f, 0.14f, 48f));
            mat.SetVector("_GlitterParams2", new Vector4(0.18f, 0.0f, 0.16f, 0.12f));
            mat.SetFloat("_GlitterPostContrast", 1.35f);
            mat.SetFloat("_GlitterSensitivity", 0.25f);
            mat.SetFloat("_GlitterEnableLighting", 0.90f);
            mat.SetFloat("_GlitterApplyTransparency", 1.0f);

            EditorUtility.SetDirty(mat);
            sb.AppendLine(string.Format("  [MAT] Configured {0} (pure white rime, ZERO blue dissolve glow!)", mat.name));
        }

        private static void BuildBodyFrostVfx(Transform vfxIce, StringBuilder sb)
        {
            var mistMat = AssetDatabase.LoadAssetAtPath<Material>(CryoMistMatPath);
            var snowMat = AssetDatabase.LoadAssetAtPath<Material>(SnowFlakeMatPath);
            if (mistMat == null || snowMat == null) return;

            // 1. HYJ_BodyFrostMist — Slow, natural white sub-zero mist curling gently off Longjian's body
            {
                var go = GetOrCreateChild(vfxIce, "HYJ_BodyFrostMist");
                go.transform.localPosition = new Vector3(0f, 0.88f, 0f);
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;

                var ps = ResetParticleSystem(go);
                var main = ps.main;
                main.duration = 6.2f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.40f, 2.20f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.10f); // Slow gentle curling cold vapor!
                main.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.68f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.94f, 0.96f, 0.99f, 0.65f),
                    new Color(1.00f, 1.00f, 1.00f, 0.82f));
                main.gravityModifier = -0.028f; // Gentle slow upward drift
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 170;
                main.playOnAwake = true;

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(52f, new AnimationCurve(
                    new Keyframe(0.00f, 0.12f),
                    new Keyframe(0.35f, 0.38f),
                    new Keyframe(0.70f, 0.82f),
                    new Keyframe(0.90f, 1.00f),
                    new Keyframe(1.00f, 0.00f)));

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.BoxShell;
                sh.scale = new Vector3(0.56f, 1.36f, 0.44f);
                sh.randomDirectionAmount = 0.35f;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.94f, 0.96f, 0.99f), 0.0f),
                        new GradientColorKey(Color.white, 0.5f),
                        new GradientColorKey(new Color(0.90f, 0.94f, 0.98f), 1.0f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.00f, 0.00f),
                        new GradientAlphaKey(0.46f, 0.25f),
                        new GradientAlphaKey(0.40f, 0.72f),
                        new GradientAlphaKey(0.00f, 1.00f)
                    });
                col.color = new ParticleSystem.MinMaxGradient(grad);

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0.0f, 0.65f),
                    new Keyframe(0.5f, 1.02f),
                    new Keyframe(1.0f, 1.30f)));

                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.28f, 0.28f);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.18f;
                noise.frequency = 0.95f;
                noise.scrollSpeed = 0.22f;

                var tsa = ps.textureSheetAnimation;
                tsa.enabled = true;
                tsa.numTilesX = 8;
                tsa.numTilesY = 8;
                tsa.animation = ParticleSystemAnimationType.WholeSheet;
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.35f);

                var rend = go.GetComponent<ParticleSystemRenderer>();
                rend.renderMode = ParticleSystemRenderMode.Billboard;
                rend.sharedMaterial = mistMat;
                rend.sortingFudge = -1.5f;

                go.SetActive(false);
                sb.AppendLine("  [VFX] Rebuilt HYJ_BodyFrostMist (slow natural white mist)");
            }

            // 2. HYJ_BodyFrostShoulders — Slow milky-white collar/shoulder frost fog rising only once frost reaches torso (11.20s+)
            {
                var go = GetOrCreateChild(vfxIce, "HYJ_BodyFrostShoulders");
                go.transform.localPosition = new Vector3(0f, 1.24f, 0.03f);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = Vector3.one;

                var ps = ResetParticleSystem(go);
                var main = ps.main;
                main.duration = 3.1f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.10f, 1.75f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.09f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.50f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.95f, 0.97f, 1.00f, 0.72f),
                    new Color(1.00f, 1.00f, 1.00f, 0.88f));
                main.gravityModifier = -0.035f;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 100;
                main.playOnAwake = true;

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(36f, new AnimationCurve(
                    new Keyframe(0.00f, 0.20f),
                    new Keyframe(0.60f, 1.00f),
                    new Keyframe(0.92f, 0.95f),
                    new Keyframe(1.00f, 0.00f)));

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Donut;
                sh.radius = 0.28f;
                sh.donutRadius = 0.11f;
                sh.randomDirectionAmount = 0.30f;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.95f, 0.97f, 1.00f), 0.0f),
                        new GradientColorKey(Color.white, 0.5f),
                        new GradientColorKey(new Color(0.90f, 0.94f, 0.98f), 1.0f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.00f, 0.00f),
                        new GradientAlphaKey(0.48f, 0.25f),
                        new GradientAlphaKey(0.38f, 0.72f),
                        new GradientAlphaKey(0.00f, 1.00f)
                    });
                col.color = new ParticleSystem.MinMaxGradient(grad);

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0.0f, 0.65f),
                    new Keyframe(1.0f, 1.28f)));

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.16f;
                noise.frequency = 1.15f;
                noise.scrollSpeed = 0.25f;

                var tsa = ps.textureSheetAnimation;
                tsa.enabled = true;
                tsa.numTilesX = 8;
                tsa.numTilesY = 8;
                tsa.animation = ParticleSystemAnimationType.WholeSheet;
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.4f);

                var rend = go.GetComponent<ParticleSystemRenderer>();
                rend.renderMode = ParticleSystemRenderMode.Billboard;
                rend.sharedMaterial = mistMat;
                rend.sortingFudge = -2.0f;

                go.SetActive(false);
                sb.AppendLine("  [VFX] Rebuilt HYJ_BodyFrostShoulders (slow white collar/shoulder mist, 11.20s+)");
            }

            // 3. HYJ_BodyFrostCrystals — Tiny delicate drifting snow-white frost dust (NOT giant cyan dots!)
            {
                var go = GetOrCreateChild(vfxIce, "HYJ_BodyFrostCrystals");
                go.transform.localPosition = new Vector3(0f, 0.94f, 0f);
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;

                var ps = ResetParticleSystem(go);
                var main = ps.main;
                main.duration = 5.6f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.20f, 2.00f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.024f); // Fine delicate frost powder!
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.95f, 0.97f, 1.00f, 0.55f),
                    new Color(1.00f, 1.00f, 1.00f, 0.78f));
                main.gravityModifier = -0.012f;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 160;
                main.playOnAwake = true;

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(45f, new AnimationCurve(
                    new Keyframe(0.00f, 0.15f),
                    new Keyframe(0.65f, 0.85f),
                    new Keyframe(0.95f, 1.00f),
                    new Keyframe(1.00f, 0.00f)));

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = new Vector3(0.66f, 1.56f, 0.50f);
                sh.randomDirectionAmount = 0.5f;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.93f, 0.96f, 1.00f), 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0.00f, 0.00f),
                        new GradientAlphaKey(0.75f, 0.25f),
                        new GradientAlphaKey(0.65f, 0.75f),
                        new GradientAlphaKey(0.00f, 1.00f)
                    });
                col.color = new ParticleSystem.MinMaxGradient(grad);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.12f;
                noise.frequency = 1.40f;
                noise.scrollSpeed = 0.25f;

                var rend = go.GetComponent<ParticleSystemRenderer>();
                rend.renderMode = ParticleSystemRenderMode.Billboard;
                rend.sharedMaterial = snowMat;

                go.SetActive(false);
                sb.AppendLine("  [VFX] Rebuilt HYJ_BodyFrostCrystals (fine delicate white frost powder)");
            }

            // 4. HYJ_BodyFrostBurst — Crisp snow-white frost dust shattering off body at 13.68s ("喝啊!!")
            {
                var go = GetOrCreateChild(vfxIce, "HYJ_BodyFrostBurst");
                go.transform.localPosition = new Vector3(0f, 1.02f, 0f);
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;

                var ps = ResetParticleSystem(go);
                var main = ps.main;
                main.duration = 3.2f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.65f, 2.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 6.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.020f, 0.058f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.94f, 0.97f, 1.00f, 0.88f),
                    new Color(1.00f, 1.00f, 1.00f, 0.96f));
                main.gravityModifier = 0.07f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 240;
                main.playOnAwake = true;

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[]
                {
                    new ParticleSystem.Burst(0.00f, 165),
                    new ParticleSystem.Burst(0.06f, 60)
                });

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.radius = 0.50f;
                sh.radiusThickness = 0.65f;

                var lim = ps.limitVelocityOverLifetime;
                lim.enabled = true;
                lim.limit = 0.38f;
                lim.dampen = 0.16f;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(new Color(0.92f, 0.96f, 1.00f), 1.0f) },
                    new[]
                    {
                        new GradientAlphaKey(0.95f, 0.00f),
                        new GradientAlphaKey(0.85f, 0.35f),
                        new GradientAlphaKey(0.55f, 0.72f),
                        new GradientAlphaKey(0.00f, 1.00f)
                    });
                col.color = new ParticleSystem.MinMaxGradient(grad);

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0.00f, 1.10f),
                    new Keyframe(0.30f, 0.80f),
                    new Keyframe(1.00f, 0.28f)));

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.20f;
                noise.frequency = 1.25f;
                noise.scrollSpeed = 0.30f;

                var rend = go.GetComponent<ParticleSystemRenderer>();
                rend.renderMode = ParticleSystemRenderMode.Billboard;
                rend.sharedMaterial = snowMat;

                go.SetActive(false);
                sb.AppendLine("  [VFX] Rebuilt HYJ_BodyFrostBurst (pure snow-white shattered frost dust)");
            }
        }

        private static void PatchHanyingjueFrostCurves(AnimationClip clip, List<RendererFrostInfo> infos, StringBuilder sb)
        {
            Undo.RecordObject(clip, "Patch Hanyingjue Slow White Frost v2 Curves");
            float endT = Mathf.Max(37.15f, clip.length);

            // Cleanly remove any stale v1 Hero_HelmetChin frost curves
            RemoveFrostCurvesOnPath(clip, P_HERO + "/Hero_HelmetChin");

            // SLOW, NATURAL 5.35-SECOND BOTTOM-TO-TOP HOARFROST CREEP (8.15s = 00:27.00 -> 13.50s = 00:32.35):
            // Remember Longjian is crouched down (0..1.42m) from 8.15s..12.40s, then rises to 1.85m by 13.45s!
            //   8.15s (00:27.00): Ground soles (h = -0.10m, a = 0.00)
            //   9.45s (00:28.30): Boots & lower shins only (h = 0.34m, a = 0.38)
            //  10.65s (00:29.50): Knees & thighs (h = 0.68m, a = 0.56)
            //  11.80s (00:30.65): Waist, belly & forearms (h = 1.02m, a = 0.70)
            //  12.80s (00:31.65): Chest, arms, shoulders & neck (h = 1.38m, a = 0.80)
            //  13.50s (00:32.35): Helmet & hair fully frosted right at peak! (h = 2.05m, a = 0.85)
            //  13.68s -> 14.20s ("喝啊!!" shatter): Cleanly bursts off to 0.00!
            foreach (var info in infos)
            {
                float idleZ     = info.IdleThreshold();
                float zStart    = info.HeightToThreshold(-0.10f);
                float zShins    = info.HeightToThreshold(0.34f);
                float zThighs   = info.HeightToThreshold(0.68f);
                float zWaist    = info.HeightToThreshold(1.02f);
                float zShoulder = info.HeightToThreshold(1.38f);
                float zHeadTop  = info.HeightToThreshold(2.05f);
                float borderW   = info.BorderWidth();
                float maxA      = info.maxFrostAlpha;

                // Pure snowy white throughout — ZERO blue tint, ZERO HDR glow!
                SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.r", 0.95f, endT);
                SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.g", 0.97f, endT);
                SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.b", 0.99f, endT);

                SetLinearCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.a",
                    (0.00f,  0.00f),
                    (8.10f,  0.00f),
                    (9.45f,  maxA * 0.45f),
                    (10.65f, maxA * 0.67f),
                    (11.80f, maxA * 0.83f),
                    (12.80f, maxA * 0.94f),
                    (13.50f, maxA),
                    (13.68f, maxA),
                    (14.20f, 0.00f),
                    (endT,   0.00f));

                SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.x", 3f, endT);
                SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.y", 1f, endT);
                SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.w", borderW, endT);

                var zCurve = new AnimationCurve(
                    MakeStepKey(0.00f,  idleZ),
                    MakeStepKey(8.12f,  zStart),
                    MakeLinearKey(8.15f,  zStart),
                    MakeLinearKey(9.45f,  zShins),
                    MakeLinearKey(10.65f, zThighs),
                    MakeLinearKey(11.80f, zWaist),
                    MakeLinearKey(12.80f, zShoulder),
                    MakeLinearKey(13.50f, zHeadTop),
                    MakeLinearKey(14.22f, zHeadTop),
                    MakeStepKey(14.25f, idleZ),
                    MakeStepKey(endT,   idleZ)
                );
                for (int i = 2; i <= 8; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(zCurve, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(zCurve, i, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetKeyRightTangentMode(zCurve, 0, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyLeftTangentMode(zCurve, 1, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(zCurve, 1, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(zCurve, 8, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyLeftTangentMode(zCurve, 9, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(zCurve, 9, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyLeftTangentMode(zCurve, 10, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetEditorCurve(clip,
                    EditorCurveBinding.FloatCurve(info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.z"),
                    zCurve);

                // Subtle crisp white ice crystal micro-glint (max 0.42)
                SetLinearCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._GlitterColor.a",
                    (0.00f,  0.00f),
                    (9.00f,  0.00f),
                    (11.50f, 0.24f),
                    (13.45f, 0.42f),
                    (13.68f, 0.42f),
                    (14.20f, 0.00f),
                    (endT,   0.00f));
            }

            SetStepActive(clip, P_VFX_ICE + "/HYJ_BodyFrostMist",      0.00f, 0f,  8.15f, 1f, 14.35f, 0f, endT);
            SetStepActive(clip, P_VFX_ICE + "/HYJ_BodyFrostShoulders", 0.00f, 0f, 11.20f, 1f, 14.15f, 0f, endT);
            SetStepActive(clip, P_VFX_ICE + "/HYJ_BodyFrostCrystals",  0.00f, 0f,  8.60f, 1f, 14.20f, 0f, endT);
            SetStepActive(clip, P_VFX_ICE + "/HYJ_BodyFrostBurst",     0.00f, 0f, 13.68f, 1f, 16.90f, 0f, endT);

            EditorUtility.SetDirty(clip);
            sb.AppendLine("[ANIM] Patched Hero_Action_Hanyingjue.anim v2: slow 5.35s pure-white frost creep, ZERO blue glow!");
        }

        private static void PatchResetClips(List<RendererFrostInfo> infos, StringBuilder sb)
        {
            int patched = 0;
            foreach (var path in ResetClipPaths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) continue;

                Undo.RecordObject(clip, "Update HYJ Frost v2 WD=OFF Resets on " + clip.name);
                RemoveFrostCurvesOnPath(clip, P_HERO + "/Hero_HelmetChin");
                float tEnd = Mathf.Max(0.10f, clip.length);

                foreach (var info in infos)
                {
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.r", 0.95f, tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.g", 0.97f, tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.b", 0.99f, tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Color2nd.a", 0.00f, tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.x", 3.00f, tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.y", 1.00f, tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.z", info.IdleThreshold(), tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._Main2ndDissolveParams.w", info.BorderWidth(), tEnd);
                    SetConstantCurve(clip, info.relPath, typeof(SkinnedMeshRenderer), "material._GlitterColor.a", 0.00f, tEnd);
                }
                foreach (var vName in NewFrostVfxNames)
                    SetConstantCurve(clip, P_VFX_ICE + "/" + vName, typeof(GameObject), "m_IsActive", 0f, tEnd);

                EditorUtility.SetDirty(clip);
                patched++;
            }
            sb.AppendLine(string.Format("[WD=OFF] Updated frost resets into {0}/{1} clips.", patched, ResetClipPaths.Length));
        }

        private static void RemoveFrostCurvesOnPath(AnimationClip clip, string path)
        {
            string[] props =
            {
                "material._Color2nd.r", "material._Color2nd.g", "material._Color2nd.b", "material._Color2nd.a",
                "material._Main2ndDissolveParams.x", "material._Main2ndDissolveParams.y",
                "material._Main2ndDissolveParams.z", "material._Main2ndDissolveParams.w",
                "material._GlitterColor.a"
            };
            foreach (var p in props)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(SkinnedMeshRenderer), p), null);
        }

        private static void RenderVerificationShots(GameObject avatar, AnimationClip hyjClip, StringBuilder sb)
        {
            Directory.CreateDirectory(ReportDir);

            // 6 shots across the slow 5.35s creep so we visually verify gradual bottom-to-top pure-white rime!
            var shots = new[]
            {
                ("hyj_frost_v2_01_shins_9s45.png",     9.45f, new Vector3(0.18f, 1.05f, 2.55f), new Vector3(0.00f, 0.90f, 0f), 40f, true,  false),
                ("hyj_frost_v2_02_thighs_10s65.png",  10.65f, new Vector3(0.18f, 1.05f, 2.55f), new Vector3(0.00f, 0.90f, 0f), 40f, true,  false),
                ("hyj_frost_v2_03_waist_11s80.png",   11.80f, new Vector3(0.10f, 1.18f, 1.95f), new Vector3(0.00f, 1.02f, 0f), 40f, true,  false),
                ("hyj_frost_v2_04_closeup_12s90.png", 12.90f, new Vector3(0.06f, 1.42f, 1.25f), new Vector3(0.00f, 1.28f, 0f), 38f, true,  false),
                ("hyj_frost_v2_05_peak_13s45.png",    13.45f, new Vector3(0.20f, 1.10f, 2.55f), new Vector3(0.00f, 0.96f, 0f), 40f, true,  true),
                ("hyj_frost_v2_06_after_14s60.png",   14.60f, new Vector3(0.00f, 1.08f, 2.55f), new Vector3(0.00f, 0.96f, 0f), 40f, true,  false)
            };

            string[] bigSpikeNames =
            {
                "HYJ_HeroIce_Wave1", "HYJ_HeroIce_Wave2", "HYJ_HeroIce_Wave3", "HYJ_HeroIce_Wave4",
                "HYJ_WorldGlacier", "HYJ_GroundNeedles", "HYJ_EdgeFrostPrisms",
                "HYJ_CryoMist", "HYJ_WorldCryoFog", "HYJ_WorldBlizzard"
            };

            var armIdleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BaseDir + "/Animations/LJ_Armored_Idle.anim");
            var helmOnClip  = AssetDatabase.LoadAssetAtPath<AnimationClip>(BaseDir + "/Animations/LJ_HeroHead_HelmetON.anim");
            var helmOffClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BaseDir + "/Animations/LJ_HeroHead_HelmetOFF.anim");

            foreach (var shot in shots)
            {
                GameObject clone = null;
                GameObject camGo = null;
                GameObject lightGo = null;
                RenderTexture rt = null;
                Texture2D tex = null;

                try
                {
                    clone = UnityEngine.Object.Instantiate(avatar);
                    clone.name = "TMP_HYJ_FrostV2Clone";
                    clone.transform.position = new Vector3(120f, 0f, 0f);
                    clone.transform.rotation = Quaternion.identity;

                    // Hide base avatar body in clone so frame focuses cleanly on Longjian
                    foreach (Transform ch in clone.transform)
                    {
                        if (ch.name != P_SYS) ch.gameObject.SetActive(false);
                    }

                    if (armIdleClip != null) armIdleClip.SampleAnimation(clone, 0f);
                    var headClip = shot.Item7 ? helmOnClip : helmOffClip;
                    if (headClip != null) headClip.SampleAnimation(clone, 0f);

                    var cloneSys = clone.transform.Find(P_SYS);
                    var cloneHero = clone.transform.Find(P_HERO);
                    if (cloneSys != null) cloneSys.gameObject.SetActive(true);
                    if (cloneHero != null) cloneHero.gameObject.SetActive(true);

                    foreach (var rn in new[] { "Hero_Armor_Legs", "Hero_Armor_Torso", "Hero_Armor_Arms", "Hero_ChestCore", "Hero_Gauntlet" })
                    {
                        var rtObj = cloneHero != null ? cloneHero.Find(rn) : null;
                        if (rtObj != null) rtObj.gameObject.SetActive(true);
                    }
                    if (cloneHero != null)
                    {
                        var hHelm = cloneHero.Find("Hero_Helmet");
                        var hChin = cloneHero.Find("Hero_HelmetChin");
                        var hHair = cloneHero.Find("Hero_Hair");
                        var hFace = cloneHero.Find("Hero_Head_Full");
                        var hEye  = cloneHero.Find("Hero_Head_Eyelash");
                        if (hHelm != null) hHelm.gameObject.SetActive(shot.Item7);
                        if (hChin != null) hChin.gameObject.SetActive(shot.Item7);
                        if (hHair != null) hHair.gameObject.SetActive(!shot.Item7);
                        if (hFace != null) hFace.gameObject.SetActive(!shot.Item7);
                        if (hEye  != null) hEye.gameObject.SetActive(!shot.Item7);
                    }

                    hyjClip.SampleAnimation(clone, shot.Item2);

                    var cloneIce = clone.transform.Find(P_VFX_ICE);
                    if (cloneIce != null)
                    {
                        if (shot.Item6)
                        {
                            foreach (var bn in bigSpikeNames)
                            {
                                var bt = cloneIce.Find(bn);
                                if (bt != null) bt.gameObject.SetActive(false);
                            }
                        }
                        SimulateChildPs(cloneIce, "HYJ_BodyFrostMist",      shot.Item2 - 8.15f);
                        SimulateChildPs(cloneIce, "HYJ_BodyFrostShoulders", shot.Item2 - 11.20f);
                        SimulateChildPs(cloneIce, "HYJ_BodyFrostCrystals",  shot.Item2 - 8.60f);
                        SimulateChildPs(cloneIce, "HYJ_BodyFrostBurst",     shot.Item2 - 13.68f);
                    }

                    lightGo = new GameObject("TMP_FrostLight");
                    var lt = lightGo.AddComponent<Light>();
                    lt.type = LightType.Directional;
                    lt.intensity = 1.25f;
                    lt.color = new Color(0.97f, 0.98f, 1.00f);
                    lightGo.transform.rotation = Quaternion.Euler(28f, -152f, 0f);

                    camGo = new GameObject("TMP_FrostCam");
                    var cam = camGo.AddComponent<Camera>();
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.06f, 0.09f, 0.14f, 1f);
                    cam.fieldOfView = shot.Item5;
                    cam.nearClipPlane = 0.05f;
                    cam.farClipPlane = 80f;

                    Vector3 heroOrigin = cloneHero != null ? cloneHero.position : clone.transform.position;
                    camGo.transform.position = heroOrigin + shot.Item3;
                    camGo.transform.LookAt(heroOrigin + shot.Item4);

                    int w = 768, h = 768;
                    rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                    cam.targetTexture = rt;
                    cam.Render();

                    RenderTexture.active = rt;
                    tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;

                    File.WriteAllBytes(Path.Combine(ReportDir, shot.Item1), tex.EncodeToPNG());
                    sb.AppendLine(string.Format("  [RENDER] {0} (t={1:F2}s, helmet={2})", shot.Item1, shot.Item2, shot.Item7 ? "ON" : "OFF"));
                }
                finally
                {
                    if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                    if (rt != null) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
                    if (camGo != null) UnityEngine.Object.DestroyImmediate(camGo);
                    if (lightGo != null) UnityEngine.Object.DestroyImmediate(lightGo);
                    if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                }
            }
        }

        private static void SimulateChildPs(Transform parent, string childName, float elapsed)
        {
            var t = parent.Find(childName);
            if (t == null || !t.gameObject.activeInHierarchy) return;
            var ps = t.GetComponent<ParticleSystem>();
            if (ps != null && elapsed > 0.01f) ps.Simulate(elapsed, true, true, false);
        }

        // ==================== Fine Powdery Pure-White Hoarfrost Texture (NO reptile Voronoi grid!) ====================

        private static void GeneratePowderyHoarfrostTexture(string assetPath, StringBuilder sb)
        {
            const int N = 512;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var pixels = new Color[N * N];

            for (int y = 0; y < N; y++)
            {
                float v = (float)y / N;
                for (int x = 0; x < N; x++)
                {
                    float u = (float)x / N;

                    // Domain-warped fine wispy rime frost + delicate powdery frost grain (pure natural white!)
                    float wx = (TileFbm(u, v, 8, 3, 101) - 0.5f) * 0.06f;
                    float wy = (TileFbm(u, v, 8, 3, 307) - 0.5f) * 0.06f;

                    float cloudMacro = TileFbm(u + wx, v + wy, 6, 4, 709);
                    float fineRime   = TileFbm(u + wx * 0.5f, v + wy * 0.5f, 22, 4, 1511);
                    float powder     = TileValueNoise(u, v, 96, 3917);
                    float microSpark = Mathf.Pow(TileValueNoise(u, v, 128, 6131), 3.0f);

                    float density = Mathf.Clamp01(0.45f * cloudMacro + 0.35f * fineRime + 0.14f * powder + 0.14f * microSpark);

                    // Pure snowy white -> soft frost silver-white (ZERO blue cast!)
                    float lum = Mathf.Lerp(0.88f, 1.00f, Mathf.SmoothStep(0.25f, 0.85f, density));
                    Color col = new Color(lum * 0.98f, lum * 0.99f, lum, 1f);

                    // Soft natural patchy rime coverage [0.28 .. 0.94] so armor seams stay naturally visible underneath!
                    col.a = Mathf.Clamp01(0.28f + 0.66f * Mathf.SmoothStep(0.24f, 0.78f, density));
                    pixels[y * N + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            string fullPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            sb.AppendLine("  [TEX] Generated fine powdery pure-white hoarfrost texture -> " + assetPath);
        }

        private static void GenerateFrostNoiseTexture(string assetPath, StringBuilder sb)
        {
            const int N = 512;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var pixels = new Color[N * N];

            for (int y = 0; y < N; y++)
            {
                float v = (float)y / N;
                for (int x = 0; x < N; x++)
                {
                    float u = (float)x / N;
                    float fbm = TileFbm(u, v, 6, 5, 5151);
                    pixels[y * N + x] = new Color(fbm, fbm, fbm, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            string fullPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            sb.AppendLine("  [TEX] Generated organic soft frost creep noise -> " + assetPath);
        }

        private static Texture2D ConfigureTextureImport(string assetPath, bool isSrgb)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = isSrgb;
                imp.alphaIsTransparency = isSrgb;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 512;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static float TileFbm(float u, float v, int baseFreq, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int freq = baseFreq;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * TileValueNoise(u, v, freq, seed + o * 131);
                norm += amp;
                amp *= 0.5f;
                freq *= 2;
            }
            return sum / norm;
        }

        private static float TileValueNoise(float u, float v, int freq, int seed)
        {
            float px = u * freq;
            float py = v * freq;
            int x0 = Mathf.FloorToInt(px);
            int y0 = Mathf.FloorToInt(py);
            float fx = px - x0;
            float fy = py - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            int ix0 = ((x0 % freq) + freq) % freq;
            int iy0 = ((y0 % freq) + freq) % freq;
            int ix1 = (ix0 + 1) % freq;
            int iy1 = (iy0 + 1) % freq;

            float n00 = Hash2(ix0, iy0, seed);
            float n10 = Hash2(ix1, iy0, seed);
            float n01 = Hash2(ix0, iy1, seed);
            float n11 = Hash2(ix1, iy1, seed);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, fx), Mathf.Lerp(n01, n11, fx), fy);
        }

        private static float Hash2(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h = h ^ (h >> 16);
                return (h & 0x00FFFFFFu) / 16777216.0f;
            }
        }

        private static GameObject GetOrCreateChild(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static ParticleSystem ResetParticleSystem(GameObject go)
        {
            var existing = go.GetComponent<ParticleSystem>();
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
            return go.AddComponent<ParticleSystem>();
        }

        private static Keyframe MakeLinearKey(float t, float v) => new Keyframe(t, v);
        private static Keyframe MakeStepKey(float t, float v) => new Keyframe(t, v, float.PositiveInfinity, float.PositiveInfinity);

        private static void SetLinearCurve(AnimationClip clip, string path, Type type, string prop, params (float t, float v)[] pts)
        {
            var keys = new Keyframe[pts.Length];
            for (int i = 0; i < pts.Length; i++) keys[i] = new Keyframe(pts[i].t, pts[i].v);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), curve);
        }

        private static void SetConstantCurve(AnimationClip clip, string path, Type type, string prop, float val, float tEnd)
        {
            var curve = new AnimationCurve(
                new Keyframe(0f, val, float.PositiveInfinity, float.PositiveInfinity),
                new Keyframe(tEnd, val, float.PositiveInfinity, float.PositiveInfinity)
            );
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), curve);
        }

        private static void SetStepActive(AnimationClip clip, string path, float t0, float v0, float t1, float v1, float t2, float v2, float tEnd)
        {
            var curve = new AnimationCurve(
                new Keyframe(t0, v0, float.PositiveInfinity, float.PositiveInfinity),
                new Keyframe(t1, v1, float.PositiveInfinity, float.PositiveInfinity),
                new Keyframe(t2, v2, float.PositiveInfinity, float.PositiveInfinity),
                new Keyframe(tEnd, 0f, float.PositiveInfinity, float.PositiveInfinity)
            );
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(GameObject), "m_IsActive"), curve);
        }
    }
}
