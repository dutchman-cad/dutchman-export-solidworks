using System.Collections.Generic;

namespace Dutchman.Export
{
    /// <summary>One curve of a sketch, in meters and in the sketch's own coordinates.</summary>
    public sealed class SketchCurve
    {
        /// <summary>SolidWorks' own name for the kind, such as swSketchLINE.</summary>
        public string Kind;
        public bool Construction;
        public bool Infinite;
        public double[] Start;
        public double[] End;
        public double[] Center;
        public double Radius;
        /// <summary>The arc is a whole circle.</summary>
        public bool Circle;
        /// <summary>1 when the arc runs counter-clockwise from its start to its end, -1 when clockwise.</summary>
        public int Turn;
    }

    /// <summary>What SolidWorks says about a sketch, as plain values.</summary>
    public sealed class SketchData
    {
        public bool Is3D;
        /// <summary>The numbers of ISketch.ModelToSketchTransform.</summary>
        public double[] ModelToSketch;
        public readonly List<SketchCurve> Curves = new List<SketchCurve>();
        public readonly List<double[]> Points = new List<double[]>();
    }

    /// <summary>One direction of a SolidWorks extrude, as plain values.</summary>
    public sealed class ExtrudeSide
    {
        /// <summary>SolidWorks' own name for the end condition, such as swEndCondBlind.</summary>
        public string EndCondition;
        /// <summary>In meters. For a mid-plane extrude it is the whole thickness.</summary>
        public double Depth;
        public bool Draft;
        public bool DraftOutward;
        /// <summary>In radians, never negative.</summary>
        public double DraftAngle;
    }

    /// <summary>What SolidWorks says about an extruded boss or cut, as plain values.</summary>
    public sealed class ExtrudeData
    {
        public bool IsBase;
        public bool IsBoss;
        public ExtrudeSide First;
        /// <summary>The second direction, or null when the feature has one.</summary>
        public ExtrudeSide Second;
        public bool Reversed;
        public bool FlipSideToCut;
        public bool Thin;
        public bool Merge;
        /// <summary>How many contours were picked. 0 means the whole sketch.</summary>
        public int PickedContours;
        /// <summary>SolidWorks' own name for where the extrude starts, such as swStartSketchPlane.</summary>
        public string Start;
        /// <summary>The extrude follows a picked direction instead of the sketch's normal.</summary>
        public bool PickedDirection;
        /// <summary>The feature is limited to some bodies.</summary>
        public bool Scoped;
        /// <summary>SolidWorks picks those bodies itself.</summary>
        public bool AutoScope;
        /// <summary>The names of the picked bodies, as they were just before the feature.</summary>
        public readonly List<string> ScopeBodies = new List<string>();
    }
}
