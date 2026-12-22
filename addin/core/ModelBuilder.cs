using System.Collections.Generic;

namespace Dutchman.Export
{
    /// <summary>Builds the pieces of the neutral model (model-schema/model.schema.json) from plain values.</summary>
    public static class ModelBuilder
    {
        public const string Schema = "dutchman-export.model/1";

        /// <summary>A feature the model has no translation for. The schema's own name for the field is fusion_type; it
        /// holds SolidWorks' type name, and source_type repeats it under a neutral name.</summary>
        public static JObj Unsupported(string id, string name, bool suppressed, string type, string why)
        {
            return new JObj().Add("id", id).Add("name", name).Add("kind", "unsupported").Add("suppressed", suppressed)
                .Add("fusion_type", type).Add("source_type", type).Add("reason", why);
        }

        /// <summary>A parameter whose value is already in the model's units: mm, degrees, or a plain number.</summary>
        public static JObj Parameter(string name, string kind, string expression, string unit, string quantity, double value)
        {
            return new JObj().Add("name", name).Add("kind", kind).Add("expression", expression)
                .Add("unit", unit).Add("quantity", quantity).Add("value", value);
        }

        /// <param name="documentUnits">What the document shows lengths and angles in. The model itself is always in mm and degrees.</param>
        public static JObj Root(string appVersion, string document, string configuration, JObj documentUnits,
            JArr parameters, JArr timeline, JArr bodies, IList<string> warnings)
        {
            JArr w = new JArr();
            foreach (string s in warnings) w.Add(s);
            JObj source = new JObj().Add("app", "solidworks").Add("app_version", appVersion).Add("document", document);
            if (!string.IsNullOrEmpty(configuration)) source.Add("configuration", configuration);
            if (documentUnits != null) source.Add("document_units", documentUnits);
            return new JObj().Add("schema", Schema).Add("source", source).Add("units", "mm")
                .Add("parameters", parameters).Add("timeline", timeline).Add("bodies", bodies).Add("warnings", w);
        }
    }
}
