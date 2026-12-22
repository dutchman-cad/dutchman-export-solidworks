using System;
using System.Collections.Generic;
using Dutchman.Export;

namespace Dutchman.Export.Tests
{
    /// <summary>A tiny test runner, so CI and a computer with SolidWorks need no test framework.</summary>
    public static class Program
    {
        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            UnitTests();
            JsonTests();
            DimensionTests();
            GlobalVariableTests();
            TypeNameTests();
            TimelineTests();
            RolledBackTests();
            RootTests();
            DesignFileTests();
            Console.WriteLine(_passed + " passed, " + _failed + " failed");
            return _failed == 0 ? 0 : 1;
        }

        private static void Check(bool condition, string what)
        {
            if (condition) { _passed++; return; }
            _failed++;
            Console.Error.WriteLine("FAIL: " + what);
        }

        private static void Near(double actual, double expected, string what)
        {
            Check(Math.Abs(actual - expected) < 1e-9, what + ": expected " + expected + " got " + actual);
        }

        private static string W(object v) { return Json.Write(v, false); }

        private static void UnitTests()
        {
            Near(Units.MToMm(0.0254), 25.4, "m to mm");
            Near(Units.RadToDeg(Math.PI), 180, "rad to deg");
            Check(W(Units.MToMm(0.1 + 0.2)) == "300", "floating point noise is removed");
            Check(W(Units.MToMm(-0.0)) == "0", "no negative zero");
        }

        private static void JsonTests()
        {
            JObj o = new JObj().Add("b", 1).Add("a", new JArr(1.5, "x\"\\\n", true, null));
            Check(W(o) == "{\"b\":1,\"a\":[1.5,\"x\\\"\\\\\\n\",true,null]}", "keys keep their order and strings are escaped: " + W(o));
            try { Json.Number(double.NaN); Check(false, "NaN is refused"); }
            catch (ArgumentException) { Check(true, "NaN is refused"); }
        }

        private static void DimensionTests()
        {
            string p = W(Parameters.Dimension("D1@Sketch1@Part1.SLDPRT", "length", 0.04));
            Check(p == "{\"name\":\"D1@Sketch1\",\"kind\":\"model\",\"expression\":\"40 mm\",\"unit\":\"mm\",\"quantity\":\"length\",\"value\":40}", "length: " + p);
            p = W(Parameters.Dimension("D2@Sketch1@Part1.SLDPRT", "angle", Math.PI / 4));
            Check(p.Contains("\"expression\":\"45 deg\"") && p.Contains("\"value\":45"), "angle: " + p);
            p = W(Parameters.Dimension("D1@LPattern1@Part1.SLDPRT", "unitless", 4));
            Check(p.Contains("\"expression\":\"4\"") && p.Contains("\"unit\":\"\""), "count: " + p);
            Check(Parameters.DimensionName("Depth") == "Depth", "a name without a feature is kept");
        }

        private static JObj Variable(string equation)
        {
            string why;
            JObj p = Parameters.GlobalVariable(equation, out why);
            Check((p == null) == !string.IsNullOrEmpty(why), "a variable is read, or left out with a reason: " + equation);
            return p;
        }

        private static void GlobalVariableTests()
        {
            string p = W(Variable("\"Wall\" = 3mm"));
            Check(p == "{\"name\":\"Wall\",\"kind\":\"user\",\"expression\":\"3 mm\",\"unit\":\"mm\",\"quantity\":\"length\",\"value\":3}", "length variable: " + p);
            p = W(Variable("\"Width\"= 1.5 in"));
            Check(p.Contains("\"expression\":\"1.5 in\"") && p.Contains("\"value\":38.1"), "inches become mm: " + p);
            p = W(Variable("\"Tilt\"=30deg"));
            Check(p.Contains("\"quantity\":\"angle\"") && p.Contains("\"value\":30"), "angle variable: " + p);
            p = W(Variable("\"Count\" = 4"));
            Check(p.Contains("\"quantity\":\"unitless\"") && p.Contains("\"value\":4"), "plain number: " + p);
            foreach (string unread in new[] { "\"A\" = \"Wall\" * 2", "\"A\" = 1 + 2", "\"A\" = 3 furlong", "\"A\" = 1,5", "\"A\" = ", "nonsense", null })
                Check(Variable(unread) == null, "left out: " + unread);
            Check(Parameters.EquationTarget("\"D1@Sketch1\" = \"Wall\" / 2") == "D1@Sketch1", "an equation names what it sets");
        }

