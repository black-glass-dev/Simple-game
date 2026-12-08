#!/usr/bin/env python3
"""Scrub Unity credential values from diagnostics before upload or annotation."""
from __future__ import annotations

import os
import re
import sys
from pathlib import Path

SENSITIVE_SUFFIXES = {".ulf", ".keystore", ".jks", ".p12", ".pfx", ".p8"}
SECRET_NAMES = ("UNITY_EMAIL", "UNITY_PASSWORD", "UNITY_SERIAL", "UNITY_LICENSE")


def scrub(data: bytes, secrets: list[bytes]) -> bytes:
    for secret in secrets:
        data = data.replace(secret, b"[REDACTED]")

    # The licensing client can echo an @response-file error derived from an
    # argument value even when GitHub masks the complete secret. Hide the full
    # parser error line and every credential argument, not just exact values.
    data = re.sub(
        rb"(?im)^.*one or more errors occurred while parsing the command line arguments.*$",
        b"Unity licensing client failed to parse activation arguments; credential details redacted.",
        data,
    )
    data = re.sub(
        rb"(?i)(--(?:username|password)(?:=|\s+))\S+",
        lambda match: match.group(1) + b"[REDACTED]",
        data,
    )
    data = re.sub(
        rb"(?i)(response file not found\s+)[\"'][^\"']*[\"']",
        lambda match: match.group(1) + b"'[REDACTED]'",
        data,
    )
    data = re.sub(
        rb"(?im)^.*access token.*$",
        b"Unity licensing access-token event redacted.",
        data,
    )
    data = re.sub(
        rb"(?i)(?:Session Id|Correlation Id|External correlation Id|Machine Id):\s*[^,\r\n]+",
        lambda match: match.group(0).split(b":", 1)[0] + b": [REDACTED]",
        data,
    )
    return data


def redact_tree(root: Path, log_source: Path | None = None, log_destination: Path | None = None) -> None:
    root.mkdir(parents=True, exist_ok=True)
    secrets = [
        os.environ[name].encode("utf-8")
        for name in SECRET_NAMES
        if os.environ.get(name)
    ]

    if log_destination is not None:
        if log_source is not None and log_source.is_file():
            log_destination.write_bytes(scrub(log_source.read_bytes(), secrets))
        else:
            log_destination.write_text(
                "No GameCI output was captured before the test step stopped.\n",
                encoding="utf-8",
            )

    redacted = 0
    removed = 0
    for path in root.rglob("*"):
        if not path.is_file():
            continue
        if path.suffix.lower() in SENSITIVE_SUFFIXES:
            path.unlink()
            removed += 1
            continue
        if log_destination is not None and path == log_destination:
            continue
        path.write_bytes(scrub(path.read_bytes(), secrets))
        redacted += 1
    print(f"Sanitized {redacted} Unity diagnostic file(s); removed {removed} credential-file candidate(s).")


if __name__ == "__main__":
    if len(sys.argv) not in (2, 4):
        raise SystemExit("usage: redact-unity-artifacts.py DIRECTORY [LOG_SOURCE LOG_DESTINATION]")
    root = Path(sys.argv[1])
    source = Path(sys.argv[2]) if len(sys.argv) == 4 else None
    destination = Path(sys.argv[3]) if len(sys.argv) == 4 else None
    if destination is not None:
        destination.parent.mkdir(parents=True, exist_ok=True)
    redact_tree(root, source, destination)
