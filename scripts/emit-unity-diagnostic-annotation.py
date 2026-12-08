#!/usr/bin/env python3
"""Expose compact, already-redacted Unity diagnostics through a GitHub check annotation."""
from __future__ import annotations

import base64
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

# GitHub truncates annotation messages at about 4 KB. Keep the encoded payload
# below that limit so actual compiler/Gradle failures survive in the check UI.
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

FATAL_FAILURE = re.compile(
    r"(?i)(?:error CS\d+|\bfatal\b|\berror:\s|FAILURE:|BuildFailedException|"
    r"(?:Gradle|Android|IL2CPP).*(?:failed|error|exception)|Execution failed for task|"
    r"Build completed with a result of Failed|Error building Player|failed to build|"
    r"aborting batchmode due to failure|scripts have compiler errors|build command exited with code [1-9]|"
    r"Process completed with exit code [1-9])"
)


def log_excerpt(lines: list[str]) -> list[str]:
    """Remove Docker pull chatter and preserve startup, failures, and final lines."""
    lines = [line for line in lines if not DOCKER_PROGRESS.match(line)]
    if len(lines) <= MAX_LOG_LINES:
        return lines

    selected = set(range(min(HEAD_LOG_LINES, len(lines))))
    selected.update(range(max(0, len(lines) - TAIL_LOG_LINES), len(lines)))
    failure_indexes = [i for i, line in enumerate(lines) if IMPORTANT_FAILURE.search(line)]
    # Keep neighborhoods around the most recent/high-signal errors, which tend
    # to contain Unity's actual failure reason after a verbose container run.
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
    """Prioritize fatal build errors, then clip to the annotation-safe size."""
    fatal_parts: list[str] = []
    other_failure_parts: list[str] = []
    tail_parts: list[str] = []
    for log_path in sorted(root.rglob("*.log")):
        try:
            lines = [line for line in log_path.read_text(encoding="utf-8", errors="replace").splitlines()
                     if not DOCKER_PROGRESS.match(line)]
        except OSError:
            continue
        if not lines:
            continue
        fatal_indexes = [i for i, line in enumerate(lines) if FATAL_FAILURE.search(line)]
        if fatal_indexes:
            excerpt = [lines[i][:500] for i in fatal_indexes[-8:]]
            fatal_parts.append(f"--- {log_path.name}: high-signal failure lines ---\n" + "\n".join(excerpt))
        else:
            failure_indexes = [i for i, line in enumerate(lines)
                               if IMPORTANT_FAILURE.search(line) and "warning:" not in line.lower()]
            if failure_indexes:
                excerpt = [lines[i][:500] for i in failure_indexes[-4:]]
                other_failure_parts.append(f"--- {log_path.name}: failure excerpt ---\n" + "\n".join(excerpt))
        # Keep a small tail from the runner/editor logs for exit status context.
        tail_parts.append(f"--- {log_path.name}: final lines ---\n" + "\n".join(line[:300] for line in lines[-4:]))

    detail_parts: list[str] = []
    for text_path in sorted(root.rglob("*.txt")):
        try:
            text = text_path.read_text(encoding="utf-8", errors="replace").strip()
        except OSError:
            continue
        if text:
            detail_parts.append(f"--- {text_path.name} ---\n{text[:500]}")

    for xml_path in sorted(root.rglob("*.xml")):
        try:
            report = ET.parse(xml_path).getroot()
        except (ET.ParseError, OSError):
            continue
        for case in report.iter():
            if not case.tag.lower().endswith("test-case"):
                continue
            if case.attrib.get("result", "").lower() not in {"failed", "error"}:
                continue
            name = case.attrib.get("fullName") or case.attrib.get("fullname") or case.attrib.get("name", "Unnamed test")
            failure = next((node for node in case if node.tag.lower().endswith("failure")), None)
            message = " ".join(((failure.findtext("message") if failure is not None else "") or "").split())
            detail_parts.append(f"FAILED TEST: {name}" + (f" — {message}" if message else ""))

    parts = fatal_parts + other_failure_parts + detail_parts + tail_parts
    text = "\n".join(parts).strip() or "No Unity diagnostic output was generated."
    encoded = text.encode("utf-8", errors="replace")
    if len(encoded) > MAX_DIAGNOSTIC_BYTES:
        # Fatal lines and outcomes lead the text, ahead of compiler warnings and
        # verbose startup/license chatter, so clipping retains the actual cause.
        encoded = encoded[:MAX_DIAGNOSTIC_BYTES]
        while encoded and (encoded[-1] & 0xC0) == 0x80:
            encoded = encoded[:-1]
        text = encoded.decode("utf-8", errors="ignore") + "\n[Diagnostic excerpt clipped to fit the GitHub annotation.]"
    return text


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("usage: emit-unity-diagnostic-annotation.py DIRECTORY HEADING")
    payload = base64.b64encode(diagnostic_text(Path(sys.argv[1])).encode("utf-8")).decode("ascii")
    # The underlying files have already been scrubbed. Base64 keeps the annotation
    # to one safe workflow-command line, without printing raw log text to Actions logs.
    print(f"::notice title={sys.argv[2]}::UNITY_DIAGNOSTIC_B64={payload}")
