#!/usr/bin/env python3
"""Collect bounded Unity/Gradle logs reachable through GameCI's Docker mounts."""
from __future__ import annotations

import json
import shutil
import sys
from pathlib import Path

MAX_FILES = 40
MAX_FILE_BYTES = 5 * 1024 * 1024
MAX_TOTAL_BYTES = 20 * 1024 * 1024
PROJECT_LOG_DIRS = (
    Path("Library/Bee"),
    Path("Temp/gradleOut"),
    Path("build/Android"),
)


def is_candidate(path: Path) -> bool:
    suffix = path.suffix.lower()
    if suffix == ".log":
        return True
    if suffix == ".txt":
        name = path.name.lower()
        return any(token in name for token in ("gradle", "build", "failure", "output"))
    return False


def collect(project_root: Path, destination: Path, home: Path | None = None) -> dict[str, object]:
    """Copy project logs and Editor.log; record config presence without its contents.

    GameCI CLI v0.1.77 mounts the runner's home at /root and the checkout at
    /github/workspace. Its Unity config is extracted under
    $HOME/.game-ci/assets/<content-hash>/unity-config and mounted read-only at
    /usr/share/unity3d/config. We inspect those host-side bind-mount sources;
    the config itself may contain a private licensing-server URL and is never
    copied to diagnostics.
    """
    project_root = project_root.resolve()
    destination.mkdir(parents=True, exist_ok=True)
    home = (home or Path.home()).resolve()
    copied_files: list[str] = []
    found_categories: set[str] = set()
    copied_bytes = 0

    def copy_text(source: Path, relative: Path, category: str) -> None:
        nonlocal copied_bytes
        if len(copied_files) >= MAX_FILES or not source.is_file():
            return
        try:
            size = source.stat().st_size
            if size > MAX_FILE_BYTES or copied_bytes + size > MAX_TOTAL_BYTES:
                return
            target = destination / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, target)
        except OSError:
            return
        copied_files.append(relative.as_posix())
        found_categories.add(category)
        copied_bytes += size

    # The checkout is bind-mounted as /github/workspace. Unity's -logFile is
    # explicitly directed to this file by run-unity-android-build.sh.
    workspace_editor_log = project_root / "artifacts/unity-build/unity-editor.log"
    copy_text(workspace_editor_log, Path("container-project/unity-editor.log"), "editor-log")
    editor_log = home / ".config/unity3d/Editor.log"
    copy_text(editor_log, Path("container-home/Editor.log"), "editor-log")
    if "editor-log" not in found_categories:
        editor_prev = home / ".config/unity3d/Editor-prev.log"
        copy_text(editor_prev, Path("container-home/Editor-prev.log"), "editor-log")

    # Unity writes Bee's backend log directly under Library/Bee (not only the
    # Android subdirectory). Include bounded text logs from the exact project
    # tree mounted at /github/workspace.
    for relative_dir in PROJECT_LOG_DIRS:
        source_dir = project_root / relative_dir
        if not source_dir.is_dir():
            continue
        for source in sorted(source_dir.rglob("*")):
            if len(copied_files) >= MAX_FILES or copied_bytes >= MAX_TOTAL_BYTES:
                break
            if source.is_file() and is_candidate(source):
                relative_source = source.relative_to(project_root)
                if relative_source.parts[0] == "Temp":
                    category = "gradle-logs"
                elif relative_source == Path("Library/Bee/bee_backend.log"):
                    category = "bee-backend"
                else:
                    category = "other-build-log"
                copy_text(source, Path("project") / relative_source, category)

    # EmbeddedAssets.cacheRoot() is $HOME/.game-ci/assets; Docker mounts the
    # selected dist/unity-config directory at /usr/share/unity3d/config.
    config_sources = sorted(home.glob(".game-ci/assets/*/unity-config/services-config.json"))
    if config_sources:
        found_categories.add("services-config")
        # Preserve evidence that the mounted file was found while withholding
        # its contents (which can contain private licensing endpoint details).
        config_note = destination / "container-paths/services-config.presence.txt"
        config_note.parent.mkdir(parents=True, exist_ok=True)
        config_note.write_text(
            "GameCI mounted /usr/share/unity3d/config/services-config.json; "
            "host bind-mount source found under $HOME/.game-ci/assets/<content-hash>/unity-config. "
            "Contents intentionally withheld.\n",
            encoding="utf-8",
        )

    missing = sorted({"editor-log", "services-config", "bee-backend", "gradle-logs"} - found_categories)

    manifest = {
        "collector": "GameCI CLI v0.1.77 bind-mount sources",
        "found_categories": sorted(found_categories),
        "missing_categories": missing,
        "copied_files": copied_files,
        "copied_bytes": copied_bytes,
        "services_config_contents_withheld": True,
    }
    (destination / "collection-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    return manifest


if __name__ == "__main__":
    if len(sys.argv) not in (3, 4):
        raise SystemExit("usage: collect-android-build-logs.py PROJECT_ROOT DESTINATION [CONTAINER_HOME]")
    manifest = collect(
        Path(sys.argv[1]),
        Path(sys.argv[2]),
        Path(sys.argv[3]) if len(sys.argv) == 4 else None,
    )
    print(
        "GameCI mounted-log collection: found=" + ",".join(manifest["found_categories"])
        + "; missing=" + (",".join(manifest["missing_categories"]) or "none")
        + f"; copied {len(manifest['copied_files'])} bounded text log(s) ({manifest['copied_bytes']} bytes)."
    )
