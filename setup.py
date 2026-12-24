#!/usr/bin/env python3
"""Downloads the libraries of the corpus at the commits it pins.

    python setup.py                     every library
    python setup.py --skip-large        all but the large ones
    python setup.py --only NAME,NAME    some of them

Each is fetched without its history and only as far as the corpus reads it, which is a small part of
what `git submodule update` would bring; that works as well. Running it again does what is missing.
"""

from __future__ import annotations

import argparse
import concurrent.futures
import pathlib
import subprocess
import sys

from harness import dotnet, manifest
from harness.manifest import ROOT, Library

PARALLEL_DOWNLOADS = 6


def git(*arguments: str, at: pathlib.Path = ROOT) -> str:
    done = subprocess.run(
        ["git", "-C", str(at), *arguments], capture_output=True, text=True, encoding="utf-8", errors="replace",
    )
    if done.returncode != 0:
        raise RuntimeError(f"git {' '.join(arguments)}: {done.stderr.strip()}")
    return done.stdout.strip()


def pinned(library: Library) -> str:
    """The commit the corpus has the library at."""
    entry = git("ls-files", "--stage", "--", library.path)
    if not entry.startswith("160000 "):
        raise RuntimeError(f"{library.path} is not a submodule")
    return entry.split()[1]


def fetch(library: Library) -> str:
    commit, folder = pinned(library), library.directory
    if (folder / ".git").exists():
        try:
            if git("rev-parse", "HEAD", at=folder) == commit:
                return "ready"
        except RuntimeError:
            pass  # An earlier download was interrupted before its first checkout.
    else:
        folder.mkdir(parents=True, exist_ok=True)
        git("init", "--quiet", at=folder)
        git("remote", "add", "origin", git("config", "--file", ".gitmodules", f"submodule.{library.path}.url"), at=folder)
        git("config", "core.longpaths", "true", at=folder)
        git("sparse-checkout", "set", *library.folders, at=folder)
    git("fetch", "--quiet", "--depth", "1", "--filter=blob:none", "origin", commit, at=folder)
    git("checkout", "--quiet", "--detach", commit, at=folder)
    return "downloaded"


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--only", default="", help="names of libraries, separated by commas")
    parser.add_argument("--skip-large", action="store_true", help="leave the large libraries out")
    arguments = parser.parse_args()
    chosen = manifest.select(manifest.load(), arguments.only, not arguments.skip_large)
    chosen = [library for library in chosen if library.is_submodule]

    failed = []
    with concurrent.futures.ThreadPoolExecutor(PARALLEL_DOWNLOADS) as pool:
        running = {pool.submit(fetch, library): library for library in chosen}
        for done in concurrent.futures.as_completed(running):
            library = running[done]
            error = done.exception()
            if error:
                failed.append(library)
            print(f"{library.name:22s} {error or done.result()}", flush=True)
    # Their repositories belong in this one's .git, as with any submodule.
    present = [library.path for library in chosen if library not in failed]
    git("submodule", "--quiet", "init", "--", *present)
    git("submodule", "absorbgitdirs", "--", *present)
    if failed:
        print(f"\n{len(failed)} not downloaded. Run it again to go on from here.")
        return 1

    installed = dotnet.frameworks(dotnet.find_dotnet(None))
    print("\n.NET " + (", ".join(f"{major} (SDK {found.sdk.name})" for major, found in installed.items()) or "has no SDK installed"))
    print("Next: python corpus.py run")
    return 0


if __name__ == "__main__":
    sys.exit(main())
