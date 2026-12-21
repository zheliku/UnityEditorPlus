"""Validate Unity Editor Plus and build reproducible UPM and Unity asset packages."""

import argparse
import gzip
import hashlib
import io
import json
from pathlib import Path
import re
import subprocess
import tarfile

ROOT = Path(__file__).resolve().parents[1]
PACKAGE = ROOT / "Packages/com.zheliku.unity-editor-plus"
TEXT_TYPES = {".cs", ".asmdef", ".json", ".md", ".meta"}
ASSET_ROOT = "Assets/UnityEditorPlus"
# This parent only exists in the asset package. Keep its identity stable across releases.
ASSET_ROOT_GUID = "f5c525eb44914cf09b8ef12e6320f472"
PNG_HEADER = b"\x89PNG\r\n\x1a\n"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def collect_package():
    files = {}
    guids = {}
    for path in sorted(PACKAGE.rglob("*")):
        name = path.relative_to(PACKAGE).as_posix()
        require(not path.is_symlink(), f"Unexpected symlink {name}")
        if path.suffix != ".meta":
            require(Path(str(path) + ".meta").is_file(), f"Missing meta for {name}")
        if path.is_dir():
            continue
        data = path.read_bytes()
        if path.suffix == ".png":
            require(data.startswith(PNG_HEADER), f"Invalid PNG or LFS pointer in {name}")
        else:
            require(path.suffix in TEXT_TYPES, f"Unexpected file {name}")
            data = data.replace(b"\r\n", b"\n")
            text = data.decode("utf-8-sig")
            require(not re.search(r"\b[A-Za-z]:[\\/]|file:", text), f"Local path in {name}")
            if path.suffix == ".meta":
                require(path.with_suffix("").exists(), f"Orphaned meta {name}")
                match = re.search(r"^guid: ([0-9a-f]{32})$", text, re.M)
                require(match, f"Invalid GUID in {name}")
                guid = match.group(1)
                require(guid not in guids, f"Duplicate GUID in {name} and {guids.get(guid)}")
                guids[guid] = name
            elif path.suffix == ".cs":
                require(name.startswith(("Editor/", "Tests/Editor/")), f"Non-editor code in {name}")
                require(not re.search(r"^using ModernGameFramework\b", text, re.M), f"MGF import in {name}")
        files[name] = data
    return files


def installation_url(info):
    repository = info["repository"]
    require(repository["directory"] == "Packages/" + info["name"], "Check the Git package directory")
    return f'{repository["url"]}?path=/{repository["directory"]}'


def validate(files):
    info = json.loads(files["package.json"])
    require(info["name"] == PACKAGE.name, "Package name differs from directory")
    require(info["unity"] == "2022.3", "Check the minimum Unity version")
    require(re.fullmatch(r"\d+\.\d+\.\d+(?:-[a-zA-Z0-9.-]+)?", info["version"]), "Invalid version")
    release_notes(files, info)
    version = f'const string Version = "{info["version"]}";'.encode()
    require(version in files["Editor/EditorPlusSettingsProvider.cs"], "Settings version differs from package.json")
    icon_guid = read_guid(files["Editor/FolderStyles/Icons.meta"])
    require(icon_guid.encode() in files["Editor/FolderStyles/FolderRule.cs"], "Default icon folder GUID changed")
    git_url = installation_url(info)
    for name in ("README.md", "README.zh-CN.md"):
        lines = (ROOT / name).read_text(encoding="utf-8").splitlines()
        require(git_url in lines and not any(git_url + "#" in line for line in lines),
                f"Use the unversioned Git URL in {name}")
    license_text = (ROOT / "LICENSE.md").read_text(encoding="utf-8").encode()
    require(info["license"] == "MIT" and files["LICENSE.md"] == license_text,
            "Check package and repository licenses")
    require(set(info["dependencies"]) == {"com.unity.modules.imgui", "com.unity.modules.uielements"},
            "Review new package dependencies")
    assemblies = [json.loads(data) for name, data in files.items() if name.endswith(".asmdef")]
    expected = {"UnityEditorPlus.Editor", "UnityEditorPlus.Editor.Tests"}
    require(len(assemblies) == 2 and {a["name"] for a in assemblies} == expected, "Unexpected assemblies")
    for assembly in assemblies:
        require(assembly["includePlatforms"] == ["Editor"], "Assembly must be editor only")
        if assembly["name"].endswith(".Tests"):
            require("UNITY_INCLUDE_TESTS" in assembly["defineConstraints"]
                    and not assembly["autoReferenced"], "Tests must be optional")
        else:
            require(not assembly.get("references"), "Review external assembly references")
    for doc in [ROOT / "README.md", ROOT / "README.zh-CN.md", PACKAGE / "README.md", *ROOT.glob("Docs/*.md")]:
        for link in re.findall(r"\]\(([^)]+)\)", doc.read_text(encoding="utf-8")):
            if link.startswith(("https://", "http://", "#")):
                continue
            target = doc.parent / link.split("#")[0].replace("%20", " ")
            require(target.is_file(), f"Broken link in {doc.name} to {link}")
            if target.suffix == ".png":
                require(target.read_bytes().startswith(PNG_HEADER), f"Missing screenshot {link}")
    return info


