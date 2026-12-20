# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-21

### Added
- **Open-Source Unity Package (`unity-package/`)**:
  - `LongjianToolkitConfig.cs`: Zero-hardcode settings window (`Longjian/Toolkit Settings...`) with automatic Avatar root discovery and project-local `Temp/` & `Library/` report/backup paths.
  - `LongjianHenshin22sBuilder.cs`: Inverse-LBS armor assembly blendshape generator, binary 3D phantom armor masks, camera-plane `Hero_Hand.L` 180° morpher dial pivot, hybrid Broken-Linear / `ClampedAuto` martial combo splines, and far-range (`Near=22m, Far=40m, Gain=10`) VRChat spatial audio setup.
  - `LongjianHyjBodyFrostBuilder.cs`: Native lilToon 3D bottom-to-top pure-white hoarfrost creep (`_Main2ndTex` + `_UseGlitter`), 4 body-hugging Shuriken cryo VFX systems, and full `Write Defaults = OFF` state resets.
  - `LongjianHanyingjue38sUpgrade.cs`: Monotonic piecewise-linear animation/VFX timeline remapper.
  - `LongjianIceFieldUpgrade.cs`: Full-environment sparse ice array and residual shatter particle builder.
  - `LongjianOrbitCamRemoteFix.cs`: Remote `Camera.m_Enabled` activator and runtime-equivalent anti-black-screen guard test.
  - `LongjianMenuAndCleanup.cs`: `VRCExpressionsMenu` pruning and validation utility.
  - 8 custom BiRP HLSL shaders including VR Cyclopean stereo `Longjian_OrbitCamOverlay.shader` (zero VR double vision), `Longjian_BlueCloudDome.shader`, `Longjian_SoftCryoMist.shader`, `Longjian_WorldFrostFloor.shader`, `Longjian_HologramVisor.shader`, and 3 refractive ice crystal shaders.
- **Antigravity Standard Skill (`.agents/skills/longjian-vrc-avatar-fx/`)**:
  - `SKILL.md` with compliant YAML frontmatter and progressive disclosure references.
  - Technical references: `architecture.md`, `vrchat-constraints.md`, and `third-party-licenses.md`.
  - Automated validator script `scripts/validate_toolkit.py` and `examples/quickstart-config.json`.
- **Governance & Quality Infrastructure**:
  - `LICENSE` (MIT), `README.md`, `CONTRIBUTING.md`, `SECURITY.md`, `examples/README.md`.
  - GitHub Issue Templates (`.yml`), Pull Request Template, and GitHub Actions CI workflow (`.github/workflows/ci.yml`).
  - Zero-dependency Python unit test suite (`tests/test_toolkit.py`).

### Security & Compliance
- Scrubbed all personal local paths, private conversation IDs, paid BOOTH avatar references, and commercial anime video/audio IDs.
- Removed `[InitializeOnLoad]` automatic scene mutations in favor of explicit `[MenuItem]` actions.
- Completed third-party dependency license compatibility audit (strictly excluding non-commercial `VRCFury` and copyrighted media).
