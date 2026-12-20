using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongjianTools
{
    public static class LongjianIceFieldUpgrade
    {
        private static string ReportDir => LongjianToolkitConfig.ReportDir;



        [MenuItem("Longjian/应用全环境疏朗冰阵更新 (Apply Ice Field Upgrade)")]
        public static void ApplyUpgradeAndVerify()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[LongjianIceFieldUpgrade] Please exit Play Mode first.");
                return;
            }

            var avatar = LongjianToolkitConfig.FindAvatarRoot();
            if (avatar == null)
            {
                Debug.LogError("[LongjianIceFieldUpgrade] Avatar <AvatarRoot> not found in active scene.");
                return;
            }

            var sys = avatar.transform.Find("Longjian_ArmorSystem");
            var vfx = sys != null ? sys.Find("Longjian_VFX") : null;
            var iceRoot = vfx != null ? vfx.Find("VFX_Hanyingjue_IceSpikes") : null;
            if (iceRoot == null)
            {
                Debug.LogError("[LongjianIceFieldUpgrade] VFX_Hanyingjue_IceSpikes not found.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== Longjian Full-Environment Sparse Non-Shrinking Ice Field Upgrade ===");
            sb.AppendLine("Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            // ------------------------------------------------------------------
            // 1. HYJ_IceCrystalSeeds (Near-body sparse 3D dome) + Child HYJ_EnvCrystalSeeds (Wide room)
            // ------------------------------------------------------------------
            var seedsT = iceRoot.Find("HYJ_IceCrystalSeeds");
            if (seedsT != null)
            {
                var ps = seedsT.GetComponent<ParticleSystem>();
                Undo.RecordObject(seedsT, "Upgrade HYJ_IceCrystalSeeds Transform");
                Undo.RecordObject(ps, "Upgrade HYJ_IceCrystalSeeds PS");

                seedsT.localPosition = new Vector3(0f, 0.72f, -0.18f);
                seedsT.localRotation = Quaternion.identity;
                seedsT.localScale = Vector3.one;

                var main = ps.main;
                main.playOnAwake = true;
                main.loop = true;
                main.duration = 9.0f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.0f, 0.03f);
                main.startSize3D = false;
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
                main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 140;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Hemisphere;
                sh.radius = 3.00f;
                sh.radiusThickness = 0.62f; // inner 1.14m .. outer 3.00m
                sh.position = Vector3.zero;
                sh.rotation = new Vector3(-90f, 0f, 0f); // +Z hemisphere points +Y (upward dome above y=0.72m)
                sh.scale = new Vector3(1.12f, 1.25f, 1.15f); // X:1.28..3.36, Z:1.42..3.75, Y_top:0.72+1.31..4.17m

                var vol = ps.velocityOverLifetime;
                vol.enabled = true;
                vol.space = ParticleSystemSimulationSpace.Local;
                vol.x = new ParticleSystem.MinMaxCurve(0f);
                vol.y = new ParticleSystem.MinMaxCurve(0f);
                vol.z = new ParticleSystem.MinMaxCurve(0f);
                vol.radial = new ParticleSystem.MinMaxCurve(-0.04f); // max 0.136m drift -> stays strictly outside body!
                vol.orbitalX = new ParticleSystem.MinMaxCurve(0f);
                vol.orbitalY = new ParticleSystem.MinMaxCurve(0.45f);
                vol.orbitalZ = new ParticleSystem.MinMaxCurve(0f);

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(18f);
                em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 18) });

                EditorUtility.SetDirty(seedsT);
                EditorUtility.SetDirty(ps);
                sb.AppendLine("[OK] HYJ_IceCrystalSeeds -> Near-body sparse 3D dome (r=1.14..3.00m, rate=18, burst=18)");

                // Child: HYJ_EnvCrystalSeeds (Wide surrounding environment ice crystals, auto-syncs m_IsActive 14.60..23.34s!)
                var envSeedsPs = EnsureChildParticleSystem(seedsT, "HYJ_EnvCrystalSeeds", ps);
                var emMain = envSeedsPs.main;
                emMain.playOnAwake = true;
                emMain.loop = true;
                emMain.duration = 9.0f;
                emMain.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 4.0f);
                emMain.startSpeed = new ParticleSystem.MinMaxCurve(0.0f, 0.05f);
                emMain.startSize3D = false;
                emMain.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.44f);
                emMain.startRotation3D = true;
                emMain.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                emMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                emMain.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                emMain.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
                emMain.simulationSpace = ParticleSystemSimulationSpace.Local;
                emMain.maxParticles = 220;
                emMain.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                var emSh = envSeedsPs.shape;
                emSh.enabled = true;
                emSh.shapeType = ParticleSystemShapeType.Hemisphere;
                emSh.radius = 9.20f;
                emSh.radiusThickness = 0.72f; // inner 2.58m .. outer 9.20m
                emSh.position = Vector3.zero;
                emSh.rotation = new Vector3(-90f, 0f, 0f);
                emSh.scale = new Vector3(1.15f, 1.15f, 0.54f); // X/Z: 3.0..10.6m wide across room, Y: 0.72..5.69m

                var emVol = envSeedsPs.velocityOverLifetime;
                emVol.enabled = true;
                emVol.space = ParticleSystemSimulationSpace.Local;
                emVol.x = new ParticleSystem.MinMaxCurve(0f);
                emVol.y = new ParticleSystem.MinMaxCurve(0f);
                emVol.z = new ParticleSystem.MinMaxCurve(0f);
                emVol.radial = new ParticleSystem.MinMaxCurve(-0.08f);
                emVol.orbitalX = new ParticleSystem.MinMaxCurve(0f);
                emVol.orbitalY = new ParticleSystem.MinMaxCurve(0.22f);
                emVol.orbitalZ = new ParticleSystem.MinMaxCurve(0f);

                var emRot = envSeedsPs.rotationOverLifetime;
                emRot.enabled = true;
                emRot.z = new ParticleSystem.MinMaxCurve(-2.0f, 2.0f);

                var emCol = envSeedsPs.colorOverLifetime;
                emCol.enabled = true;
                emCol.color = ps.colorOverLifetime.color;

                var emSol = envSeedsPs.sizeOverLifetime;
                emSol.enabled = true;
                emSol.separateAxes = false;
                emSol.size = ps.sizeOverLifetime.size;

                var emEm = envSeedsPs.emission;
                emEm.enabled = true;
                emEm.rateOverTime = new ParticleSystem.MinMaxCurve(32f);
                emEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 36) });

                EditorUtility.SetDirty(envSeedsPs.transform);
                EditorUtility.SetDirty(envSeedsPs);
                sb.AppendLine("[OK] HYJ_EnvCrystalSeeds -> Wide room crystals (r=2.58..9.20m, scale=(1.15,1.15,0.54), rate=32, burst=36)");
            }

            // ------------------------------------------------------------------
            // 2. HYJ_MiniIceHover (Near-body sparse 3D dome) + Child HYJ_EnvIceHover (Wide room)
            //    CRITICAL FIX: Condense small -> LARGE ice spike and HOLD FULL SIZE until 23.34s (NEVER shrink!)
            // ------------------------------------------------------------------
            AnimationCurve growAndHoldCurve = new AnimationCurve(
                new Keyframe(0.00f, 0.08f, 0f, 3.2f),
                new Keyframe(0.07f, 0.34f, 4.5f, 4.5f),
                new Keyframe(0.17f, 0.90f, 3.5f, 2.0f),
                new Keyframe(0.24f, 1.05f, 0.0f, 0.0f),
                new Keyframe(1.00f, 1.05f, 0.0f, 0.0f)
            );
            Gradient appearAndHoldGrad = new Gradient();
            appearAndHoldGrad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.80f, 0.95f, 1.00f), 0.00f),
                    new GradientColorKey(new Color(1.00f, 1.00f, 1.00f), 0.22f),
                    new GradientColorKey(new Color(0.88f, 0.97f, 1.00f), 1.00f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.00f, 0.00f),
                    new GradientAlphaKey(0.95f, 0.05f),
                    new GradientAlphaKey(1.00f, 0.22f),
                    new GradientAlphaKey(1.00f, 1.00f) // NEVER fades out before launch!
                }
            );

            var hoverT = iceRoot.Find("HYJ_MiniIceHover");
            if (hoverT != null)
            {
                var ps = hoverT.GetComponent<ParticleSystem>();
                Undo.RecordObject(hoverT, "Upgrade HYJ_MiniIceHover Transform");
                Undo.RecordObject(ps, "Upgrade HYJ_MiniIceHover PS");

                hoverT.localPosition = new Vector3(0f, 0.72f, -0.18f);
                hoverT.localRotation = Quaternion.identity;
                hoverT.localScale = Vector3.one;

                var main = ps.main;
                main.playOnAwake = true;
                main.loop = false;           // Single staggered condensation wave — NO vanish/respawn loop!
                main.duration = 2.8f;        // Spikes condense smoothly across 16.00s..18.80s
                main.startLifetime = new ParticleSystem.MinMaxCurve(10.0f); // > 7.34s active window: NEVER dies/shrinks before 23.34s!
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
                main.startSize3D = false;
                main.startSize = new ParticleSystem.MinMaxCurve(0.82f, 1.28f);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(-2.0f * Mathf.Deg2Rad, 2.0f * Mathf.Deg2Rad);
                main.startRotationY = new ParticleSystem.MinMaxCurve(-2.0f * Mathf.Deg2Rad, 2.0f * Mathf.Deg2Rad);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(-10.0f * Mathf.Deg2Rad, 10.0f * Mathf.Deg2Rad);
                main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 60;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Hemisphere;
                sh.radius = 2.75f;
                sh.radiusThickness = 0.62f; // inner 1.045m .. outer 2.75m (3D airy dome, NOT a crowded ring!)
                sh.position = Vector3.zero;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                sh.scale = new Vector3(1.14f, 1.38f, 1.18f); // X:1.19..3.14m (>0.77m hands), Z:1.44..3.80m (clears back/chest + spike tips!), Y_top:0.72+1.23=1.95m (>1.72m helmet)

                var vol = ps.velocityOverLifetime;
                vol.enabled = false;

                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.separateAxes = false;
                sol.size = new ParticleSystem.MinMaxCurve(1.0f, growAndHoldCurve);

                var col = ps.colorOverLifetime;
                col.enabled = true;
                col.color = new ParticleSystem.MinMaxGradient(appearAndHoldGrad);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = new ParticleSystem.MinMaxCurve(0.035f);
                noise.frequency = 1.4f;

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(6.5f); // ~18 over 2.8s + 6 burst = ~24 sparse spikes!
                em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 6) });

                EditorUtility.SetDirty(hoverT);
                EditorUtility.SetDirty(ps);
                sb.AppendLine("[OK] HYJ_MiniIceHover -> Sparse near-body 3D dome (~24 spikes, r=1.05..2.75m, loop=false, life=10s, hold=1.05 NEVER shrinks)");

                // Child: HYJ_EnvIceHover (Wide surrounding environment hovering ice spikes, auto-syncs 16.00..23.34s!)
                var envHoverPs = EnsureChildParticleSystem(hoverT, "HYJ_EnvIceHover", ps);
                var ehMain = envHoverPs.main;
                ehMain.playOnAwake = true;
                ehMain.loop = false;
                ehMain.duration = 2.8f;
                ehMain.startLifetime = new ParticleSystem.MinMaxCurve(10.0f); // NEVER dies or shrinks before 23.34s!
                ehMain.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
                ehMain.startSize3D = false;
                ehMain.startSize = new ParticleSystem.MinMaxCurve(0.92f, 1.52f);
                ehMain.startRotation3D = true;
                ehMain.startRotationX = new ParticleSystem.MinMaxCurve(-2.5f * Mathf.Deg2Rad, 2.5f * Mathf.Deg2Rad);
                ehMain.startRotationY = new ParticleSystem.MinMaxCurve(-2.5f * Mathf.Deg2Rad, 2.5f * Mathf.Deg2Rad);
                ehMain.startRotationZ = new ParticleSystem.MinMaxCurve(-12.0f * Mathf.Deg2Rad, 12.0f * Mathf.Deg2Rad);
                ehMain.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
                ehMain.simulationSpace = ParticleSystemSimulationSpace.Local;
                ehMain.maxParticles = 90;
                ehMain.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                var ehSh = envHoverPs.shape;
                ehSh.enabled = true;
                ehSh.shapeType = ParticleSystemShapeType.Hemisphere;
                ehSh.radius = 8.50f;
                ehSh.radiusThickness = 0.68f; // inner 2.72m .. outer 8.50m (seamless handoff from near-body 2.75m!)
                ehSh.position = Vector3.zero;
                ehSh.rotation = new Vector3(-90f, 0f, 0f);
                ehSh.scale = new Vector3(1.15f, 1.15f, 0.56f); // X/Z: 3.1..9.8m wide across room, Y: 0.72..5.48m

                var ehVol = envHoverPs.velocityOverLifetime;
                ehVol.enabled = false;

                var ehSol = envHoverPs.sizeOverLifetime;
                ehSol.enabled = true;
                ehSol.separateAxes = false;
                ehSol.size = new ParticleSystem.MinMaxCurve(1.0f, growAndHoldCurve);

                var ehCol = envHoverPs.colorOverLifetime;
                ehCol.enabled = true;
                ehCol.color = new ParticleSystem.MinMaxGradient(appearAndHoldGrad);

                var ehNoise = envHoverPs.noise;
                ehNoise.enabled = true;
                ehNoise.strength = new ParticleSystem.MinMaxCurve(0.045f);
                ehNoise.frequency = 1.2f;

                var ehEm = envHoverPs.emission;
                ehEm.enabled = true;
                ehEm.rateOverTime = new ParticleSystem.MinMaxCurve(13.0f); // ~36 over 2.8s + 10 burst = ~46 sparse room spikes!
                ehEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 10) });

                EditorUtility.SetDirty(envHoverPs.transform);
                EditorUtility.SetDirty(envHoverPs);
                sb.AppendLine("[OK] HYJ_EnvIceHover -> Wide room sparse hovering spikes (~46 spikes, r=2.72..8.50m, Y=0.72..5.48m, hold=1.05 NEVER shrinks)");
            }

            // ------------------------------------------------------------------
            // 3. HYJ_MapBladeStorm (Near-body forward volley) + Child HYJ_EnvBladeStorm (Wide room forward volley)
            //    Launches neatly straight +Z from BOTH near-body and wide surrounding room at 23.35s!
            // ------------------------------------------------------------------
            var stormT = iceRoot.Find("HYJ_MapBladeStorm");
            if (stormT != null)
            {
                var ps = stormT.GetComponent<ParticleSystem>();
                Undo.RecordObject(stormT, "Upgrade HYJ_MapBladeStorm Transform");
                Undo.RecordObject(ps, "Upgrade HYJ_MapBladeStorm PS");

                stormT.localPosition = new Vector3(0f, 0.72f, 0.05f);
                stormT.localRotation = Quaternion.identity;
                stormT.localScale = Vector3.one;

                var main = ps.main;
                main.playOnAwake = true;
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                var sh = ps.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Hemisphere;
                sh.radius = 2.85f;
                sh.radiusThickness = 0.63f; // inner 1.05m .. outer 2.85m
                sh.position = Vector3.zero;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                sh.scale = new Vector3(1.14f, 1.38f, 1.16f); // inner X=1.20m (>0.39m release body), inner Z=1.45m (clears extended hands!), inner Y_top=1.94m (>1.74m helmet)

                var vol = ps.velocityOverLifetime;
                vol.enabled = true;
                vol.space = ParticleSystemSimulationSpace.Local;
                vol.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                vol.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                vol.z = new ParticleSystem.MinMaxCurve(22f, 34f);
                vol.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
                vol.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vol.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vol.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(52f);
                em.SetBursts(new ParticleSystem.Burst[] {
                    new ParticleSystem.Burst(0.00f, 28),
                    new ParticleSystem.Burst(0.75f, 24),
                    new ParticleSystem.Burst(1.55f, 22),
                    new ParticleSystem.Burst(2.40f, 26)
                });

                EditorUtility.SetDirty(stormT);
                EditorUtility.SetDirty(ps);
                sb.AppendLine("[OK] HYJ_MapBladeStorm -> Near-body neat +Z volley (r=1.05..2.85m, rate=52)");

                // Child: HYJ_EnvBladeStorm (Wide room coordinated forward volley!)
                var envStormPs = EnsureChildParticleSystem(stormT, "HYJ_EnvBladeStorm", ps);
                var esMain = envStormPs.main;
                esMain.playOnAwake = true;
                esMain.loop = false;
                esMain.duration = 4.2f;
                esMain.startLifetime = new ParticleSystem.MinMaxCurve(1.65f, 2.35f);
                esMain.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
                esMain.startSize3D = true;
                esMain.startSizeX = new ParticleSystem.MinMaxCurve(0.95f, 1.65f);
                esMain.startSizeY = new ParticleSystem.MinMaxCurve(1.05f, 1.80f);
                esMain.startSizeZ = new ParticleSystem.MinMaxCurve(1.25f, 2.20f);
                esMain.startRotation3D = false;
                esMain.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
                esMain.simulationSpace = ParticleSystemSimulationSpace.World;
                esMain.maxParticles = 600;
                esMain.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                var esSh = envStormPs.shape;
                esSh.enabled = true;
                esSh.shapeType = ParticleSystemShapeType.Hemisphere;
                esSh.radius = 8.50f;
                esSh.radiusThickness = 0.68f; // inner 2.72m .. outer 8.50m (exact match to HYJ_EnvIceHover!)
                esSh.position = Vector3.zero;
                esSh.rotation = new Vector3(-90f, 0f, 0f);
                esSh.scale = new Vector3(1.15f, 1.15f, 0.56f);

                var esVol = envStormPs.velocityOverLifetime;
                esVol.enabled = true;
                esVol.space = ParticleSystemSimulationSpace.Local;
                esVol.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                esVol.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                esVol.z = new ParticleSystem.MinMaxCurve(24f, 38f);
                esVol.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
                esVol.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                esVol.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                esVol.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);

                var esCol = envStormPs.colorOverLifetime;
                esCol.enabled = ps.colorOverLifetime.enabled;
                if (esCol.enabled) esCol.color = ps.colorOverLifetime.color;

                var esSol = envStormPs.sizeOverLifetime;
                esSol.enabled = false;

                var esEm = envStormPs.emission;
                esEm.enabled = true;
                esEm.rateOverTime = new ParticleSystem.MinMaxCurve(75f);
                esEm.SetBursts(new ParticleSystem.Burst[] {
                    new ParticleSystem.Burst(0.00f, 48),
                    new ParticleSystem.Burst(0.75f, 38),
                    new ParticleSystem.Burst(1.55f, 36),
                    new ParticleSystem.Burst(2.40f, 44)
                });

                EditorUtility.SetDirty(envStormPs.transform);
                EditorUtility.SetDirty(envStormPs);
                sb.AppendLine("[OK] HYJ_EnvBladeStorm -> Wide room neat +Z volley (r=2.72..8.50m, rate=75)");
            }

            // ------------------------------------------------------------------
            // 4. Offline detached-clone verification (zero-clipping + never-shrink + multi-angle renders)
            // ------------------------------------------------------------------
            RunDetachedVerification(sys, sb);

            // Save scene cleanly
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            bool saved = EditorSceneManager.SaveOpenScenes();
            sb.AppendLine("SaveOpenScenes=" + saved + " isDirty=" + EditorSceneManager.GetActiveScene().isDirty);


            Directory.CreateDirectory(ReportDir);
            string reportPath = Path.Combine(ReportDir, "ice_env_upgrade_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("[LongjianIceFieldUpgrade] Completed! Report saved to: " + reportPath + "\n" + sb.ToString());
        }

        private static ParticleSystem EnsureChildParticleSystem(Transform parent, string childName, ParticleSystem templatePs)
        {
            var childT = parent.Find(childName);
            GameObject go;
            if (childT == null)
            {
                go = new GameObject(childName);
                Undo.RegisterCreatedObjectUndo(go, "Create " + childName);
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = childT.gameObject;
                Undo.RecordObject(go.transform, "Update " + childName);
            }

            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.layer = parent.gameObject.layer;
            go.SetActive(true); // Always active when parent activates!

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = Undo.AddComponent<ParticleSystem>(go);

            var srcR = templatePs.GetComponent<ParticleSystemRenderer>();
            var dstR = go.GetComponent<ParticleSystemRenderer>();
            if (srcR != null && dstR != null)
            {
                Undo.RecordObject(dstR, "Copy Renderer " + childName);
                dstR.renderMode = srcR.renderMode;
                dstR.sharedMaterial = srcR.sharedMaterial;
                dstR.meshDistribution = srcR.meshDistribution;
                dstR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dstR.receiveShadows = false;
                dstR.sortingLayerID = srcR.sortingLayerID;
                dstR.sortingOrder = srcR.sortingOrder;
                dstR.pivot = srcR.pivot;
                if (srcR.meshCount > 0)
                {
                    var meshes = new Mesh[srcR.meshCount];
                    srcR.GetMeshes(meshes);
                    dstR.SetMeshes(meshes, meshes.Length);
                }
                EditorUtility.SetDirty(dstR);
            }

            return ps;
        }

        private static void RunDetachedVerification(Transform sys, StringBuilder sb)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/longjian/Converted/Animations/Hero/Hero_Action_Hanyingjue.anim");
            if (clip == null) { sb.AppendLine("WARN: Hero_Action_Hanyingjue.anim not found for verification."); return; }

            Directory.CreateDirectory(ReportDir);
            var dummyRoot = new GameObject("__IceEnvVerifyDummy__");
            dummyRoot.transform.position = new Vector3(95f, 0f, 95f);
            var cloneSys = UnityEngine.Object.Instantiate(sys.gameObject, dummyRoot.transform);
            cloneSys.name = "Longjian_ArmorSystem";
            cloneSys.transform.localPosition = sys.localPosition;
            cloneSys.transform.localRotation = sys.localRotation;
            cloneSys.transform.localScale = sys.localScale;
            cloneSys.SetActive(true);

            var camGo = new GameObject("__IceEnvCam__");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.10f, 0.15f, 1f);
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;

            var lightGo = new GameObject("__IceEnvLight__");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.25f;
            lightGo.transform.rotation = Quaternion.Euler(30f, 155f, 0f);

            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var tempMats = new List<Material>();

            Action<string, Vector3, Vector3> snap = (filename, pos, lookAt) =>
            {
                camGo.transform.position = pos;
                camGo.transform.LookAt(lookAt);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(ReportDir, filename), tex.EncodeToPNG());
            };

            try
            {
                var cloneHero = cloneSys.transform.Find("Longjian_HeroModel");
                var cloneVfx = cloneSys.transform.Find("Longjian_VFX");
                var cloneIce = cloneVfx.Find("VFX_Hanyingjue_IceSpikes");
                var cloneBlast = cloneVfx.Find("VFX_Hanyingjue_Blast");

                cloneHero.gameObject.SetActive(true);
                foreach (Transform tr in cloneHero)
                {
                    tr.gameObject.SetActive(true);
                    if (tr.name.Contains("Hair")) tr.gameObject.SetActive(false);
                }
                foreach (var r in cloneHero.GetComponentsInChildren<Renderer>(true))
                {
                    r.gameObject.SetActive(true);
                    r.enabled = true;
                    var mats = r.sharedMaterials;
                    var newMats = new Material[mats.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        var m = new Material(mats[i]);
                        if (m.HasProperty("_Color"))
                        {
                            var c = m.GetColor("_Color");
                            c.a = 1f;
                            m.SetColor("_Color", c);
                        }
                        tempMats.Add(m);
                        newMats[i] = m;
                    }
                    r.sharedMaterials = newMats;
                }

                Func<List<Vector3>> collectHeroVerts = () =>
                {
                    var pts = new List<Vector3>();
                    var m = new Mesh();
                    foreach (var smr in cloneHero.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                    {
                        if (smr.sharedMesh == null) continue;
                        smr.BakeMesh(m);
                        var vs = m.vertices;
                        for (int i = 0; i < vs.Length; i += 4)
                            pts.Add(cloneIce.InverseTransformPoint(smr.transform.TransformPoint(vs[i])));
                    }
                    UnityEngine.Object.DestroyImmediate(m);
                    return pts;
                };

                // --- Check t = 21.0s (5.0s after hover start) AND t = 23.2s (7.2s after hover start, proving ZERO shrinking!) ---
                clip.SampleAnimation(dummyRoot, 21.0f);
                cloneSys.SetActive(true);
                cloneHero.gameObject.SetActive(true);
                cloneVfx.gameObject.SetActive(true);
                cloneIce.gameObject.SetActive(true);
                foreach (Transform ch in cloneIce)
                {
                    ch.gameObject.SetActive(ch.name == "HYJ_IceCrystalSeeds" || ch.name == "HYJ_MiniIceHover" || ch.name == "HYJ_CondenseGlow");
                }
                if (cloneBlast != null) cloneBlast.gameObject.SetActive(false);

                var psSeeds = cloneIce.Find("HYJ_IceCrystalSeeds").GetComponent<ParticleSystem>();
                var psEnvSeeds = psSeeds.transform.Find("HYJ_EnvCrystalSeeds").GetComponent<ParticleSystem>();
                var psHover = cloneIce.Find("HYJ_MiniIceHover").GetComponent<ParticleSystem>();
                var psEnvHover = psHover.transform.Find("HYJ_EnvIceHover").GetComponent<ParticleSystem>();
                var psGlow = cloneIce.Find("HYJ_CondenseGlow").GetComponent<ParticleSystem>();

                psSeeds.Simulate(6.4f, true, true);
                psHover.Simulate(5.0f, true, true);
                psGlow.Simulate(4.2f, true, true);

                var heroVerts = collectHeroVerts();
                sb.AppendLine("--- VERIFICATION AT t=21.0s (5.0s after hover start) ---");
                AuditHoverPS("HYJ_MiniIceHover", psHover, cloneIce, heroVerts, sb);
                AuditHoverPS("HYJ_EnvIceHover", psEnvHover, cloneIce, heroVerts, sb);
                AuditSeedsPS("HYJ_IceCrystalSeeds", psSeeds, cloneIce, heroVerts, sb);
                AuditSeedsPS("HYJ_EnvCrystalSeeds", psEnvSeeds, cloneIce, heroVerts, sb);

                Vector3 lookTarget = cloneIce.TransformPoint(new Vector3(0f, 1.45f, 0f));
                snap("ice_env_01_wide_front_t21.png", cloneIce.TransformPoint(new Vector3(0f, 1.85f, 9.2f)), lookTarget);
                snap("ice_env_02_mid_front_t21.png", cloneIce.TransformPoint(new Vector3(0f, 1.35f, 5.2f)), cloneIce.TransformPoint(new Vector3(0f, 1.25f, 0f)));
                snap("ice_env_03_wide_34_t21.png", cloneIce.TransformPoint(new Vector3(5.8f, 2.35f, 7.2f)), lookTarget);

                // --- Check t = 23.2s (7.2s after hover start — right before launch, verifying ZERO shrinking!) ---
                psHover.Simulate(7.2f, true, true);
                sb.AppendLine("--- VERIFICATION AT t=23.2s (7.2s after hover start, NEVER-SHRINK CHECK) ---");
                AuditHoverPS("HYJ_MiniIceHover@23.2s", psHover, cloneIce, heroVerts, sb);
                AuditHoverPS("HYJ_EnvIceHover@23.2s", psEnvHover, cloneIce, heroVerts, sb);
                snap("ice_env_04_hold_fullsize_t232.png", cloneIce.TransformPoint(new Vector3(0f, 1.85f, 9.2f)), lookTarget);

                // --- Check t = 23.60s (Release volley from both near-body & room!) ---
                clip.SampleAnimation(dummyRoot, 23.60f);
                cloneSys.SetActive(true);
                cloneHero.gameObject.SetActive(true);
                foreach (Transform ch in cloneIce)
                {
                    ch.gameObject.SetActive(ch.name == "HYJ_MapBladeStorm" || ch.name == "HYJ_BladeStreaks");
                }
                if (cloneBlast != null)
                {
                    cloneBlast.gameObject.SetActive(true);
                    foreach (Transform ch in cloneBlast) ch.gameObject.SetActive(ch.name == "Blast_Shards");
                }
                var psStorm = cloneIce.Find("HYJ_MapBladeStorm").GetComponent<ParticleSystem>();
                var psStreaks = cloneIce.Find("HYJ_BladeStreaks").GetComponent<ParticleSystem>();
                var psBlast = cloneBlast != null ? cloneBlast.Find("Blast_Shards").GetComponent<ParticleSystem>() : null;
                psStorm.Simulate(0.16f, true, true);
                psStreaks.Simulate(0.16f, true, true);
                if (psBlast != null) psBlast.Simulate(0.16f, true, true);

                snap("ice_env_05_release_wide_t236.png", cloneIce.TransformPoint(new Vector3(6.2f, 2.2f, 7.8f)), cloneIce.TransformPoint(new Vector3(0f, 1.5f, 2.5f)));
            }
            finally
            {
                cam.targetTexture = null;
                foreach (var m in tempMats) UnityEngine.Object.DestroyImmediate(m);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(lightGo);
                UnityEngine.Object.DestroyImmediate(dummyRoot);
            }
        }

        private static void AuditHoverPS(string label, ParticleSystem ps, Transform iceRoot, List<Vector3> heroVerts, StringBuilder sb)
        {
            var buf = new ParticleSystem.Particle[256];
            int n = ps.GetParticles(buf);
            float minClear = 999f, minSize = 999f, maxSize = 0f, sumSize = 0f;
            float minX = 999f, maxX = -999f, minY = 999f, maxY = -999f, minZ = 999f, maxZ = -999f;
            int under12cm = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 wp = ps.transform.TransformPoint(buf[i].position);
                Vector3 lp = iceRoot.InverseTransformPoint(wp);
                if (lp.x < minX) minX = lp.x; if (lp.x > maxX) maxX = lp.x;
                if (lp.y < minY) minY = lp.y; if (lp.y > maxY) maxY = lp.y;
                if (lp.z < minZ) minZ = lp.z; if (lp.z > maxZ) maxZ = lp.z;

                float curSz = buf[i].GetCurrentSize(ps);
                if (curSz < minSize) minSize = curSz;
                if (curSz > maxSize) maxSize = curSz;
                sumSize += curSz;

                float best = 999f;
                for (int v = 0; v < heroVerts.Count; v++)
                {
                    Vector3 hv = heroVerts[v];
                    float dz = Mathf.Max(0f, Mathf.Abs(hv.z - lp.z) - 0.55f);
                    float d = Mathf.Sqrt((hv.x - lp.x) * (hv.x - lp.x) + (hv.y - lp.y) * (hv.y - lp.y) + dz * dz);
                    if (d < best) best = d;
                }
                if (best < minClear) minClear = best;
                if (best < 0.12f) under12cm++;
            }
            float avgSize = n > 0 ? sumSize / n : 0f;
            sb.AppendLine(string.Format("  {0}: count={1}, size=[{2:F2}..{3:F2}] avg={4:F2}, X=[{5:F2},{6:F2}] Y=[{7:F2},{8:F2}] Z=[{9:F2},{10:F2}], minClear={11:F3}m, under12cm={12}",
                label, n, minSize, maxSize, avgSize, minX, maxX, minY, maxY, minZ, maxZ, minClear, under12cm));
        }

        private static void AuditSeedsPS(string label, ParticleSystem ps, Transform iceRoot, List<Vector3> heroVerts, StringBuilder sb)
        {
            var buf = new ParticleSystem.Particle[300];
            int n = ps.GetParticles(buf);
            float minClear = 999f;
            float minX = 999f, maxX = -999f, minY = 999f, maxY = -999f;
            int under12cm = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 wp = ps.transform.TransformPoint(buf[i].position);
                Vector3 lp = iceRoot.InverseTransformPoint(wp);
                if (lp.x < minX) minX = lp.x; if (lp.x > maxX) maxX = lp.x;
                if (lp.y < minY) minY = lp.y; if (lp.y > maxY) maxY = lp.y;
                float best = 999f;
                for (int v = 0; v < heroVerts.Count; v++)
                {
                    float d = (heroVerts[v] - lp).magnitude;
                    if (d < best) best = d;
                }
                if (best < minClear) minClear = best;
                if (best < 0.12f) under12cm++;
            }
            sb.AppendLine(string.Format("  {0}: count={1}, X=[{2:F2},{3:F2}] Y=[{4:F2},{5:F2}], minClear={6:F3}m, under12cm={7}",
                label, n, minX, maxX, minY, maxY, minClear, under12cm));
        }
    }
}
