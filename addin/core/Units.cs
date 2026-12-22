using System;

namespace Dutchman.Export
{
    /// <summary>
    /// SolidWorks' API gives lengths in meters and angles in radians, whatever units the document shows.
    /// The neutral model wants millimeters and degrees.
    /// </summary>
    public static class Units
    {
        public const double MToMmFactor = 1000.0;

        /// <summary>Round away floating point noise such as 1.0000000000000002.</summary>
        public static double Clean(double v)
        {
            double r = Math.Round(v, 9);
            return r == 0.0 ? 0.0 : r;
        }

        public static double MToMm(double m) { return Clean(m * MToMmFactor); }
        public static double RadToDeg(double rad) { return Clean(rad * 180.0 / Math.PI); }
    }
}
