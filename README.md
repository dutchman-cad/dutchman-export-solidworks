# dutchman-export-solidworks

Exports a SolidWorks part's feature history to a SolidCraft command script, from inside SolidWorks. It is a Dutchman
`cad-exporter` module and the sibling of [dutchman-export-inventor](https://github.com/dutchman-cad/dutchman-export-inventor)
and [dutchman-export-fusion](https://github.com/dutchman-cad/dutchman-export-fusion).

**This is the skeleton.** It lists a part's features and reads its parameters. It does not read any geometry yet, so it
does not make a usable SolidCraft design. The plan is in
[issue 1](https://github.com/dutchman-cad/dutchman-export-solidworks/issues/1).

## Parts

| Path | What it is |
|---|---|
| `addin/core/` | Pure logic: units (m to mm, radians to degrees), JSON, the timeline, and parameters. Compiles without SolidWorks. |
| `addin/solidworks/` | Reads the open part through SolidWorks' API. Builds only where SolidWorks is installed. |
| `addin/batch/` | `dutchman-export-solidworks-batch.exe`: attaches to the running SolidWorks and writes the open part's model. |
| `addin/tests/` | Unit tests for `addin/core` (a small runner, no test framework). |
| `model-schema/model.schema.json` | The neutral model (`dutchman-export.model/1`), shared with the other exporters. |
| `crates/solidcraft-emit` | Model JSON to SolidCraft script. Shared with the other exporters, unchanged. |
| `crates/dutchman-export-solidworks` | The module program (`info`, `install-addin`, `open-docs`, `emit`, `build`, `validate`). |

## Use

Open a part in SolidWorks, then run:

```
dutchman-export-solidworks-batch.exe OUT-BASE
```

It writes `OUT-BASE.model.json`, or the next free name such as `OUT-BASE (2).model.json`. It only reads: it never starts
or quits SolidWorks, never opens, changes, saves, or closes a document, and never moves the rollback bar.

## What is covered today

- **Name and units**: the document's name, its active configuration, and the units it shows. The model itself is always in
  millimeters and degrees.
- **Features**: every feature in tree order, with SolidWorks' own type name. Each is marked `unsupported` with the reason,
  because geometry is not read yet. A sketch stands just before the first feature that uses it. Suppressed features and
  features after the rollback bar are listed and marked as not part of the shape.
- **Parameters**: the dimensions that drive the part, and global variables that are a plain number with or without a unit.
  A warning names each one it leaves out: dimensions that only measure, and global variables with a formula.

Folders, the origin, and the built-in planes are not features. The program prints each one it passed over.

If a part has several configurations, only the active one is exported, and a warning names it.

## Build and test

Pure logic (any computer with the .NET SDK, and in CI on `windows-latest`):

```
dotnet run --project addin/tests/DutchmanExport.Tests.csproj
```

The exporter (only where SolidWorks is installed; it uses the C# compiler that is part of Windows). Start SolidWorks first,
or pass `-SolidWorksPath` with the folder that holds `SLDWORKS.exe`:

```
powershell -ExecutionPolicy Bypass -File addin/build.ps1        # writes addin/out
powershell -ExecutionPolicy Bypass -File addin/build.ps1 -Test  # unit tests with Windows' own compiler
```

The module program:

```
cargo fmt --all -- --check
cargo clippy --workspace --all-targets -- -D warnings
cargo test --workspace
```

Set `SOLIDCRAFT_CLI` to a `solidcraft-cli` binary to also check that each emitted script builds to the model's mass
properties.

Which SolidWorks versions have been tried is in [docs/solidworks-versions.md](docs/solidworks-versions.md).

## License

Apache-2.0. See `LICENSE`.
