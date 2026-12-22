# Contributing

Contributions are welcome. The neutral model and `solidcraft-emit` are shared by all Dutchman exporters, so when they cannot
express something, open an issue first. Do not change them here. CI reports drift.

## The merge gate: a recorded run

GitHub runners have no SolidWorks. CI builds and tests the pure logic and the Rust program, but not `addin/solidworks`. So a
pull request that touches `addin/solidworks/` or `addin/batch/` needs a recorded run on a computer with SolidWorks: build with
`addin/build.ps1`, open a part, run `dutchman-export-solidworks-batch.exe`, and paste what it printed. Add a table with the
part, its features in SolidWorks, the features rebuilt, whether the volume is right, and what was left out and why. Say
plainly what was not tested.

## Rules

- **Never guess.** What cannot be read with certainty is left out and named with its reason.
- **Only read.** Never save, change, or close a document the exporter did not open.
- **No SolidWorks files.** Never commit the interop files or anything else from a SolidWorks installation.
- **No private data.** Never commit a `.model.json` file with a path or a user name in it. A saved SolidWorks part can hold
  the Windows user name.
- **Your own code.** Nothing from the SolidWorks SDK samples, other exporters, other converters, or any GPL, LGPL, or AGPL
  project. Reading the public API reference to learn what a call does is fine.

## Setup

- Rust (see `rust-version` in `Cargo.toml`) for the module program and `solidcraft-emit`.
- The .NET SDK for the logic project and its tests. The code is C# 5, so no `?.`, string interpolation, or expression-bodied
  members.
- To build the exporter: SolidWorks. The exporter compiles against the interop files in its `api\redist` folder.

## Before you push

```
cargo fmt --all
cargo clippy --workspace --all-targets -- -D warnings
cargo test --workspace
dotnet run --project addin/tests/DutchmanExport.Tests.csproj
python scripts/check-oxford-comma.py
```

## Style

US English. Plain words in commit messages and issues. Keep changes small and say what you tested.
