#!/usr/bin/env python3
"""Copy likely Unity/Gradle text logs into the diagnostics tree for redaction."""
from __future__ import annotations

import shutil
import sys
from pathlib import Path

MAX_FILES = 40
MAX_FILE_BYTES = 5 * 1024 * 1024
MAX_TOTAL_BYTES = 20 * 1024 * 1024
SOURCE_DIRS = (
    Path("Library/Bee/Android"),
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


def collect(project_root: Path, destination: Path) -> int:
    destination.mkdir(parents=True, exist_ok=True)
    copied = 0
    total_bytes = 0
    for relative in SOURCE_DIRS:
        source_root = project_root / relative
        if not source_root.is_dir():
            continue
        for source in sorted(source_root.rglob("*")):
            if copied >= MAX_FILES or total_bytes >= MAX_TOTAL_BYTES:
                return copied
            if not source.is_file() or not is_candidate(source):
                continue
            try:
                source_size = source.stat().st_size
                if source_size > MAX_FILE_BYTES or total_bytes + source_size > MAX_TOTAL_BYTES:
                    continue
                subpath = source.relative_to(project_root)
                target = destination / subpath
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(source, target)
                copied += 1
                total_bytes += source_size
            except OSError:
                continue
    return copied


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("usage: collect-android-build-logs.py PROJECT_ROOT DESTINATION")
    count = collect(Path(sys.argv[1]), Path(sys.argv[2]))
    print(f"Collected {count} Unity/Gradle text log file(s) for redaction and failure extraction.")
