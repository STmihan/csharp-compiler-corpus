#!/usr/bin/env python3
"""Compiles a corpus of real C# with a compiler, and compares what comes out with what `csc` makes.

    python corpus.py list
    python corpus.py describe [--check]                   write LIBRARIES.md, or see that it is up to date
    python corpus.py run                                  check the corpus with csc alone
    python corpus.py run [options] -- COMPILER [ARG...]   check a compiler
    python corpus.py run --profile unity ...              as C# 9, optimized; or `release`, instead of `modern`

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

from harness import describe, dotnet, known, manifest, sources
from harness.dotnet import RUN_TIMEOUT_SECS, Framework, Result
from harness.manifest import DEFAULT_PROFILE, PROFILES, ROOT, Library

OUT = ROOT / "out"
REPORT = ROOT / "reports" / "latest.json"
# Large libraries take several gigabytes each.
DEFAULT_JOBS = 4

ERROR = re.compile(r"(?m)^.*\berror\b.*$", re.IGNORECASE)

# What a profile adds its own to.
COMMON_OPTIONS = ["/nologo", "/nostdlib+", "/unsafe+"]
LIBRARY_OPTIONS = [*COMMON_OPTIONS, "/target:library", "/debug-", "/deterministic+", "/nullable:annotations"]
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
    """One run of the corpus over one framework, in one profile."""

    def __init__(self, framework: Framework, profile: str, compiler: list[str] | None):
        self.framework = framework
        self.profile = profile
        self.compiler = compiler
        self.references = framework.references()
        self.folder = OUT / f"net{framework.major}" / profile
        self.verifier = self.folder / "verify" / "Verify.dll"
        options = [*PROGRAM_OPTIONS, *PROFILES[DEFAULT_PROFILE]]
        built = compile_to(framework.csc, self.verifier, options, self.references, [ROOT / "tools" / "Verify.cs"])
        if not self.verifier.exists():
            raise SystemExit(f"tools/Verify.cs did not compile:\n{built.text}")
        dotnet.write_runtime_config(self.verifier, framework)

    def library(self, library: Library) -> dict:
        work = self.folder / library.name
        work.mkdir(parents=True, exist_ok=True)
        files = sources.collect(library, self.framework, work)
        extra = [self.framework.sdk / name for name in library.sdk_references]
        extra += [self.dependency(library, work, **dependency) for dependency in library.dependencies]
        defines = [*sources.symbols(self.framework.major), *library.defines]
        options = [*LIBRARY_OPTIONS, *PROFILES[self.profile], f"/define:{';'.join(defines)}"]
        if library.nowarn:
            options.append(f"/nowarn:{','.join(library.nowarn)}")

        row = {"framework": f"net{self.framework.major}", "profile": self.profile, "library": library.name, "files": len(files)}
        sides = {"csc": self.framework.csc} | ({"compiler": self.compiler} if self.compiler else {})
        observed = {}
        for side, command in sides.items():
            assembly = work / side / f"{library.name}.dll"
            result = compile_to(command, assembly, options, [*self.references, *extra], files)
            row[side] = summary_of(result, assembly)
            if row[side]["ok"]:
                for path in extra:
                    shutil.copy2(path, assembly.parent)
                observed[side] = self.observe(library, command, assembly, extra, row[side])
        if self.compiler:
            for what in ("verify", "program"):
                row[what] = compare(what, observed)
        row["passed"], row["failed"] = checks_of(row) if self.compiler else ([], [])
        row["ok"] = side_ok(row["csc"]) and not row["failed"]
        return row

    def dependency(self, library: Library, work: pathlib.Path, name: str, path: str) -> pathlib.Path:
        """An assembly the library refers to. It is not under test, so `csc` compiles it for both."""
        built = work / "dependencies" / name / f"{name}.dll"
        files = sorted((ROOT / path).rglob("*.cs"))
        result = compile_to(self.framework.csc, built, [*LIBRARY_OPTIONS, *PROFILES[self.profile]], self.references, files)
        if not built.exists():
            raise SystemExit(f"{library.name}: {path} did not compile:\n{result.text[:2000]}")
        return built

    def observe(
        self, library: Library, command: list[str], assembly: pathlib.Path, extra: list[pathlib.Path], row: dict,
    ) -> dict[str, str]:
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
            defines = f"/define:{';'.join(sources.symbols(self.framework.major))}"
            options = [*PROGRAM_OPTIONS, *PROFILES[self.profile], defines]
            built = compile_to(command, program, options, [*self.references, *extra, assembly], [ROOT / library.program])
            row["program"] = summary_of(built, program)
            if row["program"]["ok"]:
                for path in assembly.parent.glob("*.dll"):
                    shutil.copy2(path, program.parent)
                dotnet.write_runtime_config(program, self.framework)
                ran = self.execute(program)
                (program.parent / "output.txt").write_text(ran.text, encoding="utf-8")
                found["program"] = f"exit code {ran.code}\n{ran.out}"
                if ran.code != 0:
                    row["program"] |= {"ok": False, "first_error": f"the program ended with {ran.code}"}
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


def side_ok(side: dict) -> bool:
    """Whether a compiler compiled the library, and the program if there is one, and the program ran."""
    return side["ok"] and side.get("program", side)["ok"]


def checks_of(row: dict) -> tuple[list[str], list[str]]:
    """The checks the compiler under test passed, and the ones it failed. One that could not be made,
    because either compiler had nothing to show, is in neither."""
    side = row["compiler"]
    results = {"compile": side["ok"]}
    if side["ok"]:
        results |= {what: row[what] in ("same", "none") for what in ("verify", "program") if row[what] != "-"}
        if not side_ok(side):
            results["program"] = False
    return [check for check, good in results.items() if good], [check for check, good in results.items() if not good]


def entries_of(row: dict, which: str) -> set[known.Failure]:
    """What `failed` in a row, or what `passed`, as the list of known failures names it."""
    return {(row["framework"], row["profile"], row["library"], check) for check in row[which]}


def as_listed(row: dict, listed: set[known.Failure]) -> bool:
    """Whether nothing failed in a row but what is known to. There is no such list for `csc`."""
    return side_ok(row["csc"]) and entries_of(row, "failed") <= listed


def show(row: dict, has_compiler: bool, listed: set[known.Failure]) -> str:
    def side(name: str) -> str:
        result = row[name]
        state = "ok" if side_ok(result) else f"{result['errors']} err" if result["errors"] else "FAIL"
        return f"{state:>8s} {result['seconds']:6.1f}s"

    mark = "  " if row["ok"] else "~ " if as_listed(row, listed) else "! "
    line = f"{mark}{row['library']:22s} {row['files']:5d} | {side('csc')}"
    return line + (f" | {side('compiler')} | {row['verify']:>7s} | {row['program']:>7s}" if has_compiler else "")


def run(arguments: argparse.Namespace, compiler: list[str] | None) -> int:
    installed = dotnet.frameworks(dotnet.find_dotnet(arguments.dotnet))
    majors = [int(part) for part in arguments.net.split(",")] if arguments.net else list(installed)
    missing = [str(major) for major in majors if major not in installed]
    if missing or not majors:
        raise SystemExit(f"No SDK and runtime of .NET {', '.join(missing)} installed; there is {', '.join(map(str, installed))}")
    libraries = manifest.load()
    chosen = manifest.select(libraries, arguments.only, arguments.all)
    listed = known.load(arguments.known, libraries) if arguments.known else set()

    rows, skipped = [], []
    for major in majors:
        framework = installed[major]
        print(f"\n.NET {framework.runtime.name}, csc of SDK {framework.sdk.name}, {arguments.profile} ({' '.join(PROFILES[arguments.profile])})")
        print("  Library                Files |      csc          " + ("|     compiler     |  verify | program" if compiler else ""))
        over = Run(framework, arguments.profile, compiler)
        printing = threading.Lock()

        def one(library: Library) -> dict:
            row = over.library(library)
            with printing:
                print(show(row, compiler is not None, listed), flush=True)
            return row

        reasons = {library.name: library.left_out(major, arguments.profile) for library in chosen}
        with concurrent.futures.ThreadPoolExecutor(arguments.jobs) as pool:
            rows += pool.map(one, [library for library in chosen if not reasons[library.name]])
        for name, reason in reasons.items():
            if reason:
                print(f"  {name:22s}     - | {reason}")
                skipped.append({"framework": f"net{major}", "profile": arguments.profile, "library": name, "reason": reason})

    REPORT.parent.mkdir(exist_ok=True)
    report = {"compiler": compiler, "profile": arguments.profile, "results": rows, "skipped": skipped}
    REPORT.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return conclude(rows, len(skipped), listed)


def conclude(rows: list[dict], skipped: int, listed: set[known.Failure]) -> int:
    """Says what failed and what the list of known failures has to do with it, and gives the exit code."""
    for row in rows:
        for side in ("csc", "compiler"):
            result = row.get(side, {})
            for part in (result, result.get("program", {})):
                if part.get("first_error"):
                    print(f"\n{row['framework']} {row['library']}, {side}: {part['first_error']}")

    failures = set().union(*(entries_of(row, "failed") for row in rows))
    passed = set().union(*(entries_of(row, "passed") for row in rows))
    new = failures - listed
    if new:
        print("\nFailed:" + "".join(f"\n  {' '.join(failure)}" for failure in sorted(new)))
    if listed & passed:
        print("\nThese pass now; take them off the list of known failures:"
              + "".join(f"\n  {' '.join(failure)}" for failure in sorted(listed & passed)))

    good = [row for row in rows if row["ok"]]
    forgiven = [row for row in rows if not row["ok"] and as_listed(row, listed)]
    print(f"\n{len(good)} of {len(rows)} passed" + (f", {len(forgiven)} failed as listed" if forgiven else "")
          + (f", {skipped} left out" if skipped else "") + f". Logs are in {OUT.name}/, the report in {REPORT.relative_to(ROOT)}")
    return 0 if len(good) + len(forgiven) == len(rows) else 1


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
    options.add_argument("--profile", choices=PROFILES, default=DEFAULT_PROFILE, help=f"how to compile them ({DEFAULT_PROFILE})")
    options.add_argument("--only", default="", help="names of libraries, separated by commas")
    options.add_argument("--all", action="store_true", help="the large libraries as well")
    options.add_argument("--jobs", type=int, default=DEFAULT_JOBS, help=f"libraries at a time ({DEFAULT_JOBS})")
    options.add_argument("--known", type=pathlib.Path, metavar="FILE", help="the failures known of COMPILER, see README.md")
    options.add_argument("--dotnet", type=pathlib.Path, help="the folder of .NET (DOTNET_ROOT, or the one on the path)")
    arguments = parser.parse_args(own)
    if arguments.command == "list":
        for library in manifest.load():
            print(f"{library.name:22s} {library.about}{' (large)' if library.large else ''}")
        return 0
    if arguments.command == "describe":
        libraries = manifest.load()
        return describe.check(libraries) if arguments.check else describe.write(libraries)
    if arguments.known and not compiler:
        parser.error("--known is about a compiler under test; name one after --")
    return run(arguments, compiler)


if __name__ == "__main__":
    raise SystemExit(main())
