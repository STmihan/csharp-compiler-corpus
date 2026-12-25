# C# compiler corpus

Real C# to test a C# compiler with: 25 open-source projects, Roslyn among them, and one written for what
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
folders the corpus reads. `git submodule update --init` gets them whole; on Windows some paths in them need
`git config --global core.longpaths true`.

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
is one, for [Rustlyn](https://github.com/stasiandr/rustlyn). An adapter should end with an error on an
option it does not know: one that it drops without a word makes the comparison worth less than it looks.

```
.NET 10.0.15, csc of SDK 10.0.402, modern (/langversion:preview /optimize-)
  Library            Files |      csc          |     compiler     |  verify | program
  Serilog              114 |       ok    1.1s |       ok    1.1s |    same |    same
! LiteNetLib            38 |       ok    1.7s |       ok    1.3s | differs |    same
```

| Option | |
|---|---|
| `--net 10,11` | versions of .NET, instead of every one installed |
| `--profile unity` | how they are compiled, instead of `modern` |
| `--only A,B` | some libraries; `python corpus.py list` names them |
| `--all` | the large ones as well, which is Roslyn |
| `--jobs 4` | libraries at a time |
| `--known FILE` | the failures that are known of the compiler |
| `--dotnet DIR` | where .NET is, instead of `DOTNET_ROOT` or the one on the path |

The exit code is 0 when everything passed, or failed only as known. `reports/latest.json` has the results,
and `out/net10/modern/Serilog/` what they came from, in `csc/` and in `compiler/`: the response file, the log, the
assembly, `verify.txt`, and the program with its output.

### Profiles

A run compiles every library, and the program that uses it, in one of three ways:

| Profile | C# | |
|---|---|---|
| `modern` | `preview` | not optimized |
| `unity` | 9 | optimized |
| `release` | `preview` | optimized |

`unity` is C# as projects for the Unity engine have it. Everything still runs on plain .NET: Unity itself is
not needed. Most libraries are written in a newer C#, and `csc` does not compile them there either. The run
names what it leaves out and why, and so does `reports/latest.json`. `release` has those optimized as well.

### Known failures

A compiler that does not pass everything yet can keep a list of what it fails, and give it with `--known`.
The list belongs to the compiler, so there is none here. It has one failure a line: the framework, the
profile, the library and the check, which is `compile`, `verify` or `program`.

```
# A comment, to the end of the line.
net10 modern LiteNetLib verify
net10 unity UniTask program
```

A failure that is not on the list fails the run. One that is on it is marked with `~` and does not. When a
check on the list passes, the run says to take it off; it does not fail for that. A check that could not be
made, because the library did not compile, counts as neither. What `csc` itself fails cannot be listed.

## What is in it

**[LIBRARIES.md](LIBRARIES.md)** says of each library what it is, why it is here, and which license and
commit it is at. Each asks something else of a compiler: size, unsafe code, type inference, `async`,
expression trees, generated code, or simply being ordinary. The page is written from
[`libraries.toml`](libraries.toml), which also has how each is compiled.

Source generators run under `csc` beforehand, and both compilers get what they wrote. So a compiler needs
no support for generators.

### Adding a library

```sh
git submodule add --depth 1 https://github.com/owner/project libraries/project
```

Describe it in `libraries.toml`; `why` is what it has that the others do not. Add a program to `programs/`
that prints something that does not depend on the machine or the time, and run it in every profile:

```sh
python corpus.py run --only Project
python corpus.py run --only Project --profile release
python corpus.py run --only Project --profile unity
python corpus.py describe            # writes LIBRARIES.md
```

To move one to a newer commit, check that commit out in its folder, `git add` it, and run the same.

## License

[MIT](LICENSE); [NOTICE](NOTICE) names what comes from elsewhere. The libraries are not part of this repository and have licenses of their own.
