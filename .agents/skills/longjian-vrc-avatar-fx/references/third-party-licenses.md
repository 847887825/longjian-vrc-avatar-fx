# Third-Party Dependency & License Compatibility Audit

Project license: **MIT License** (`./LICENSE`).
This repository contains **only original C# Editor scripts, custom HLSL shaders, validation scripts, and Skill documentation**. No third-party SDK binaries, shaders, models, or media files are redistributed.

## 1. Required Peer Dependencies (Installed by User via VCC / VPM)

| Package / Dependency | Version Audited | License | Bundled? | Compatibility with MIT |
| :--- | :--- | :--- | :--- | :--- |
| Unity Engine (Built-in Render Pipeline) | `2022.3.22f1` | Unity EULA (Proprietary) | No | Compatible (host runtime only) |
| `com.vrchat.base` & `com.vrchat.avatars` | `3.10.1` | VRChat SDK License (`https://hello.vrchat.com/legal/sdk`) | No | Compatible as external peer API (`VRCSpatialAudioSource`, `VRCExpressionsMenu`); must NOT bundle SDK sources/DLLs |
| `jp.lilxyzw.liltoon` | `2.3.2` | **MIT License** | No | Fully compatible (material properties animated by name only) |

## 2. Optional Companion Ecosystem Packages (Audited in Original Workspace)

| Package | Version Audited | License | Bundled / Required? | Compatibility Verdict |
| :--- | :--- | :--- | :--- | :--- |
| `nadena.dev.modular-avatar` | `1.16.2` | MIT License | Optional / No | Compatible |
| `nadena.dev.ndmf` | `1.11.0` | MIT License (subcomponents MIT) | Optional / No | Compatible |
| `vrchat.blackstartx.gesture-manager` | `3.9.8` | MIT License | Optional / No | Compatible |
| `com.anatawa12.avatar-optimizer` | `1.9.26` | MIT License | Optional / No | Compatible |
| `de.thryrallo.vrc.avatar-performance-tools` | `1.3.7` | MIT License | Optional / No | Compatible |
| `dev.vrlabs.av3manager` | `2.1.2` | MIT License | Optional / No | Compatible |
| `com.llealloo.audiolink` | `3.1.2` | MIT License | Optional / No | Compatible |
| `nadena.dev.misc-vrc-tools` | `0.0.8` | MIT License | Optional / No | Compatible |
| `cc.moyuer.avatartoolkit` | `2.1.2` | Apache-2.0 | Optional / No | Compatible as external tool |
| `com.vrcfury.vrcfury` | `1.1286.0` | **Custom Non-Commercial / Dual License** (`VRCFury (c) 2024 Senky`) | **EXCLUDED** | **Incompatible with unrestricted MIT redistribution — strictly NOT referenced or bundled** |

## 3. Excluded Proprietary & Copyrighted Assets

To guarantee clean legal redistribution under MIT on GitHub, the following asset classes from the original local workspace are **strictly excluded** from both the Git repository and the packaged Skill `.zip`:

1. Paid BOOTH third-party base Avatar meshes, textures, prefabs, and scenes.
2. Commercial anime reference videos (`.mp4`), extracted audio tracks (`.ogg`/`.wav`), and character models (`.fbx`/`.asset`).
3. Local machine tool paths (such as local `file:` Unity MCP paths in `Packages/manifest.json`) and Unity caches (`Library/`, `Temp/`, `Logs/`, `UserSettings/`).
