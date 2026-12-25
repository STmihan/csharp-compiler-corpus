"""The list of failures that are known of the compiler under test, which that compiler keeps.

One failure a line, `FRAMEWORK PROFILE LIBRARY CHECK`; `#` begins a comment:

    net10 modern LiteNetLib verify    # a store through a pointer is one byte short
"""

from __future__ import annotations

import pathlib
import re

from .manifest import Library

# What a compiler under test can fail at, in the order it is checked:
#   compile  the library compiles
#   verify   the runtime accepts it as it does the one of `csc`
#   program  a program that uses it compiles, runs, and prints what it prints with `csc`
CHECKS = ("compile", "verify", "program")

FRAMEWORK = re.compile(r"net(\d+)")

# Framework, profile, library and check.
Failure = tuple[str, str, str, str]


def load(path: pathlib.Path, libraries: list[Library], profiles: tuple[str, ...]) -> set[Failure]:
    """The failures a file lists. An entry that cannot come up in any run is an error."""
    try:
        text = path.read_text(encoding="utf-8")
    except OSError as error:
        raise SystemExit(f"The list of known failures cannot be read: {error}")
    by_name = {library.name: library for library in libraries}
    found: set[Failure] = set()
    for number, line in enumerate(text.splitlines(), 1):
        entry = tuple(line.split("#", 1)[0].split())
        if not entry:
            continue
        problem = problem_of(entry, by_name, profiles) or ("it is there twice" if entry in found else "")
        if problem:
            raise SystemExit(f"{path}:{number}: `{' '.join(entry)}`: {problem}")
        found.add(entry)
    return found


def problem_of(entry: tuple[str, ...], libraries: dict[str, Library], profiles: tuple[str, ...]) -> str:
    """Why an entry cannot be right, or nothing."""
    if len(entry) != 4:
        return "an entry is FRAMEWORK PROFILE LIBRARY CHECK"
    framework, profile, name, check = entry
    major = FRAMEWORK.fullmatch(framework)
    if not major:
        return f"`{framework}` is no framework; one is called net10"
    if profile not in profiles:
        return f"no profile `{profile}`, only {', '.join(profiles)}"
    if name not in libraries:
        return f"no library `{name}`; see python corpus.py list"
    if check not in CHECKS:
        return f"no check `{check}`, only {', '.join(CHECKS)}"
    if int(major[1]) in libraries[name].skip_net:
        return f"{name} is not compiled for .NET {major[1]}"
    return ""
