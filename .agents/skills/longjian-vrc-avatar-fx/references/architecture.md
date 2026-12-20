# Architecture Reference — Longjian VRC Avatar FX Toolkit

## 1. Zero-Conflict lilToon Channel Partitioning

All armor and hair renderers use `Hidden/lilToonOnePassTransparent` (`lts_onetrans.shader`), partitioned across independent shader channels so Summon/Dehenshin, Henshin Phantom Assembly, and Hanyingjue Body Frost never fight over the same material property:

| System | Shader Properties Animated | Rest Default | Notes |
| :--- | :--- | :--- | :--- |
| Summon / Helmet Fade | `_Color.a` | `1.0` | Controls global visibility fade |
| Henshin Phantom Assembly | `_AlphaMaskScale`, `_Emission2ndBlend`, `_RimColor.a` | `0.0`, `0.0`, `0.30` | Uses `_AlphaMaskMode = 2` (Multiply) with binary 3D triangle armor masks; renderQueue `2465` above BlueCloudDome `2100` |
| Hanyingjue 3D Frost Creep | `_Color2nd.rgba`, `_Main2ndDissolveParams.xyzw`, `_GlitterColor.a` | `a=0`, `z=+5.0`, `a=0` | Uses `_Main2ndTexAlphaMode = 0` so `fd.col.a` is never modified; `_Main2ndDissolveColor = (0,0,0,0)` avoids neon glow edges |

> **Shared Material Guard**: Always inspect `smr.sharedMaterial` before assigning frost curves. For example, if a chin guard shares `Mat_Hero_Face`, exclude it from frost material configuration so skin remains untouched.

## 2. Camera-Plane 180° Morpher Dial Pivot (`Hero_Hand.L`)

To rotate a wrist-mounted morpher 180° purely in-plane without twisting human wrist bones or detaching the mesh:

1. Compute the morpher's dominant skinning bone (`Hero_Hand.L`) and exact rest skinning matrix `restSkinM = bone.localToWorldMatrix * origBindpose` from the original 21-bone rig.
2. Anchor the pivot center `cWorld` near the contact point between vertex mean `vMean` and `Hero_Hand.L.position` (`Vector3.Lerp(vMean, hdLT.position, 0.25f)`) instead of the asymmetric outer wingtip AABB midpoint.
3. Compute the exact camera-plane spin axis in `Hero_Hand.L` local space for the close-up pose:
   - `hdL_world_closeup = shoulder.rotation * qMorphUA_L * qMorphFA_L_steady * qMorphHD_L_steady`
   - `spinAxis_hdLocal = Inverse(hdL_world_closeup) * heroRoot.forward`
4. Create a two-node hierarchy under `Hero_Hand.L`:
   - `Hero_MorpherDialFrame` (static alignment frame, `localRotation = LookRotation(spinAxis_hdLocal, spinUp_hdLocal)`)
   - `Hero_MorpherDialPivot` (animated child, `localRotation = Quaternion.identity` at rest; animated `0° -> +90° -> +180°` around `Vector3.forward` over `0.20s`).
5. Rebind the single-bone dial mesh using `bindposes = [pivot.worldToLocalMatrix * restSkinM]`, guaranteeing `0.000mm` rest-pose deviation.

## 3. Hybrid Animation Spline Tangents

- **Assembly & Precision Holds (`0.00s – 22.99s`)**: Force `Broken + Linear` tangents to guarantee zero cubic overshoot on knee joints, helmet descent, and hold poses.
- **Dynamic Martial Arts (`>= 23.00s`)**: Use `ClampedAuto` C1 overshoot-free splines paired with manual shortest-arc sign flipping (`if (Quaternion.Dot(prev, q) < 0) q = -q`) so whip kicks accelerate fluidly without backward knee flips.
- **Never** call `clip.EnsureQuaternionContinuity()` on broken-linear quaternion curves.

## 4. VR Zero-Double-Vision Cyclopean Stereo Cinema Overlay

Raw 2D NDC clip-space overlays cause severe double vision in VR headsets due to asymmetric / canted per-eye projection frustums. `Longjian_OrbitCamOverlay.shader` solves this by:

1. Under `#if defined(USING_STEREO_MATRICES)`, computing the shared Cyclopean head pose from both eyes (`camPos = 0.5 * (eye0 + eye1)`, `camForward = normalize(fwdL + fwdR)`, orthonormalized `camRight` & `camUp`).
2. Constructing a single shared 3D virtual cinema plane `3.0m` in front of `camPos` (`halfH = dist * _VRWindowScale`, `halfW = halfH * _VideoAspect`) and projecting it with `UnityWorldToClipPos(worldPos)` so both eyes converge cleanly on the exact same 3D plane.
3. Keeping Desktop / Photo Camera in true Aspect-Fill (`Cover`) 100% edge-to-edge fullscreen mode (`#else`).
4. Preserving:
   - Self-camera recursion guard (`_ProjectionParams.z == 137.42`, `_ProjectionParams.y == 0.083`),
   - Mirror hide (`_VRChatMirrorMode > 0.5`),
   - 12m distance smooth fade (`_MaxDistance = 12.0`, `_FadeRange = 2.0`),
   - 5-point RT liveness check (auto-discards pure `(0,0,0,0)` unrendered RT so strangers with Camera safety shields never get a black screen).
