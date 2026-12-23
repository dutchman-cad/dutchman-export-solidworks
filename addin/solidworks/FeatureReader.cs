using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace Dutchman.Export.Sw
{
    /// <summary>
    /// Copies what defines a feature out of SolidWorks' objects into plain values. It never calls ModifyDefinition.
    /// </summary>
    public sealed class FeatureReader
    {
        private readonly IModelDoc2 _doc;

        public FeatureReader(IModelDoc2 doc) { _doc = doc; }

        /// <summary>The feature's data, or null when this version does not read its type.</summary>
        public object Read(IFeature f, string type)
        {
            switch (type)
            {
                case "ProfileFeature":
                case "3DProfileFeature": return Sketch((ISketch)f.GetSpecificFeature2());
                case "Extrusion":
                case "Boss":
                case "Cut": return Extrude(f.GetDefinition() as IExtrudeFeatureData2);
                default: return null;
            }
        }

        // ---- sketches ----

        private static SketchData Sketch(ISketch sketch)
        {
            SketchData data = new SketchData { Is3D = sketch.Is3D() };
            if (data.Is3D) return data;
            data.ModelToSketch = Numbers(sketch.ModelToSketchTransform.ArrayData);
            foreach (ISketchSegment segment in Items(sketch.GetSketchSegments())) data.Curves.Add(Curve(segment));
            foreach (ISketchPoint point in Items(sketch.GetSketchPoints2())) data.Points.Add(At(point));
            return data;
        }

        private static SketchCurve Curve(ISketchSegment segment)
        {
            SketchCurve c = new SketchCurve { Kind = ((swSketchSegments_e)segment.GetType()).ToString(), Construction = segment.ConstructionGeometry };
            ISketchLine line = segment as ISketchLine;
            ISketchArc arc = segment as ISketchArc;
            if (line != null)
            {
                c.Infinite = line.Infinite;
                c.Start = At((ISketchPoint)line.GetStartPoint2());
                c.End = At((ISketchPoint)line.GetEndPoint2());
            }
            else if (arc != null)
            {
                c.Start = At((ISketchPoint)arc.GetStartPoint2());
                c.End = At((ISketchPoint)arc.GetEndPoint2());
                c.Center = At((ISketchPoint)arc.GetCenterPoint2());
                c.Radius = arc.GetRadius();
                c.Circle = arc.IsCircle() == 1;
                c.Turn = arc.GetRotationDir();
            }
            return c;
        }

        private static double[] At(ISketchPoint p) { return new[] { p.X, p.Y }; }

        // ---- extrudes ----

        private ExtrudeData Extrude(IExtrudeFeatureData2 d)
        {
            if (d == null) throw new InvalidOperationException("SolidWorks gave no definition for it");
            object direction1, direction2;
            int type1, type2;
            ExtrudeData e = new ExtrudeData
            {
                IsBase = d.IsBaseExtrude(), IsBoss = d.IsBossFeature(), Reversed = d.ReverseDirection, FlipSideToCut = d.FlipSideToCut,
                Thin = d.IsThinFeature(), Merge = d.Merge, Start = ((swStartConditions_e)d.FromType).ToString(),
                Scoped = d.FeatureScope, AutoScope = d.AutoSelect, First = Side(d, true), Second = d.BothDirections ? Side(d, false) : null
            };
            WithSelections(d.AccessSelections(_doc, null), d.ReleaseSelectionAccess, delegate
            {
                e.PickedContours = d.GetContoursCount();
                d.GetDirectionReference(out direction1, out type1, out direction2, out type2);
                e.PickedDirection = type1 != -1;
                foreach (IBody2 body in Items(d.FeatureScopeBodies)) e.ScopeBodies.Add(body.Name);
            });
            return e;
        }

        private static ExtrudeSide Side(IExtrudeFeatureData2 d, bool forward)
        {
            return new ExtrudeSide
            {
                EndCondition = ((swEndConditions_e)d.GetEndCondition(forward)).ToString(), Depth = d.GetDepth(forward),
                Draft = d.GetDraftWhileExtruding(forward), DraftOutward = d.GetDraftOutward(forward), DraftAngle = d.GetDraftAngle(forward)
            };
        }

        // ---- helpers ----

        /// <summary>
        /// Reads what a feature picked. SolidWorks rolls the part back to just before the feature for that, and only
        /// ReleaseSelectionAccess brings it forward again, so that is called after an error too.
        /// </summary>
        private static void WithSelections(bool access, Action release, Action read)
        {
            if (!access) throw new InvalidOperationException("SolidWorks does not let its picked items be read");
            try { read(); }
            finally { release(); }
        }

        /// <summary>The items of an array that the API returns as a plain object. Nothing at all is an empty array.</summary>
        private static IEnumerable<object> Items(object returned)
        {
            IEnumerable list = returned as IEnumerable;
            return list == null ? new object[0] : list.Cast<object>();
        }

        private static double[] Numbers(object returned) { return Items(returned).Select(n => Convert.ToDouble(n)).ToArray(); }
    }
}
