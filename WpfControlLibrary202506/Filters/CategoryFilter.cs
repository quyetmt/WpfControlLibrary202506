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
            if (elem.Category == null) return false;

#if REVIT2022 || REVIT2023
            return elem.Category.Id.IntegerValue == (int)_targetCategory;
#else
            return elem.Category.Id.Value == (int)_targetCategory;
#endif
        }

        public bool AllowReference(Reference reference, XYZ position) => true;
    }
}