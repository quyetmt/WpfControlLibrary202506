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

            switch (Request.Take())
            {
                //Use to select framing tags
                case RequestId.SelectFramingTag:
                    //Get Element by PickObject follow Category
                    Reference pickFramingTag = uidoc.Selection.PickObject(ObjectType.Element,new CategoryFilter(BuiltInCategory.OST_StructuralFramingTags),"Pick Framing Tag");
                    ElementId typeId = pickFramingTag.ElementId;
                    ElementType tagType = doc.GetElement(typeId) as ElementType;
                    Element tagElement = doc.GetElement(pickFramingTag);
                    IndependentTag m_tag = tagElement as IndependentTag;

                    var framingTags = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralFramingTags)
                        .WhereElementIsNotElementType()
                        .ToElements();

                    using (Transaction tran = new Transaction(doc, "Change Framing Tag follow Type Name: " + doc.GetElement(pickFramingTag.ElementId).Name))
                    {
                    tran.Start();                    
                        if (pickFramingTag != null && tagType != null)
                        {
                            // Get the tagged element
                            ElementId taggedId = m_tag.GetTaggedLocalElementIds().FirstOrDefault() as ElementId;
                            Element taggedElement = doc.GetElement(taggedId);

                            TaskDialog taskDialog = new TaskDialog("Change Framing Tag");
                            taskDialog.MainContent = "Do you want to change Framing Tag has information Family: " + tagType.FamilyName + "and Type: " + tagType.Name + "?";
                            taskDialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;

                            if (taskDialog.Show() == TaskDialogResult.Ok)
                            {
                                //foreach (var framingTag in framingTags)
                                //{
                                //    ElementId _typeId = framingTag.Id;
                                //    ElementType _tagType = doc.GetElement(typeId) as ElementType;
                                //    Element _tag = doc.GetElement(typeId);

                                //    //IndependentTag m_tag= (tagElement as IndependentTag);
                                //    //FamilyInstance familyInstance = m_tag.GetTaggedLocalElements().FirstOrDefault() as FamilyInstance;

                                //    if (_tagType != null && _tag is IndependentTag _independentTag)
                                //    {
                                //        //Get the tagged element
                                //        ElementId _taggedId = _independentTag.GetTaggedLocalElementIds().FirstOrDefault() as ElementId;
                                //        Element _taggedElement = doc.GetElement(_taggedId);
                                //        TaskDialog.Show("Tagged Element", "Family Name is: " + taggedElement.Name);
                                //    }
                                //}
                                TaskDialog.Show("Tagged Element", "Family Name is: " + taggedElement.Id.ToString());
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
