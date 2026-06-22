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
                using (Transaction tran = new Transaction(doc, "Creating Parts for Elements"))
                {
                    tran.Start();

                    Reference reference =
    uidoc.Selection.PickObject(
        Autodesk.Revit.UI.Selection.ObjectType.LinkedElement,
        "Select element in linked model");

                    RevitLinkInstance linkInstance =
                        doc.GetElement(reference.ElementId)
                        as RevitLinkInstance;

                    Document linkDoc =
                        linkInstance.GetLinkDocument();

                    Element linkedElement = linkDoc.GetElement(reference.ElementId) as Element;
                        linkDoc.GetElement(reference.LinkedElementId);

                    TaskDialog.Show(
                        "Selected",
                        $"{linkedElement.Id}\n{linkedElement.Name}");

                    FamilyInstance fi =
    linkedElement as FamilyInstance;

                    if (fi != null)
                    {
                        string familyName =
                            fi.Symbol.Family.Name;

                        TaskDialog.Show(
                            "Family Name",
                            familyName);
                    }



                    //Reference reference = uidoc.Selection.PickObject(ObjectType.Element, "Pick Revit Link");
                    //RevitLinkInstance link = doc.GetElement(reference) as RevitLinkInstance;
                    //if (link == null)
                    //    return Result.Failed;

                    //Document linkDoc = link.GetLinkDocument();

                    //if (linkDoc == null)
                    //{
                    //    TaskDialog.Show("Error", "Linked document is not loaded.");
                    //    return Result.Failed;
                    //}

                    //IList<Element> eles = new FilteredElementCollector(linkDoc)
                    //    .WhereElementIsNotElementType()
                    //    .ToElements();

                    //var familyInstances = new FilteredElementCollector(linkDoc)
                    //    .OfClass(typeof(FamilyInstance))
                    //    .Cast<FamilyInstance>()
                    //    .ToList();

                    //foreach (Element element in familyInstances)
                    //{
                    //    string name = element.Name;
                    //    ElementId id = element.Id;

                    //    Debug.WriteLine($"{id} - {name}");
                    //    TaskDialog.Show("Family Instance", $"ID: {id}\nName: {name}");
                    //}


                    //BoundingBoxXYZ cropBox = activeView.CropBox;

                    //Outline outline = new Outline(cropBox.Min, cropBox.Max);

                    //BoundingBoxIntersectsFilter filter = new BoundingBoxIntersectsFilter(outline);

                    //var list_Element = new FilteredElementCollector(linkDoc)
                    //    .WherePasses(filter)
                    //    .WhereElementIsNotElementType()
                    //    .ToElements();

                    //TaskDialog.Show("Visible Elements", $"Number of visible elements in the link: {list_Element.Count}");

                    tran.Commit();
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
                return Result.Failed;
            }
        }
    }
}
