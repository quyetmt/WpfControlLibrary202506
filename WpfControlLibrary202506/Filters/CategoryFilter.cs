using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfControlLibrary202506.Filters
{
    internal class CategoryFilter : ISelectionFilter
    {
        private readonly BuiltInCategory _targetCategory;

        public CategoryFilter(BuiltInCategory category)
        {
            _targetCategory = category;
        }

        public bool AllowElement(Element elem)
        {
            return elem.Category != null && elem.Category.Id.IntegerValue == (int)_targetCategory;
        }

        public bool AllowReference(Reference reference, XYZ position) => true;
    }
}
