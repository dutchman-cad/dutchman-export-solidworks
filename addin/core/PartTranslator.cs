using System;
using System.Collections.Generic;

namespace Dutchman.Export
{
    /// <summary>
    /// Translates one feature after the other from plain values into the model. A feature that has no exact translation
    /// throws an InvalidOperationException whose message is the reason that goes into the model.
    /// </summary>
    public sealed class PartTranslator
    {
        private readonly Dictionary<int, SketchBuilder> _sketches = new Dictionary<int, SketchBuilder>();
        private readonly BodyNames _bodies = new BodyNames();

        /// <summary>The feature in the model, or null when this version does not read its type.</summary>
        public JObj Translate(TreeItem item, string id)
        {
            if (item.Data is SketchData) return Sketch(item, (SketchData)item.Data, id);
            if (item.Data is ExtrudeData) return Extrude(item, (ExtrudeData)item.Data, id);
            return null;
        }

        /// <summary>A feature that is part of the shape was left out.</summary>
        public void LeftOut(TreeItem item)
        {
            if (!Timeline.IsSketch(item) && item.Type != "RefPlane" && item.Type != "RefAxis" && item.Type != "Helix") _bodies.Lose(item.Name + " is left out");
        }

        // ---- sketches ----

        private JObj Sketch(TreeItem item, SketchData data, string id)
        {
            if (data.Is3D) throw new InvalidOperationException("3D sketches are not translated");
            SketchBuilder sketch = new SketchBuilder(id, item.Name, SketchFrame.FromModelToSketch(data.ModelToSketch).Plane());
            foreach (SketchCurve c in data.Curves) Add(sketch, c);
            foreach (double[] p in data.Points) sketch.AddPoint(p[0], p[1]);
            JObj built = sketch.Build();
            if (item.Id.HasValue) _sketches[item.Id.Value] = sketch;
            return built;
        }

        private static void Add(SketchBuilder sketch, SketchCurve c)
        {
            switch (c.Kind)
            {
                case "swSketchLINE":
                    if (c.Infinite) throw new InvalidOperationException("it has an infinite line");
                    sketch.AddLine(c.Start[0], c.Start[1], c.End[0], c.End[1], c.Construction);
                    return;
                case "swSketchARC":
                    if (c.Circle) sketch.AddCircle(c.Center[0], c.Center[1], c.Radius, c.Construction);
                    else if (c.Turn != 1 && c.Turn != -1) throw new InvalidOperationException("an arc does not say which way it turns");
                    else sketch.AddArc(c.Center[0], c.Center[1], c.Start[0], c.Start[1], c.End[0], c.End[1], c.Turn < 0, c.Construction);
                    return;
                default: throw new InvalidOperationException("it has a curve of the kind " + c.Kind + ", which is not translated");
            }
        }

        /// <summary>The one flat sketch among a feature's children.</summary>
        private SketchBuilder SketchOf(TreeItem item)
        {
            TreeItem found = null;
            foreach (TreeItem child in item.Children)
            {
                if (!Timeline.IsSketch(child)) continue;
                if (found != null) throw new InvalidOperationException("it uses more than one sketch");
                found = child;
            }
            if (found == null) throw new InvalidOperationException("its sketch was not found");
            SketchBuilder sketch;
            if (!found.Id.HasValue || !_sketches.TryGetValue(found.Id.Value, out sketch))
                throw new InvalidOperationException("its sketch, " + found.Name + ", is left out");
            return sketch;
        }

        // ---- extrudes ----

        private JObj Extrude(TreeItem item, ExtrudeData e, string id)
        {
            bool cut = item.Type == "Cut";
            if (cut == (e.IsBase || e.IsBoss)) throw new InvalidOperationException("SolidWorks does not say clearly whether it adds or cuts");
            if (e.Thin) throw new InvalidOperationException("thin extrudes are not translated");
            if (e.PickedContours > 0) throw new InvalidOperationException("it uses picked contours of its sketch, which are not translated");
            if (e.Start != "swStartSketchPlane") throw new InvalidOperationException("it does not start on its sketch plane (" + e.Start + "), which is not translated");
            if (e.PickedDirection) throw new InvalidOperationException("it does not go straight out of its sketch, which is not translated");
            if (e.FlipSideToCut) throw new InvalidOperationException("it cuts away the outside of its sketch, which is not translated");
            SketchBuilder sketch = SketchOf(item);
            JArr profiles = sketch.DefaultProfiles();
            // Without "reverse", a boss goes along the sketch's normal and a cut goes against it.
            JObj extent = Extrusion.Extent(e.First, e.Second, cut == e.Reversed);
            if (!cut && (string)extent.Get("type") == "through_all") throw new InvalidOperationException("a boss that goes through all is not translated");
            JObj feature = new JObj().Add("id", id).Add("name", item.Name).Add("kind", "extrude").Add("suppressed", false)
                .Add("sketch", sketch.Id).Add("profiles", profiles);
            bool separate = !cut && (e.IsBase || !e.Merge);
            feature.Add("operation", cut ? "cut" : separate ? "new" : "join").Add("extent", extent);
            Extrusion.AddTaper(feature, e.First, e.Second, cut == e.Reversed);
            // The body names come last, so that a refused feature leaves them as they were.
            if (separate)
            {
                _bodies.Made(item.Name);
                feature.Add("body_name", item.Name);
            }
            else
            {
                JArr targets = _bodies.Targets(item.Name, e.Scoped, e.AutoScope, e.ScopeBodies);
                if (targets != null) feature.Add("targets", targets);
            }
            return feature;
        }
    }
}
