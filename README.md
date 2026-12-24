# C# compiler corpus

Real C# to test a C# compiler with: 22 open-source projects, Roslyn among them, and one written for what
the others do not have. Each is compiled with the compiler under test and with `csc`, and the two results
are compared by what they do.

For every library and every version of .NET installed, it checks that

1. **it compiles**, from the sources, symbols and references its own build uses;
2. **the runtime accepts it**: every type loads, and the JIT compiles every method that is not generic,
   with the same outcome as for the assembly `csc` makes;
3. **it works**: a small program that uses the library, compiled by the same compiler, prints what it
   prints when `csc` compiles both.

## Setup

You need Python 3.11, Git, and one or more [.NET SDKs](https://dot.net), 8 or newer.

```sh
git clone https://github.com/STmihan/csharp-compiler-corpus
cd csharp-compiler-corpus
python setup.py          # about 180 MB; --skip-large leaves Roslyn out
python corpus.py run     # checks the corpus itself, with csc alone
```

The projects are Git submodules, each at a commit that is known to work. `setup.py` fetches only the
folders the corpus reads. `git submodule update --init` gets them whole.

## Testing a compiler

Put its command after `--`:

```sh
python corpus.py run -- dotnet /path/to/csc.dll
python corpus.py run --net 10 --only Serilog,Dapper -- mycompiler --fast
```

It is started the way `csc` is, `mycompiler --fast /noconfig @options.rsp`. The response file has one
option a line: `/target`, `/out`, `/r`, `/define`, `/nowarn`, `/langversion`, `/nullable` and the like,
and then the files. The compiler has to write the assembly to `/out`, name it after that file, and exit
with 0. Lines of output that say `error` are counted.

A compiler with a command line of its own needs an adapter. [`adapters/rustlyn.py`](adapters/rustlyn.py)
is one, for [Rustlyn](https://github.com/stasiandr/rustlyn).

```
.NET 10.0.15, csc of SDK 10.0.402
  Library            Files |      csc          |     compiler     |  verify | program
  Serilog              114 |       ok    1.1s |       ok    1.1s |    same |    same
! LiteNetLib            38 |       ok    1.7s |       ok    1.3s | differs |    same
```

| Option | |
|---|---|
| `--net 10,11` | versions of .NET, instead of every one installed |
| `--only A,B` | some libraries; `python corpus.py list` names them |
| `--all` | the large ones as well, which is Roslyn |
| `--jobs 4` | libraries at a time |
| `--dotnet DIR` | where .NET is, instead of `DOTNET_ROOT` or the one on the path |

The exit code is 0 when everything passed. `reports/latest.json` has the results, and
`out/net10/Serilog/` what they came from, in `csc/` and in `compiler/`: the response file, the log, the
assembly, `verify.txt`, and the program with its output.

## What is in it

[`libraries.toml`](libraries.toml) describes the libraries and says which version of .NET each is not for.

- **Libraries**: Newtonsoft.Json, Serilog, Dapper, NodaTime, MoreLinq, Polly, Humanizer, FluentValidation,
  Markdig, YamlDotNet, CsvHelper, Stateless, Scriban, LiteDB, Bogus
- **Hard on a compiler**: BepuPhysics2 (SIMD and unsafe code), LiteNetLib (unsafe code), BouncyCastle (2300
  files), MathNet.Numerics (very long methods), LanguageExt.Core (higher-kinded generics, static abstract
  members), FastExpressionCompiler (expression trees)
- **Roslyn**: the C# compiler, 2200 files
- **Constructions**, in `own/`: one interface implemented in several constructions at once

Source generators run under `csc` beforehand, and both compilers get what they wrote. So a compiler needs
no support for generators.

### Adding a library

```sh
git submodule add --depth 1 https://github.com/owner/project libraries/project
```

Describe it in `libraries.toml`, add a program to `programs/` that prints something that does not depend on
the machine or the time, and run `python corpus.py run --only Project`.

To move one to a newer commit, check that commit out in its folder, run the corpus, and commit the change.

## License

[MIT](LICENSE); [NOTICE](NOTICE) names what comes from elsewhere. The libraries are not part of this repository and have licenses of their own.
