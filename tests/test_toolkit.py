"""Automated validation & hygiene tests for longjian-vrc-avatar-fx."""

import importlib.util
import json
import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
SKILL_DIR = REPO_ROOT / ".agents" / "skills" / "longjian-vrc-avatar-fx"
VALIDATOR_PATH = SKILL_DIR / "scripts" / "validate_toolkit.py"


def load_validator():
    spec = importlib.util.spec_from_file_location("validate_toolkit", VALIDATOR_PATH)
    mod = importlib.util.module_from_spec(spec)
    assert spec.loader is not None
    spec.loader.exec_module(mod)
    return mod


class TestLongjianToolkitOpenSource(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.validator = load_validator()

    def test_full_validator_passes_with_zero_errors(self) -> None:
        errors = self.validator.validate_repo(REPO_ROOT)
        self.assertEqual(errors, [], f"Validator reported issues:\n" + "\n".join(errors))

    def test_skill_frontmatter_and_progressive_disclosure(self) -> None:
        skill_md = SKILL_DIR / "SKILL.md"
        text = skill_md.read_text(encoding="utf-8")
        self.assertTrue(text.startswith("---\n"), "SKILL.md must begin with YAML frontmatter.")
        self.assertIn("name: longjian-vrc-avatar-fx", text)
        self.assertIn("description:", text)
        # Keep main SKILL.md concise (progressive disclosure)
        self.assertLess(len(text.splitlines()), 120)
        for ref in [
            "references/architecture.md",
            "references/vrchat-constraints.md",
            "references/third-party-licenses.md",
            "examples/quickstart-config.json",
            "scripts/validate_toolkit.py",
        ]:
            self.assertTrue((SKILL_DIR / ref).is_file(), f"Missing Skill asset: {ref}")

    def test_mit_license_and_package_metadata_consistent(self) -> None:
        lic = (REPO_ROOT / "LICENSE").read_text(encoding="utf-8")
        self.assertIn("MIT License", lic)
        pkg = json.loads((REPO_ROOT / "unity-package" / "package.json").read_text(encoding="utf-8"))
        self.assertEqual(pkg["license"], "MIT")
        self.assertEqual(pkg["name"], "com.longjian.vrc-avatar-fx")
        self.assertIn("com.vrchat.avatars", pkg["vpmDependencies"])
        self.assertIn("jp.lilxyzw.liltoon", pkg["vpmDependencies"])
        self.assertNotIn("com.vrcfury.vrcfury", pkg["vpmDependencies"])

    def test_unity_editor_scripts_use_config_and_no_autorun(self) -> None:
        ed_dir = REPO_ROOT / "unity-package" / "Editor"
        cs_files = sorted(ed_dir.glob("*.cs"))
        self.assertEqual(len(cs_files), 7)
        for cs in cs_files:
            raw = cs.read_text(encoding="utf-8")
            self.assertNotIn("[InitializeOnLoad]", raw, f"{cs.name} must not auto-mutate scenes on load.")
            if cs.name != "LongjianToolkitConfig.cs":
                self.assertIn("LongjianToolkitConfig", raw, f"{cs.name} should use LongjianToolkitConfig.")

    def test_frost_builder_uses_vector_z_not_color_b_and_zero_blue_glow(self) -> None:
        frost_cs = (REPO_ROOT / "unity-package" / "Editor" / "LongjianHyjBodyFrostBuilder.cs").read_text(
            encoding="utf-8"
        )
        self.assertIn("material._Main2ndDissolveParams.z", frost_cs)
        self.assertNotIn("material._Main2ndDissolveParams.b", frost_cs)
        self.assertIn('mat.SetColor("_Main2ndDissolveColor", new Color(0f, 0f, 0f, 0f))', frost_cs)
        self.assertIn("new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f))", frost_cs)

    def test_henshin_builder_has_hand_l_dial_pivot_and_loud_vrc_audio(self) -> None:
        henshin_cs = (REPO_ROOT / "unity-package" / "Editor" / "LongjianHenshin22sBuilder.cs").read_text(
            encoding="utf-8"
        )
        self.assertIn('P_MORPHER_FRAME = P_HD_L + "/Hero_MorpherDialFrame"', henshin_cs)
        self.assertIn("ForceHybridTangents", henshin_cs)
        self.assertIn("vrcsp.UseAudioSourceVolumeCurve = true", henshin_cs)
        self.assertIn("vrcsp.Near = 22.0f", henshin_cs)
        self.assertIn("vrcsp.Far = 40.0f", henshin_cs)
        self.assertIn("vrcsp.Gain = 10.0f", henshin_cs)
        self.assertNotIn("EnsureQuaternionContinuity", henshin_cs)

    def test_orbit_cam_overlay_shader_has_vr_cyclopean_stereo_and_anti_black_screen(self) -> None:
        shader = (REPO_ROOT / "unity-package" / "Shaders" / "Longjian_OrbitCamOverlay.shader").read_text(
            encoding="utf-8"
        )
        for token in [
            "USING_STEREO_MATRICES",
            "unity_StereoWorldSpaceCameraPos",
            "unity_StereoMatrixV",
            "_VRDepth",
            "_VRWindowScale",
            "_VRChatMirrorMode",
            "isSelfOrbitCam",
            "if (max(maxAlpha, sumRgb) < 0.002) discard;",
        ]:
            self.assertIn(token, shader, f"OrbitCamOverlay missing required token: {token}")

    def test_all_shaders_have_valid_shader_header_and_no_urp_dependency(self) -> None:
        sh_dir = REPO_ROOT / "unity-package" / "Shaders"
        sh_files = sorted(sh_dir.glob("*.shader"))
        self.assertEqual(len(sh_files), 8)
        for sh in sh_files:
            raw = sh.read_text(encoding="utf-8")
            self.assertRegex(raw, r'^\s*Shader\s+"Custom/Longjian_')
            self.assertNotIn("UniversalPipeline", raw, f"{sh.name} must stay Built-in Render Pipeline (BiRP).")
            self.assertNotIn("Packages/com.unity.render-pipelines", raw)

    def test_no_binary_proprietary_media_or_caches_present(self) -> None:
        forbidden_exts = {".mp4", ".ogg", ".wav", ".mp3", ".fbx", ".blend", ".unity", ".prefab", ".unitypackage"}
        for path in REPO_ROOT.rglob("*"):
            if ".git" in path.parts or "dist" in path.parts:
                continue
            if path.is_file():
                self.assertNotIn(
                    path.suffix.lower(),
                    forbidden_exts,
                    f"Forbidden proprietary/binary asset found in repo: {path}",
                )


if __name__ == "__main__":
    unittest.main()
