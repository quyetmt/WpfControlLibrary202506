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

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    internal class ConvertToFamilyCommand : IExternalCommand
    {
        public static ExternalEvent externalEvent; //Not change
        public static RequestHandler_ConvertToFamily handler_ConvertToFamily;
        public static ConvertToFamily convertToFamily;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;
            Autodesk.Revit.DB.View activeView = uidoc.ActiveView;

            if (convertToFamily != null && convertToFamily.IsVisible)
            {
                convertToFamily.Focus();
                return Result.Succeeded;
            }

            handler_ConvertToFamily = new RequestHandler_ConvertToFamily();
            externalEvent = ExternalEvent.Create(handler_ConvertToFamily);
            convertToFamily = new ConvertToFamily(externalEvent, handler_ConvertToFamily, commandData);
            convertToFamily.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler_ConvertToFamily : IExternalEventHandler
    {
        public Request_ConvertToFamily Request_ConvertToFamily { get; set; } = new Request_ConvertToFamily();
        public ExternalCommandData CommandData { get; set; } //Not change
        public List<Element> list_Elements { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;

            switch (Request_ConvertToFamily.Take())
            {
                //Use to pick Model In-Place in model
                case RequestId_ConvertToFamily.SelectModel:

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
                            //TaskDialog.Show("Element Name", $"Id: {ele_ModelInPlace.Id}\nName: {ele_ModelInPlace.Name}");
                        }

                        //Set Element Name to TextBox in WPF
                        ConvertToFamily convertToFamily = ConvertToFamilyCommand.convertToFamily;
                        convertToFamily.SetFamilyName(list_Elements[0].Name);

                        tran.Commit();
                    }
                    break;

                //Use to convert Model In-Place to Family Revit
                case RequestId_ConvertToFamily.Convert:

                    using (Transaction tran = new Transaction(doc, "Select Model In-Place"))
                    {
                        tran.Start();

                        //Create Name for Family
                        ConvertToFamily convertToFamily = ConvertToFamilyCommand.convertToFamily;
                        string familyName = convertToFamily.txtFamilyName.Text;

                        var template = convertToFamily.selectFamilyTemplate.SelectedItem;

                        if (template == null)
                        {
                            TaskDialog.Show("Error", "Select template first.");
                            return;
                        }

                        // FIX: Try to cast template to a type that has a Path property, or get the path string directly
                        // If selectFamilyTemplate.SelectedItem is a ComboBoxItem or similar, extract the path accordingly
                        string templatePath = null;

                        // Try to handle common cases
                        if (template is string pathStr)
                        {
                            templatePath = pathStr;
                        }
                        else if (template is ComboBoxItem comboBoxItem && comboBoxItem.Content is string comboPath)
                        {
                            templatePath = comboPath;
                        }
                        else if (template != null)
                        {
                            // Try reflection as a fallback if you know the property name
                            var prop = template.GetType().GetProperty("Path");
                            if (prop != null)
                            {
                                templatePath = prop.GetValue(template) as string;
                            }
                        }

                        if (string.IsNullOrEmpty(templatePath))
                        {
                            TaskDialog.Show("Error", "Could not determine template path.");
                            return;
                        }

                        Autodesk.Revit.DB.Document famDoc = app.Application.NewFamilyDocument(templatePath);

                        //var element = list_Elements[0];
                        //Element element = list_Elements.First();

                        //List<Solid> solids = GetSolids(element);

                        using (Transaction t = new Transaction(famDoc, "Create Geometry"))
                        {
                            t.Start();
                            foreach (Element element in list_Elements)
                            {
                                List<Solid> solids = GetSolids(element);
                                foreach (Solid solid in solids)
                                {
                                    FreeFormElement.Create(famDoc, solid);
                                }
                            }

                            t.Commit();
                        }

                        string savePath = $@"D:\Temp\{familyName}.rfa";

                        SaveAsOptions opt = new SaveAsOptions();

                        opt.OverwriteExistingFile = true;

                        famDoc.SaveAs(savePath, opt);

                        Family loadedFamily;
                        doc.LoadFamily(savePath, new FamilyLoadOption(), out loadedFamily);

                        FamilySymbol symbol = doc.GetElement(loadedFamily.GetFamilySymbolIds().First()) as FamilySymbol;

                        //using (Transaction t = new Transaction(doc, "Place Family"))
                        //{
                        //    t.Start();

                        //    if (!symbol.IsActive)
                        //    {
                        //        symbol.Activate();
                        //        doc.Regenerate();
                        //    }

                        //    doc.Create.NewFamilyInstance(XYZ.Zero, symbol, StructuralType.NonStructural);

                        //    t.Commit();
                        //}


                        famDoc.Close(false);

                        TaskDialog.Show("Success", "Convert Complete");

                        TaskDialog.Show("Family Name", $"Family Template: {famDoc}");

                        TaskDialog.Show("Family Name", $"Family Name: {familyName}");

                        tran.Commit();
                    }
                    break;

            }
        }

        private List<Solid> GetSolids(Element element)
        {
            List<Solid> solids =
                new List<Solid>();

            Options opt = new Options();

            opt.DetailLevel =
                ViewDetailLevel.Fine;

            GeometryElement geoElement =
                element.get_Geometry(opt);

            foreach (GeometryObject geoObj
                in geoElement)
            {
                if (geoObj is Solid solid
                    && solid.Volume > 0)
                {
                    solids.Add(solid);
                }

                else if (geoObj is GeometryInstance geoInst)
                {
                    GeometryElement instGeo =
                        geoInst.GetInstanceGeometry();

                    foreach (GeometryObject instObj
                        in instGeo)
                    {
                        if (instObj is Solid instSolid
                            && instSolid.Volume > 0)
                        {
                            solids.Add(instSolid);
                        }
                    }
                }
            }

            return solids;
        }

        public class FamilyLoadOption  : IFamilyLoadOptions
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

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId_ConvertToFamily
    {
        None,
        SelectModel,
        Convert
    }

    public class Request_ConvertToFamily
    {
        private volatile RequestId_ConvertToFamily _request = RequestId_ConvertToFamily.None;

        public void Make(RequestId_ConvertToFamily request) => _request = request;
        public RequestId_ConvertToFamily Take()
        {
            RequestId_ConvertToFamily result = _request;
            _request = RequestId_ConvertToFamily.None;
            return result;
        }
    }

}
