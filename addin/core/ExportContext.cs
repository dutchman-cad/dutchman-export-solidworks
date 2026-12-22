using System.Collections.Generic;

namespace Dutchman.Export
{
    /// <summary>Warnings and ids collected while one part is read.</summary>
    public sealed class ExportContext
    {
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _notFeatures = new List<string>();
        private int _next;

        public IList<string> Warnings { get { return _warnings; } }

        /// <summary>Tree items that are not features (folders, the origin, the built-in planes), as "name (type)".</summary>
        public IList<string> NotFeatures { get { return _notFeatures; } }

        public void Warn(string message)
        {
            _warnings.Add(message);
        }

        /// <summary>The next timeline id: t1, t2, ...</summary>
        public string NextId()
        {
            _next++;
            return "t" + _next;
        }
    }
}
