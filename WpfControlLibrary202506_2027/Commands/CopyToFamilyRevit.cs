using RevitTaskDialog = Autodesk.Revit.UI.TaskDialog;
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
using MessageBox = System.Windows.Forms.MessageBox;
using Path = System.IO.Path;
using Transform = Autodesk.Revit.DB.Transform;

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    internal class CopyToFamilyRevit : IExternalCommand
    {
        public static ExternalEvent externalEvent; //Not change
        public static RequestHandler_CopyToFamily handler_CopyToFamily;
        public static CopyToFamily copyToFamily;
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;
            Autodesk.Revit.DB.View activeView = uidoc.ActiveView;

            if (copyToFamily != null && copyToFamily.IsVisible)
            {
                copyToFamily.Focus();
                return Result.Succeeded;
            }

            handler_CopyToFamily = new RequestHandler_CopyToFamily();
            externalEvent = ExternalEvent.Create(handler_CopyToFamily);
            copyToFamily = new CopyToFamily(externalEvent, handler_CopyToFamily, commandData);
            copyToFamily.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler_CopyToFamily : IExternalEventHandler
    {
        public Request_CopyToFamily Request_CopyToFamily { get; set; } = new Request_CopyToFamily();
        public ExternalCommandData CommandData { get; set; } //Not change
        public List<Element> list_Elements { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;

            switch (Request_CopyToFamily.Take())
            {
                //Use to pick Model In-Place in model
                case RequestId_CopyToFamily.SelectModel:

                    list_Elements.Clear();
                    using (Transaction tran = new Transaction(doc, "Select Model In-Place"))
                    {
                        tran.Start();
                        //Get Element by PickObject follow Category
                        IList<Reference> pickObjects = uidoc.Selection.PickObjects(ObjectType.Element, "Pick Model In-Place");

                        foreach (Reference pickElement in pickObjects)
                        {
                            Element ele_ModelInPlace = doc.GetElement(pickElement);
                            list_Elements.Add(ele_ModelInPlace);
                            //RevitTaskDialog.Show("Element Name", $"Id: {ele_ModelInPlace.Id}\nName: {ele_ModelInPlace.Name}");
                        }

                        //Set Element Name to TextBox in WPF
                        CopyToFamily copyToFamily = CopyToFamilyRevit.copyToFamily;
                        copyToFamily.Set_FamilyName(list_Elements[0].Name);

                        tran.Commit();
                    }
                    break;

                //Use to convert Model In-Place to Family Revit
                case RequestId_CopyToFamily.Convert:

                    using (Transaction tran = new Transaction(doc, "Copy Model In-Place To Family Revit"))
                    {
                        tran.Start();

                        //Create Name for Family
                        CopyToFamily copyToFamily = CopyToFamilyRevit.copyToFamily;
                        string familyName = copyToFamily.txt_FamilyName.Text;

                        string templatePath = copyToFamily.select_FamilyTemplate.SelectedItem as string;

                        try
                        {
                            if (string.IsNullOrEmpty(templatePath) || !File.Exists(templatePath))
                            {
                                RevitTaskDialog.Show("Error", "Please select a valid family template.");
                                return;
                            }

                            Autodesk.Revit.DB.Document famDoc = app.Application.NewFamilyDocument(templatePath);


                            using (Transaction t = new Transaction(famDoc, "Create Geometry"))
                            {
                                t.Start();

                                //ICollection<ElementId> ids = new List<ElementId>(){modelInPlace.Id};

                                foreach (Element element in list_Elements)
                                {
                                    List<Solid> solids = GetSolids(element);
                                    XYZ center = GetSolidsCenter(solids);
                                    Transform moveToOrigin = Transform.CreateTranslation(new XYZ(-center.X, -center.Y, -center.Z));
                                    foreach (Solid solid in solids)
                                    {
                                        Solid movedSolid = SolidUtils.CreateTransformed(solid, moveToOrigin);
                                        FreeFormElement.Create(famDoc, movedSolid);
                                    }
                                    doc.Delete(element.Id); // Optionally delete the original element from the project after extracting its geometry

                                    //ICollection<ElementId> ids = new List<ElementId>() { element.Id };
                                    ////CopyPasteOptions options = new CopyPasteOptions();
                                    //ICollection<ElementId> newIds = ElementTransformUtils.CopyElements(doc, ids, famDoc, Transform.Identity, new CopyPasteOptions());
                                }

                                t.Commit();
                            }

                            Family existingFamily = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>().FirstOrDefault(f => f.Name.Equals(familyName, StringComparison.OrdinalIgnoreCase));

                            string familyName_New = null;

                            if (existingFamily != null)
                            {
                                familyName_New = $"{copyToFamily.txt_FamilyName.Text}_{DateTime.Today:yyyyMMdd}";
                            }
                            else
                            {
                                familyName_New = familyName;
                            }

                            //Create folder to save family
                            //string folderPath = @"C:\Autodesk\TempConvertToFamily";
                            string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TempConvertToFamily");

                            if (!Directory.Exists(folderPath))
                            {
                                Directory.CreateDirectory(folderPath);
                            }

                            string savePath = $@"{folderPath}\{familyName_New}.rfa";

                            SaveAsOptions opt = new SaveAsOptions();

                            opt.OverwriteExistingFile = true;

                            famDoc.SaveAs(savePath, opt);

                            famDoc.Close(false);

                            Family loadedFamily;


                            if (!doc.LoadFamily(savePath, new FamilyLoadOption(), out loadedFamily))
                            {
                                RevitTaskDialog.Show("Error", "LoadFamily failed.");
                                return;
                            }

                            FamilySymbol symbol = loadedFamily.GetFamilySymbolIds().Select(id => doc.GetElement(id)).OfType<FamilySymbol>().FirstOrDefault();
                            try
                            {
                                if (symbol == null)
                                {
                                    RevitTaskDialog.Show("Error", "No family symbol found in the loaded family.");
                                    return;
                                }

                                //Element sourceElement = list_Elements.First();
                                //BoundingBoxXYZ bbox = sourceElement.get_BoundingBox(null);
                                //XYZ center = (bbox.Min + bbox.Max) / 2.0;

                                if (!symbol.IsActive)
                                {
                                    symbol.Activate();
                                    doc.Regenerate();
                                }

                                FamilyInstance instance = doc.Create.NewFamilyInstance(XYZ.Zero, symbol, StructuralType.NonStructural);
                            }
                            catch (Exception ex)
                            {
                                RevitTaskDialog.Show("Error", $"An error occurred while retrieving the family symbol: {ex.Message}");
                                return;
                            }

                            RevitTaskDialog.Show("Success", $"Family saved:\n{savePath}");

                            //RevitTaskDialog.Show("Family Name", $"Family Template: {famDoc}");

                            //RevitTaskDialog.Show("Family Name", $"Family Name: {familyName}");
                        }
                        catch
                        {
                            // If an exception occurs, just return to exit the case block.
                            return;
                        }

                        tran.Commit();
                    }
                    break;

            }
        }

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

        public class FamilyLoadOption : IFamilyLoadOptions
        {
            public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
            {
                overwriteParameterValues = true;
                return true;
            }

            public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
            {
                source = FamilySource.Family;
                overwriteParameterValues = true;
                return true;
            }
        }

        private XYZ GetSolidsCenter(List<Solid> solids)
        {
            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double minZ = double.MaxValue;

            double maxX = double.MinValue;
            double maxY = double.MinValue;
            double maxZ = double.MinValue;

            foreach (Solid solid in solids)
            {
                BoundingBoxXYZ bb = solid.GetBoundingBox();

                minX = Math.Min(minX, bb.Min.X);
                minY = Math.Min(minY, bb.Min.Y);
                minZ = Math.Min(minZ, bb.Min.Z);

                maxX = Math.Max(maxX, bb.Max.X);
                maxY = Math.Max(maxY, bb.Max.Y);
                maxZ = Math.Max(maxZ, bb.Max.Z);
            }

            return new XYZ(
                (minX + maxX) / 2.0,
                (minY + maxY) / 2.0,
                (minZ + maxZ) / 2.0);
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId_CopyToFamily
    {
        None,
        SelectModel,
        Convert
    }

    public class Request_CopyToFamily
    {
        private volatile RequestId_CopyToFamily _request = RequestId_CopyToFamily.None;

        public void Make(RequestId_CopyToFamily request) => _request = request;
        public RequestId_CopyToFamily Take()
        {
            RequestId_CopyToFamily result = _request;
            _request = RequestId_CopyToFamily.None;
            return result;
        }
    }

}



