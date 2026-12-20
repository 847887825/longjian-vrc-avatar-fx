# Longjian VRC Avatar FX Toolkit (`longjian-vrc-avatar-fx`)

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](./LICENSE)
[![Unity](https://img.shields.io/badge/Unity-2022.3.22f1%20BiRP-black.svg)](https://unity.com/)
[![VRChat SDK3](https://img.shields.io/badge/VRChat-SDK3%20Avatars-00c896.svg)](https://creators.vrchat.com/)
[![CI](https://img.shields.io/badge/CI-GitHub%20Actions-2088FF.svg)](./.github/workflows/ci.yml)

一套面向 **Unity 2022.3 Built-in Render Pipeline (BiRP) + VRChat SDK3 Avatars** 的开源特效工具链、自定义 HLSL 着色器集与 **Antigravity Agent Skill**。

> **版权与合规声明**：本仓库**仅包含自研 C# Editor 自动化脚本、自定义 HLSL Shader、校验脚本与 Agent Skill 文档**，已严格剥离任何付费第三方模型、商业动漫音视频素材与第三方 SDK 二进制文件。用户需自备基础模型、音效文件并通过 VRChat Creator Companion (VCC) 安装必需依赖。

---

## 核心特性

### 1. 自定义 BiRP / VRChat HLSL Shader 套件 (`unity-package/Shaders/`)
| Shader | 作用 | VR / VRChat 专项优化 |
| :--- | :--- | :--- |
| `Longjian_OrbitCamOverlay.shader` | 多人环绕电影镜头全屏覆盖 | **Cyclopean 共享头姿 3D 立体巨幕**（消除 VR 左右眼重影）、12m 范围渐隐、镜子隐藏、5 点防陌生人黑屏自检 |
| `Longjian_BlueCloudDome.shader` | 异空间蓝云球穹顶 | 支持 `_DomeAlpha` / `_BreakFlash` 破碎闪白，与透明幻影护甲队列 (`2100` vs `2465`) 零穿插 |
| `Longjian_HologramVisor.shader` | 扫描线能量护目镜 | 轻量无 GrabPass，适合头盔特写 |
| `Longjian_RealGlacialIce.shader` | 冰柱/巨冰折射冰晶 | 共享命名 `GrabPass { "_LongjianIceGrab" }`，单帧仅抓取一次 |
| `Longjian_RealIceBlade.shader` | 冰刃/飞刺折射材质 | 复用 `_LongjianIceGrab` + Fresnel 锐边高光 |
| `Longjian_RealShatterShard.shader` | 碎冰飞片倒角晶体 | 几何 Fresnel + UV 倒角边缘高亮 |
| `Longjian_SoftCryoMist.shader` | 深度软粒子 8×8 序列帧寒雾 | `_CameraDepthTexture` 深度软混合，避免切地硬边 |
| `Longjian_WorldFrostFloor.shader` | 地表冰霜蔓延与冰釉折射 | Voronoi 蔓延裁剪 + PBR 粗糙度冰面镜面反射 |

### 2. Unity Editor 自动化构建工具 (`unity-package/Editor/`)
- **`LongjianToolkitConfig.cs`**：零硬编码配置面板（菜单 `Longjian/Toolkit Settings...`），自动探测场景中挂载 `Longjian_ArmorSystem` 的 Avatar 根节点，所有报告与备份统一写入项目内 `Temp/` 与 `Library/`。
- **`LongjianHenshin22sBuilder.cs`**：Inverse-LBS 姿势补偿铠甲拼装 BlendShape、二值化 3D 幻影透明遮罩、左手 `Hero_Hand.L` 相机平面 `180°` 表盘自转轴、混合样条（前段稳固线性 + 武打段 `ClampedAuto` 流畅鞭腿）与 `22m` 远距大音量 `VRCSpatialAudioSource` 配置。
- **`LongjianHyjBodyFrostBuilder.cs`**：基于 lilToon 原生 `_Main2ndTex`（3D 物体空间自下而上慢速蔓延）+ `_UseGlitter`（纯白微闪）+ 4 组 Shuriken 贴身冷雾/爆碎粒子，零冲突变身透明通道与头盔切换，完整写入 `Write Defaults = OFF` 复位曲线。
- **`LongjianHanyingjue38sUpgrade.cs`**：分段线性单调时间轴重映射器（保留斜率/阶跃切线，用于动画与多轨 VFX 对齐新音轨）。
- **`LongjianIceFieldUpgrade.cs`**：全图稀疏立体冰阵 + 破冰残留消融 Shuriken 粒子升级器。
- **`LongjianOrbitCamRemoteFix.cs`**：远端玩家 `Camera.m_Enabled` 显式动画激活 + 自动运行态防黑屏自检测试。
- **`LongjianMenuAndCleanup.cs`**：`VRCExpressionsMenu` 槽位清理、无用参数裁剪与菜单结构校验。

### 3. Antigravity 标准 Skill (`.agents/skills/longjian-vrc-avatar-fx/`)
内置完整的 `SKILL.md`、架构与避坑参考手册（`references/`）、示例配置（`examples/`）及零依赖 Python 校验脚本（`scripts/validate_toolkit.py`），可直接安装到任何支持 Antigravity / Agent Skills 规范的工作区。

---

## 快速安装与使用

### 方式 A：在 Unity 2022.3 VRChat 工程中使用工具包
1. 通过 **VRChat Creator Companion (VCC)** 创建或打开 `Unity 2022.3.22f1` Avatars 工程，并安装：
   - `VRChat SDK - Avatars` (`>= 3.5.0`)
   - `lilToon` (`>= 1.7.0`)
2. 将本仓库的 `unity-package/` 复制到工程的 `Packages/com.longjian.vrc-avatar-fx/`（或将其中的 `Editor/` 与 `Shaders/` 放入 `Assets/LongjianFX/`）。
3. 在 Unity 顶部菜单点击 `Longjian -> Toolkit Settings...`，确认或留空 `Avatar Root Name`（自动探测包含 `Longjian_ArmorSystem` 的 Avatar 根节点），点击 `Test Auto-Detect`。
4. 按需从 `Longjian/` 菜单手动触发各项构建或修复工具（所有脚本默认**不会**在导入编译时自动篡改你的场景）。

更多分步示例（含层级约定、自定义音频替换与验证截图位置）见 [examples/README.md](./examples/README.md)。

### 方式 B：安装为 Antigravity Agent Skill
- **项目级安装**：将 `.agents/skills/longjian-vrc-avatar-fx/` 复制到你的项目 `.agents/skills/` 目录；
- **全局安装**：解压发布包 `longjian-vrc-avatar-fx-skill.zip` 到 `~/.gemini/config/skills/longjian-vrc-avatar-fx/`；
- 运行本地校验测试：
  ```bash
  python .agents/skills/longjian-vrc-avatar-fx/scripts/validate_toolkit.py
  python -m unittest discover -s tests -v
  ```

---

## 依赖说明与第三方许可证兼容性

本仓库自身以 **MIT License** 开源，不打包或再分发任何第三方 SDK 代码。完整依赖审查表见 [third-party-licenses.md](./.agents/skills/longjian-vrc-avatar-fx/references/third-party-licenses.md)：

| 依赖 | 用途 | 许可证 | 与本项目 MIT 兼容性 |
| :--- | :--- | :--- | :--- |
| Unity 2022.3 LTS (BiRP) | 宿主引擎 | Unity EULA | 仅作为运行环境，不再分发（兼容） |
| `com.vrchat.base` / `com.vrchat.avatars` (`>=3.5.0`) | VRChat SDK3 组件与空间音频 API | VRChat SDK Proprietary | 仅引用公开编译接口，用户通过 VCC 自装（兼容） |
| `jp.lilxyzw.liltoon` (`>=1.7.0`) | 角色材质着色器属性驱动 | MIT | 完全兼容 |
| `nadena.dev.modular-avatar` / `ndmf`（可选） | 非破坏式 Avatar 组装 | MIT | 完全兼容（非强依赖） |
| `com.vrcfury.vrcfury`（**未采用**） | — | 自定义非商用协议 | **已明确排除，未依赖、未包含** |

---

## 已知限制

1. **仅支持 Built-in Render Pipeline (BiRP)**：VRChat Avatars 仅使用 BiRP + Shuriken，不兼容 URP / HDRP / VFX Graph。
2. **不包含角色模型与音视频资产**：需用户自备符合 `Longjian_ArmorSystem` 层级约定的 Avatar 骨架、网格与自定义音频（`.ogg`/`.wav`）。
3. **Quest / Android 移动端限制**：含 `GrabPass` 的冰晶折射着色器与 `Camera` RenderTexture 环绕镜头仅适用于 **PC / PCVR**，Android/Quest 需提供简化回退材质。
4. **远端玩家环绕镜头受安全等级约束**：VRChat 陌生人默认屏蔽远端 Avatar Camera；`Longjian_OrbitCamOverlay.shader` 已内置 5 点采样防黑屏丢弃逻辑，陌生人仍可正常观看 3D 冰阵特效而不会黑屏。
5. **Unity 编译验证需在本地编辑器执行**：GitHub Actions CI 执行 Python 静态校验、隐私泄露扫描、Shader/C# 语法与平衡性测试及 Skill 规范测试，但不运行需要商业许可证的 Unity Editor 完整场景渲染。

---

## 参与贡献与变更记录

- 贡献规范与 PR 清单：[CONTRIBUTING.md](./CONTRIBUTING.md)
- 版本更新日志：[CHANGELOG.md](./CHANGELOG.md)
- 安全与隐私策略：[SECURITY.md](./SECURITY.md)
- 开源协议：[MIT License](./LICENSE)
