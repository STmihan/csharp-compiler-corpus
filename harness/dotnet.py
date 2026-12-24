"""Finding .NET, and running it."""

from __future__ import annotations

import dataclasses
import json
import os
import pathlib
import shutil
import struct
import subprocess
import time

COMPILE_TIMEOUT_SECS = 300
RUN_TIMEOUT_SECS = 60


@dataclasses.dataclass(frozen=True)
class Result:
    code: int
    seconds: float
    out: str
    err: str

    @property
    def text(self) -> str:
        return self.out + self.err


@dataclasses.dataclass(frozen=True)
class Framework:
    """One version of .NET: its runtime, which is compiled against, and the newest SDK of it."""

    major: int
    dotnet: pathlib.Path
    runtime: pathlib.Path
    sdk: pathlib.Path

    @property
    def roslyn(self) -> pathlib.Path:
        return self.sdk / "Roslyn" / "bincore"

    @property
    def csc(self) -> list[str]:
        return [str(self.dotnet), str(self.roslyn / "csc.dll")]

    def references(self) -> list[pathlib.Path]:
        return [path for path in sorted(self.runtime.glob("*.dll")) if is_managed(path)]

    def regex_generator(self) -> pathlib.Path:
        packs = self.dotnet.parent / "packs" / "Microsoft.NETCore.App.Ref"
        found = sorted(
            packs.glob(f"{self.major}.*/analyzers/dotnet/cs/System.Text.RegularExpressions.Generator.dll"),
            key=lambda path: version(path.parents[3].name),
        )
        if not found:
            raise SystemExit(f"No regex generator for .NET {self.major} under {packs}")
        return found[-1]


def run(command: list[str], timeout: int = COMPILE_TIMEOUT_SECS) -> Result:
    started = time.monotonic()
    try:
        done = subprocess.run(
            command, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=timeout,
        )
        return Result(done.returncode, time.monotonic() - started, done.stdout, done.stderr)
    except subprocess.TimeoutExpired:
        return Result(-1, time.monotonic() - started, "", f"error: no answer after {timeout}s\n")


def version(name: str) -> tuple[int, ...]:
    return tuple(int(part) if part.isdigit() else 0 for part in name.split("-")[0].split("."))


def find_dotnet(given: pathlib.Path | None) -> pathlib.Path:
    """The `dotnet` program: of the folder given, of `DOTNET_ROOT`, or the one on the path."""
    name = "dotnet.exe" if os.name == "nt" else "dotnet"
    folder = given or os.environ.get("DOTNET_ROOT")
    if folder:
        path = pathlib.Path(folder) / name
        if not path.exists():
            raise SystemExit(f"No {path}")
        return path
    found = shutil.which("dotnet")
    if not found:
        raise SystemExit("No .NET SDK found. Install one from https://dot.net, or say where it is in DOTNET_ROOT")
    return pathlib.Path(found).resolve()


def frameworks(dotnet: pathlib.Path) -> dict[int, Framework]:
    """Every version of .NET that has both a runtime and an SDK installed, by its major number."""
    root = dotnet.parent

    def newest(folder: pathlib.Path, needs: str) -> dict[int, pathlib.Path]:
        found = [path for path in folder.glob("*") if (path / needs).exists()]
        return {version(path.name)[0]: path for path in sorted(found, key=lambda path: version(path.name))}

    runtimes = newest(root / "shared" / "Microsoft.NETCore.App", "System.Private.CoreLib.dll")
    sdks = newest(root / "sdk", "Roslyn/bincore/csc.dll")
    return {
        major: Framework(major, dotnet, runtimes[major], sdks[major])
        for major in sorted(runtimes.keys() & sdks.keys())
    }


def write_runtime_config(assembly: pathlib.Path, framework: Framework) -> None:
    options = {
        "tfm": f"net{framework.major}.0",
        "framework": {"name": "Microsoft.NETCore.App", "version": framework.runtime.name},
    }
    path = assembly.with_suffix(".runtimeconfig.json")
    path.write_text(json.dumps({"runtimeOptions": options}, indent=2), encoding="utf-8")


def is_managed(path: pathlib.Path) -> bool:
    """Whether a file is a PE image with a CLR header (ECMA-335 II.25)."""
    image = path.read_bytes()[:1024]
    if image[:2] != b"MZ":
        return False
    header = struct.unpack_from("<I", image, 0x3C)[0]
    if image[header:header + 4] != b"PE\0\0":
        return False
    optional = header + 24
    is_64_bit = struct.unpack_from("<H", image, optional)[0] == 0x20B
    # The fifteenth data directory, after the fixed part of the optional header.
    directory = optional + (112 if is_64_bit else 96) + 14 * 8
    return struct.unpack_from("<I", image, directory)[0] != 0
