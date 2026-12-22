using System;

namespace Dutchman.Export
{
    /// <summary>Plain geometry helpers. No SolidWorks objects in here.</summary>
    public static class Geo
    {
        public static double Dot(double[] a, double[] b) { return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]; }

        public static double[] Cross(double[] a, double[] b)
        {
            return new double[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        }

        public static bool Close(double[] a, double[] b, double tol)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!(Math.Abs(a[i] - b[i]) <= tol)) return false;
            return true;
        }

        /// <summary>Counter-clockwise sweep in radians from start to end around center, in (0, 2 pi].</summary>
        public static double CcwSweepRad(double cx, double cy, double sx, double sy, double ex, double ey)
        {
            double sweep = Math.Atan2(ey - cy, ex - cx) - Math.Atan2(sy - cy, sx - cx);
            while (sweep < 0) sweep += 2 * Math.PI;
            while (sweep >= 2 * Math.PI) sweep -= 2 * Math.PI;
            return sweep < 1e-12 ? 2 * Math.PI : sweep;
        }

        // SolidCraft's origin planes. XZ has y toward -Z, so that x cross y points along +Y.
        private static readonly string[] StandardName = { "XY", "XZ", "YZ" };
        private static readonly double[][] StandardX = { new double[] { 1, 0, 0 }, new double[] { 1, 0, 0 }, new double[] { 0, 1, 0 } };
        private static readonly double[][] StandardY = { new double[] { 0, 1, 0 }, new double[] { 0, 0, -1 }, new double[] { 0, 0, 1 } };

        /// <summary>
        /// The origin plane, in SolidCraft's convention, that has these axes, and the offset along its normal.
        /// Null when there is none, or when the sketch origin is not on that normal.
        /// </summary>
        public static string StandardPlane(double[] originMm, double[] x, double[] y, out double offsetMm)
        {
            offsetMm = 0;
            for (int i = 0; i < 3; i++)
            {
                if (!Close(x, StandardX[i], 1e-9) || !Close(y, StandardY[i], 1e-9)) continue;
                double[] n = Cross(StandardX[i], StandardY[i]);
                double off = Dot(originMm, n);
                if (!Close(originMm, new double[] { off * n[0], off * n[1], off * n[2] }, 1e-6)) return null;
                offsetMm = Units.Clean(off);
                return StandardName[i];
            }
            return null;
        }
    }
}
