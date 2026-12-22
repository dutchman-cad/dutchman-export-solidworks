using System;

namespace Dutchman.Export
{
    /// <summary>One direction of a SolidWorks extrude, as plain values.</summary>
    public sealed class ExtrudeSide
    {
        /// <summary>SolidWorks' own name for the end condition, such as swEndCondBlind.</summary>
        public string EndCondition;
        /// <summary>In meters. For a mid-plane extrude it is the whole thickness.</summary>
        public double Depth;
    }

    /// <summary>Turns the ends of a SolidWorks boss or cut into the model's extent. What has no exact match is refused by name.</summary>
    public static class Extrusion
    {
        /// <param name="second">The second direction, or null when the feature has one.</param>
        /// <param name="alongNormal">Whether the first direction goes along the sketch's normal.</param>
        public static JObj Extent(ExtrudeSide first, ExtrudeSide second, bool alongNormal)
        {
            string direction = alongNormal ? "positive" : "negative";
            if (second == null)
            {
                switch (first.EndCondition)
                {
                    case "swEndCondBlind": return new JObj().Add("type", "distance").Add("distance_mm", DepthMm(first)).Add("direction", direction);
                    case "swEndCondMidPlane": return new JObj().Add("type", "distance").Add("distance_mm", DepthMm(first)).Add("direction", "symmetric");
                    case "swEndCondThroughAll": return new JObj().Add("type", "through_all").Add("direction", direction);
                    case "swEndCondThroughAllBoth": return new JObj().Add("type", "through_all").Add("direction", "symmetric");
                    default: throw new InvalidOperationException("the end condition " + first.EndCondition + " is not translated");
                }
            }
            if (first.EndCondition == "swEndCondThroughAll" && second.EndCondition == "swEndCondThroughAll")
                return new JObj().Add("type", "through_all").Add("direction", "symmetric");
            if (first.EndCondition != "swEndCondBlind" || second.EndCondition != "swEndCondBlind")
                throw new InvalidOperationException("the two directions end at " + first.EndCondition + " and " + second.EndCondition + ", which is not translated");
            // The model's first distance always goes along the normal.
            return new JObj().Add("type", "two_sides").Add("distance_mm", DepthMm(alongNormal ? first : second)).Add("distance2_mm", DepthMm(alongNormal ? second : first));
        }

        private static double DepthMm(ExtrudeSide side)
        {
            double mm = Units.MToMm(side.Depth);
            if (!(mm > 0) || double.IsInfinity(mm)) throw new InvalidOperationException("the depth is not a positive length");
            return mm;
        }
    }
}
