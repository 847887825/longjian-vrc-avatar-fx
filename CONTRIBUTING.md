# Contributing to Longjian VRC Avatar FX Toolkit

感谢你对本项目的关注与贡献！提交 Issue 或 Pull Request 前，请阅读以下约定。

## 1. 严禁提交的内容（版权与隐私红线）

请**绝对不要**在任何 Commit、PR 或 Issue 附件中提交：
- 付费或第三方版权模型（如 BOOTH Avatar、商业角色网格与贴图）；
- 未获开源授权的动漫/影视原片视频（`.mp4`）、音轨/配音（`.ogg` / `.wav` / `.mp3`）；
- 第三方 Unity SDK 源码或 `.unitypackage`（VRChat SDK、lilToon 等请通过 VPM 声明）；
- 本机用户主目录绝对路径、个人会话 UUID、API Key 或账号凭据；
- Unity 缓存目录（`Library/`、`Temp/`、`Logs/`、`UserSettings/`）。

## 2. 技术规范

### Unity C# Editor 脚本 (`unity-package/Editor/`)
- **禁止 `[InitializeOnLoad]` 静默修改场景**：所有修改场景/资产的工具必须由 `[MenuItem("Longjian/...")]` 显式触发。
- **零硬编码路径与模型名**：统一通过 `LongjianToolkitConfig` 读取目录与查找 Avatar 根节点。
- **Write Defaults = OFF 铁律**：凡在动作 Clip 中动画化的任何材质属性、`m_IsActive`、BlendShape 或骨骼节点，必须同步在所有 Idle/Stand 复位 Clip 中写入显式复位曲线。
- **Edit Mode 严禁直接对活场景 Avatar 调用 `clip.SampleAnimation`**：预览渲染必须实例化临时 Clone，并在 `finally` 中 `DestroyImmediate` 彻底销毁。
- **避免 `clip.EnsureQuaternionContinuity()` 破坏手动线性/混合切线**：请手动通过 `Quaternion.Dot(prev, curr) < 0` 翻号保证最短弧连续性。

### HLSL Shader (`unity-package/Shaders/`)
- 仅使用 **Built-in Render Pipeline (CGPROGRAM / UnityCG.cginc)**，确保 VRChat PC / PCVR 兼容。
- 所有 Shader 必须包含完整的实例化与立体渲染宏：`UNITY_VERTEX_INPUT_INSTANCE_ID`、`UNITY_VERTEX_OUTPUT_STEREO`、`UNITY_SETUP_INSTANCE_ID`、`UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO`、`UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX`。
- 全屏/镜头覆盖类 Shader 在 VR 下必须使用 Cyclopean 共享头姿 3D 平面投影，禁止直接平铺 2D NDC Clip-Space 造成 VR 重影。

### Antigravity Skill (`.agents/skills/longjian-vrc-avatar-fx/`)
- 遵循渐进式披露原则：主 `SKILL.md` 保持精炼，大段技术细节放在 `references/`。
- `SKILL.md` 顶部 YAML Frontmatter 必须保留小写连字符 `name` 与第三人称 `description`。

## 3. 提交前本地检查

提交 PR 前请在仓库根目录运行：

```bash
python .agents/skills/longjian-vrc-avatar-fx/scripts/validate_toolkit.py
python -m unittest discover -s tests -v
```

确保所有校验与单元测试全部 `OK` 后再发起 Pull Request。
