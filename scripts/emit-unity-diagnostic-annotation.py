#!/usr/bin/env python3
"""Expose a compact, already-redacted Unity diagnostic through a GitHub check annotation."""
from __future__ import annotations

import base64
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

MAX_DIAGNOSTIC_BYTES = 12_000
MAX_LOG_LINES = 80


def diagnostic_text(root: Path) -> str:
    parts: list[str] = []
    for log_path in sorted(root.rglob("*.log")):
        try:
            lines = log_path.read_text(encoding="utf-8", errors="replace").splitlines()
        except OSError:
            continue
        parts.append(f"--- {log_path.name} (last {MAX_LOG_LINES} lines) ---")
        parts.extend(lines[-MAX_LOG_LINES:])

    for text_path in sorted(root.rglob("*.txt")):
        try:
            text = text_path.read_text(encoding="utf-8", errors="replace").strip()
        except OSError:
            continue
        if text:
            parts.append(f"--- {text_path.name} ---")
            parts.append(text)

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
            parts.append(f"FAILED TEST: {name}" + (f" — {message}" if message else ""))

    text = "\n".join(parts).strip() or "No Unity diagnostic output was generated."
    encoded = text.encode("utf-8", errors="replace")
    if len(encoded) > MAX_DIAGNOSTIC_BYTES:
        encoded = b"[Diagnostic excerpt truncated to fit the GitHub annotation. Full redacted files are in the workflow artifact.]\n" + encoded[-MAX_DIAGNOSTIC_BYTES:]
    return encoded.decode("utf-8", errors="replace")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("usage: emit-unity-diagnostic-annotation.py DIRECTORY HEADING")
    payload = base64.b64encode(diagnostic_text(Path(sys.argv[1])).encode("utf-8")).decode("ascii")
    # The underlying files have already been scrubbed. Base64 keeps the annotation
    # to one safe workflow-command line, without printing raw log text to Actions logs.
    print(f"::notice title={sys.argv[2]}::UNITY_DIAGNOSTIC_B64={payload}")
