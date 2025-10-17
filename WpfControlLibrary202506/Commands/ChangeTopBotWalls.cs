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

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    internal class ChangeTopBotWalls : IExternalCommand
    {
        public static ExternalEvent externalEvent; //Not change
        public static RequestHandler_ChangeTopBotWalls handler_ChangeTopBotWalls;
        public static WPF_ChangeTopBotWalls wpf_ChangeTopBotWalls;
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;

            // Load views
            var views = new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate)
                .OrderBy(v => v.ViewType.ToString()) //Sort by View Type and then sort by Name
                .ThenBy(v => v.Name)
                .ToList();
            List<View> list_View = new List<View>();
            foreach (var view in views)
            {
                if (view.ViewType.ToString().Contains("Plan") || view.ViewType.ToString().Contains("Elevation") || view.ViewType.ToString().Contains("Section"))
                {
                    list_View.Add(view);
                }
            }


            if (wpf_ChangeTopBotWalls != null && wpf_ChangeTopBotWalls.IsVisible)
            {
                wpf_ChangeTopBotWalls.Focus();
                return Result.Succeeded;
            }

            handler_ChangeTopBotWalls = new RequestHandler_ChangeTopBotWalls();
            externalEvent = ExternalEvent.Create(handler_ChangeTopBotWalls);
            wpf_ChangeTopBotWalls = new WPF_ChangeTopBotWalls(externalEvent, handler_ChangeTopBotWalls, commandData, list_View);
            wpf_ChangeTopBotWalls.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler_ChangeTopBotWalls : IExternalEventHandler
    {
        public Request_ChangeTopBotWalls Request_ChangeTopBotWalls { get; set; } = new Request_ChangeTopBotWalls();
        public ExternalCommandData CommandData { get; set; } //Not change
        public List<View> ViewTargets { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;

            switch (Request_ChangeTopBotWalls.Take())
            {
                //Use to Cloud framing tags error
                case RequestId_ChangeTopBotWalls.ChangeTopBotWalls:

                    using (Transaction tran = new Transaction(doc, "Change Top & Bottom of Walls"))
                    {
                        tran.Start();

                        TaskDialog.Show("Modeless", " View Select");

                        tran.Commit();
                    }
                    //TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;
            }
        }


        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId_ChangeTopBotWalls
    {
        None,
        ChangeTopBotWalls
    }

    public class Request_ChangeTopBotWalls
    {
        private volatile RequestId_ChangeTopBotWalls _request = RequestId_ChangeTopBotWalls.None;

        public void Make(RequestId_ChangeTopBotWalls request) => _request = request;
        public RequestId_ChangeTopBotWalls Take()
        {
            RequestId_ChangeTopBotWalls result = _request;
            _request = RequestId_ChangeTopBotWalls.None;
            return result;
        }
    }
}
