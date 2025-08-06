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
    internal class MatchGrids : IExternalCommand
    {
        public static ExternalEvent externalEvent; //Not change
        public static RequestHandler_MatchGrids handler_MatchGrids;
        public static WPF_MatchGrids wpf_MatchGrids;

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
            foreach(var view in views)
            {
                if(view.ViewType.ToString().Contains("Plan") || view.ViewType.ToString().Contains("Elevation") || view.ViewType.ToString().Contains("Section"))
                {
                    list_View.Add(view);
                }
            }


            if (wpf_MatchGrids != null && wpf_MatchGrids.IsVisible)
            {
                wpf_MatchGrids.Focus();
                return Result.Succeeded;
            }

            handler_MatchGrids = new RequestHandler_MatchGrids();
            externalEvent = ExternalEvent.Create(handler_MatchGrids);
            wpf_MatchGrids = new WPF_MatchGrids(externalEvent, handler_MatchGrids, commandData, list_View);
            wpf_MatchGrids.Show();

            return Result.Succeeded;
        }
    }
    public class RequestHandler_MatchGrids : IExternalEventHandler
    {
        public Request_MatchGrids Request_MatchGrids { get; set; } = new Request_MatchGrids();
        public ExternalCommandData CommandData { get; set; } //Not change
        public View ViewSelected { get; set; }
        public string Text { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;

            switch (Request_MatchGrids.Take())
            {
                //Use to Cloud framing tags error
                case RequestId_MatchGrids.MatchGrids:
                    //Get all Framing Tag in active View
                    var list_FramingTag = new FilteredElementCollector(doc, activeView.Id).OfCategory(BuiltInCategory.OST_StructuralFramingTags)
                        .WhereElementIsNotElementType()
                        .ToElements();

                    Reference pickFramingTag = uidoc.Selection.PickObject(ObjectType.Element, new CategoryFilter(BuiltInCategory.OST_StructuralFramingTags), "Pick Framing Tag");

                    using (Transaction tran = new Transaction(doc, "Match Grids"))
                    {
                        tran.Start();

                        //View selectedView = doc.GetElement(ViewSelected.Id) as View;
                        //if (selectedView != null && !selectedView.IsTemplate)
                        //{
                        //    uidoc.ActiveView = selectedView;
                        //}

                        //foreach (var type in cloudTypes)
                        //{
                        //    TaskDialog.Show("Modeless", type.Name.ToString());
                        //}
                        TaskDialog.Show("Modeless", pickFramingTag.ElementId.ToString());

                        tran.Commit();
                    }
                    //TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;
            }
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId_MatchGrids
    {
        None,
        MatchGrids
    }

    public class Request_MatchGrids
    {
        private volatile RequestId_MatchGrids _request = RequestId_MatchGrids.None;

        public void Make(RequestId_MatchGrids request) => _request = request;
        public RequestId_MatchGrids Take()
        {
            RequestId_MatchGrids result = _request;
            _request = RequestId_MatchGrids.None;
            return result;
        }
    }
}
