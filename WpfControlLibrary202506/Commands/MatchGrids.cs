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
using Transform = Autodesk.Revit.DB.Transform;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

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

        private FilteredElementCollector _gridsInViewTempCollector;
        private ICollection<ElementId> _gridIds;
        private FilteredElementCollector _levelsInViewTempCollector;
        private ICollection<ElementId> _levelIds;
        private View _selectedViewTemp;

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
                            .OfClass(typeof(Grid))
                            .Cast<Grid>()
                            .ToList();

                        var levels = new FilteredElementCollector(doc, ViewSelected.Id)
                            .OfCategory(BuiltInCategory.OST_Levels)
                            .WhereElementIsNotElementType()
                            .Cast<Level>()
                            .ToList();


                        //Get CropBox of Source View
                        BoundingBoxXYZ cropBox = ViewSelected.CropBox;
                        //Apply Crop Box
                        foreach (var view_Target in ViewTargets)
                        {
                            view_Target.CropBox = cropBox;
                            view_Target.CropBoxActive = true;
                            view_Target.CropBoxVisible = true;

                            foreach (Level level in levels)
                            {
                                if (!level.CanBeHidden(view_Target)) continue;

                                // Check bubble visibility on both ends in source view
                                bool bubbleEnd0 = level.IsBubbleVisibleInView(DatumEnds.End0, ViewSelected);
                                bool bubbleEnd1 = level.IsBubbleVisibleInView(DatumEnds.End1, ViewSelected);

                                // Find the same grid in target view (same ElementId)
                                var targetLevel = doc.GetElement(level.Id) as Level;
                                if (targetLevel != null)
                                {
                                    // Apply bubble visibility for End0
                                    if (bubbleEnd0)
                                        targetLevel.ShowBubbleInView(DatumEnds.End0, view_Target);
                                    else
                                        targetLevel.HideBubbleInView(DatumEnds.End0, view_Target);

                                    // Apply bubble visibility for End1
                                    if (bubbleEnd1)
                                        targetLevel.ShowBubbleInView(DatumEnds.End1, view_Target);
                                    else
                                        targetLevel.HideBubbleInView(DatumEnds.End1, view_Target);
                                }

                                // Copy curve position
                                try
                                {
                                    // Ensure level can be visible in target view
                                    if (!level.CanBeVisibleInView(view_Target))
                                        continue;

                                    // Only proceed if the grid has 2D extents in the source view
                                    if (level.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected) != DatumExtentType.ViewSpecific ||
                                        level.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected) != DatumExtentType.ViewSpecific)
                                        continue;

                                    //Switch to 2D in both views
                                    level.SetDatumExtentType(DatumEnds.End0, ViewSelected, DatumExtentType.ViewSpecific);
                                    level.SetDatumExtentType(DatumEnds.End1, ViewSelected, DatumExtentType.ViewSpecific);
                                    level.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                                    level.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

                                    // Get 2D positions in view selected
                                    DatumExtentType end0 = level.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected);
                                    DatumExtentType end1 = level.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected);

                                    // Apply positions from source to target
                                    level.SetDatumExtentType(DatumEnds.End0, view_Target, end0);
                                    level.SetDatumExtentType(DatumEnds.End1, view_Target, end1);

                                    _selectedViewTemp = doc.GetElement(ViewSelected.Id) as View;

                                    // Collect levels visible in view
                                    _levelsInViewTempCollector = new FilteredElementCollector(doc, ViewSelected.Id)
                                                                            .OfCategory(BuiltInCategory.OST_Levels)
                                                                            .WhereElementIsNotElementType();
                                    // Level Ids
                                    _levelIds = _levelsInViewTempCollector.ToElementIds();

                                    // List to store level display settings
                                    IEnumerable<LevelSpecsInView> levelsTemplates = _levelsInViewTempCollector.Select(e => new LevelSpecsInView((e as Level), _selectedViewTemp));

                                    // Collect levels visible in view
                                    FilteredElementCollector levelsMatchCollector = new FilteredElementCollector(doc, view_Target.Id)
                                                                            .OfCategory(BuiltInCategory.OST_Levels)
                                                                            .WhereElementIsNotElementType();
                                    foreach (Element element in levelsMatchCollector)
                                    {
                                        ElementId lId = element.Id;
                                        Level lMatch = element as Level;
                                        if (_levelIds.Contains(lId))
                                        {
                                            LevelSpecsInView levelSpecs = levelsTemplates.First(g => g.LevelId == lId);

                                            // Points from datum plane in grid template and destination grid
                                            XYZ matchOrigin = GetPointInCurveLevel(view_Target, lMatch);
                                            XYZ originPoint = GetPointInCurveLevel(_selectedViewTemp, levelSpecs.SelectedLevel);

                                            // Match grid guide line to view direction
                                            XYZ viewDir = _selectedViewTemp.ViewDirection;
                                            XYZ dist;

                                            if (viewDir.Z == 1 || viewDir.Z == -1)
                                                dist = new XYZ(0, 0, matchOrigin.Z - originPoint.Z);
                                            else if (viewDir.Y == 1 || viewDir.Y == -1)
                                                dist = new XYZ(0, matchOrigin.Y - originPoint.Y, 0);
                                            else
                                                dist = new XYZ(matchOrigin.X - originPoint.X, 0, 0);

                                            // Get curve in the view selected
                                            IList<Curve> sourceCurves = levelSpecs.SelectedLevel.GetCurvesInView(DatumExtentType.ViewSpecific, ViewSelected);
                                            if (sourceCurves == null || sourceCurves.Count == 0) continue;

                                            foreach (Curve curve in sourceCurves)
                                            {
                                                // Move grid guide line to plane of the view
                                                Transform trans = Transform.CreateTranslation(dist);
                                                Curve transCurve = curve.CreateTransformed(trans);
                                                // Set grid line extensions in view
                                                lMatch.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);
                                            }

                                            // Leader end 0 (left/bottom bubble)
                                            try
                                            {
                                                Leader leaderEnd0 = levelSpecs.SelectedLevel.GetLeader(DatumEnds.End0, ViewSelected);
                                                if (leaderEnd0 != null)
                                                {
                                                    if (!view_Target.Id.Equals(ViewSelected.Id))
                                                    {
                                                        Leader leaderEnd0Match = lMatch.GetLeader(DatumEnds.End0, view_Target);
                                                        if (leaderEnd0Match == null)
                                                        {
                                                            leaderEnd0Match = lMatch.AddLeader(DatumEnds.End0, view_Target);
                                                        }
                                                        else
                                                        {
                                                            XYZ elbowTemplate0 = leaderEnd0.Elbow;
                                                            XYZ endTemplate0 = leaderEnd0.End;
                                                            leaderEnd0Match.Elbow = new XYZ(elbowTemplate0.X, elbowTemplate0.Y, matchOrigin.Z);
                                                            leaderEnd0Match.End = new XYZ(endTemplate0.X, endTemplate0.Y, matchOrigin.Z);

                                                            lMatch.SetLeader(DatumEnds.End0, view_Target, leaderEnd0Match);
                                                        }
                                                    }
                                                }

                                                Leader leaderEnd1 = levelSpecs.SelectedLevel.GetLeader(DatumEnds.End1, ViewSelected);
                                                if (leaderEnd1 != null)
                                                {
                                                    if (!view_Target.Id.Equals(ViewSelected.Id))
                                                    {
                                                        Leader leaderEnd1Match = lMatch.GetLeader(DatumEnds.End1, view_Target);
                                                        if (leaderEnd1Match == null)
                                                        {
                                                            leaderEnd1Match = lMatch.AddLeader(DatumEnds.End1, view_Target);
                                                        }
                                                        else
                                                        {
                                                            XYZ elbowTemplate1 = leaderEnd1.Elbow;
                                                            XYZ endTemplate1 = leaderEnd1.End;
                                                            leaderEnd1Match.Elbow = new XYZ(elbowTemplate1.X, elbowTemplate1.Y, matchOrigin.Z);
                                                            leaderEnd1Match.End = new XYZ(endTemplate1.X, endTemplate1.Y, matchOrigin.Z);

                                                            lMatch.SetLeader(DatumEnds.End1, view_Target, leaderEnd1Match);
                                                        }
                                                    }
                                                }
                                            }
                                            catch { }
                                        }
                                    }
                                }
                                catch
                                {
                                    // continue on any failure
                                    continue;
                                }
                            }

                            foreach (Grid grid in grids)
                            {
                                if (!grid.CanBeHidden(view_Target)) continue;

                                // Check bubble visibility on both ends in source view
                                bool bubbleEnd0 = grid.IsBubbleVisibleInView(DatumEnds.End0, ViewSelected);
                                bool bubbleEnd1 = grid.IsBubbleVisibleInView(DatumEnds.End1, ViewSelected);

                                // Find the same grid in target view (same ElementId)
                                var targetGrid = doc.GetElement(grid.Id) as Grid;
                                if (targetGrid != null)
                                {
                                    // Apply bubble visibility for End0
                                    if (bubbleEnd0)
                                        targetGrid.ShowBubbleInView(DatumEnds.End0, view_Target);
                                    else
                                        targetGrid.HideBubbleInView(DatumEnds.End0, view_Target);

                                    // Apply bubble visibility for End1
                                    if (bubbleEnd1)
                                        targetGrid.ShowBubbleInView(DatumEnds.End1, view_Target);
                                    else
                                        targetGrid.HideBubbleInView(DatumEnds.End1, view_Target);

                                    // Copy curve position
                                    try
                                    {
                                        // Ensure grid can be visible in target view
                                        if (!grid.CanBeVisibleInView(view_Target))
                                            continue;

                                        // Only proceed if the grid has 2D extents in the source view
                                        if (grid.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected) != DatumExtentType.ViewSpecific ||
                                            grid.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected) != DatumExtentType.ViewSpecific)
                                            continue;

                                        //Switch to 2D in both views
                                        grid.SetDatumExtentType(DatumEnds.End0, ViewSelected, DatumExtentType.ViewSpecific);
                                        grid.SetDatumExtentType(DatumEnds.End1, ViewSelected, DatumExtentType.ViewSpecific);
                                        grid.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                                        grid.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

                                        // Get 2D positions in view selected
                                        DatumExtentType end0 = grid.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected);
                                        DatumExtentType end1 = grid.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected);

                                        // Apply positions from source to target
                                        grid.SetDatumExtentType(DatumEnds.End0, view_Target, end0);
                                        grid.SetDatumExtentType(DatumEnds.End1, view_Target, end1);

                                        _selectedViewTemp = doc.GetElement(ViewSelected.Id) as View;

                                        // Collect grids visible in view
                                        _gridsInViewTempCollector = new FilteredElementCollector(doc, ViewSelected.Id)
                                                                                .OfCategory(BuiltInCategory.OST_Grids)
                                                                                .WhereElementIsNotElementType();
                                        // Grid Ids
                                        _gridIds = _gridsInViewTempCollector.ToElementIds();

                                        // List to store grid display settings
                                        IEnumerable<GridSpecsInView> gridsTemplates = _gridsInViewTempCollector.Select(e => new GridSpecsInView((e as Grid), _selectedViewTemp));

                                        // Collect grids visible in view
                                        FilteredElementCollector gridsMatchCollector = new FilteredElementCollector(doc, view_Target.Id)
                                                                                .OfCategory(BuiltInCategory.OST_Grids)
                                                                                .WhereElementIsNotElementType();
                                        foreach (Element element in gridsMatchCollector)
                                        {
                                            ElementId gId = element.Id;
                                            Grid gMatch = element as Grid;
                                            if (_gridIds.Contains(gId))
                                            {
                                                GridSpecsInView gridSpecs = gridsTemplates.First(g => g.GridId == gId);

                                                // Points from datum plane in grid template and destination grid
                                                XYZ matchOrigin = GetPointInCurve(view_Target, gMatch);
                                                XYZ originPoint = GetPointInCurve(_selectedViewTemp, gridSpecs.SelectedGrid);

                                                // Match grid guide line to view direction
                                                XYZ viewDir = _selectedViewTemp.ViewDirection;
                                                XYZ dist;

                                                if (viewDir.Z == 1 || viewDir.Z == -1)
                                                    dist = new XYZ(0, 0, matchOrigin.Z - originPoint.Z);
                                                else if (viewDir.Y == 1 || viewDir.Y == -1)
                                                    dist = new XYZ(0, matchOrigin.Y - originPoint.Y, 0);
                                                else
                                                    dist = new XYZ(matchOrigin.X - originPoint.X, 0, 0);

                                                // Get curve in the view selected
                                                IList<Curve> sourceCurves = gridSpecs.SelectedGrid.GetCurvesInView(DatumExtentType.ViewSpecific, ViewSelected);
                                                if (sourceCurves == null || sourceCurves.Count == 0) continue;
                                                //Curve curve = sourceCurves.FirstOrDefault();

                                                //// Move grid guide line to plane of the view
                                                //Transform trans = Transform.CreateTranslation(dist);
                                                //Curve transCurve = curve.CreateTransformed(trans);
                                                //// Set grid line extensions in view
                                                //gMatch.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);

                                                foreach (Curve curve in sourceCurves)
                                                {
                                                    // Move grid guide line to plane of the view
                                                    Transform trans = Transform.CreateTranslation(dist);
                                                    Curve transCurve = curve.CreateTransformed(trans);
                                                    // Set grid line extensions in view
                                                    gMatch.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);
                                                }

                                                // Leader end 0 (left/bottom bubble)
                                                try
                                                {
                                                    Leader leaderEnd0 = gridSpecs.SelectedGrid.GetLeader(DatumEnds.End0, ViewSelected);
                                                    if (leaderEnd0 != null)
                                                    {
                                                        if (!view_Target.Id.Equals(ViewSelected.Id))
                                                        {
                                                            Leader leaderEnd0Match = gMatch.GetLeader(DatumEnds.End0, view_Target);
                                                            if (leaderEnd0Match == null)
                                                            {
                                                                leaderEnd0Match = gMatch.AddLeader(DatumEnds.End0, view_Target);
                                                            }
                                                            else
                                                            {
                                                                XYZ elbowTemplate0 = leaderEnd0.Elbow;
                                                                XYZ endTemplate0 = leaderEnd0.End;
                                                                leaderEnd0Match.Elbow = new XYZ(elbowTemplate0.X, elbowTemplate0.Y, matchOrigin.Z);
                                                                leaderEnd0Match.End = new XYZ(endTemplate0.X, endTemplate0.Y, matchOrigin.Z);

                                                                gMatch.SetLeader(DatumEnds.End0, view_Target, leaderEnd0Match);
                                                            }
                                                        }
                                                    }

                                                    Leader leaderEnd1 = gridSpecs.SelectedGrid.GetLeader(DatumEnds.End1, ViewSelected);
                                                    if (leaderEnd1 != null)
                                                    {
                                                        if (!view_Target.Id.Equals(ViewSelected.Id))
                                                        {
                                                            Leader leaderEnd1Match = gMatch.GetLeader(DatumEnds.End1, view_Target);
                                                            if (leaderEnd1Match == null)
                                                            {
                                                                leaderEnd1Match = gMatch.AddLeader(DatumEnds.End1, view_Target);
                                                            }
                                                            else
                                                            {
                                                                XYZ elbowTemplate1 = leaderEnd1.Elbow;
                                                                XYZ endTemplate1 = leaderEnd1.End;
                                                                leaderEnd1Match.Elbow = new XYZ(elbowTemplate1.X, elbowTemplate1.Y, matchOrigin.Z);
                                                                leaderEnd1Match.End = new XYZ(endTemplate1.X, endTemplate1.Y, matchOrigin.Z);

                                                                gMatch.SetLeader(DatumEnds.End1, view_Target, leaderEnd1Match);
                                                            }
                                                        }
                                                    }
                                                }
                                                catch { }
                                            }
                                        }
                                    }
                                    catch
                                    {
                                        // continue on any failure
                                        continue;
                                    }
                                    //catch (Exception ex)
                                    //{
                                    //    TaskDialog.Show("Warning", $"Grid {grid.Name}: {ex.Message}");
                                    //}
                                }


                            }
                        }

                        tran.Commit();
                    }
                    //TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;
            }
        }

        private XYZ GetPointInCurve(View view, Grid grid)
        {
            Options optMatch = new Options { View = view };
            GeometryElement geoEleMatch = grid.get_Geometry(optMatch);
            XYZ point = new XYZ();
            foreach (GeometryObject geoObj in geoEleMatch)
            {
                if (geoObj is Line)
                {
                    point = (geoObj as Line).Origin;
                    break;
                }
                else if (geoObj is Arc)
                {
                    point = (geoObj as Arc).Center;
                    break;
                }
            }

            return point;
        }

        private XYZ GetPointInCurveLevel(View view, Level level)
        {
            Options optMatch = new Options { View = view };
            GeometryElement geoEleMatch = level.get_Geometry(optMatch);
            XYZ point = new XYZ();
            foreach (GeometryObject geoObj in geoEleMatch)
            {
                if (geoObj is Line)
                {
                    point = (geoObj as Line).Origin;
                    break;
                }
                else if (geoObj is Arc)
                {
                    point = (geoObj as Arc).Center;
                    break;
                }
            }

            return point;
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
