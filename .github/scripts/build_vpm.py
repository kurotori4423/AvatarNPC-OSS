"""検証済みのUnityアセットから配布ZIPとVPM一覧を生成する。"""

import argparse
import hashlib
import json
import os
import re
import subprocess
from datetime import date
from pathlib import Path, PurePosixPath
from tempfile import TemporaryDirectory
from urllib.parse import quote
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

PACKAGE_ROOT = Path(__file__).resolve().parents[2]
PACKAGE_ID = "com.kurotori.avatarnpc"
REPOSITORY = "https://github.com/kurotori4423/AvatarNPC-OSS"
LISTING_URL = "https://kurotori4423.github.io/AvatarNPC-OSS/index.json"

PACKAGE_DIRS = ("Runtime/", "Editor/", "Samples~/ShapellDemo/")
UNIMPORTED_DIRS = {"Samples~", "Samples~/ShapellDemo"}
ROOT_FILES = (
    "package.json",
    "version.txt",
    "README.md",
    "LICENSE.md",
    "Third Party Notices.md",
    "CHANGELOG.md",
)
REQUIRED = {
    *ROOT_FILES,
    *(path + ".meta" for path in ROOT_FILES),
    "Runtime.meta",
    "Editor.meta",
    "Runtime/AvatarNPC.Runtime.asmdef",
    "Runtime/AvatarNPC.Runtime.asset",
    "Editor/AvatarNPC.Editor.asmdef",
    "Editor/EasySetupTools/NPCEasySetupTool.cs",
    "Samples~/ShapellDemo/Scenes/ShapellDemo.unity",
    "Samples~/ShapellDemo/Scenes/ShapellDemo/NavMesh.asset",
    "Samples~/ShapellDemo/Models/Shapell/LICENSE.txt",
    "Samples~/ShapellDemo/Shaders/arktoon/LICENSE",
}
EXCLUDED_DIRS = {"assets", "library", "projectsettings", "test", "tests", "website~"}
EXCLUDED_NAMES = ("mixamo", "samplehuman", "notosans", "gridboxdefault", "serializedudonprograms")
SEMVER = re.compile(
    r"(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)"
    r"(?:-((?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)"
    r"(?:\.(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*))?"
    r"(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?"
)


def read_manifest(tag):
    """配布の基準となるバージョンを読み、表示用テキスト・変更履歴・タグと照合する。"""
    manifest = json.loads((PACKAGE_ROOT / "package.json").read_text(encoding="utf-8-sig"))
    version = manifest["version"]
    if manifest["name"] != PACKAGE_ID or not SEMVER.fullmatch(version):
        raise ValueError("Invalid package ID or SemVer in package.json")
    if not manifest["displayName"] or not manifest["author"]["name"] or not manifest["author"]["email"]:
        raise ValueError("VPM display name and author name/email are required")
    if (PACKAGE_ROOT / "version.txt").read_text(encoding="utf-8-sig").strip() != version:
        raise ValueError("version.txt does not match package.json")
    if tag is not None and tag != f"v{version}":
        raise ValueError(f"Git tag {tag!r} does not match v{version}")

    changelog = (PACKAGE_ROOT / "CHANGELOG.md").read_text(encoding="utf-8-sig")
    heading = re.search(rf"^## \[{re.escape(version)}\] - (\d{{4}}-\d{{2}}-\d{{2}})$", changelog, re.M)
    if not heading:
        raise ValueError(f"CHANGELOG.md must have a dated entry for {version}")
    date.fromisoformat(heading[1])
    return manifest


