"""Extract concise Unity, Gradle, and APK-verification failures from redacted logs."""
from __future__ import annotations

import re
from pathlib import Path

MAX_BLOCK_CHARS = 4_000
MAX_REPORT_CHARS = 10_000
MAX_LINES_PER_BLOCK = 36

GRADLE_HEADER = re.compile(r"(?i)^\s*FAILURE:\s+Build (?:failed|completed with an exception)")
WHAT_WENT_WRONG = re.compile(r"(?i)^\s*\* What went wrong:")
GRADLE_TASK = re.compile(r"(?i)(?:Execution failed for task|> Task .*(?:FAILED|failed))")
GRADLE_HEADING = re.compile(r"^\s*\* (?:Try|Exception is|Get more help):")
APK_VERIFY_ERROR = re.compile(
    r"(?:^\s*\[ERROR\]|APK verification failed|apksigner verify failed|"
    r"aapt (?:could not|dump .* failed)|Expected (?:minSdk|targetSdk|package)|"
    r"APK is missing or empty)",
    re.IGNORECASE | re.MULTILINE,
)
UNITY_ERROR = re.compile(
    r"(?i)(?:error CS\d+|^\s*\[ERROR\]|\b(?:UnityException|BuildFailedException|"
    r"CommandInvokationFailure|InvalidOperationException)\b|\bException:\s|"
    r"Error building Player|Build completed with a result of Failed|"
    r"Scripts have compiler errors|Aborting batchmode due to failure)"
)
NON_FATAL_NOISE = re.compile(
    r"(?i)(?:xkbcomp.*not fatal|errors from xkbcomp are not fatal|"
    r"(?:ULF|license).*(?:return|cleanup).*(?:not found|unavailable|error))"
)


def _clip_line(line: str, limit: int = 700) -> str:
    line = line.rstrip()
    return line if len(line) <= limit else line[:limit] + " …[line clipped]"


def _block(lines: list[str], start: int, count: int, *, before: int = 0) -> list[str]:
    """Take a bounded block around a diagnostic marker, stopping at section ends."""
    first = max(0, start - before)
    last = min(len(lines), start + count)
    result: list[str] = []
    blank_count = 0
    for index in range(first, last):
        line = lines[index]
        if index > start and GRADLE_HEADING.match(line):
            break
        if index > start and line.strip() == "":
            blank_count += 1
            if blank_count >= 2:
                break
        else:
            blank_count = 0
        result.append(_clip_line(line))
    return result


def failure_blocks(root: Path) -> list[str]:
    """Return actual Gradle/Unity failure blocks from already-redacted text logs."""
    gradle_blocks: list[str] = []
    verification_blocks: list[str] = []
    unity_blocks: list[str] = []
    seen: set[str] = set()

    paths = sorted(
        path for path in root.rglob("*")
        if path.is_file() and (
            path.suffix.lower() == ".log"
            or (path.suffix.lower() == ".txt" and "gradle" in path.name.lower())
        )
    )
    for path in paths:
        try:
            lines = path.read_text(encoding="utf-8", errors="replace").splitlines()
        except OSError:
            continue
        if not lines:
            continue
        relative_name = path.relative_to(root).as_posix()

        def add(kind: str, selected: list[str]) -> None:
            selected = [line for line in selected if line.strip() and not NON_FATAL_NOISE.search(line)]
            if not selected:
                return
            content = "\n".join(selected)
            key = re.sub(r"\s+", " ", content).strip()
            if key in seen:
                return
            seen.add(key)
            label = f"--- {kind} in {relative_name} ---"
            block_text = label + "\n" + content
            if kind.startswith("Gradle"):
                gradle_blocks.append(block_text[:MAX_BLOCK_CHARS])
            elif kind.startswith("APK verification"):
                verification_blocks.append(block_text[:MAX_BLOCK_CHARS])
            else:
                unity_blocks.append(block_text[:MAX_BLOCK_CHARS])

        if path.name == "apk-verification.log":
            for index, line in enumerate(lines):
                if APK_VERIFY_ERROR.search(line):
                    add("APK verification failure", _block(lines, index, 10, before=1))
            continue

        # Capture Gradle's complete failure explanation, including the failing task
        # and the lines under '* What went wrong:', not just the generic exit code.
        for index, line in enumerate(lines):
            if GRADLE_HEADER.match(line):
                add("Gradle failure block", _block(lines, index, MAX_LINES_PER_BLOCK))
            elif WHAT_WENT_WRONG.match(line):
                add("Gradle What went wrong block", _block(lines, index, MAX_LINES_PER_BLOCK))
            elif GRADLE_TASK.search(line):
                add("Gradle failing task", _block(lines, index, 10, before=2))

        for index, line in enumerate(lines):
            if UNITY_ERROR.search(line) and not NON_FATAL_NOISE.search(line):
                add("Unity Editor error/exception", _block(lines, index, 5, before=2))

    return gradle_blocks + verification_blocks + unity_blocks


def failure_report(root: Path, max_chars: int = MAX_REPORT_CHARS) -> str:
    """Format extracted failure blocks, with a bounded fallback if no block exists."""
    blocks = failure_blocks(root)
    if not blocks:
        return "No specific Unity Editor, Gradle, or APK-verification failure block was found in the captured redacted logs."
    report = "\n\n".join(blocks)
    if len(report) > max_chars:
        report = report[:max_chars].rsplit("\n", 1)[0] + "\n[Failure report clipped; full redacted logs remain in the workflow artifact.]"
    return report
