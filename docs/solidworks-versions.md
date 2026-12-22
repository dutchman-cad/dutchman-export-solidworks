# SolidWorks versions

What has been tried, and what it showed. Add a row for each version you run the exporter on.

| SolidWorks | Attaches | Compiles with C# 5 and .NET Framework 4 | Notes |
|---|---|---|---|
| 3DEXPERIENCE R2027x (revision 35.0.0) | yes | yes, against interop files 35.0.0.5115 | Starts only through the platform's desktop shortcut, so the exporter attaches to a running SolidWorks and never starts one. |

## Confirmed on real parts

With 3DEXPERIENCE R2027x, revision 35.0.0:

- `Marshal.GetActiveObject("SldWorks.Application")` finds the SolidWorks that the platform started.
- The three built-in planes come before the origin in the feature tree.
- A sketch that an extrude, a sweep, a loft, or an edge flange uses is in the tree before that feature and is also its
  child. A Hole Wizard feature's two sketches are only its children.
- `IDimension.GetSystemValue3` gives meters and radians, and a plain count for a pattern's number of copies.
- `ISketch.ModelToSketchTransform` multiplies a point as a row, then adds the move, in meters.
- `AccessSelections` works on a part that is opened read-only, but the part can then count as changed. The program that
  step 1 adds does not call it.

## To confirm on a real part

- The mark for features after the rollback bar.
- Global variables, equations, and dimensions that only measure.
- The type names in `addin/core/Timeline.cs` for lights, folders, and other items that are not features, as far as they
  are not in the parts tried so far. The program prints each one it passes over, and a type that is not in that list is
  listed as a feature.
