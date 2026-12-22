using System;

namespace Dutchman.Export
{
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

        /// <summary>The sides' slope in degrees: positive when the shape widens away from the sketch, as in SolidCraft.</summary>
        public static void AddTaper(JObj feature, ExtrudeSide first, ExtrudeSide second, bool alongNormal)
        {
            // The model's first distance always goes along the normal, and so does its first slope.
            ExtrudeSide one = second == null || alongNormal ? first : second, two = one == first ? second : first;
            feature.Add("taper_deg", TaperDeg(one));
            string type = (string)((JObj)feature.Get("extent")).Get("type");
            // An explicit zero, because SolidCraft would otherwise give the second side the slope of the first.
            if (type == "two_sides") feature.Add("taper2_deg", TaperDeg(two));
            else if (TaperDeg(first) != 0 && second != null) throw new InvalidOperationException("a draft on a feature that goes through all both ways is not translated");
        }

        private static double TaperDeg(ExtrudeSide side)
        {
            if (!side.Draft) return 0;
            double degrees = Units.RadToDeg(side.DraftAngle);
            if (!(degrees >= 0 && degrees < 90)) throw new InvalidOperationException("the draft angle is not between 0 and 90 degrees");
            return side.DraftOutward ? degrees : -degrees;
        }

        private static double DepthMm(ExtrudeSide side)
        {
            double mm = Units.MToMm(side.Depth);
            if (!(mm > 0) || double.IsInfinity(mm)) throw new InvalidOperationException("the depth is not a positive length");
            return mm;
        }
    }
}
