using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Dutchman.Export
{
    /// <summary>Turns SolidWorks dimensions and global variables into the model's parameters.</summary>
    public static class Parameters
    {
        /// <summary>"D1@Sketch1" from SolidWorks' "D1@Sketch1@Part1.SLDPRT": the file's name is no part of the dimension's.</summary>
        public static string DimensionName(string fullName)
        {
            string[] parts = (fullName ?? "").Split('@');
            return parts.Length < 2 ? fullName : parts[0] + "@" + parts[1];
        }

        /// <summary>A dimension in the API's units: meters for "length", radians for "angle", a plain number for "unitless".</summary>
        public static JObj Dimension(string fullName, string quantity, double systemValue)
        {
            string unit = quantity == "length" ? "mm" : quantity == "angle" ? "deg" : "";
            double value = quantity == "length" ? Units.MToMm(systemValue) : quantity == "angle" ? Units.RadToDeg(systemValue) : Units.Clean(systemValue);
            string expression = Text(value) + (unit.Length > 0 ? " " + unit : "");
            return ModelBuilder.Parameter(DimensionName(fullName), "model", expression, unit, quantity, value);
        }

        private static readonly Regex Assignment = new Regex("^\\s*\"([^\"]+)\"\\s*=\\s*(.*?)\\s*$", RegexOptions.Singleline);
        private static readonly Regex Literal = new Regex(@"^([+-]?(?:\d+(?:\.\d*)?|\.\d+))\s*([A-Za-z]*)$");

        // Exact by definition: 1 in = 25.4 mm.
        private static readonly Dictionary<string, double> LengthInMm = new Dictionary<string, double>
        {
            { "mm", 1.0 }, { "cm", 10.0 }, { "m", 1000.0 }, { "in", 25.4 }, { "ft", 304.8 }
        };

        /// <summary>The left side of an equation such as "D1@Sketch1" = "Width" / 2, without its quotes, or null.</summary>
        public static string EquationTarget(string equation)
        {
            Match m = Assignment.Match(equation ?? "");
            return m.Success ? m.Groups[1].Value : null;
        }

        /// <summary>
        /// A global variable, when its equation is a plain number with or without a unit. Anything else returns null
        /// with the reason: a formula's unit cannot be told from the equation alone.
        /// </summary>
        public static JObj GlobalVariable(string equation, out string why)
        {
            why = null;
            Match m = Assignment.Match(equation ?? "");
            if (!m.Success) { why = "its equation could not be understood: " + equation; return null; }
            string name = m.Groups[1].Value, right = m.Groups[2].Value;
            Match literal = Literal.Match(right);
            double number;
            if (!literal.Success || !double.TryParse(literal.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                why = "it is a formula, and formulas are not read yet: " + right;
                return null;
            }
            string unit = literal.Groups[2].Value.ToLowerInvariant();
            double factor;
            if (unit.Length == 0) return ModelBuilder.Parameter(name, "user", Text(number), "", "unitless", Units.Clean(number));
            if (LengthInMm.TryGetValue(unit, out factor))
                return ModelBuilder.Parameter(name, "user", Text(number) + " " + unit, unit, "length", Units.Clean(number * factor));
            if (unit == "deg") return ModelBuilder.Parameter(name, "user", Text(number) + " deg", "deg", "angle", Units.Clean(number));
            if (unit == "rad") return ModelBuilder.Parameter(name, "user", Text(number) + " rad", "rad", "angle", Units.RadToDeg(number));
            why = "its unit is not known to this exporter: " + right;
            return null;
        }

        private static string Text(double v) { return Json.Number(v); }
    }
}
