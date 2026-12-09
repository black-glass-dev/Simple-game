#!/usr/bin/env python3
"""Emit a compact, redacted Unity/Gradle failure block as a check annotation."""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from unity_build_failure_diagnostics import failure_report

MAX_DIAGNOSTIC_BYTES = 2400
MAX_LOG_LINES = 80
HEAD_LOG_LINES = 12
TAIL_LOG_LINES = 15
DOCKER_PROGRESS = re.compile(
    r"^[0-9a-f]{12}: (?:Pulling fs layer|Waiting|Downloading|Verifying Checksum|Download complete|Pull complete|Already exists)$"
)
IMPORTANT_FAILURE = re.compile(
    r"(?i)(?:error CS\d+|FAILURE:|BuildFailedException|Gradle.*failed|error:|\[error\]|\berror\b|"
    r"\bfail(?:ed|ure)?\b|\bexception\b|\bfatal\b|aborting batchmode|scripts have compiler errors|exit code [1-9])"
)


def log_excerpt(lines: list[str]) -> list[str]:
    """Keep the legacy compact excerpt helper for regression testing/tools."""
    lines = [line for line in lines if not DOCKER_PROGRESS.match(line)]
    if len(lines) <= MAX_LOG_LINES:
        return lines
    selected = set(range(min(HEAD_LOG_LINES, len(lines))))
    selected.update(range(max(0, len(lines) - TAIL_LOG_LINES), len(lines)))
    failure_indexes = [i for i, line in enumerate(lines) if IMPORTANT_FAILURE.search(line)]
    for index in failure_indexes[-20:]:
        selected.update(range(max(0, index - 1), min(len(lines), index + 2)))
    if len(selected) > MAX_LOG_LINES:
        protected = set(range(min(HEAD_LOG_LINES, len(lines))))
        protected.update(range(max(0, len(lines) - TAIL_LOG_LINES), len(lines)))
        remaining = sorted(selected - protected)
        selected = protected | set(remaining[-(MAX_LOG_LINES - len(protected)):])
    output: list[str] = []
    previous = -1
    for index in sorted(selected):
        if previous >= 0 and index > previous + 1:
            output.append(f"... {index - previous - 1} other log lines omitted ...")
        output.append(lines[index])
        previous = index
    return output


def diagnostic_text(root: Path) -> str:
    """Return failure blocks first, plus collection status and outcome, within annotation limits."""
    sections: list[str] = []
    for manifest_path in sorted(root.rglob("collection-manifest.json")):
        try:
            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            continue
        sections.append(
            "Container log collection: found="
            + (", ".join(manifest.get("found_categories", [])) or "none")
            + "; missing="
            + (", ".join(manifest.get("missing_categories", [])) or "none")
            + ". services-config contents withheld."
        )
        break
    sections.append(failure_report(root, max_chars=MAX_DIAGNOSTIC_BYTES - 600))
    outcome = root / "build-outcome.txt"
    if outcome.is_file():
        try:
            sections.append(outcome.read_text(encoding="utf-8", errors="replace").strip()[:300])
        except OSError:
            pass
    text = "\n\n".join(section for section in sections if section)
    encoded = text.encode("utf-8", errors="replace")[:MAX_DIAGNOSTIC_BYTES]
    while encoded and (encoded[-1] & 0xC0) == 0x80:
        encoded = encoded[:-1]
    return encoded.decode("utf-8", errors="ignore")


def escape_property(value: str) -> str:
    return value.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A").replace(":", "%3A").replace(",", "%2C")


def escape_command_data(value: str) -> str:
    return value.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("usage: emit-unity-diagnostic-annotation.py DIRECTORY HEADING")
    message = diagnostic_text(Path(sys.argv[1]))
    print(f"::notice title={escape_property(sys.argv[2])}::{escape_command_data(message)}")
