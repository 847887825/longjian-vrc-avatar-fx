# VRChat & Unity 2022.3 BiRP Constraints Reference

## 1. Render Pipeline & Particle Rules
- **Built-in Render Pipeline (BiRP) ONLY**: VRChat SDK3 Avatars do not support URP, HDRP, Shader Graph (URP/HDRP targets), or VFX Graph.
- **Shuriken Particle Systems**: All VFX must use Unity's built-in `ParticleSystem` (Shuriken). When sampling 8×8 wispy mist flipbooks (`WispySmoke03b_8x8.tga`), explicitly enable `TextureSheetAnimation` with `numTilesX = 8`, `numTilesY = 8`, and `frameOverTime = MinMaxCurve(1f, Linear(0,0,1,1))` (multiplier MUST be `1f`, never `0f`).

## 2. ShaderLab Property Binding Names in Unity AnimationClips
Check the exact ShaderLab `Properties` declaration before binding `material.*` curves:
- ShaderLab `Color` (e.g., `_Color`, `_Color2nd`, `_GlitterColor`, `_RimColor`): animate **`.r`, `.g`, `.b`, `.a`**.
- ShaderLab `Vector` (e.g., `_Main2ndDissolveParams`): animate **`.x`, `.y`, `.z`, `.w`** (NOT `.r/.g/.b/.a` — `.b` is silently ignored on `Vector` properties in Unity!).

## 3. Write Defaults = OFF Discipline
VRChat recommends `Write Defaults = OFF` across FX Animator states. Every animated parameter or component property must be explicitly restored in idle/stand/exit states:
- Material floats/colors/vectors (`_Color2nd.a`, `_Main2ndDissolveParams.z`, `_GlitterColor.a`, `_AlphaMaskScale`, `_Emission2ndBlend`, `_RimColor.a`)
- BlendShapes (`ASM_*`)
- `m_IsActive` on all VFX/SFX/undersuit GameObjects
- Custom transforms (`Hero_MorpherDialPivot.m_LocalRotation = Quaternion.identity`)

## 4. VRChat Avatar Far-Range Audio (`VRCSpatialAudioSource`)
VRChat's auto-added `VRC_SpatialAudioSource` defaults to `Near = 0` and `UseAudioSourceVolumeCurve = false`, causing steep `1/r` volume dropoff at 3–5 meters. For loud, clear skill audio up to 22m:
- `AudioSource`: `volume = 1.0`, `spatialBlend = 1.0`, `spatialize = true`, `rolloffMode = AudioRolloffMode.Linear`, `minDistance = 22.0f`, `maxDistance = 40.0f`
- `VRCSpatialAudioSource`: `EnableSpatialization = true`, `UseAudioSourceVolumeCurve = true`, `Gain = 10.0f` (VRChat avatar max), `Near = 22.0f`, `Far = 40.0f` (VRChat avatar max), `VolumetricRadius = 8.0f`

## 5. Edit-Mode Verification Safety
- **NEVER** call `AnimationClip.SampleAnimation(liveAvatar, t)` directly on the active scene Avatar in Edit Mode—it mutates serialized transforms, blendshapes, and active flags on the real scene object.
- Always `Instantiate` a fresh clone positioned far from the origin (e.g. `(120, 0, 0)`), clone temporary materials if mutating properties, render via an isolated `Camera` + `RenderTexture`, and destroy every temporary object in a `finally` block.
