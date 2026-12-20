#!/usr/bin/env python3
"""
Standalone zero-dependency validator for longjian-vrc-avatar-fx.
Validates:
  1. Antigravity SKILL.md YAML frontmatter, naming conventions, and relative links
  2. Zero leaked personal paths, credentials, paid avatar identifiers, or commercial clip IDs
  3. Unity C# Editor script hygiene (balanced braces, no [InitializeOnLoad] auto-mutation)
  4. HLSL BiRP shader hygiene (balanced braces, stereo instancing macros, Cyclopean VR overlay)
  5. Open-source governance & license consistency (MIT)
"""

from __future__ import annotations

import json
import os
import re
import sys
from pathlib import Path

FORBIDDEN_PATTERNS = [
    (r"C:\\Users\\", "Hardcoded Windows user path"),
    (r"D:\\VRChatProject", "Hardcoded local Unity workspace path"),
    (r"\bzihao\b", "Personal username"),
    (r"75a421b0-3959-4496-ba89-895e0c05f8af", "Private conversation UUID"),
    (r"\bMarycia\b", "Third-party paid BOOTH avatar name"),
    (r"\bbn0010_", "Third-party paid BOOTH avatar prefix"),
    (r"\b907069691\b", "Commercial reference video ID"),
    (r"\b442682936\b", "Commercial reference video ID"),
    (r"\b36244292884\b", "Commercial reference video ID"),
    (r"ghp_[A-Za-z0-9]{20,}", "GitHub personal access token"),
    (r"AIza[0-9A-Za-z\-_]{30,}", "Google API key"),
    (r"-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----", "Private cryptographic key"),
]

REQUIRED_STEREO_MACROS = [
    "UNITY_VERTEX_INPUT_INSTANCE_ID",
    "UNITY_VERTEX_OUTPUT_STEREO",
    "UNITY_SETUP_INSTANCE_ID",
    "UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO",
    "UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX",
]


def find_repo_root() -> Path:
    here = Path(__file__).resolve()
    for parent in [here.parent] + list(here.parents):
        if (parent / "LICENSE").is_file() and (parent / "unity-package").is_dir():
            return parent
    # Fallback when Skill is installed standalone outside the repo
    return here.parent.parent


def strip_comments_and_strings(text: str) -> str:
    text = re.sub(r"/\*[\s\S]*?\*/", "", text)
    text = re.sub(r"//.*", "", text)
    text = re.sub(r"@\"(?:\"\"|[^\"])*\"", '""', text)
    text = re.sub(r"\"(?:\\.|[^\"\\])*\"", '""', text)
    text = re.sub(r"'(?:\\.|[^'\\])'", "''", text)
    return text


def validate_skill(skill_dir: Path, errors: list[str]) -> None:
    skill_md = skill_dir / "SKILL.md"
    if not skill_md.is_file():
        errors.append(f"Missing required Skill file: {skill_md}")
        return

    content = skill_md.read_text(encoding="utf-8")
    fm_match = re.match(r"^---\r?\n([\s\S]*?)\r?\n---\r?\n", content)
    if not fm_match:
        errors.append("SKILL.md missing valid YAML frontmatter block (`--- ... ---`).")
        return

    fm = fm_match.group(1)
    name_m = re.search(r"^name:\s*([a-z0-9-]+)\s*$", fm, re.MULTILINE)
    if not name_m:
        errors.append("SKILL.md frontmatter missing valid lowercase hyphenated `name`.")
    elif name_m.group(1) != skill_dir.name:
        errors.append(
            f"SKILL.md name '{name_m.group(1)}' does not match directory '{skill_dir.name}'."
        )

    if not re.search(r"^description:\s*\S+", fm, re.MULTILINE):
        errors.append("SKILL.md frontmatter missing `description`.")

    # Verify all relative markdown links resolve inside skill_dir
    for link_m in re.finditer(r"\[[^\]]+\]\((\./[^)#]+)\)", content):
        rel = link_m.group(1)
        target = (skill_dir / rel).resolve()
        if not target.exists():
            errors.append(f"Broken relative link in SKILL.md: {rel}")


