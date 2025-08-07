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
using Grid = Autodesk.Revit.DB.Grid;
using System.Windows.Controls.Primitives;
using Prism.Mvvm;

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
        public List<View> ViewTargets { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;

            switch (Request_MatchGrids.Take())
            {
                //Use to Cloud framing tags error
                case RequestId_MatchGrids.MatchGrids:

                    using (Transaction tran = new Transaction(doc, "Match Grids"))
                    {
                        tran.Start();

                        //TaskDialog.Show("Modeless", ViewSelected.Name.ToString() + " View Select");

                        //foreach(var view_Target in ViewTargets)
                        //{
                        //    TaskDialog.Show("Modeless", view_Target.Name.ToString() + " View Target");
                        //}

                        if (ViewSelected == null)
                        {
                            TaskDialog.Show("Note Source View", "Please select source view.");
                            return;
                        }
                        if (ViewTargets.Count == 0)
                        {
                            TaskDialog.Show("Note Target View", "Please select at least one target view.");
                            return;
                        }

                        var grids = new FilteredElementCollector(doc, ViewSelected.Id)
                            .OfCategory(BuiltInCategory.OST_Grids)
                            .WhereElementIsNotElementType()
                            .Cast<Grid>()
                            .ToList();


                        //Get CropBox of Source View
                        BoundingBoxXYZ cropBox = ViewSelected.CropBox;
                        //Apply Crop Box
                        foreach (var view_Target in ViewTargets)
                        {
                            view_Target.CropBox = cropBox;
                            view_Target.CropBoxActive = true;
                            view_Target.CropBoxVisible = true;

                            foreach (Grid grid in grids)
                            {
                                if (!grid.CanBeHidden(view_Target)) continue;

                                // Ensure grid is visible in target view
                                if (!grid.IsHidden(ViewSelected))
                                {
                                    grid.ShowBubbleInView(DatumEnds.End0, view_Target);
                                    grid.ShowBubbleInView(DatumEnds.End1, view_Target);
                                }

                                // Only proceed if the grid has 2D extents in the source view
                                if (grid.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected) != DatumExtentType.ViewSpecific ||
                                    grid.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected) != DatumExtentType.ViewSpecific)
                                    continue;

                                // Copy curve position
                                try
                                {
                                    //// Get 2D positions in source view
                                    //DatumExtentType end0 = grid.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected);
                                    //DatumExtentType end1 = grid.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected);

                                    //// Make sure extents are view-specific in target view
                                    //grid.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                                    //grid.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

                                    //// Apply positions from source to target
                                    //grid.SetDatumExtentType(DatumEnds.End0, view_Target, end0);
                                    //grid.SetDatumExtentType(DatumEnds.End1, view_Target, end1);


                                    // Get 2D positions in source view
                                    XYZ p0 = grid.GetDatumExtentPosition(DatumEnds.End0, ViewSelected);
                                    XYZ p1 = grid.GetDatumExtentPosition(DatumEnds.End1, ViewSelected);

                                    // Ensure grid uses 2D extents in target view
                                    grid.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                                    grid.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

                                    // Apply positions from source to target
                                    grid.SetDatumExtentPosition(DatumEnds.End0, view_Target, p0);
                                    grid.SetDatumExtentPosition(DatumEnds.End1, view_Target, p1);


                                }
                                catch
                                {
                                    // continue on any failure
                                    continue;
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
