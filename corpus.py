#!/usr/bin/env python3
"""Compiles a corpus of real C# with a compiler, and compares what comes out with what `csc` makes.

    python corpus.py list
    python corpus.py describe [--check]                   write LIBRARIES.md, or see that it is up to date
    python corpus.py run                                  check the corpus with csc alone
    python corpus.py run [options] -- COMPILER [ARG...]   check a compiler

COMPILER is started as `csc` is, `COMPILER ARG... /noconfig @options.rsp`. See README.md.
"""

from __future__ import annotations

import argparse
import concurrent.futures
import json
import pathlib
import re
import shutil
import sys
import threading

from harness import describe, dotnet, manifest, sources
from harness.dotnet import RUN_TIMEOUT_SECS, Framework, Result
from harness.manifest import ROOT, Library

OUT = ROOT / "out"
REPORT = ROOT / "reports" / "latest.json"
# Large libraries take several gigabytes each.
DEFAULT_JOBS = 4

ERROR = re.compile(r"(?m)^.*\berror\b.*$", re.IGNORECASE)

COMMON_OPTIONS = ["/nologo", "/nostdlib+", "/unsafe+", "/langversion:preview"]
LIBRARY_OPTIONS = [*COMMON_OPTIONS, "/target:library", "/optimize-", "/debug-", "/deterministic+", "/nullable:annotations"]
PROGRAM_OPTIONS = [*COMMON_OPTIONS, "/target:exe"]


def compile_to(
    compiler: list[str], out: pathlib.Path, options: list[str], references: list[pathlib.Path], files: list[pathlib.Path],
) -> Result:
    """Compiles `files` to `out`, leaving the response file and the log beside it."""
    shutil.rmtree(out.parent, ignore_errors=True)
    out.parent.mkdir(parents=True)
    response = out.with_suffix(".rsp")
    lines = [*options, f'/out:"{out}"', *(f'/r:"{path}"' for path in references), *(f'"{path}"' for path in files)]
    response.write_text("\n".join(lines) + "\n", encoding="utf-8")
    result = dotnet.run([*compiler, "/noconfig", f"@{response}"])
    out.with_suffix(".log").write_text(result.text, encoding="utf-8")
    return result


def summary_of(result: Result, out: pathlib.Path) -> dict:
    errors = ERROR.findall(result.text)
    lines = result.text.strip().splitlines() or [f"exit code {result.code}"]
    ok = result.code == 0 and out.exists()
    return {
        "ok": ok,
        "seconds": round(result.seconds, 2),
        "errors": len(errors),
        "first_error": "" if ok else (errors[0].strip() if errors else lines[-1]),
    }


class Run:
    """One run of the corpus over one framework."""

    def __init__(self, framework: Framework, compiler: list[str] | None):
        self.framework = framework
        self.compiler = compiler
        self.references = framework.references()
        self.folder = OUT / f"net{framework.major}"
        self.verifier = self.folder / "verify" / "Verify.dll"
        built = compile_to(framework.csc, self.verifier, PROGRAM_OPTIONS, self.references, [ROOT / "tools" / "Verify.cs"])
        if not self.verifier.exists():
            raise SystemExit(f"tools/Verify.cs did not compile:\n{built.text}")
        dotnet.write_runtime_config(self.verifier, framework)

    def library(self, library: Library) -> dict:
        work = self.folder / library.name
        work.mkdir(parents=True, exist_ok=True)
        files = sources.collect(library, self.framework, work)
        extra = [self.framework.sdk / name for name in library.sdk_references]
        defines = [*sources.symbols(self.framework.major), *library.defines]
        options = [*LIBRARY_OPTIONS, f"/define:{';'.join(defines)}"]
        if library.nowarn:
            options.append(f"/nowarn:{','.join(library.nowarn)}")

        row = {"framework": f"net{self.framework.major}", "library": library.name, "files": len(files)}
        sides = {"csc": self.framework.csc} | ({"compiler": self.compiler} if self.compiler else {})
        observed = {}
        for side, command in sides.items():
            assembly = work / side / f"{library.name}.dll"
            result = compile_to(command, assembly, options, [*self.references, *extra], files)
            row[side] = summary_of(result, assembly)
            if row[side]["ok"]:
                for path in extra:
                    shutil.copy2(path, assembly.parent)
                observed[side] = self.observe(library, command, assembly, row[side])
        if self.compiler:
            for what in ("verify", "program"):
                row[what] = compare(what, observed)
        row["ok"] = all(row[side]["ok"] for side in sides) and all(
            row.get(what, "same") in ("same", "none") for what in ("verify", "program")
        )
        return row

    def observe(self, library: Library, command: list[str], assembly: pathlib.Path, row: dict) -> dict[str, str]:
        """What can be seen of a compiled library from outside: what the runtime makes of it, and what
        a program that uses it prints. The program is compiled by the same compiler."""
        verified = self.execute(self.verifier, str(assembly))
        report = verified.text
        if verified.code != 0:
            # The runtime itself went down; the last method named is the one it was compiling.
            traced = self.execute(self.verifier, str(assembly), "--trace").out.splitlines()
            report += f"\nThe last method compiled: {traced[-1] if traced else 'none'}\n"
        (assembly.parent / "verify.txt").write_text(report, encoding="utf-8")
        found = {"verify": f"exit code {verified.code}\n{verified.out}"}
        if library.program:
            name = pathlib.Path(library.program).stem
            program = assembly.parent / "program" / f"{name}Program.dll"
            options = [*PROGRAM_OPTIONS, f"/define:{';'.join(sources.symbols(self.framework.major))}"]
            built = compile_to(command, program, options, [*self.references, assembly], [ROOT / library.program])
            row["program"] = summary_of(built, program)
            if row["program"]["ok"]:
                for path in assembly.parent.glob("*.dll"):
                    shutil.copy2(path, program.parent)
                dotnet.write_runtime_config(program, self.framework)
                ran = self.execute(program)
                (program.parent / "output.txt").write_text(ran.text, encoding="utf-8")
                found["program"] = f"exit code {ran.code}\n{ran.out}"
                row["program"]["ok"] = ran.code == 0
            row["ok"] = row["ok"] and row["program"]["ok"]
        return found

    def execute(self, assembly: pathlib.Path, *arguments: str) -> Result:
        return dotnet.run([str(self.framework.dotnet), str(assembly), *arguments], RUN_TIMEOUT_SECS)


