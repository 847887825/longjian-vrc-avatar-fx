## 变更摘要

<!-- 简明说明本 PR 的改动内容与动机 -->

## 关联 Issue

Closes #

## 自检清单

- [ ] 未包含任何付费第三方模型、商业音视频素材、第三方 SDK 源码或本机绝对路径/密钥
- [ ] Unity Editor 脚本未引入静默 `[InitializeOnLoad]` 场景修改，路径均通过 `LongjianToolkitConfig` 获取
- [ ] 新增动画曲线已同步补齐 `Write Defaults = OFF` 复位曲线
- [ ] Shader 变更保留完整 VR 实例化/立体宏（`UNITY_VERTEX_OUTPUT_STEREO` 等），且兼容 BiRP
- [ ] 本地已通过校验与单元测试：
  - `python .agents/skills/longjian-vrc-avatar-fx/scripts/validate_toolkit.py`
  - `python -m unittest discover -s tests -v`
- [ ] 如涉及公开接口或行为变更，已同步更新 `README.md` / `SKILL.md` / `CHANGELOG.md`
