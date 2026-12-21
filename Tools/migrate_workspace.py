"""Split an old Workspace YAML file without overwriting existing Editor Plus settings."""

import argparse
from pathlib import Path
import re

EDITOR = Path(__file__).resolve().parents[1] / "Packages/com.zheliku.unity-editor-plus/Editor"
SCHEMAS = {
    "Common/Settings/General": {
        "lineColor": "lineColor", "rowColor": "rowColor", "separatorColor": "lineColor"
    },
    "Hierarchy/Hierarchy": {
        "enabled": "hierarchy", "treeLines": "hierarchyLines", "alternateRows": "alternateRows",
        "separators": "separators", "components": "components", "activeToggle": "activeToggle",
        "maxIcons": "maxIcons"
    },
    "Project/Project": {
        "enabled": "project", "treeLines": "projectLines", "alternateRows": "alternateRows",
        "separators": "separators", "folderColors": "folderColors", "folderIcons": "folderColors"
    },
    "Inspector/Inspector": {
        "enabled": "project", "folderColors": "folderColors", "folderIcons": "folderColors"
    },
    "FolderStyles/FolderStyle": {"folders": "folders"},
}


def migrate(project):
    source = project / "ProjectSettings/ModernGameFramework.Editor.asset"
    text = source.read_text(encoding="utf-8-sig")
    if not text.startswith("%YAML") or "MonoBehaviour:" not in text:
        raise ValueError("Expected a text-serialized Workspace asset")
    header, marker, rules = text.partition("\n  _folders:")
    prefix, script, _ = header.partition("\n  m_Script:")
    if not marker or not script or not rules.strip():
        raise ValueError("Missing m_Script or _folders in the Workspace asset")
    # Do not accidentally copy later top-level settings into the folder list.
    rules = re.split(r"^  [a-zA-Z_]\w*:", rules, maxsplit=1, flags=re.M)[0]
    if rules.strip() != "[]" and not rules.lstrip().startswith("- "):
        raise ValueError("Expected a list of Workspace folder rules")
    fields = dict(re.findall(r"^  _([A-Za-z]+): (.+)$", header, re.M))
    fields["folders"] = rules.rstrip()
    required = {field for schema in SCHEMAS.values() for field in schema.values()}
    missing = sorted(required.difference(fields))
    if missing:
        raise ValueError("Missing Workspace fields " + ", ".join(missing))
    output = source.parent / "EditorPlus"
    files = {}
    for key, schema in SCHEMAS.items():
        meta = EDITOR / (key + "Settings.cs.meta")
        match = re.search(r"^guid: ([a-f0-9]{32})$", meta.read_text(encoding="utf-8"), re.M)
        if not match:
            raise ValueError(f"Missing script GUID in {meta}")
        guid = match.group(1)
        target = output / (Path(key).name + "Settings.asset")
        content = prefix + "\n  m_Script: {fileID: 11500000, guid: " + guid + ", type: 3}\n"
        content += "  m_Name:\n  m_EditorClassIdentifier:\n"
        for new, old in schema.items():
            value = fields[old]
            content += f"  _{new}:" + ("" if old == "folders" else " ") + value + "\n"
        files[target] = content
    output.mkdir(exist_ok=True)
    for target, content in files.items():
        if target.exists():
            print("Kept", target)
            continue
        with target.open("x", encoding="utf-8", newline="\n") as stream:
            stream.write(content)
        print("Created", target)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path, help="Path to a closed Unity project")
    try:
        migrate(parser.parse_args().project.resolve())
    except (OSError, ValueError) as error:
        parser.error(str(error))
