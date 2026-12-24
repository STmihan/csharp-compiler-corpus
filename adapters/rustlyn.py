#!/usr/bin/env python3
"""Runs Rustlyn (https://github.com/stasiandr/rustlyn) the way `csc` is run.

    python corpus.py run -- python adapters/rustlyn.py PATH_TO_RUSTLYN

It needs the example programs of a release build:

    cargo build --release -p rustlyn-semantics --example bind -p rustlyn-emit --example assemble --example build

A library is bound for its errors and then assembled; a body replaced with a stub counts as an error.
"""

import os
import pathlib
import subprocess
import sys
import tempfile

SUFFIX = ".exe" if os.name == "nt" else ""


def main() -> int:
    # What reads this expects UTF-8, whatever the console is set to.
    sys.stdout.reconfigure(encoding="utf-8")
    examples = pathlib.Path(sys.argv[1]) / "target" / "release" / "examples"
    bind, assemble, build = (examples / f"{name}{SUFFIX}" for name in ("bind", "assemble", "build"))
    for program in (bind, assemble, build):
        if not program.exists():
            print(f"error: no {program}; see the top of {__file__}")
            return 1

    response = next(argument[1:] for argument in sys.argv[2:] if argument.startswith("@"))
    options: dict[str, str] = {}
    references: list[pathlib.Path] = []
    sources: list[str] = []
    for line in pathlib.Path(response).read_text(encoding="utf-8").splitlines():
        if line.startswith("/r:"):
            references.append(pathlib.Path(line[3:].strip('"')))
        elif line.startswith('"'):
            sources.append(line.strip('"'))
        elif line.startswith("/"):
            name, _, value = line[1:].partition(":")
            options[name] = value.strip('"')
    out = pathlib.Path(options["out"])
    # Rustlyn takes a folder of references, and files beside it. The folder is the framework's.
    framework = references[0].parent
    others = [path for path in references if path.parent != framework]
    defines = ["--define", options.get("define", "")]

    if options["target"] == "exe":
        extra = [part for path in others for part in ("--reference", str(path))]
        # It calls the assembly what the source file is called.
        source = out.with_suffix(".cs")
        source.write_bytes(pathlib.Path(sources[0]).read_bytes())
        built = call([build, source, out.parent, "--references", framework, "--unsafe", *defines, *extra])
        print(built.stdout + built.stderr)
        return built.returncode

    with tempfile.TemporaryDirectory() as folder:
        if others:
            for path in [*framework.glob("*.dll"), *others]:
                link(path, pathlib.Path(folder) / path.name)
            framework = pathlib.Path(folder)
        files = "\n".join(sources) + "\n"
        dump = out.with_suffix(".bind.txt")
        bound = call([bind, framework, *defines, "--nowarn", options.get("nowarn", ""), "--dump", dump], files)
        if bound.returncode != 0 or not dump.exists():
            print(f"error: bind ended with {bound.returncode}\n{bound.stderr}")
            return 1
        found = [line.split("\t", 1)[-1] for line in dump.read_text(encoding="utf-8").splitlines()]
        errors = [line for line in found if ": error " in line]
        print("\n".join(errors))

        assembled = call([assemble, framework, out, *defines], files)
        print(assembled.stdout + assembled.stderr)
        stubs = out.with_suffix(".stubs.txt")
        stubbed = [line for line in stubs.read_text(encoding="utf-8").splitlines() if line.strip()] if stubs.exists() else []
        for line in stubbed:
            print(f"error: replaced with a stub: {line}")
        return 1 if errors or stubbed else assembled.returncode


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
