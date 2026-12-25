#!/usr/bin/env python3
"""Runs Rustlyn (https://github.com/stasiandr/rustlyn) the way `csc` is run.

    python corpus.py run -- python adapters/rustlyn.py PATH_TO_RUSTLYN

It needs the example programs of a release build:

    cargo build --release -p rustlyn-semantics --example bind -p rustlyn-emit --example assemble --example build

A library is bound for its errors and then assembled; a body replaced with a stub counts as an error.

Every option is passed on, or is in IGNORED with the reason why it is not. Any other is an error: an option
that got lost would make two compilations look alike that are not.
"""

import dataclasses
import os
import pathlib
import subprocess
import sys
import tempfile

SUFFIX = ".exe" if os.name == "nt" else ""

# Options of `csc` that are on or off, and what Rustlyn calls them.
SWITCHES = {"checked": "--checked", "optimize": "--optimize", "unsafe": "--unsafe"}
# Options that have a value.
VALUES = {"langversion": "--langversion", "nullable": "--nullable"}
# Options that have a list, and what stands between its items.
LISTS = {"define": ("--define", ";"), "nowarn": ("--nowarn", ",")}
# `/nullable+` and `/nullable-` are short for these.
NULLABLE_SWITCH = {"+": "enable", "-": "disable"}
# What Rustlyn has no option for.
IGNORED = {
    "debug": "it writes no debug information",
    "deterministic": "the same input always gives the same assembly",
    "noconfig": "it reads no default response file",
    "nologo": "it prints no banner",
    "nostdlib": "it references only what it is given",
}
TARGETS = ("exe", "library")


class UsageError(Exception):
    """Options this adapter cannot pass on."""


@dataclasses.dataclass
class Request:
    """What `csc` was asked for."""

    target: str
    out: pathlib.Path
    references: list[pathlib.Path]
    sources: list[str]
    # The other options, as Rustlyn takes them.
    options: list[str]


def main() -> int:
    # What reads this expects UTF-8, whatever the console is set to.
    sys.stdout.reconfigure(encoding="utf-8")
    examples = pathlib.Path(sys.argv[1]) / "target" / "release" / "examples"
    bind, assemble, build = (examples / f"{name}{SUFFIX}" for name in ("bind", "assemble", "build"))
    for program in (bind, assemble, build):
        if not program.exists():
            print(f"error: no {program}; see the top of {__file__}")
            return 1
    try:
        request = parse(expand(sys.argv[2:]))
    except UsageError as error:
        print(f"error: {error}")
        return 1
    return (build_program(build, request) if request.target == "exe" else build_library(bind, assemble, request))


def expand(arguments: list[str]) -> list[str]:
    """The arguments, with the lines of a response file in its place."""
    lines = []
    for argument in arguments:
        if argument.startswith("@"):
            lines += pathlib.Path(argument[1:]).read_text(encoding="utf-8").splitlines()
        else:
            lines.append(argument)
    return [line for line in lines if line.strip()]


def parse(arguments: list[str]) -> Request:
    given: dict[str, str] = {}
    lists: dict[str, list[str]] = {name: [] for name in LISTS}
    references: list[pathlib.Path] = []
    sources: list[str] = []
    for argument in arguments:
        if argument.startswith('"'):
            sources.append(argument.strip('"'))
            continue
        if not argument.startswith("/"):
            raise UsageError(f"`{argument}` is neither an option nor a file in quotes")
        name, colon, value = argument[1:].partition(":")
        value = value.strip('"')
        if not colon and name[-1:] in ("+", "-"):
            name, value = name[:-1], name[-1]
        if name == "r":
            references.append(pathlib.Path(value))
        elif name in LISTS:
            lists[name] += filter(None, value.split(LISTS[name][1]))
        elif name in SWITCHES and value not in ("", "+", "-"):
            raise UsageError(f"`{argument}` can only be on or off")
        elif name in SWITCHES or name in VALUES or name in ("target", "out"):
            given[name] = value
        elif name not in IGNORED:
            raise UsageError(f"adapters/rustlyn.py does not know the option `{argument}`")

    for name in ("target", "out"):
        if name not in given:
            raise UsageError(f"no `/{name}`")
    if given["target"] not in TARGETS:
        raise UsageError(f"Rustlyn makes no `/target:{given['target']}`, only {' and '.join(TARGETS)}")
    if not references or not sources:
        raise UsageError("no references or no files")
    options = [flag for name, flag in SWITCHES.items() if given.get(name, "-") != "-"]
    for name, flag in VALUES.items():
        if name in given:
            value = given[name]
            options += [flag, NULLABLE_SWITCH.get(value or "+", value) if name == "nullable" else value]
    for name, (flag, separator) in LISTS.items():
        if lists[name]:
            options += [flag, separator.join(lists[name])]
    return Request(given["target"], pathlib.Path(given["out"]), references, sources, options)


def build_program(build: pathlib.Path, request: Request) -> int:
    framework, others = split_references(request.references)
    extra = [part for path in others for part in ("--reference", path)]
    extra += [part for path in request.sources[1:] for part in ("--source", path)]
    # It calls the assembly what the first source file is called.
    source = request.out.with_suffix(".cs")
    source.write_bytes(pathlib.Path(request.sources[0]).read_bytes())
    built = call([build, source, request.out.parent, "--references", framework, *request.options, *extra])
    print(built.stdout + built.stderr)
    return built.returncode


def build_library(bind: pathlib.Path, assemble: pathlib.Path, request: Request) -> int:
    framework, others = split_references(request.references)
    out = request.out
    with tempfile.TemporaryDirectory() as folder:
        if others:
            for path in [*framework.glob("*.dll"), *others]:
                link(path, pathlib.Path(folder) / path.name)
            framework = pathlib.Path(folder)
        files = "\n".join(request.sources) + "\n"
        dump = out.with_suffix(".bind.txt")
        bound = call([bind, framework, *request.options, "--dump", dump], files)
        if bound.returncode != 0 or not dump.exists():
            print(f"error: bind ended with {bound.returncode}\n{bound.stderr}")
            return 1
        found = [line.split("\t", 1)[-1] for line in dump.read_text(encoding="utf-8").splitlines()]
        errors = [line for line in found if ": error " in line]
        print("\n".join(errors))

        assembled = call([assemble, framework, out, *request.options], files)
        print(assembled.stdout + assembled.stderr)
        stubs = out.with_suffix(".stubs.txt")
        stubbed = [line for line in stubs.read_text(encoding="utf-8").splitlines() if line.strip()] if stubs.exists() else []
        for line in stubbed:
            print(f"error: replaced with a stub: {line}")
        return 1 if errors or stubbed else assembled.returncode


def split_references(references: list[pathlib.Path]) -> tuple[pathlib.Path, list[pathlib.Path]]:
    """Rustlyn takes a folder of references, and files beside it. The folder is the framework's."""
    framework = references[0].parent
    return framework, [path for path in references if path.parent != framework]


def call(command: list, text: str | None = None) -> subprocess.CompletedProcess:
    return subprocess.run(
        [str(part) for part in command], input=text, capture_output=True, text=True, encoding="utf-8", errors="replace",
    )


def link(source: pathlib.Path, target: pathlib.Path) -> None:
    """The same file under another name, or a copy of it where the disks differ."""
    try:
        os.link(source, target)
    except OSError:
        target.write_bytes(source.read_bytes())


if __name__ == "__main__":
    raise SystemExit(main())
