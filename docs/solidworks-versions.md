# SolidWorks versions

What has been tried, and what it showed. Add a row for each version you run the exporter on.

| SolidWorks | Attaches | Compiles with C# 5 and .NET Framework 4 | Notes |
|---|---|---|---|
| 3DEXPERIENCE R2027x (revision 35.0.0) | not tried yet | not tried yet | Starts only through the platform's desktop shortcut, so the exporter attaches to a running SolidWorks and never starts one. |

## To confirm on a real part

These come from the public API reference or general knowledge, not from a run:

- `Marshal.GetActiveObject("SldWorks.Application")` finds the SolidWorks that the platform started.
- The interop files are in `api\redist` beside `SLDWORKS.exe`.
- The three built-in planes come before the origin in the feature tree.
- The type names in `addin/core/Timeline.cs` that are passed over as folders and other items that are not features. The
  program prints each one it passes over, and a type that is not in that list is listed as a feature.
- `IDimension.GetSystemValue3` gives meters and radians, and a plain count for a pattern's number of copies.
