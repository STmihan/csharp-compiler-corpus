"""What `libraries.toml` says of each library."""

from __future__ import annotations

import dataclasses
import pathlib
import tomllib

ROOT = pathlib.Path(__file__).resolve().parent.parent
MANIFEST = ROOT / "libraries.toml"
SUBMODULES = "libraries/"

# What a library and its program are compiled as, and the options that make the difference.
PROFILES = {
    "modern": ("/langversion:preview", "/optimize-"),
    # The C# that Unity has, optimized as for the build of a game.
    "unity": ("/langversion:9", "/optimize+"),
    "release": ("/langversion:preview", "/optimize+"),
}
DEFAULT_PROFILE = "modern"


@dataclasses.dataclass(frozen=True)
class Library:
    name: str
    about: str
    why: str
    license: str
    license_file: str
    path: str
    sources: tuple[str, ...]
    exclude: tuple[str, ...] = ()
    defines: tuple[str, ...] = ()
    nowarn: tuple[str, ...] = ()
    program: str = ""
    implicit_usings: tuple[str, ...] = ()
    skip_net: tuple[int, ...] = ()
    # Profiles it is left out of, and why.
    skip_profile: dict[str, str] = dataclasses.field(default_factory=dict)
    large: bool = False
    # Run the regex generator of the SDK over it.
    regex_generator: bool = False
    # A generator of its own: the sources it is built from, and the files it reads.
    generator_sources: tuple[str, ...] = ()
    additional_files: str = ""
    sync_methods: bool = False
    # `.resx` files, and the class to write for the strings of each.
    resources: tuple[dict[str, str], ...] = ()
    sdk_references: tuple[str, ...] = ()
    # Assemblies `csc` builds before it, whatever is under test: the name of each, and its folder.
    dependencies: tuple[dict[str, str], ...] = ()

    @property
    def directory(self) -> pathlib.Path:
        return ROOT / self.path

    @property
    def is_submodule(self) -> bool:
        return self.path.startswith(SUBMODULES)

    def left_out(self, major: int, profile: str) -> str:
        """Why it is not compiled for a version of .NET in a profile, or nothing."""
        return f"not for .NET {major}" if major in self.skip_net else self.skip_profile.get(profile, "")

    @property
    def folders(self) -> list[str]:
        """The folders of its repository the corpus reads."""
        files = [*self.generator_sources, self.additional_files, *(r["file"] for r in self.resources)]
        found = {*self.sources}
        for file in filter(None, files):
            is_file = pathlib.PurePosixPath(file).suffix in (".cs", ".yml", ".resx")
            found.add(str(pathlib.PurePosixPath(file).parent) if is_file else file)
        return sorted(found)


def load() -> list[Library]:
    fields = {field.name: field for field in dataclasses.fields(Library)}
    required = [name for name, field in fields.items() if field.default is field.default_factory is dataclasses.MISSING]
    libraries = []
    for entry in tomllib.loads(MANIFEST.read_text(encoding="utf-8"))["library"]:
        name = entry.get("name", "?")
        for key in entry.keys() - fields.keys():
            raise SystemExit(f"{MANIFEST.name}: {name} has an unknown key `{key}`")
        for key in required:
            if key not in entry:
                raise SystemExit(f"{MANIFEST.name}: {name} has no `{key}`")
        for profile in entry.get("skip_profile", {}).keys() - PROFILES.keys():
            raise SystemExit(f"{MANIFEST.name}: {name} is left out of `{profile}`, which is no profile")
        libraries.append(Library(**{
            key: tuple(value) if isinstance(value, list) else value for key, value in entry.items()
        }))
    return libraries


def select(libraries: list[Library], names: str, everything: bool) -> list[Library]:
    """The libraries named in a comma-separated list; without one, all but the large ones."""
    wanted = [name.strip().lower() for name in names.split(",") if name.strip()]
    if not wanted:
        return [library for library in libraries if everything or not library.large]
    known = {library.name.lower(): library for library in libraries}
    unknown = [name for name in wanted if name not in known]
    if unknown:
        raise SystemExit(f"No library called {', '.join(unknown)}. See: python corpus.py list")
    return [known[name] for name in wanted]
