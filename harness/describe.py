"""Writes LIBRARIES.md, which says of each library what it is, why it is here and whose it is."""

from __future__ import annotations

import re
import subprocess

from .manifest import MANIFEST, ROOT, Library

PAGE = ROOT / "LIBRARIES.md"
COMMAND = "python corpus.py describe"

HEADER = f"""\
<!-- Written by `{COMMAND}` from {MANIFEST.name}. Change that, and run it again. -->

# The libraries

Each is a submodule at the commit named here, except the ones written for this corpus. The license is the
library's main one; its file also names what a library borrowed under others.

| Library | What it is | License | Commit |
|---|---|---|---|
"""


def page(libraries: list[Library]) -> str:
    """The whole page, from the manifest and from what Git knows of the submodules."""
    commits = pinned_commits()
    rows = "".join(row(library, commits) for library in libraries)
    return HEADER + rows + "\n## Why each is here\n" + "".join(section(library) for library in libraries)


def row(library: Library, commits: dict[str, str]) -> str:
    name = f"[{library.name}](#{anchor(library.name)})"
    if not library.is_submodule:
        return f"| {name} | {library.about} | [{library.license}]({library.license_file}) | [here]({library.path}) |\n"
    url, commit = repository(library), commits[library.path]
    license_link = f"[{library.license}]({url}/blob/{commit}/{library.license_file})"
    return f"| {name} | {library.about} | {license_link} | [`{commit[:7]}`]({url}/tree/{commit}) |\n"


def section(library: Library) -> str:
    notes = []
    if library.large:
        notes.append("Large: run only when it is named, or with `--all`.")
    if library.skip_net:
        notes.append(f"Not compiled for .NET {' and '.join(map(str, library.skip_net))}.")
    for profile, reason in library.skip_profile.items():
        notes.append(f"Left out of the profile `{profile}`: {reason}.")
    link = f"[{repository(library).removeprefix('https://')}]({repository(library)})\n\n" if library.is_submodule else ""
    about = f"\n### {library.name}\n\n{link}{library.why.strip()}\n"
    return about + (f"\n{' '.join(notes)}\n" if notes else "")


def anchor(heading: str) -> str:
    """The anchor GitHub gives a heading."""
    return re.sub(r"[^\w\- ]", "", heading.lower()).replace(" ", "-")


def repository(library: Library) -> str:
    return git("config", "--file", ".gitmodules", f"submodule.{library.path}.url").strip().removesuffix(".git")


def pinned_commits() -> dict[str, str]:
    """The commit of every submodule, whether it is downloaded or not."""
    found = {}
    for line in git("ls-files", "--stage").splitlines():
        entry, path = line.split("\t", 1)
        mode, commit, _ = entry.split()
        if mode == "160000":
            found[path] = commit
    return found


def git(*arguments: str) -> str:
    return subprocess.run(
        ["git", "-C", str(ROOT), *arguments], capture_output=True, text=True, encoding="utf-8", check=True,
    ).stdout


def write(libraries: list[Library]) -> int:
    PAGE.write_text(page(libraries), encoding="utf-8", newline="\n")
    print(f"Wrote {PAGE.name}")
    return 0


def check(libraries: list[Library]) -> int:
    """Whether the page is what would be written now."""
    if PAGE.exists() and PAGE.read_text(encoding="utf-8") == page(libraries):
        print(f"{PAGE.name} is up to date")
        return 0
    print(f"{PAGE.name} does not match {MANIFEST.name} or the submodules. Run: {COMMAND}")
    return 1