def compare(what: str, observed: dict[str, dict[str, str]]) -> str:
    """`same` or `differs`, `none` where there is nothing to compare, `-` where one side has nothing."""
    expected, actual = (observed.get(side, {}).get(what) for side in ("csc", "compiler"))
    if len(observed) == 2 and expected is None and actual is None:
        return "none"
    if expected is None or actual is None:
        return "-"
    return "same" if expected == actual else "differs"


def show(row: dict, has_compiler: bool) -> str:
    def side(name: str) -> str:
        result = row[name]
        state = "ok" if result["ok"] else f"{result['errors']} err" if result["errors"] else "FAIL"
        return f"{state:>8s} {result['seconds']:6.1f}s"

    line = f"{'  ' if row['ok'] else '! '}{row['library']:22s} {row['files']:5d} | {side('csc')}"
    return line + (f" | {side('compiler')} | {row['verify']:>7s} | {row['program']:>7s}" if has_compiler else "")


def run(arguments: argparse.Namespace, compiler: list[str] | None) -> int:
    installed = dotnet.frameworks(dotnet.find_dotnet(arguments.dotnet))
    majors = [int(part) for part in arguments.net.split(",")] if arguments.net else list(installed)
    missing = [str(major) for major in majors if major not in installed]
    if missing or not majors:
        raise SystemExit(f"No SDK and runtime of .NET {', '.join(missing)} installed; there is {', '.join(map(str, installed))}")
    chosen = manifest.select(manifest.load(), arguments.only, arguments.all)

    rows = []
    for major in majors:
        framework = installed[major]
        print(f"\n.NET {framework.runtime.name}, csc of SDK {framework.sdk.name}")
        print("  Library                Files |      csc          " + ("|     compiler     |  verify | program" if compiler else ""))
        over = Run(framework, compiler)
        printing = threading.Lock()

        def one(library: Library) -> dict:
            row = over.library(library)
            with printing:
                print(show(row, compiler is not None), flush=True)
            return row

        built_for = [library for library in chosen if major not in library.skip_net]
        with concurrent.futures.ThreadPoolExecutor(arguments.jobs) as pool:
            rows += pool.map(one, built_for)
        for library in chosen:
            if library not in built_for:
                print(f"  {library.name:22s}     - | not for .NET {major}")

    failed = [row for row in rows if not row["ok"]]
    for row in failed:
        for side in ("csc", "compiler"):
            result = row.get(side, {})
            for part in (result, result.get("program", {})):
                if part.get("first_error"):
                    print(f"\n{row['framework']} {row['library']}, {side}: {part['first_error']}")
    REPORT.parent.mkdir(exist_ok=True)
    REPORT.write_text(json.dumps({"compiler": compiler, "results": rows}, indent=2) + "\n", encoding="utf-8")
    print(f"\n{len(rows) - len(failed)} of {len(rows)} passed. Logs are in {OUT.name}/, the report in {REPORT.relative_to(ROOT)}")
    return 1 if failed else 0


def main() -> int:
    own, compiler = sys.argv[1:], None
    if "--" in own:
        at = own.index("--")
        own, compiler = own[:at], own[at + 1:] or None
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("list", help="show the libraries")
    page = commands.add_parser("describe", help="write LIBRARIES.md from libraries.toml")
    page.add_argument("--check", action="store_true", help="only see whether it is up to date")
    options = commands.add_parser("run", help="compile the libraries and compare")
    options.add_argument("--net", default="", help="major versions of .NET, such as 8,10 (every installed one)")
    options.add_argument("--only", default="", help="names of libraries, separated by commas")
    options.add_argument("--all", action="store_true", help="the large libraries as well")
    options.add_argument("--jobs", type=int, default=DEFAULT_JOBS, help=f"libraries at a time ({DEFAULT_JOBS})")
    options.add_argument("--dotnet", type=pathlib.Path, help="the folder of .NET (DOTNET_ROOT, or the one on the path)")
    arguments = parser.parse_args(own)
    if arguments.command == "list":
        for library in manifest.load():
            print(f"{library.name:22s} {library.about}{' (large)' if library.large else ''}")
        return 0
    if arguments.command == "describe":
        libraries = manifest.load()
        return describe.check(libraries) if arguments.check else describe.write(libraries)
    return run(arguments, compiler)


if __name__ == "__main__":
    raise SystemExit(main())
