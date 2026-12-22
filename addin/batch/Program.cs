using System;
using System.IO;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace Dutchman.Export.Sw
{
    /// <summary>
    /// Attaches to the SolidWorks that is already running and writes the open part's model.
    ///   dutchman-export-solidworks-batch.exe OUT-BASE
    /// writes OUT-BASE.model.json, or the next free name. It never starts or quits SolidWorks, never opens, changes,
    /// saves, or closes a document, and never replaces a file.
    /// </summary>
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("usage: dutchman-export-solidworks-batch OUT-BASE");
                return 2;
            }
            try
            {
                ISldWorks app = RunningSolidWorks.Attach();
                Console.WriteLine("solidworks " + app.RevisionNumber());
                IModelDoc2 doc = (IModelDoc2)app.ActiveDoc;
                if (doc == null || doc.GetType() != (int)swDocumentTypes_e.swDocPART)
                {
                    Console.Error.WriteLine("error: open a part in SolidWorks first");
                    return 4;
                }
                PartReader reader = new PartReader(app, doc);
                JObj model = reader.Read();
                string script = DesignFiles.FreeScriptPath(Path.GetFullPath(args[0]));
                string path = script.Substring(0, script.Length - ".solidcraft.json".Length) + ".model.json";
                File.WriteAllText(path, Json.Write(model, true) + "\n", new UTF8Encoding(false));
                // Only the file's name, so this output can go in a pull request as it is.
                Console.WriteLine("model " + Path.GetFileName(path));
                Console.WriteLine("features " + ((JArr)model.Get("timeline")).Count);
                Console.WriteLine("parameters " + ((JArr)model.Get("parameters")).Count);
                foreach (string item in reader.Context.NotFeatures) Console.WriteLine("not a feature " + item);
                foreach (string warning in reader.Context.Warnings) Console.WriteLine("warning " + warning);
                return 0;
            }
            catch (InvalidOperationException ex)
            {
                Console.Error.WriteLine("error: " + ex.Message);
                return 3;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("error: " + ex);
                return 1;
            }
        }
    }
}