def check_index(files):
    def git(*args):
        return subprocess.check_output(["git", *args], cwd=ROOT)

    git("diff", "--cached", "--check")
    # A checkout without Git LFS must contain the actual artwork, including the demo template.
    for entry in git("ls-files", "-z", "--", "Docs/Images/*.png", "Assets/TutorialInfo/Icons/URP.png").split(b"\0"):
        if not entry:
            continue
        name = entry.decode()
        staged = git("cat-file", "blob", ":" + name)
        require(staged == (ROOT / name).read_bytes() and staged.startswith(PNG_HEADER),
                f"Check staged image or LFS attributes for {name}")
    prefix = PACKAGE.relative_to(ROOT).as_posix() + "/"
    tracked = {}
    for entry in git("ls-files", "--stage", "-z", "--", prefix).split(b"\0"):
        if entry:
            header, name = entry.decode().split("\t", 1)
            tracked[name[len(prefix):]] = header.split()[1]
    require(files.keys() == tracked.keys(), "Git index and working package file lists differ")
    for name, data in files.items():
        algorithm = "sha1" if len(tracked[name]) == 40 else "sha256"
        blob = f"blob {len(data)}\0".encode() + data
        require(hashlib.new(algorithm, blob).hexdigest() == tracked[name], f"Git content differs for {name}")
    git("diff", "--exit-code", "--", "README*.md", "Docs", "LICENSE.md", ".gitattributes")
    require(not git("ls-files", "--others", "--exclude-standard", "--", "README*.md", "Docs"),
            "Untracked documentation or images")


def read_guid(meta):
    match = re.search(rb"^guid: ([a-f0-9]{32})$", meta, re.M)
    require(match, "Invalid asset GUID")
    return match.group(1).decode()


def release_notes(files, info):
    version = re.escape(info["version"])
    changelog = files["CHANGELOG.md"].decode("utf-8")
    entry = re.search(rf"^## \[{version}\] - \d{{4}}-\d{{2}}-\d{{2}}\n(.*?)(?=^## |\Z)", changelog, re.M | re.S)
    require(entry and entry.group(1).strip(), "Missing changelog entry")
    return entry.group(1).strip()


def unity_assets(files):
    # Match Unity's GUID-based layout. Only the editor and documentation belong under Assets.
    root_meta = f"fileFormatVersion: 2\nguid: {ASSET_ROOT_GUID}\nfolderAsset: yes\n".encode()
    assets = {"": root_meta}
    for name, meta in files.items():
        if not name.endswith(".meta"):
            continue
        path = name[:-5]
        if path == "Editor" or path.startswith("Editor/") or path in {"LICENSE.md", "README.md", "CHANGELOG.md"}:
            assets[path] = meta

    entries = {}
    for path, meta in assets.items():
        guid = read_guid(meta)
        require(f"{guid}/pathname" not in entries, f"Duplicate asset GUID for {path}")
        pathname = ASSET_ROOT + ("/" + path if path else "")
        entries[f"{guid}/pathname"] = pathname.encode()
        entries[f"{guid}/asset.meta"] = meta
        if path in files:
            entries[f"{guid}/asset"] = files[path]
        else:
            require(b"folderAsset: yes" in meta, f"Missing folder flag for {pathname}")
    return entries


def write_archive(output, files):
    buffer = io.BytesIO()
    with gzip.GzipFile(fileobj=buffer, mode="wb", mtime=0) as zipped:
        with tarfile.open(mode="w", fileobj=zipped, format=tarfile.USTAR_FORMAT) as archive:
            for name, data in files.items():
                member = tarfile.TarInfo(name)
                member.size = len(data)
                archive.addfile(member, io.BytesIO(data))
    payload = buffer.getvalue()
    with tarfile.open(fileobj=io.BytesIO(payload), mode="r:gz") as archive:
        require(len(archive.getmembers()) == len(files), "Wrong archive member count")
        for name, data in files.items():
            require(archive.extractfile(name).read() == data, f"Bad archive entry {name}")
    output.parent.mkdir(exist_ok=True)
    output.write_bytes(payload)
    print(output, hashlib.sha256(payload).hexdigest())


def build(files, info):
    output = ROOT / "Builds" / f"{info['name']}-{info['version']}.tgz"
    write_archive(output, {"package/" + name: data for name, data in files.items()})


def build_unitypackage(files, info, tag=None):
    version = info["version"]
    require(tag is None or tag == f"v{version}", "Git tag differs from package.json")
    output = ROOT / "Builds" / f"UnityEditorPlus-{version}.unitypackage"
    write_archive(output, unity_assets(files))
    notes = release_notes(files, info)
    git_url = installation_url(info)
    instructions = (
        "### Installation\n\n"
        "1. **Git (recommended)** — Add this URL in Unity Package Manager.\n\n"
        f"   ```text\n   {git_url}\n   ```\n\n"
        f"2. **Asset package** — Download `{output.name}` below and import it with "
        "**Assets → Import Package → Custom Package**.\n\n"
        "The Git URL tracks the default branch. To update an existing installation, "
        "add the same URL again in Package Manager.\n\n"
        "Choose one method. Open **Edit → Project Settings → Editor Plus** to configure the extension."
    )
    (output.parent / "release-notes.md").write_text(instructions + "\n\n" + notes + "\n", encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--staged", action="store_true", help="Verify the Git index matches the package")
    parser.add_argument("--build", action="store_true", help="Write a checked tarball under Builds/")
    parser.add_argument("--unitypackage", action="store_true", help="Build the Assets installer and release notes")
    parser.add_argument("--tag", help="Require the release tag to match the package version")
    args = parser.parse_args()
    try:
        package_files = collect_package()
        package_info = validate(package_files)
        if args.staged:
            check_index(package_files)
        print("Verified", len(package_files), "files for", package_info["name"], package_info["version"])
        if args.build:
            build(package_files, package_info)
        if args.unitypackage:
            build_unitypackage(package_files, package_info, args.tag)
    except subprocess.CalledProcessError as error:
        parser.error(error.output.decode(errors="replace") or str(error))
    except (KeyError, ValueError, OSError, tarfile.TarError) as error:
        parser.error(str(error))