        private static void TypeNameTests()
        {
            Check(Timeline.TypeName("Fillet", delegate { throw new InvalidOperationException(); }) == "Fillet", "GetTypeName is asked only for ICE");
            Check(Timeline.TypeName("ICE", delegate { return "Extrusion"; }) == "Extrusion", "an Instant3D feature gives its real type");
            Check(Timeline.TypeName("ICE", delegate { return ""; }) == "ICE", "an unknown real type keeps ICE");
        }

        private static TreeItem Item(int id, string name, string type, params TreeItem[] children)
        {
            TreeItem item = new TreeItem { Id = id, Name = name, Type = type };
            item.Children.AddRange(children);
            return item;
        }

        private static string Names(JArr timeline)
        {
            List<string> names = new List<string>();
            foreach (JObj item in timeline) names.Add((string)item.Get("name"));
            return string.Join(",", names.ToArray());
        }

        private static void TimelineTests()
        {
            TreeItem suppressed = Item(9, "Fillet1", "Fillet");
            suppressed.Suppressed = true;
            TreeItem broken = Item(10, "Bad1", "Shell");
            broken.Problem = "no answer";
            List<TreeItem> tree = new List<TreeItem>
            {
                Item(1, "Comments", "CommentsFolder"),
                Item(2, "Front Plane", "RefPlane"),
                Item(3, "Origin", "OriginProfileFeature"),
                Item(5, "Boss-Extrude1", "Extrusion", Item(4, "Sketch1", "ProfileFeature")),
                Item(4, "Sketch1", "ProfileFeature"),
                Item(6, "Plane1", "RefPlane"),
                Item(7, "Folder1", "FtrFolder", Item(8, "Cut-Extrude1", "Cut", Item(4, "Sketch1", "ProfileFeature"), Item(20, "Note1", "Odd"))),
                suppressed,
                broken,
                Item(11, "Mystery1", "NeverSeenBefore")
            };
            ExportContext ctx = new ExportContext();
            JArr timeline = Timeline.Build(tree, "Default", ctx);
            Check(Names(timeline) == "Sketch1,Boss-Extrude1,Plane1,Cut-Extrude1,Fillet1,Bad1,Mystery1", "tree order; each sketch once, before its first use: " + Names(timeline));
            Check(string.Join(",", ctx.NotFeatures) == "Comments (CommentsFolder),Front Plane (RefPlane),Origin (OriginProfileFeature),Folder1 (FtrFolder)", "items that are not features are named: " + string.Join(",", ctx.NotFeatures));
            Check(ctx.Warnings.Count == 1 && ctx.Warnings[0].Contains("Note1 (Odd)"), "a part of a feature that is not a sketch is named");
            JObj first = (JObj)timeline[0];
            Check(W(first) == "{\"id\":\"t1\",\"name\":\"Sketch1\",\"kind\":\"unsupported\",\"suppressed\":false,\"fusion_type\":\"ProfileFeature\",\"source_type\":\"ProfileFeature\",\"reason\":\"" + Timeline.NotReadYet + "\"}", "entry: " + W(first));
            JObj off = (JObj)timeline[4];
            Check((bool)off.Get("suppressed") && (string)off.Get("reason") == "suppressed in configuration Default", "a suppressed feature is listed as such");
            Check((string)((JObj)timeline[5]).Get("reason") == "could not be read: no answer", "an unreadable feature gives its reason");
            JArr unnumbered = Timeline.Build(new List<TreeItem> { new TreeItem { Name = "A", Type = "X" }, new TreeItem { Name = "A", Type = "X" } }, "Default", new ExportContext());
            Check(unnumbered.Count == 2, "features without a number are never merged");
            JArr noOrigin = Timeline.Build(new List<TreeItem> { Item(1, "Plane1", "RefPlane") }, "Default", new ExportContext());
            Check(noOrigin.Count == 1, "without an origin no plane is taken for a built-in one");
            ExportContext notes = new ExportContext();
            JArr none = Timeline.Build(new List<TreeItem> { Item(1, "Annotations", "DetailCabinet", Item(17, "Notes", "NotesAreaFtrFolder"), Item(18, "Notes1___EndTag___", "NotesAreaFtrFolder")) }, "Default", notes);
            Check(none.Count == 0 && notes.NotFeatures.Count == 3, "the folders inside Annotations are not features");
        }

