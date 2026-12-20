# 安装与使用示例 (Installation & Usage Examples)

本文档演示如何在 **Unity 2022.3 VRChat SDK3 Avatars** 工程中接入 `unity-package/`，以及如何把 `.agents/skills/longjian-vrc-avatar-fx/` 当作 Antigravity Skill 调用。

---

## 示例 1：Unity 工程导入与基础配置

1. 打开 **VRChat Creator Companion (VCC)**，新建或打开一个 `Unity 2022.3.22f1` Avatars 项目，确保已安装：
   - `com.vrchat.avatars` (`>= 3.5.0`)
   - `jp.lilxyzw.liltoon` (`>= 1.7.0`)
2. 将仓库中的 `unity-package/` 拷贝为：
   ```text
   <YourUnityProject>/Packages/com.longjian.vrc-avatar-fx/
   ```
   （或直接拷贝 `unity-package/Editor/` 与 `unity-package/Shaders/` 到 `Assets/LongjianFX/`）。
3. 回到 Unity 等待编译完成，点击顶部菜单：
   ```text
   Longjian -> Toolkit Settings... (配置工具路径与模型根节点)
   ```
4. 在设置窗口中：
   - `Avatar Root Name`：可留空自动探测，或填入你的 Avatar 根节点名（如 `MyAvatar`）；
   - `FX System Child Name`：默认 `Longjian_ArmorSystem`；
   - `Converted Assets Dir`：默认 `Assets/longjian/Converted`；
   - 点击 **Test Auto-Detect** 确认层级匹配成功。

---

## 示例 2：推荐场景层级约定

若要直接复用全部 6 个自动化构建器，Avatar 根节点下建议保持如下层级结构（各部件名称可在对应脚本顶部常量区按需调整）：

```text
<AvatarRoot>
└── Longjian_ArmorSystem
    ├── Longjian_HeroModel
    │   ├── Armature_Hero/Hero_Hips/.../Hero_Forearm.L/Hero_Hand.L
    │   ├── Hero_Armor_Legs       (SkinnedMeshRenderer, lilToon OnePassTransparent)
    │   ├── Hero_Armor_Torso      (SkinnedMeshRenderer, lilToon OnePassTransparent)
    │   ├── Hero_Armor_Arms       (SkinnedMeshRenderer, lilToon OnePassTransparent)
    │   ├── Hero_ChestCore        (SkinnedMeshRenderer, lilToon OnePassTransparent)
    │   ├── Hero_Gauntlet         (SkinnedMeshRenderer, lilToon OnePassTransparent)
    │   ├── Hero_Helmet           (SkinnedMeshRenderer, lilToon OnePassTransparent)
    │   └── Hero_Hair             (SkinnedMeshRenderer, lilToon OnePassTransparent)
    ├── Longjian_OrbitCamRig
    │   ├── OrbitPivot/Camera_HYJ_Orbit   (Camera -> 16:9 RenderTexture, stereoTargetEye=None)
    │   └── HYJ_OrbitScreenOverlay        (Quad + Custom/Longjian_OrbitCamOverlay)
    ├── Longjian_SFX
    │   ├── SFX_Henshin22s        (AudioSource + VRCSpatialAudioSource)
    │   └── SFX_Hanyingjue        (AudioSource + VRCSpatialAudioSource)
    └── Longjian_VFX
        ├── VFX_Henshin22s_Root
        └── VFX_Hanyingjue_IceSpikes
```

---

## 示例 3：按菜单顺序执行构建与自检

1. **构建 29.15s 完整变身 + 相机平面异能锁翻转 + 远距大音量**：
   - 菜单点击：`Longjian -> 构建超兽武装完整变身 v20`
   - 构建完成后可在 `<YourUnityProject>/Temp/LongjianFX_Reports/` 查看 `henshin22_v20_report.txt` 与 4 张预览图。
2. **添加寒影决慢速纯白 3D 全身结霜与 4 组贴身寒霜粒子**：
   - 菜单点击：`Longjian -> 添加寒影决全身寒霜特效 v2`
   - 预览图与日志输出至 `<YourUnityProject>/Temp/LongjianFX_Reports/hyj_frost_v2_*.png`。
3. **检查远端环绕镜头防黑屏与 VR 立体巨幕**：
   - 菜单点击：`Longjian -> 修复多人环绕镜头黑屏 (Fix Remote OrbitCam Black Screen)`
   - 日志中会输出 `antiBlackScreenPass=True` 与 `liveOrbitPass=True` 两项实机渲染测试结果。

---

## 示例 4：作为 Antigravity Skill 调用

安装 `.agents/skills/longjian-vrc-avatar-fx/` 后，你可以直接向 Agent 提出如下任务（Agent 会自动按渐进式披露加载 `SKILL.md` 与对应参考手册）：

- *"帮我给这个 VRChat BiRP 角色做一个 3D 自下而上的纯白全身结霜特效，不能和现有的透明变身冲突，且必须适配 Write Defaults OFF。"*
- *"VR 玩家看我的环绕镜头全屏覆盖层有重影，帮我按 Cyclopean 立体巨幕改好，并保留 12 米渐隐和陌生人防黑屏。"*
- *"帮我把左手手腕上的变身器拆成独立表盘轴，只让变身器原地正对镜头自转 180°，不要拧角色的手腕。"*
- *"我的 VRChat 角色技能音效离 5 米就听不清了，帮我按 SDK3 规范配成 22 米全响度。"*
