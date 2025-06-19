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
                case RequestId.SelectElement:
                    //Get Element by PickObject
                    Reference r = uidoc.Selection.PickObject(ObjectType.Element);

                    using (Transaction tran = new Transaction(doc, "Delete Element Id: " + r.ElementId))
                    {
                        tran.Start();
                        if (r != null)
                        {
                            //TaskDialog.Show("Element Id: ", r.ElementId.ToString());
                            //doc.Delete(r.ElementId);

                            TaskDialog taskDialog = new TaskDialog("Delete Element Selected");
                            taskDialog.MainContent = "Do you want to delete this object";
                            taskDialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;

                            if (taskDialog.Show() == TaskDialogResult.Ok)
                            {
                                doc.Delete(r.ElementId);
                                TaskDialog.Show("Delete Element Selected", "You deleted this object, Id: " + r.ElementId.ToString());
                                tran.Commit();
                            }
                            else
                            {
                                TaskDialog.Show("Delete Element Selected", "This object, Id: " + r.ElementId.ToString() + " have not deleted");
                                tran.RollBack();
                            }
                        }
                        //tran.Commit();
                    }


                    TaskDialog.Show("Modeless", "Revit is ready to select elements.");
                    break;
            }
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId
    {
        None,
        SelectElement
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
