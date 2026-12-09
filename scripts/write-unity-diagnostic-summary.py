#!/usr/bin/env python3
"""Append a compact, already-redacted Unity diagnostic excerpt to the Actions job summary."""
from __future__ import annotations

import json
import os
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from unity_build_failure_diagnostics import failure_report

MAX_LOG_LINES = 100
MAX_TEST_FAILURES = 20
MAX_SUMMARY_CHARS = 14_000


def summarize(root: Path, heading: str) -> str:
    parts = [f"## {heading}", ""]
    outcome = root / "build-outcome.txt"
    if outcome.is_file():
        parts.extend([outcome.read_text(encoding="utf-8", errors="replace").strip(), ""])

    manifests = sorted(root.rglob("collection-manifest.json"))
    for manifest_path in manifests:
        try:
            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            continue
        found = ", ".join(manifest.get("found_categories", [])) or "none"
        missing = ", ".join(manifest.get("missing_categories", [])) or "none"
        parts.extend([
            "### Container log collection status",
            f"Found: {found}",
            f"Missing: {missing}",
            f"Copied bounded text logs: {len(manifest.get('copied_files', []))} "
            f"({manifest.get('copied_bytes', 0)} bytes).",
            "The GameCI services-config contents are intentionally withheld.",
            "",
        ])
        break

    extracted = failure_report(root, max_chars=7_000)
    if not extracted.startswith("No specific Unity Editor, Gradle, or APK-verification failure block"):
        parts.extend([
            "### Extracted Unity/Gradle/APK-verification failure block (redacted)",
            "```text",
            extracted,
            "```",
            "",
        ])
    else:
        parts.extend(["### Failure-block extraction", extracted, ""])

    failures: list[str] = []
    for xml_path in sorted(root.rglob("*.xml")):
        try:
            parsed = ET.parse(xml_path).getroot()
        except (ET.ParseError, OSError):
            continue
        for case in parsed.iter():
            if not case.tag.lower().endswith("test-case"):
                continue
            if case.attrib.get("result", "").lower() not in {"failed", "error"}:
                continue
            test_name = case.attrib.get("fullName") or case.attrib.get("fullname") or case.attrib.get("name", "Unnamed test")
            detail_node = next((node for node in case if node.tag.lower().endswith("failure")), None)
            detail = ""
            if detail_node is not None:
                detail = " ".join((detail_node.findtext("message") or "").split())
            failures.append(f"- `{test_name}`" + (f": {detail}" if detail else ""))
            if len(failures) >= MAX_TEST_FAILURES:
                failures.append("- Additional failures omitted; see the test-result artifact.")
                break
        if len(failures) >= MAX_TEST_FAILURES:
            break
    if failures:
        parts.extend(["### Failed Unity tests", *failures, ""])

    logs = sorted(root.rglob("*.log"))
    if logs:
        parts.append("### Redacted log tail (full log is in the workflow artifact)")
        for log_path in logs:
            try:
                lines = log_path.read_text(encoding="utf-8", errors="replace").splitlines()
            except OSError:
                continue
            parts.append(f"#### `{log_path.name}`")
            parts.extend("    " + line for line in lines[-MAX_LOG_LINES:])
            parts.append("")
    if not failures and not logs:
        parts.append("No Unity test-result XML or log file was generated.")
    text = "\n".join(parts)
    return text[:MAX_SUMMARY_CHARS]


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("usage: write-unity-diagnostic-summary.py DIRECTORY HEADING")
    summary_path = os.environ.get("GITHUB_STEP_SUMMARY")
    if not summary_path:
        raise SystemExit("GITHUB_STEP_SUMMARY is not available")
    path = Path(sys.argv[1])
    text = summarize(path, sys.argv[2])
    with Path(summary_path).open("a", encoding="utf-8") as stream:
        stream.write(text + "\n")