def validate_repo(root: Path) -> list[str]:
    errors: list[str] = []

    skill_dir = root / ".agents" / "skills" / "longjian-vrc-avatar-fx"
    if not skill_dir.is_dir() and (root / "SKILL.md").is_file():
        skill_dir = root

    validate_skill(skill_dir, errors)

    # Validate quickstart JSON
    cfg_json = skill_dir / "examples" / "quickstart-config.json"
    if cfg_json.is_file():
        try:
            json.loads(cfg_json.read_text(encoding="utf-8"))
        except json.JSONDecodeError as exc:
            errors.append(f"Invalid JSON in {cfg_json}: {exc}")

    # Full-repo checks when running in repository context
    unity_pkg = root / "unity-package"
    if unity_pkg.is_dir():
        # 1. Governance & metadata files
        for req in [
            "LICENSE",
            "README.md",
            "CONTRIBUTING.md",
            "CHANGELOG.md",
            "SECURITY.md",
            ".gitignore",
            "unity-package/package.json",
            ".github/workflows/ci.yml",
            ".github/PULL_REQUEST_TEMPLATE.md",
            ".github/ISSUE_TEMPLATE/bug_report.yml",
            ".github/ISSUE_TEMPLATE/feature_request.yml",
        ]:
            if not (root / req).is_file():
                errors.append(f"Missing required open-source file: {req}")

        pkg_json = unity_pkg / "package.json"
        if pkg_json.is_file():
            try:
                data = json.loads(pkg_json.read_text(encoding="utf-8"))
                if data.get("license") != "MIT":
                    errors.append(f"package.json license expected 'MIT', got {data.get('license')!r}")
            except json.JSONDecodeError as exc:
                errors.append(f"Invalid JSON in unity-package/package.json: {exc}")

        # 2. C# Editor scripts hygiene
        cs_files = sorted((unity_pkg / "Editor").glob("*.cs"))
        if len(cs_files) < 7:
            errors.append(f"Expected >= 7 C# Editor scripts, found {len(cs_files)}")

        for cs in cs_files:
            raw = cs.read_text(encoding="utf-8")
            if "[InitializeOnLoad]" in raw:
                errors.append(f"{cs.name} must not contain [InitializeOnLoad] auto-mutation in open-source build.")
            cleaned = strip_comments_and_strings(raw)
            if cleaned.count("{") != cleaned.count("}"):
                errors.append(
                    f"Unbalanced braces in {cs.name}: '{{'={cleaned.count('{')}, '}}'={cleaned.count('}')}"
                )

        # 3. HLSL BiRP shaders hygiene
        sh_files = sorted((unity_pkg / "Shaders").glob("*.shader"))
        if len(sh_files) < 8:
            errors.append(f"Expected >= 8 HLSL shaders, found {len(sh_files)}")

        for sh in sh_files:
            raw = sh.read_text(encoding="utf-8")
            cleaned = strip_comments_and_strings(raw)
            if cleaned.count("{") != cleaned.count("}"):
                errors.append(
                    f"Unbalanced braces in {sh.name}: '{{'={cleaned.count('{')}, '}}'={cleaned.count('}')}"
                )
            for macro in REQUIRED_STEREO_MACROS:
                if macro not in raw:
                    errors.append(f"{sh.name} missing VR stereo macro: {macro}")
            if sh.name == "Longjian_OrbitCamOverlay.shader":
                if "USING_STEREO_MATRICES" not in raw or "unity_StereoWorldSpaceCameraPos" not in raw:
                    errors.append(
                        "Longjian_OrbitCamOverlay.shader missing Cyclopean VR stereo projection (USING_STEREO_MATRICES)."
                    )

    # 4. Secret, private path, and third-party commercial identifier scan across all text files
    skip_dirs = {".git", "__pycache__", "dist"}
    self_path = Path(__file__).resolve()
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = [d for d in dirnames if d not in skip_dirs]
        for fn in filenames:
            fp = Path(dirpath) / fn
            if fp.resolve() == self_path:
                continue
            if fp.suffix.lower() in {".png", ".jpg", ".jpeg", ".zip", ".ogg", ".mp4"}:
                continue
            try:
                txt = fp.read_text(encoding="utf-8")
            except UnicodeDecodeError:
                continue
            for pattern, label in FORBIDDEN_PATTERNS:
                if re.search(pattern, txt, re.IGNORECASE):
                    # Allow explicit mention in tests/test_toolkit.py when testing the detector itself
                    if fp.name == "test_toolkit.py":
                        continue
                    errors.append(f"Sensitive/forbidden match ({label}) in {fp.relative_to(root)}")

    return errors


def main() -> int:
    root = find_repo_root()
    errors = validate_repo(root)
    if errors:
        print(f"VALIDATION FAILED ({len(errors)} issue(s)):")
        for err in errors:
            print(f"  - {err}")
        return 1
    print(f"VALIDATION PASSED cleanly for root: {root}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
