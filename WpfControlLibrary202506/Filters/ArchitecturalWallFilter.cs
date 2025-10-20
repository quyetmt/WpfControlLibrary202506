using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfControlLibrary202506.Filters
{
    public class ArchitecturalWallFilter : ISelectionFilter
    {
        private readonly Document _doc;
        private readonly string _targetWorksetName;

        public ArchitecturalWallFilter(Document doc, string targetWorksetName)
        {
            _doc = doc;
            _targetWorksetName = targetWorksetName;
        }

        public bool AllowElement(Element elem)
        {
            if (elem is Wall)
            {
                WorksetId wsId = elem.WorksetId;
                Workset ws = _doc.GetWorksetTable().GetWorkset(wsId);

                if (ws != null && ws.Name.Equals(_targetWorksetName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public bool AllowReference(Reference reference, XYZ position) => true;
    }
}