def package_paths(manifest):
    """Unityに渡す配布対象だけを選び、登録済みサンプルとメタファイルを確認する。"""
    tracked = subprocess.check_output(["git", "ls-files", "-z"], cwd=PACKAGE_ROOT)
    root_paths = {*(path + ".meta" for path in ROOT_FILES), *ROOT_FILES, "Runtime.meta", "Editor.meta"}
    archive_paths = {
        path for path in tracked.decode("utf-8").split("\0")
        if path in root_paths or path.startswith(PACKAGE_DIRS)
    }
    if missing := REQUIRED - archive_paths:
        raise ValueError(f"Required package files are missing: {', '.join(sorted(missing))}")

    sample_paths = {sample["path"] + "/" for sample in manifest.get("samples", [])}
    if sample_paths != {path for path in PACKAGE_DIRS if path.startswith("Samples~/")}:
        raise ValueError("package.json samples and the archive paths must agree")
    for name in sorted(archive_paths):
        path = PurePosixPath(name)
        tokens = tuple(part.lower() for part in path.parts)
        normalized = re.sub(r"[^a-z0-9]", "", name.lower())
        if (set(tokens) & EXCLUDED_DIRS or any(part.startswith(".") for part in tokens)
                or any(term in normalized for term in EXCLUDED_NAMES)):
            raise ValueError(f"Excluded asset found in an archive path: {name}")
        file_path = PACKAGE_ROOT / name
        if not file_path.is_file() or file_path.is_symlink() or not file_path.resolve().is_relative_to(PACKAGE_ROOT):
            raise ValueError(f"Package source is not a regular file in the checkout: {name}")
        if not name.endswith(".meta") and name + ".meta" not in archive_paths:
            raise ValueError(f"Unity .meta is missing from the archive: {name}")
        for parent in path.parents:
            directory = parent.as_posix()
            if directory != "." and directory not in UNIMPORTED_DIRS and directory + ".meta" not in archive_paths:
                raise ValueError(f"Unity folder .meta is missing from the archive: {directory}")
    return sorted(archive_paths)


def write_archive(destination, paths):
    """ZIP直下にpackage.jsonを置き、タイムスタンプとパーミッションを揃える。"""
    with ZipFile(destination, "w") as archive:
        for relative in paths:
            info = ZipInfo(relative)
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            archive.writestr(info, (PACKAGE_ROOT / relative).read_bytes(), ZIP_DEFLATED, 6)

    with ZipFile(destination) as archive:
        if archive.namelist() != paths or archive.testzip() is not None:
            raise ValueError("Generated ZIP failed integrity checks")

    with destination.open("rb") as file:
        return hashlib.file_digest(file, "sha256").hexdigest()


def write_listing(destination, manifest, archive_name, digest, previous_path):
    """ReleaseのアセットURLとZIPのSHA-256を対象バージョンの一覧に追加する。"""
    author_name = manifest["author"]["name"]
    previous = {"packages": {}} if previous_path is None else json.loads(
        previous_path.read_text(encoding="utf-8-sig")
    )
    if previous_path is not None and (previous.get("id") != PACKAGE_ID or previous.get("url") != LISTING_URL):
        raise ValueError("The previous listing belongs to a different VPM repository")

    version = manifest["version"]
    tag = quote(f"v{version}", safe="")
    packages = previous["packages"]
    versions = packages.setdefault(PACKAGE_ID, {"versions": {}})["versions"]
    entry = {
        **manifest,
        "url": f"{REPOSITORY}/releases/download/{tag}/{quote(archive_name, safe='')}",
        "zipSHA256": digest,
        "changelogUrl": f"{REPOSITORY}/blob/{tag}/CHANGELOG.md",
    }
    if version in versions and versions[version] != entry:
        raise ValueError(f"Package {version} already exists in the listing with different metadata or SHA-256")
    versions[version] = entry

    listing = {
        "name": manifest["displayName"],
        "id": PACKAGE_ID,
        "author": author_name,
        "url": LISTING_URL,
        "packages": packages,
    }
    destination.write_text(json.dumps(listing, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")


def main():
    """同じコマンドでローカルとCIの候補を生成する。"""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=PACKAGE_ROOT / "dist~")
    parser.add_argument("--tag", default=os.environ.get("GITHUB_REF_NAME") if os.environ.get("GITHUB_REF_TYPE") == "tag" else None)
    parser.add_argument("--previous-listing", type=Path)
    args = parser.parse_args()

    manifest = read_manifest(args.tag)
    paths = package_paths(manifest)
    archive_name = f"{PACKAGE_ID}-{manifest['version']}.zip"
    args.output.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=args.output) as directory:
        staging = Path(directory)
        digest = write_archive(staging / archive_name, paths)
        write_listing(staging / "index.json", manifest, archive_name, digest, args.previous_listing)
        for name in (archive_name, "index.json"):
            (staging / name).replace(args.output / name)
    print(f"{archive_name}: {len(paths)} files, SHA-256 {digest}")
    print(f"VPM listing: {args.output / 'index.json'}")


if __name__ == "__main__":
    try:
        main()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as error:
        raise SystemExit(str(error)) from error
