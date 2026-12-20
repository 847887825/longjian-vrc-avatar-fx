---
name: longjian-vrc-avatar-fx
description: >-
  Guides the creation, debugging, and validation of VRChat SDK3 Avatar cinematic FX
  in Unity 2022.3 Built-in Render Pipeline (BiRP) with lilToon and Shuriken particles.
  Use when building procedural armor-assembly blendshapes, native lilToon 3D frost-creep
  coats, camera-plane 180-degree wrist morpher dials, VR zero-double-vision Cyclopean
  orbit-camera overlays, Write Defaults OFF resets, or far-range VRCSpatialAudioSource setups.
---

# Longjian VRC Avatar FX Skill

Use this skill to author, maintain, and verify VRChat SDK3 Avatar VFX, procedural Unity Editor animation builders, and BiRP/VR-safe HLSL shaders without breaking `Write Defaults = OFF`, lilToon transparency channels, or PCVR stereo convergence.

## Quick Routing

1. **Architecture & Channel Partitioning** (lilToon Main2nd vs AlphaMask, Camera-Plane Dial Pivot, Cyclopean VR Stereo, Hybrid Tangents):
   Read [references/architecture.md](./references/architecture.md).
2. **Hard VRChat / Unity BiRP Constraints & Pitfalls** (ShaderLab Vector `.z` vs Color `.b`, Edit-Mode Clone-Only `SampleAnimation`, `EnsureQuaternionContinuity` hazard, `VRCSpatialAudioSource` attenuation):
   Read [references/vrchat-constraints.md](./references/vrchat-constraints.md).
3. **Third-Party Dependency & License Compliance** (MIT vs VRChat SDK vs lilToon vs excluded non-commercial packages):
   Read [references/third-party-licenses.md](./references/third-party-licenses.md).
4. **Configuration Template**:
   Inspect [examples/quickstart-config.json](./examples/quickstart-config.json).

## Standard Workflow

### Step 1: Verify Pipeline & Workspace Hygiene
- Confirm the target project is **Unity 2022.3 Built-in Render Pipeline (BiRP)** with `com.vrchat.avatars` and `jp.lilxyzw.liltoon`. Never introduce URP/HDRP shaders or VFX Graph assets for VRChat Avatars.
- Configure the avatar root and asset base directory via `Longjian/Toolkit Settings...` (`LongjianToolkitConfig.cs`) rather than hardcoding scene names, user paths, or third-party avatar names.
- Never use `[InitializeOnLoad]` to mutate scenes automatically in shared or open-source scripts; expose explicit `[MenuItem("Longjian/...")]` commands.

### Step 2: Implement or Modify Effects Safely
- **Surface Frost / Material Overlays**: Use lilToon's native `_Main2ndTex` (`_Main2ndTexAlphaMode = 0`) with 3D object-space dissolve (`_Main2ndDissolveParams` Vector `.x=3, .y=1, .z=threshold, .w=border`) and `_UseGlitter`. Keep `_Color2nd.a = 0`, `_GlitterColor.a = 0`, and `_Main2ndDissolveParams.z = +5.0` at rest so transparent armor-assembly (`_AlphaMaskScale`) and summon fades (`_Color.a`) never collide.
- **Mechanical Wrist Morpher Flip**: Mount a two-node static frame + animated zero-rotation pivot directly under `Hero_Hand.L` (the morpher's true dominant bone), aligned to `Inverse(hdL_world_closeup) * heroRoot.forward` so the 180-degree spin stays strictly flat in the camera plane with zero wrist detachment.
- **VR Stereo Screen Overlay**: Project the orbit camera RenderTexture onto a Cyclopean shared-head-pose 3D cinema plane (`USING_STEREO_MATRICES`) at `3.0m` convergence depth (`Longjian_OrbitCamOverlay.shader`), preserving self-camera recursion guards, mirror hiding, distance fade, and 5-tap anti-black-screen discard for remote clients.
- **Far-Range VRChat Audio**: Set `AudioSource` to `Linear` (`minDistance = 22m, maxDistance = 40m`) and configure `VRCSpatialAudioSource` (`EnableSpatialization = true`, `UseAudioSourceVolumeCurve = true`, `Gain = 10`, `Near = 22`, `Far = 40`, `VolumetricRadius = 8`).
- **Write Defaults = OFF Resets**: Whenever adding animated properties (`material.*`, `blendShape.*`, `m_IsActive`, or custom pivot transforms), write matching reset curves into all idle, stand, walk/run, and sibling action clips.

### Step 3: Validate Before Delivering
1. Run the automated repository & skill validator:
   ```bash
   python ./scripts/validate_toolkit.py
   ```
2. Run the unit test suite (if running inside the full repository):
   ```bash
   python -m unittest discover -s tests -v
   ```
3. Inside Unity Editor, trigger the corresponding `Longjian/...` menu item and inspect the rendered verification PNGs and report text file under `<ProjectRoot>/Temp/LongjianFX_Reports/`. Never call `clip.SampleAnimation` on the live scene Avatar—always instantiate a temporary clone and destroy it inside `finally`.
