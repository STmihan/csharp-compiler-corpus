<!-- Written by `python corpus.py describe` from libraries.toml. Change that, and run it again. -->

# The libraries

Each is a submodule at the commit named here, except the ones written for this corpus. The license is the
library's main one; its file also names what a library borrowed under others.

| Library | What it is | License | Commit |
|---|---|---|---|
| [Newtonsoft.Json](#newtonsoftjson) | JSON | [MIT](https://github.com/JamesNK/Newtonsoft.Json/blob/52fa3aef1f2cadcd3a3f874251eddc98d3efbbaa/LICENSE.md) | [`52fa3ae`](https://github.com/JamesNK/Newtonsoft.Json/tree/52fa3aef1f2cadcd3a3f874251eddc98d3efbbaa) |
| [Serilog](#serilog) | structured logging | [Apache-2.0](https://github.com/serilog/serilog/blob/f951c20cbccf2154eb09920437bd95e8b37f75c0/LICENSE) | [`f951c20`](https://github.com/serilog/serilog/tree/f951c20cbccf2154eb09920437bd95e8b37f75c0) |
| [Dapper](#dapper) | object mapping for SQL | [Apache-2.0](https://github.com/DapperLib/Dapper/blob/03e41f4fdb7f11c961bf30ce3455725cafa94190/License.txt) | [`03e41f4`](https://github.com/DapperLib/Dapper/tree/03e41f4fdb7f11c961bf30ce3455725cafa94190) |
| [NodaTime](#nodatime) | dates and times | [Apache-2.0](https://github.com/nodatime/nodatime/blob/b1dc3ad9ffe5b09f4b205578c62bf648c119092f/LICENSE.txt) | [`b1dc3ad`](https://github.com/nodatime/nodatime/tree/b1dc3ad9ffe5b09f4b205578c62bf648c119092f) |
| [MoreLinq](#morelinq) | more LINQ operators | [Apache-2.0](https://github.com/morelinq/MoreLINQ/blob/d217ab1e8eac68247650c27e977b767dd66bcab0/COPYING.txt) | [`d217ab1`](https://github.com/morelinq/MoreLINQ/tree/d217ab1e8eac68247650c27e977b767dd66bcab0) |
| [Polly](#polly) | retries, timeouts and circuit breakers | [BSD-3-Clause](https://github.com/App-vNext/Polly/blob/2f2627dd1dc7e28d3112aef375ad55f4152c45fb/LICENSE) | [`2f2627d`](https://github.com/App-vNext/Polly/tree/2f2627dd1dc7e28d3112aef375ad55f4152c45fb) |
| [Humanizer](#humanizer) | text for people | [MIT](https://github.com/Humanizr/Humanizer/blob/6d672b2a25d28d4df74458c40d176ad334ee07af/license.txt) | [`6d672b2`](https://github.com/Humanizr/Humanizer/tree/6d672b2a25d28d4df74458c40d176ad334ee07af) |
| [FluentValidation](#fluentvalidation) | validation rules | [Apache-2.0](https://github.com/FluentValidation/FluentValidation/blob/5903fa65863ec66dabf10646b9c09b33130a03e8/License.txt) | [`5903fa6`](https://github.com/FluentValidation/FluentValidation/tree/5903fa65863ec66dabf10646b9c09b33130a03e8) |
| [Markdig](#markdig) | Markdown | [BSD-2-Clause](https://github.com/xoofx/markdig/blob/cb5bff386939a02c506417748a911e92a929890f/license.txt) | [`cb5bff3`](https://github.com/xoofx/markdig/tree/cb5bff386939a02c506417748a911e92a929890f) |
| [YamlDotNet](#yamldotnet) | YAML | [MIT](https://github.com/aaubry/YamlDotNet/blob/96e95091cd4f554fe0e6b5adfdd78032aed87272/LICENSE.txt) | [`96e9509`](https://github.com/aaubry/YamlDotNet/tree/96e95091cd4f554fe0e6b5adfdd78032aed87272) |
| [CsvHelper](#csvhelper) | CSV | [MS-PL OR Apache-2.0](https://github.com/JoshClose/CsvHelper/blob/85f60c5ea6c117c9473788aeb79217231921a717/LICENSE.txt) | [`85f60c5`](https://github.com/JoshClose/CsvHelper/tree/85f60c5ea6c117c9473788aeb79217231921a717) |
| [Stateless](#stateless) | state machines | [Apache-2.0](https://github.com/dotnet-state-machine/stateless/blob/11960687bb4124baf6cde0b7ea589d9c0abbb85d/LICENSE) | [`1196068`](https://github.com/dotnet-state-machine/stateless/tree/11960687bb4124baf6cde0b7ea589d9c0abbb85d) |
| [Scriban](#scriban) | templates | [BSD-2-Clause](https://github.com/scriban/scriban/blob/f6b75dec9fda9d8dec82c049a460c6153dc6b9fc/license.txt) | [`f6b75de`](https://github.com/scriban/scriban/tree/f6b75dec9fda9d8dec82c049a460c6153dc6b9fc) |
| [LiteDB](#litedb) | an embedded database | [MIT](https://github.com/litedb-org/LiteDB/blob/fa712fb21fc740cfcefdf7c4ec604ca017bb2034/LICENSE) | [`fa712fb`](https://github.com/litedb-org/LiteDB/tree/fa712fb21fc740cfcefdf7c4ec604ca017bb2034) |
| [Bogus](#bogus) | fake data | [MIT](https://github.com/bchavez/Bogus/blob/6ece18c5c22648ab4606e45a0aaf2f07fc5259e4/LICENSE) | [`6ece18c`](https://github.com/bchavez/Bogus/tree/6ece18c5c22648ab4606e45a0aaf2f07fc5259e4) |
| [BepuPhysics2](#bepuphysics2) | 3D physics | [Apache-2.0](https://github.com/bepu/bepuphysics2/blob/29ed466870534c413aba9eeccd813cf15d135d0b/LICENSE.md) | [`29ed466`](https://github.com/bepu/bepuphysics2/tree/29ed466870534c413aba9eeccd813cf15d135d0b) |
| [LiteNetLib](#litenetlib) | UDP networking | [MIT](https://github.com/RevenantX/LiteNetLib/blob/9a9308eb9c5ad7bbc23bb4f7d55948236b0393e6/LICENSE.txt) | [`9a9308e`](https://github.com/RevenantX/LiteNetLib/tree/9a9308eb9c5ad7bbc23bb4f7d55948236b0393e6) |
| [BouncyCastle](#bouncycastle) | cryptography | [MIT](https://github.com/bcgit/bc-csharp/blob/4c62fba5d115cb17cd4d60c055e7e832f0871591/LICENSE.md) | [`4c62fba`](https://github.com/bcgit/bc-csharp/tree/4c62fba5d115cb17cd4d60c055e7e832f0871591) |
| [MathNet.Numerics](#mathnetnumerics) | linear algebra and statistics | [MIT](https://github.com/mathnet/mathnet-numerics/blob/84e9432bc1e8a6b2ae7acd32cda4175abeaeaed1/LICENSE.md) | [`84e9432`](https://github.com/mathnet/mathnet-numerics/tree/84e9432bc1e8a6b2ae7acd32cda4175abeaeaed1) |
| [LanguageExt.Core](#languageextcore) | functional programming | [MIT](https://github.com/louthy/language-ext/blob/54d27a2d76cf3f14b964ce1ab421ae80a080bb7a/LICENSE.md) | [`54d27a2`](https://github.com/louthy/language-ext/tree/54d27a2d76cf3f14b964ce1ab421ae80a080bb7a) |
| [FastExpressionCompiler](#fastexpressioncompiler) | expression trees compiled to IL | [MIT](https://github.com/dadhi/FastExpressionCompiler/blob/da14580f10fd19ae2361a8e91cfad4b2dfec182a/LICENSE) | [`da14580`](https://github.com/dadhi/FastExpressionCompiler/tree/da14580f10fd19ae2361a8e91cfad4b2dfec182a) |
| [UniTask](#unitask) | async for Unity | [MIT](https://github.com/Cysharp/UniTask/blob/bb18bb4a2cf4ecd48514823b6a9b29a1574e9b72/LICENSE) | [`bb18bb4`](https://github.com/Cysharp/UniTask/tree/bb18bb4a2cf4ecd48514823b6a9b29a1574e9b72) |
| [Morpeh](#morpeh) | an entity component system for Unity | [MIT](https://github.com/scellecs/morpeh/blob/7bcaf7845e667e9aec397ad97911ba2c5a28a296/LICENSE.md) | [`7bcaf78`](https://github.com/scellecs/morpeh/tree/7bcaf7845e667e9aec397ad97911ba2c5a28a296) |
| [VContainer](#vcontainer) | dependency injection for Unity | [MIT](https://github.com/hadashiA/VContainer/blob/71932d27fe56dc16dafa4b1edcde7e9dcace7955/LICENSE) | [`71932d2`](https://github.com/hadashiA/VContainer/tree/71932d27fe56dc16dafa4b1edcde7e9dcace7955) |
| [Constructions](#constructions) | written for this corpus | [MIT](LICENSE) | [here](own/Constructions) |
| [UnityConstructions](#unityconstructions) | written for this corpus | [MIT](LICENSE) | [here](own/UnityConstructions) |
| [Roslyn](#roslyn) | the C# compiler itself | [MIT](https://github.com/dotnet/roslyn/blob/3d56c95bad984d562e02812340f7f0b9c7d11723/License.txt) | [`3d56c95`](https://github.com/dotnet/roslyn/tree/3d56c95bad984d562e02812340f7f0b9c7d11723) |

## Why each is here

### Newtonsoft.Json

[github.com/JamesNK/Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json)

Old and widely used code that builds for many frameworks: some 660 `#if` decide what is compiled. It reads
types by reflection, writes IL with `ILGenerator`, and overloads one conversion operator for every
primitive type.

### Serilog

[github.com/serilog/serilog](https://github.com/serilog/serilog)

Overloads that differ in little: `params` arrays beside `params ReadOnlySpan`, generic ones, and
priorities between them. Small, and quick to compile, so a good one to begin with.

Not compiled for .NET 8. Left out of the profile `unity`: needs C# 13.

### Dapper

[github.com/DapperLib/Dapper](https://github.com/DapperLib/Dapper)

Iterators, `async` and `dynamic` in one file of 4300 lines, and a mapper that writes its own IL at run
time. It needs what the regex generator of the SDK writes.

Left out of the profile `unity`: needs C# 12.

### NodaTime

[github.com/nodatime/nodatime](https://github.com/nodatime/nodatime)

Structs that behave like numbers: more than 130 operators, interfaces implemented explicitly, `readonly`
members. One operator taken for another gives a wrong date.

Left out of the profile `unity`: needs C# 12.

### MoreLinq

[github.com/morelinq/MoreLINQ](https://github.com/morelinq/MoreLINQ)

Iterators: 166 `yield`s, many in local functions so that arguments are checked first. A generated file of
7300 lines wraps every operator, which makes for many overloads that take lambdas.

Left out of the profile `unity`: needs C# 13.

### Polly

[github.com/App-vNext/Polly](https://github.com/App-vNext/Polly)

`async` over `ValueTask`, with state passed through generic parameters to lambdas that capture nothing.

Not compiled for .NET 8. Left out of the profile `unity`: needs C# 13.

### Humanizer

[github.com/Humanizr/Humanizer](https://github.com/Humanizr/Humanizer)

Tables of words for dozens of languages, `switch` expressions and records. It is the one library with a
source generator of its own, so it checks that the output of a generator compiles.

Left out of the profile `unity`: needs C# 12.

### FluentValidation

[github.com/FluentValidation/FluentValidation](https://github.com/FluentValidation/FluentValidation)

Fluent generics: one chain of calls infers its type arguments from expression trees, step after step.

Left out of the profile `unity`: needs C# 11.

### Markdig

[github.com/xoofx/markdig](https://github.com/xoofx/markdig)

A fast parser: generic structs with interface constraints, spans, `stackalloc` and `goto`, and the `field`
keyword of C# 14.

Not compiled for .NET 8. Left out of the profile `unity`: needs C# 14.

### YamlDotNet

[github.com/aaubry/YamlDotNet](https://github.com/aaubry/YamlDotNet)

Plain object-oriented code: events, a wide class hierarchy, generic constraints, structs passed by `in`.
It is here for being ordinary.

Left out of the profile `unity`: needs C# 12.

### CsvHelper

[github.com/JoshClose/CsvHelper](https://github.com/JoshClose/CsvHelper)

A parser that uses the newest there is: SIMD, `ref struct`s, spans and extension blocks, beside records
that take part in `dynamic` binding.

Not compiled for .NET 8. Left out of the profile `unity`: needs C# 13.

### Stateless

[github.com/dotnet-state-machine/stateless](https://github.com/dotnet-state-machine/stateless)

Everything is nested in `StateMachine<TState, TTrigger>`, a class in some thirty parts. Nested types have
to carry the type parameters of the types around them.

### Scriban

[github.com/scriban/scriban](https://github.com/scriban/scriban)

A parser and an interpreter whose `async` half is generated from the other. 250 partial declarations and
317 `#if`.

### LiteDB

[github.com/litedb-org/LiteDB](https://github.com/litedb-org/LiteDB)

Iterators, locks, buffers read through pointers, imports of native functions, and a translator of LINQ
expressions to its own query language.

Left out of the profile `unity`: needs C# 12.

### Bogus

[github.com/bchavez/Bogus](https://github.com/bchavez/Bogus)

Rules given as expression trees, and generated data from a fixed seed: a program that uses it prints the
same text only if every step is the same.

Left out of the profile `unity`: needs C# 12.

### BepuPhysics2

[github.com/bepu/bepuphysics2](https://github.com/bepu/bepuphysics2)

The hardest on structs: 8000 uses of vector types, 250 type parameters constrained to `unmanaged`, 2400
`in` parameters, pointers, explicit layout and static abstract members. The simulation adds up small
errors, so a wrong instruction changes the result.

Left out of the profile `unity`: needs C# 12.

### LiteNetLib

[github.com/RevenantX/LiteNetLib](https://github.com/RevenantX/LiteNetLib)

Native sockets for Windows and for Unix through `[DllImport]`, whose library names are constants, and
packets read and written through pointers.

### BouncyCastle

[github.com/bcgit/bc-csharp](https://github.com/bcgit/bc-csharp)

Size: 2300 files and 468 000 lines, with tables in single files of 23 000 lines and a line of 23 000
characters. Bit arithmetic throughout, where one wrong instruction gives another hash.

Left out of the profile `unity`: needs C# 13.

### MathNet.Numerics

[github.com/mathnet/mathnet-numerics](https://github.com/mathnet/mathnet-numerics)

Very long bodies: a file of 7600 lines translated from Fortran, with 484 `goto`s in it, and arrays of
constants on a line of 29 000 characters. Overloads for four number types, and operators between matrices.

Not compiled for .NET 8 and 9.

### LanguageExt.Core

[github.com/louthy/language-ext](https://github.com/louthy/language-ext)

The hardest on type inference: higher kinds emulated with generics nested many deep, 2200 operators, 820
extension blocks and static abstract members. Most of it is one expression that has to infer everything,
and a compiler that is not careful there takes minutes.

Not compiled for .NET 8 and 9. Left out of the profile `unity`: needs C# 14.

### FastExpressionCompiler

[github.com/dadhi/FastExpressionCompiler](https://github.com/dadhi/FastExpressionCompiler)

Four files, one of them of 15 000 lines, that turn expression trees into IL with some 770 uses of
`ILGenerator` and its opcodes. What they write at run time runs only if they were compiled right.

Left out of the profile `unity`: needs C# 13.

### UniTask

[github.com/Cysharp/UniTask](https://github.com/Cysharp/UniTask)

Tasks that are structs, with builders, awaiters and state machines of its own for `async`, kept in pools
and handed on by `ref`. `WhenAll` and `WhenAny` are generated for up to fifteen type parameters, and every
operator of its LINQ is written out by hand.

### Morpeh

[github.com/scellecs/morpeh](https://github.com/scellecs/morpeh)

Structs that are only ever reached by reference: `ref` returns out of arrays that are pinned and read
through pointers, and enumerators that are structs. Some 290 methods are marked to be inlined.

### VContainer

[github.com/hadashiA/VContainer](https://github.com/hadashiA/VContainer)

Reflection over the constructors, fields and properties of what it makes, so the metadata a compiler writes
for a program decides what the program does.

### Constructions

One interface implemented in several constructions by one type, such as `IStore<int, string>` and
`IStore<string, string>`, and reached through type parameters. None of the others does this with indexers,
properties, events and static abstract members at once.

Left out of the profile `unity`: needs C# 11.

### UnityConstructions

What C# looks like in a Unity project: `==` and `bool` of objects that can be destroyed, beside `?.` and
`??` that do not ask them; coroutines; fields found by reflection, in their order; structs changed through
references; masks and vectors that rely on conversions; unmanaged memory; delegates of `UnityAction`. It is
compiled against a small stand-in for UnityEngine, which is written for it.

Left out of the profile `modern`: it is about C# 9. Left out of the profile `release`: it is about C# 9.

### Roslyn

[github.com/dotnet/roslyn](https://github.com/dotnet/roslyn)

Everything else at once: 2200 files and 787 000 lines, a generated file of 39 000, 1300 property patterns,
870 `switch` expressions, nullable structs, and local functions inside generic methods.

Large: run only when it is named, or with `--all`. Not compiled for .NET 8 and 9. Left out of the profile `unity`: needs C# 14.