        private static void RolledBackTests()
        {
            TreeItem after = Item(2, "Cut1", "Cut");
            after.RolledBack = true;
            ExportContext ctx = new ExportContext();
            JArr timeline = Timeline.Build(new List<TreeItem> { Item(1, "Boss1", "Extrusion"), after }, "Default", ctx);
            JObj item = (JObj)timeline[1];
            Check((bool)item.Get("suppressed") && ((string)item.Get("reason")).Contains("rollback bar"), "a rolled back feature is listed but not part of the shape");
            Check(ctx.Warnings.Count == 1 && ctx.Warnings[0].Contains("rolled back"), "a rolled back part says so once");
        }

        private static void RootTests()
        {
            JObj units = new JObj().Add("length", "swINCHES").Add("angle", "swDEGREES");
            string r = W(ModelBuilder.Root("35.0.0", "Part1", "Default", units, new JArr(), new JArr(), new JArr(), new[] { "one" }));
            Check(r == "{\"schema\":\"dutchman-export.model/1\",\"source\":{\"app\":\"solidworks\",\"app_version\":\"35.0.0\",\"document\":\"Part1\",\"configuration\":\"Default\","
                + "\"document_units\":{\"length\":\"swINCHES\",\"angle\":\"swDEGREES\"}},\"units\":\"mm\",\"parameters\":[],\"timeline\":[],\"bodies\":[],\"warnings\":[\"one\"]}", "root: " + r);
        }

        private static void DesignFileTests()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dxi-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            try
            {
                string b = System.IO.Path.Combine(dir, "part");
                Check(DesignFiles.FreeDesignPath(b) == b + ".sc", "first design name");
                System.IO.File.WriteAllText(b + ".sc", "");
                Check(DesignFiles.FreeDesignPath(b) == b + " (2).sc", "an existing design is never replaced");
                Check(DesignFiles.FreeScriptPath(b + ".sc") == b + " (2).solidcraft.json", "the whole export takes the next free name");
                Check(DesignFiles.FreeScriptPath(b + " v1.2.SC") == b + " v1.2.solidcraft.json", "only the .sc ending is replaced");
                System.IO.File.WriteAllText(b + " (2).model.json", "");
                Check(DesignFiles.FreeScriptPath(b) == b + " (3).solidcraft.json", "an existing model file is never replaced");
                Check(DesignFiles.InstalledCli(new string[] { null, "", dir }) == null, "no installed SolidCraft");
                Check(DesignFiles.StartProblem(0) == null, "a SolidCraft that starts has no problem");
                Check(DesignFiles.StartProblem(-1073741511) == "SolidCraft did not start. It needs Windows 10 or newer.", "an older Windows is named");
                Check(DesignFiles.StartProblem(3).Contains("exit code 3"), "another start problem gives the code");
                string folder = System.IO.Path.Combine(dir, "SolidCraft");
                System.IO.Directory.CreateDirectory(folder);
                string cli = System.IO.Path.Combine(folder, "solidcraft-cli.exe");
                System.IO.File.WriteAllText(cli, "");
                Check(DesignFiles.InstalledCli(new string[] { null, dir }) == cli, "installed SolidCraft is found");
                Check(DesignFiles.InstalledClis(new string[] { dir, dir }).Count == 1, "one installed SolidCraft is listed once");
                Check(DesignFiles.ParseVersion("solidcraft-cli 0.66.0\n").Equals(new Version(0, 66, 0)), "a printed version is read");
                Check(DesignFiles.ParseVersion("") == null && DesignFiles.ParseVersion(null) == null, "no printed version");
                Check(DesignFiles.Newest(new Version[] { new Version(0, 49, 0), null, new Version(0, 66, 0), new Version(0, 9, 0) }) == 2, "the newest SolidCraft is used");
                Check(DesignFiles.Newest(new Version[] { null }) == -1, "no known version");
                Check(DesignFiles.VersionProblem(new Version(0, 49, 0)) == "SolidCraft 0.49.0 is too old for this exporter. Install SolidCraft 0.61 or newer and export again.", "an old SolidCraft is named");
                Check(DesignFiles.VersionProblem(new Version(0, 61, 0)) == null && DesignFiles.VersionProblem(null) == null, "a new enough SolidCraft has no problem");
            }
            finally { System.IO.Directory.Delete(dir, true); }
        }
    }
}
