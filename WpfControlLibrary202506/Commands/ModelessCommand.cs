using System;
using System.IO;
using System.Windows;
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
            if (wpf_ChangeAnnotation != null && wpf_ChangeAnnotation.IsVisible)
            {
                wpf_ChangeAnnotation.Focus();
                return Result.Succeeded;
            }

            handler = new RequestHandler();
            externalEvent = ExternalEvent.Create(handler);
            wpf_ChangeAnnotation = new WPF_ChangeAnnotation(externalEvent, handler, commandData);
            wpf_ChangeAnnotation.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler : IExternalEventHandler
    {
        public Request Request { get; set; } = new Request();
        public ExternalCommandData CommandData { get; set; }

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

                                    try
                                    {
                                        if(tagElement is FamilyInstance tagInstance)
                                        {
                                            FamilySymbol currentType = tagInstance.Symbol;
                                            ElementId currentTypeId = tagPicked.Id;
                                            var newTagTypes = new FilteredElementCollector(doc)
                                                .OfClass(typeof(FamilySymbol))
                                                .Cast<FamilySymbol>()
                                                .Where(sym => sym.Family.Id == currentType.Family.Id && sym.Id != currentTypeId)
                                                .ToList();
                                            FamilySymbol newTagType = newTagTypes.First();

                                            if (framingTag != null && _structuralUsage != 7 && _structuralUsage != 8 && elevationAtTop != null && _elevationAtTop != null && familySymbol.FamilyName == _familySymbol.FamilyName)
                                            {
                                                //independentFramingTag.ChangeTypeId(newTagType.Id);
                                                doc.Delete(framingTag.Id);
                                                n++;
                                            }

                                            if (framingTag != null && _structuralUsage != 7 && _structuralUsage != 8 && elevationAtTop == null && _elevationAtTop == null && familySymbol.FamilyName == _familySymbol.FamilyName)
                                            {
                                                //independentFramingTag.ChangeTypeId(newTagType.Id);
                                                doc.Delete(framingTag.Id);
                                                n++;
                                            }

                                            if (framingTag != null && _structuralUsage == structuralUsage && _structuralUsage == 7 || _structuralUsage == 8)
                                            {
                                                //independentFramingTag.ChangeTypeId(newTagType.Id);
                                                doc.Delete(framingTag.Id);
                                                n++;
                                            }
                                        }
                                    }
                                    catch 
                                    { 
                                        continue;
                                    }
                                }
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

                //Use to unhide framing tags
                case RequestId.UnhideFramingTag:
                    //Get Element by PickObject
                    Reference r1 = uidoc.Selection.PickObject(ObjectType.Element);

                    using (Transaction tran = new Transaction(doc, "Delete Element Id: " + r1.ElementId))
                    {
                        tran.Start();
                        if (r1 != null)
                        {
                            //TaskDialog.Show("Element Id: ", r.ElementId.ToString());
                            //doc.Delete(r.ElementId);

                            TaskDialog taskDialog = new TaskDialog("Delete Element Selected");
                            taskDialog.MainContent = "Do you want to delete this object";
                            taskDialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;

                            if (taskDialog.Show() == TaskDialogResult.Ok)
                            {
                                doc.Delete(r1.ElementId);
                                TaskDialog.Show("Delete Element Selected", "You deleted this object, Id: " + r1.ElementId.ToString());
                                tran.Commit();
                            }
                            else
                            {
                                TaskDialog.Show("Delete Element Selected", "This object, Id: " + r1.ElementId.ToString() + " have not deleted");
                                tran.RollBack();
                            }
                        }
                        //tran.Commit();
                    }
                    TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;

                //Use to Cloud framing tags error
                case RequestId.CloudFramingTagError:
                    //Get Element by PickObject
                    Reference r2 = uidoc.Selection.PickObject(ObjectType.Element);

                    using (Transaction tran = new Transaction(doc, "Delete Element Id: " + r2.ElementId))
                    {
                        tran.Start();
                        if (r2 != null)
                        {
                            //TaskDialog.Show("Element Id: ", r.ElementId.ToString());
                            //doc.Delete(r.ElementId);

                            TaskDialog taskDialog = new TaskDialog("Delete Element Selected");
                            taskDialog.MainContent = "Do you want to delete this object";
                            taskDialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;

                            if (taskDialog.Show() == TaskDialogResult.Ok)
                            {
                                doc.Delete(r2.ElementId);
                                TaskDialog.Show("Delete Element Selected", "You deleted this object, Id: " + r2.ElementId.ToString());
                                tran.Commit();
                            }
                            else
                            {
                                TaskDialog.Show("Delete Element Selected", "This object, Id: " + r2.ElementId.ToString() + " have not deleted");
                                tran.RollBack();
                            }
                        }
                        //tran.Commit();
                    }
                    TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;

            }
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId
    {
        None,
        SelectFramingTag,
        UnhideFramingTag,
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
