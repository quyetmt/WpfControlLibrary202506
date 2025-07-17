using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using WpfControlLibrary202506.Windows;
using Autodesk.Revit.UI.Selection;
using Autodesk.Revit.Attributes;
using WpfControlLibrary202506.Filters;
using Azure;
using System.Windows.Media;
//using Application = Autodesk.Revit.ApplicationServices.Application;

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class ModelessCommand : IExternalCommand
    {
        public static ExternalEvent externalEvent;
        public static RequestHandler handler;
        public static WPF_ChangeAnnotation wpf_ChangeAnnotation;
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            //UIApplication uiapp = commandData.Application;
            //Application app = uiapp.Application;

            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;
            var cloudTypes = new FilteredElementCollector(doc)
                .OfClass(typeof(Revision))
                .Cast<Revision>()
                .OrderBy(r => r.SequenceNumber)
                .ToList();
            

            if (wpf_ChangeAnnotation != null && wpf_ChangeAnnotation.IsVisible)
            {
                wpf_ChangeAnnotation.Focus();
                return Result.Succeeded;
            }

            handler = new RequestHandler();
            externalEvent = ExternalEvent.Create(handler);
            wpf_ChangeAnnotation = new WPF_ChangeAnnotation(externalEvent, handler, commandData, cloudTypes);
            wpf_ChangeAnnotation.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler : IExternalEventHandler
    {
        public Request Request { get; set; } = new Request();
        public ExternalCommandData CommandData { get; set; }

        public Revision SelectedRevisionCloudType { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;

            switch (Request.Take())
            {
                //Use to select framing tags
                case RequestId.SelectFramingTag:
                    //Get Element by PickObject follow Category
                    Reference pickFramingTag = uidoc.Selection.PickObject(ObjectType.Element,new CategoryFilter(BuiltInCategory.OST_StructuralFramingTags),"Pick Framing Tag");
                    Element tagElement = doc.GetElement(pickFramingTag);
                    Element tagType = doc.GetElement(tagElement.GetTypeId());

                    var framingTags = new FilteredElementCollector(doc, activeView.Id).OfCategory(BuiltInCategory.OST_StructuralFramingTags)
                        .WhereElementIsNotElementType()
                        .ToElements();

                    using (Transaction tran = new Transaction(doc, "Change Framing Tag follow Type Name: " + doc.GetElement(pickFramingTag.ElementId).Name))
                    {
                    tran.Start();                    
                        if (tagElement != null && pickFramingTag.ElementId != null)
                        {
                            TaskDialog taskDialog = new TaskDialog("Change Framing Tag");
                            taskDialog.MainContent = "Do you want to change Framing Tag?";
                            taskDialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;

                            if (taskDialog.Show() == TaskDialogResult.Ok)
                            {
                                // Get the tagged element
                                IndependentTag tagPicked = tagElement as IndependentTag;
                                ElementId taggedId = tagPicked.GetTaggedLocalElementIds().FirstOrDefault() as ElementId;
                                Element taggedElement = doc.GetElement(taggedId);
                                FamilyInstance familyInstance = taggedElement as FamilyInstance;
                                int structuralUsage = familyInstance.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger();
                                FamilySymbol familySymbol = doc.GetElement(familyInstance.GetTypeId()) as FamilySymbol;

                                //Checking Structaural Framing has slope?
                                string elevationAtTop = familyInstance.get_Parameter(BuiltInParameter.STRUCTURAL_ELEVATION_AT_TOP).AsValueString();

                                string familyName = doc.GetElement(pickFramingTag.ElementId).Name;

                                //declare variable
                                int n = 0;
                                IList<ElementId> hideListFramingTagTemporary = new List<ElementId>();

                                foreach (var framingTag in framingTags)
                                {
                                    IndependentTag independentFramingTag = framingTag as IndependentTag;
                                    ElementId _taggedId = independentFramingTag.GetTaggedLocalElementIds().FirstOrDefault() as ElementId;
                                    Element _taggedElement = doc.GetElement(_taggedId);
                                    FamilyInstance _familyInstance = _taggedElement as FamilyInstance;
                                    int _structuralUsage = _familyInstance.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger();
                                    FamilySymbol _familySymbol = doc.GetElement(_familyInstance.GetTypeId()) as FamilySymbol;

                                    //Checking Structaural Framing has slope?
                                    string _elevationAtTop = _familyInstance.get_Parameter(BuiltInParameter.STRUCTURAL_ELEVATION_AT_TOP).AsValueString();

                                    if (_structuralUsage != 7 && _structuralUsage != 8)
                                    {
                                        if (elevationAtTop != null && _elevationAtTop != null && familySymbol.FamilyName == _familySymbol.FamilyName)
                                        {
                                            independentFramingTag.ChangeTypeId(tagType.Id);
                                            hideListFramingTagTemporary.Add(framingTag.Id);
                                            n++;
                                        }

                                        else if (elevationAtTop == null && _elevationAtTop == null && familySymbol.FamilyName == _familySymbol.FamilyName)
                                        {
                                            independentFramingTag.ChangeTypeId(tagType.Id);
                                            hideListFramingTagTemporary.Add(framingTag.Id);
                                            n++;
                                        }
                                    }

                                    else if (_structuralUsage == structuralUsage && (_structuralUsage == 7 || _structuralUsage == 8))
                                    {
                                        independentFramingTag.ChangeTypeId(tagType.Id);
                                        hideListFramingTagTemporary.Add(framingTag.Id);
                                        n++;
                                    }
                                }
                                activeView.HideElementsTemporary(hideListFramingTagTemporary);
                                TaskDialog.Show("Change Framing Tag", "Structural Framings has changed: " + n.ToString() + Environment.NewLine +  "Family Name of Structural Framing: " + familySymbol.FamilyName + Environment.NewLine + "Type Tag for Framing: " + familyName);
                                tran.Commit();
                            }
                            else
                            {
                                TaskDialog.Show("Change Framing Tag", "Framing Tag has not changed!");
                                tran.RollBack();
                            }
                        }
                    }
                    //TaskDialog.Show("Modeless", "Revit is ready to select elements.");
                    break;

                //Use to Cloud framing tags error
                case RequestId.CloudFramingTagError:
                    //Get all Framing Tag in active View
                    var list_FramingTag = new FilteredElementCollector(doc, activeView.Id).OfCategory(BuiltInCategory.OST_StructuralFramingTags)
                        .WhereElementIsNotElementType()
                        .ToElements();
                    var cloudTypes = new FilteredElementCollector(doc)
                        .OfClass(typeof(Revision))
                        .ToList();

                    using (Transaction tran = new Transaction(doc, "Creating Revision Cloud for FramingTags Error"))
                    {
                        tran.Start();
                        foreach(var framingTag in list_FramingTag)
                        {
                            IndependentTag independentFramingTag = framingTag as IndependentTag;
                            ElementId taggedId = independentFramingTag.GetTaggedLocalElementIds().FirstOrDefault() as ElementId;
                            Element taggedElement = doc.GetElement(taggedId);
                            FamilyInstance familyInstance = taggedElement as FamilyInstance;
                            int structuralUsage = familyInstance.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger();
                            FamilySymbol familySymbol = doc.GetElement(familyInstance.GetTypeId()) as FamilySymbol;

                            //Checking Structaural Framing has slope?
                            string elevationAtTop = familyInstance.get_Parameter(BuiltInParameter.STRUCTURAL_ELEVATION_AT_TOP).AsValueString();

                            if (elevationAtTop == null && independentFramingTag.TagText.Contains("(~)") )
                            {
                                BoundingBoxXYZ boundingBox = framingTag.get_BoundingBox(activeView);
                                if(boundingBox != null)
                                {
                                    XYZ min = boundingBox.Min;
                                    XYZ max = boundingBox.Max;

                                    double x_min = min.X;
                                    double y_min = min.Y;
                                    double z_min = min.Z;
                                    double x_max = max.X;
                                    double y_max = max.Y;
                                    double z_max = max.Z;

                                    XYZ _min = new XYZ(x_max,y_min,z_min);
                                    XYZ _max = new XYZ(x_min,y_max,z_min);

                                    //Creating CurveLoop
                                    var curves = new List<Curve>
                                    {
                                        Line.CreateBound(min, _min),
                                        Line.CreateBound(_min, max),
                                        Line.CreateBound(max, _max),
                                        Line.CreateBound(_max, min)
                                    };
                                    CurveLoop curveLoop = CurveLoop.Create(curves);

                                    foreach(var cloudType in cloudTypes)
                                    {
                                        if(cloudType.Name.ToString() != SelectedRevisionCloudType.Name)
                                        {

                                            //TaskDialog.Show("Change Framing Tag", independentFramingTag.TagText);
                                            TaskDialog.Show("Change Framing Tag", SelectedRevisionCloudType.Name);
                                            break;
                                        }
                                    }

                                }

                            }
                        }


                        tran.Commit();
                    }
                    //TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;

            }
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId
    {
        None,
        SelectFramingTag,
        CloudFramingTagError
    }

    public class Request
    {
        private volatile RequestId _request = RequestId.None;

        public void Make(RequestId request) => _request = request;
        public RequestId Take()
        {
            RequestId result = _request;
            _request = RequestId.None;
            return result;
        }
    }
}
