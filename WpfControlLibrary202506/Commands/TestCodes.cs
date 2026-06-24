using Audit.Core;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Azure;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Azure.Documents;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using System.Xml;
using System.Xml.Linq;
using WpfControlLibrary202506.Filters;
using WpfControlLibrary202506.Windows;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Document = Autodesk.Revit.DB.Document;
using MessageBox = System.Windows.Forms.MessageBox;
using Path = System.IO.Path;
using Transform = Autodesk.Revit.DB.Transform;
using View = Autodesk.Revit.DB.View;

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    internal class TestCodes : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;
            try
            {
                Reference reference = uidoc.Selection.PickObject(ObjectType.Element, "Pick Revit Link");
                RevitLinkInstance link = doc.GetElement(reference) as RevitLinkInstance;
                if (link == null)
                    return Result.Failed;

                Document linkDoc = link.GetLinkDocument();

                if (linkDoc == null)
                {
                    TaskDialog.Show("Error", "Linked document is not loaded.");
                    return Result.Failed;
                }

                IList<Element> visibleLinkedElements = new FilteredElementCollector(doc, activeView.Id, link.Id)
                    .WhereElementIsNotElementType()
                    .ToList();

                //IList<Element> list_eles = new FilteredElementCollector(doc, activeView.Id)
                //    .WhereElementIsNotElementType()
                //    .ToElements();

                TaskDialog.Show("Visible Elements", $"Number of visible elements in the link: {visibleLinkedElements.Count}");


                List<Solid> resultSolids = new List<Solid>();
                using (Transaction tran = new Transaction(doc, "Creating Parts for Elements"))
                {
                    tran.Start();

                    foreach (Element element in visibleLinkedElements)
                    {
                        List<Solid> solids = GetSolids(element);
                        foreach (Solid solid in solids)
                        {
                            if (solid != null && solid.Volume > 0)
                            {
                                resultSolids.Add(solid);
                            }
                        }
                    }
                    Solid union = UnionAllSolids(resultSolids);

                    //get DirectShape
                    GeometryObject[] geosolid = new GeometryObject[] { union };
                    DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_GenericModel));
                    ds.SetShape(geosolid);

                    //// Copy visible elements from the linked document to the current document
                    //ICollection<ElementId> elementIdsToCopy = visibleLinkedElements.Select(e => e.Id).ToList();
                    //ICollection<ElementId> copiedIds = ElementTransformUtils.CopyElements(linkDoc, elementIdsToCopy, doc, link.GetTransform(), new CopyPasteOptions());
                    //// Create parts for the copied elements
                    //PartUtils.CreateParts(doc, copiedIds);

                    tran.Commit();
                }

                //using (Transaction tran = new Transaction(doc, "Creating Parts for Elements"))
                //{
                //    tran.Start();

                //    foreach (Element ele in visibleLinkedElements)
                //    {
                //        ICollection<ElementId> ids = new List<ElementId> { ele.Id };

                //        if (PartUtils.AreElementsValidForCreateParts(doc, ids))
                //        {
                //            PartUtils.CreateParts(doc, ids);

                //            doc.Regenerate();
                //        }
                //    }

                //    tran.Commit();
                //}

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
                return Result.Failed;
            }
        }

        // Helper method to get solids from an element
        private List<Solid> GetSolids(Element element)
        {
            List<Solid> solids = new List<Solid>();

            Options opt = new Options();

            opt.DetailLevel = ViewDetailLevel.Fine;

            GeometryElement geoElement = element.get_Geometry(opt);

            foreach (GeometryObject geoObj in geoElement)
            {
                if (geoObj is Solid solid && solid.Volume > 0)
                {
                    solids.Add(solid);
                }

                else if (geoObj is GeometryInstance geoInst)
                {
                    GeometryElement instGeo = geoInst.GetInstanceGeometry();

                    foreach (GeometryObject instObj in instGeo)
                    {
                        if (instObj is Solid instSolid && instSolid.Volume > 0)
                        {
                            solids.Add(instSolid);
                        }
                    }
                }
            }
            return solids;
        }

        // Helper method to union all solids
        private Solid UnionAllSolids(List<Solid> solids)
        {
            if (solids == null || solids.Count == 0)
                return null;

            Solid result = solids.First();

            foreach (Solid s in solids.Skip(1))
            {
                // Add validation before boolean operations
                if (s == null || s.Volume < 1e-6)
                    continue;

                try
                {
                    Solid temp = BooleanOperationsUtils.ExecuteBooleanOperation(
                        result,
                        s,
                        BooleanOperationsType.Union);

                    // Verify result is valid before updating
                    if (temp != null && temp.Volume > 1e-6)
                    {
                        result = temp;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Union failed: {ex.Message}");
                    // Skip invalid or non-intersecting solids
                }
            }

            return result;
        }
    }
}
