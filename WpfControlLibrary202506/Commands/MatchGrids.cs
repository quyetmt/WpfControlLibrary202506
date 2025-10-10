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
using System.Diagnostics;
using System.Reflection.Emit;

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
                            .OfClass(typeof(Grid))
                            .Cast<Grid>()
                            .ToList();

                        var levels = new FilteredElementCollector(doc, ViewSelected.Id)
                            .OfClass(typeof(Level))
                            .Cast<Level>()
                            .ToList();

                        View _selectedViewTemp = doc.GetElement(ViewSelected.Id) as View;

                        // Collect grids visible in view
                        FilteredElementCollector _gridsInViewTempCollector = new FilteredElementCollector(doc, _selectedViewTemp.Id)
                                                                .OfCategory(BuiltInCategory.OST_Grids)
                                                                .WhereElementIsNotElementType();
                        // Grid Ids
                        ICollection<ElementId> _gridIds = _gridsInViewTempCollector.ToElementIds();

                        // List to store grid display settings
                        IEnumerable<GridSpecsInView> gridsTemplates = _gridsInViewTempCollector.Select(e => new GridSpecsInView((e as DatumPlane), _selectedViewTemp));

                        // Collect levels visible in view
                        FilteredElementCollector _levelsInViewTempCollector = new FilteredElementCollector(doc, _selectedViewTemp.Id)
                                                                .OfCategory(BuiltInCategory.OST_Levels)
                                                                .WhereElementIsNotElementType();
                        // Level Ids
                        ICollection<ElementId> _levelIds = _levelsInViewTempCollector.ToElementIds();

                        // List to store level display settings
                        IEnumerable<LevelSpecsInView> levelsTemplates = _levelsInViewTempCollector.Select(e => new LevelSpecsInView((e as Level), _selectedViewTemp));

                        //Get CropBox of Source View
                        BoundingBoxXYZ cropBox = ViewSelected.CropBox;
                        //Apply Crop Box
                        foreach (var view_Target in ViewTargets)
                        {
                            view_Target.CropBox = cropBox;
                            view_Target.CropBoxActive = true;
                            view_Target.CropBoxVisible = true;

                            // Collect grids visible in view
                            FilteredElementCollector gridsMatchCollector = new FilteredElementCollector(doc, view_Target.Id)
                                                                    .OfCategory(BuiltInCategory.OST_Grids)
                                                                    .WhereElementIsNotElementType();
                            foreach (Element element in gridsMatchCollector)
                            {
                                ElementId gId = element.Id;
                                DatumPlane gMatch = element as DatumPlane;
                                if (_gridIds.Contains(gId))
                                {
                                    GridSpecsInView gridSpecs = gridsTemplates.First(g => g.GridId == gId);

                                    // Only proceed if the grid has 2D extents in the source view
                                    if (gridSpecs.SelectedGrid.GetDatumExtentTypeInView(DatumEnds.End0, _selectedViewTemp) != DatumExtentType.ViewSpecific ||
                                        gridSpecs.SelectedGrid.GetDatumExtentTypeInView(DatumEnds.End1, _selectedViewTemp) != DatumExtentType.ViewSpecific)
                                        continue;

                                    //Switch to 2D in both views
                                    gridSpecs.SelectedGrid.SetDatumExtentType(DatumEnds.End0, _selectedViewTemp, DatumExtentType.ViewSpecific);
                                    gridSpecs.SelectedGrid.SetDatumExtentType(DatumEnds.End1, _selectedViewTemp, DatumExtentType.ViewSpecific);
                                    gMatch.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                                    gMatch.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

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
                                    IList<Curve> sourceCurves = gridSpecs.SelectedGrid.GetCurvesInView(DatumExtentType.ViewSpecific, _selectedViewTemp);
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

                                    // Match start and end bubble
                                    MatchGridBubble(gridSpecs, view_Target, gMatch, DatumEnds.End0);
                                    MatchGridBubble(gridSpecs, view_Target, gMatch, DatumEnds.End1);

                                    // Match start and end leader 
                                    MatchGridLeader(gridSpecs, view_Target, gMatch, matchOrigin, DatumEnds.End0);
                                    MatchGridLeader(gridSpecs, view_Target, gMatch, matchOrigin, DatumEnds.End1);

                                    // Match 2D extension
                                    MatchGrid2DExtents(gridSpecs, view_Target, gMatch, DatumEnds.End0);
                                    MatchGrid2DExtents(gridSpecs, view_Target, gMatch, DatumEnds.End1);
                                }
                            }

                            //// Copy levels
                            //FilteredElementCollector levelsMatchCollector = new FilteredElementCollector(doc, view_Target.Id)
                            //                                        .OfCategory(BuiltInCategory.OST_Levels)
                            //                                        .WhereElementIsNotElementType();
                            //foreach (Element element in levelsMatchCollector)
                            //{
                            //    ElementId lId = element.Id;
                            //    Level lMatch = element as Level;
                            //    if (_levelIds.Contains(lId))
                            //    {
                            //        LevelSpecsInView levelSpecs = levelsTemplates.First(g => g.LevelId == lId);

                            //        //// Only proceed if the grid has 2D extents in the source view
                            //        //if (gridSpecs.SelectedGrid.GetDatumExtentTypeInView(DatumEnds.End0, _selectedViewTemp) != DatumExtentType.ViewSpecific ||
                            //        //    gridSpecs.SelectedGrid.GetDatumExtentTypeInView(DatumEnds.End1, _selectedViewTemp) != DatumExtentType.ViewSpecific)
                            //        //    continue;

                            //        ////Switch to 2D in both views
                            //        //gridSpecs.SelectedGrid.SetDatumExtentType(DatumEnds.End0, _selectedViewTemp, DatumExtentType.ViewSpecific);
                            //        //gridSpecs.SelectedGrid.SetDatumExtentType(DatumEnds.End1, _selectedViewTemp, DatumExtentType.ViewSpecific);
                            //        //gMatch.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                            //        //gMatch.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

                            //        // Points from datum plane in grid template and destination grid
                            //        XYZ matchOrigin = GetPointInCurveLevel(view_Target, lMatch);
                            //        XYZ originPoint = GetPointInCurveLevel(_selectedViewTemp, levelSpecs.SelectedLevel);

                            //        // Match grid guide line to view direction
                            //        XYZ viewDir = _selectedViewTemp.ViewDirection;
                            //        XYZ dist;

                            //        if (viewDir.Z == 1 || viewDir.Z == -1)
                            //            dist = new XYZ(0, 0, matchOrigin.Z - originPoint.Z);
                            //        else if (viewDir.Y == 1 || viewDir.Y == -1)
                            //            dist = new XYZ(0, matchOrigin.Y - originPoint.Y, 0);
                            //        else
                            //            dist = new XYZ(matchOrigin.X - originPoint.X, 0, 0);

                            //        // Get curve in the view selected
                            //        IList<Curve> sourceCurves = levelSpecs.SelectedLevel.GetCurvesInView(DatumExtentType.ViewSpecific, _selectedViewTemp);
                            //        if (sourceCurves == null || sourceCurves.Count == 0) continue;
                            //        //Curve curve = sourceCurves.FirstOrDefault();

                            //        //// Move grid guide line to plane of the view
                            //        //Transform trans = Transform.CreateTranslation(dist);
                            //        //Curve transCurve = curve.CreateTransformed(trans);
                            //        //// Set grid line extensions in view
                            //        //gMatch.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);

                            //        foreach (Curve curve in sourceCurves)
                            //        {
                            //            // Move grid guide line to plane of the view
                            //            Transform trans = Transform.CreateTranslation(dist);
                            //            Curve transCurve = curve.CreateTransformed(trans);
                            //            // Set grid line extensions in view
                            //            lMatch.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);
                            //        }

                            //        // Match start and end bubble
                            //        MatchLevelBubble(levelSpecs, view_Target, lMatch, DatumEnds.End0);
                            //        MatchLevelBubble(levelSpecs, view_Target, lMatch, DatumEnds.End1);

                            //        // Match start and end leader 
                            //        MatchLevelLeader(levelSpecs, view_Target, lMatch, matchOrigin, DatumEnds.End0);
                            //        MatchLevelLeader(levelSpecs, view_Target, lMatch, matchOrigin, DatumEnds.End1);

                            //        // Match 2D extension
                            //        MatchLevel2DExtents(levelSpecs, view_Target, lMatch, DatumEnds.End0);
                            //        MatchLevel2DExtents(levelSpecs, view_Target, lMatch, DatumEnds.End1);
                            //    }
                            //}

                            //foreach (Level level in levels)
                            //{
                            //    if (!level.CanBeHidden(view_Target)) continue;

                            //    // Check bubble visibility on both ends in source view
                            //    bool bubbleEnd0 = level.IsBubbleVisibleInView(DatumEnds.End0, ViewSelected);
                            //    bool bubbleEnd1 = level.IsBubbleVisibleInView(DatumEnds.End1, ViewSelected);

                            //    // Find the same grid in target view (same ElementId)
                            //    Level targetLevel = doc.GetElement(level.Id) as Level;
                            //    if (targetLevel != null)
                            //    {
                            //        // Apply bubble visibility for End0
                            //        if (bubbleEnd0)
                            //            targetLevel.ShowBubbleInView(DatumEnds.End0, view_Target);
                            //        else
                            //            targetLevel.HideBubbleInView(DatumEnds.End0, view_Target);

                            //        // Apply bubble visibility for End1
                            //        if (bubbleEnd1)
                            //            targetLevel.ShowBubbleInView(DatumEnds.End1, view_Target);
                            //        else
                            //            targetLevel.HideBubbleInView(DatumEnds.End1, view_Target);
                            //    }

                            //    // Copy curve position
                            //    try
                            //    {
                            //        // Ensure level can be visible in target view
                            //        if (!level.CanBeVisibleInView(view_Target))
                            //            continue;

                            //        // Only proceed if the grid has 2D extents in the source view
                            //        if (level.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected) != DatumExtentType.ViewSpecific ||
                            //            level.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected) != DatumExtentType.ViewSpecific)
                            //            continue;

                            //        //Switch to 2D in both views
                            //        level.SetDatumExtentType(DatumEnds.End0, ViewSelected, DatumExtentType.ViewSpecific);
                            //        level.SetDatumExtentType(DatumEnds.End1, ViewSelected, DatumExtentType.ViewSpecific);
                            //        level.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                            //        level.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

                            //        // Get 2D positions in view selected
                            //        DatumExtentType end0 = level.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected);
                            //        DatumExtentType end1 = level.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected);

                            //        // Apply positions from source to target
                            //        level.SetDatumExtentType(DatumEnds.End0, view_Target, end0);
                            //        level.SetDatumExtentType(DatumEnds.End1, view_Target, end1);

                            //        // Points from datum plane in level template and destination level
                            //        XYZ matchOrigin = (level.GetCurvesInView(DatumExtentType.ViewSpecific, view_Target).FirstOrDefault() as Line).Origin;
                            //        XYZ originPoint = (level.GetCurvesInView(DatumExtentType.ViewSpecific, _selectedViewTemp).FirstOrDefault() as Line).Origin;

                            //        // Match grid guide line to view direction
                            //        XYZ viewDir = _selectedViewTemp.ViewDirection;
                            //        XYZ dist;

                            //        if (viewDir.X == 1 || viewDir.X == -1)
                            //            dist = new XYZ(matchOrigin.X - originPoint.X, 0, 0);
                            //        else if (viewDir.Y == 1 || viewDir.Y == -1)
                            //            dist = new XYZ(0, matchOrigin.Y - originPoint.Y, 0);
                            //        else
                            //            dist = new XYZ(0, 0, matchOrigin.Z - originPoint.Z);

                            //        // Get curve in the view selected
                            //        IList<Curve> sourceCurves = level.GetCurvesInView(DatumExtentType.ViewSpecific, _selectedViewTemp);
                            //        if (sourceCurves == null || sourceCurves.Count == 0) continue;
                            //        Curve curve = sourceCurves.FirstOrDefault();

                            //        // Move level guide line to plane of the view
                            //        Transform trans = Transform.CreateTranslation(dist);
                            //        Curve transCurve = curve.CreateTransformed(trans);
                            //        // Set level line extensions in view
                            //        level.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);

                            //        if (level.GetLeader(DatumEnds.End0, _selectedViewTemp) != level.GetLeader(DatumEnds.End0, view_Target))
                            //        {
                            //            level.AddLeader(DatumEnds.End0, view_Target);

                            //            if (level.GetLeader(DatumEnds.End0, _selectedViewTemp) != null)
                            //            {
                            //                Leader leader0 = level.GetLeader(DatumEnds.End0, _selectedViewTemp);
                            //                leader0.Elbow = new XYZ(leader0.Elbow.X, leader0.Elbow.Y, originPoint.Z);
                            //                leader0.End = new XYZ(leader0.End.X, leader0.End.Y, originPoint.Z);

                            //                // Apply the same endpoint
                            //                level.SetLeader(DatumEnds.End0, view_Target, leader0);
                            //            }
                            //        }


                            //        if (level.GetLeader(DatumEnds.End1, _selectedViewTemp) != level.GetLeader(DatumEnds.End1, view_Target))
                            //        {
                            //            level.AddLeader(DatumEnds.End1, view_Target);

                            //            if (level.GetLeader(DatumEnds.End1, _selectedViewTemp) != null)
                            //            {
                            //                Leader leader1 = level.GetLeader(DatumEnds.End1, _selectedViewTemp);
                            //                leader1.Elbow = new XYZ(leader1.Elbow.X, leader1.Elbow.Y, originPoint.Z);
                            //                leader1.End = new XYZ(leader1.End.X, leader1.End.Y, originPoint.Z);

                            //                // Apply the same endpoint
                            //                level.SetLeader(DatumEnds.End1, view_Target, leader1);
                            //            }
                            //        }
                            //    }
                            //    catch
                            //    {
                            //        // continue on any failure
                            //        continue;
                            //    }
                            //}
                        }

                        tran.Commit();
                    }
                    //TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;
            }
        }

        private void MatchGridBubble(GridSpecsInView gridSpecs, View vMatch, DatumPlane gridToMatch, DatumEnds datumEnds)
        {
            bool hasBubble;
            bool hasBubbleGridToMatch = gridToMatch.IsBubbleVisibleInView(datumEnds, vMatch);

            if (datumEnds == DatumEnds.End0)
                hasBubble = gridSpecs.StartBubble;
            else
                hasBubble = gridSpecs.EndBubble;

            if (hasBubble && !hasBubbleGridToMatch)
            {
                gridToMatch.ShowBubbleInView(datumEnds, vMatch);
            }
            else if (!hasBubble && hasBubbleGridToMatch)
            {
                gridToMatch.HideBubbleInView(datumEnds, vMatch);
            }
        }
        private void MatchLevelBubble(LevelSpecsInView levelSpecs, View vMatch, Level levelToMatch, DatumEnds datumEnds)
        {
            bool hasBubble;
            bool hasBubbleGridToMatch = levelToMatch.IsBubbleVisibleInView(datumEnds, vMatch);

            if (datumEnds == DatumEnds.End0)
                hasBubble = levelSpecs.StartBubble;
            else
                hasBubble = levelSpecs.EndBubble;

            if (hasBubble && !hasBubbleGridToMatch)
            {
                levelToMatch.ShowBubbleInView(datumEnds, vMatch);
            }
            else if (!hasBubble && hasBubbleGridToMatch)
            {
                levelToMatch.HideBubbleInView(datumEnds, vMatch);
            }
        }

        private void MatchGrid2DExtents(GridSpecsInView gridSpecs, View vMatch, DatumPlane gridToMatch, DatumEnds datumEnds)
        {
            DatumExtentType datumExtent = gridSpecs.SelectedGrid.GetDatumExtentTypeInView(datumEnds, vMatch);
            gridToMatch.SetDatumExtentType(datumEnds, vMatch, datumExtent);
        }
        private void MatchLevel2DExtents(LevelSpecsInView levelSpecs, View vMatch, Level levelToMatch, DatumEnds datumEnds)
        {
            DatumExtentType datumExtent = levelSpecs.SelectedLevel.GetDatumExtentTypeInView(datumEnds, vMatch);
            levelToMatch.SetDatumExtentType(datumEnds, vMatch, datumExtent);
        }

        private void MatchGridLeader(GridSpecsInView gridSpecs, View vMatch, DatumPlane gridToMatch, XYZ matchOrigin, DatumEnds datumEnds)
        {
            Leader leaderEnd;

            if (datumEnds == DatumEnds.End0)
                leaderEnd = gridSpecs.LeaderStart;
            else
                leaderEnd = gridSpecs.LeaderEnd;

            if (leaderEnd != null)
            {
                Leader leaderEndMatch = gridToMatch.GetLeader(datumEnds, vMatch);

                //if (datumEnds == DatumEnds.End0)
                //{
                //    leaderEnd.Elbow = new XYZ(leaderEnd.Anchor.X + (leaderEnd.End.X - leaderEnd.Anchor.X) / 2,
                //        leaderEnd.Anchor.Y + (leaderEnd.End.Y - leaderEnd.Anchor.Y) / 2,
                //        leaderEnd.Anchor.Z + (leaderEnd.End.Z - leaderEnd.Anchor.Z) / 2);
                //}
                //else
                //{
                //    leaderEnd.Elbow = new XYZ(leaderEnd.Anchor.X, leaderEnd.Anchor.Y, leaderEnd.Anchor.Z);
                //}

                XYZ elbowTemplate = leaderEnd.Elbow;
                XYZ endTemplate = leaderEnd.End;

                if (leaderEndMatch == null)
                {
                    leaderEndMatch = gridToMatch.AddLeader(datumEnds, vMatch);

                    leaderEndMatch.Elbow = new XYZ(elbowTemplate.X, elbowTemplate.Y, matchOrigin.Z);
                    leaderEndMatch.End = new XYZ(endTemplate.X, endTemplate.Y, matchOrigin.Z);
                    gridToMatch.SetLeader(datumEnds, vMatch, leaderEndMatch);
                }
                else
                {
                    leaderEndMatch.Elbow = new XYZ(elbowTemplate.X, elbowTemplate.Y, matchOrigin.Z);
                    leaderEndMatch.End = new XYZ(endTemplate.X, endTemplate.Y, matchOrigin.Z);
                    gridToMatch.SetLeader(datumEnds, vMatch, leaderEndMatch);
                }
            }
        }
        private void MatchLevelLeader(LevelSpecsInView levelSpecs, View vMatch, Level levelToMatch, XYZ matchOrigin, DatumEnds datumEnds)
        {
            Leader leaderEnd;

            if (datumEnds == DatumEnds.End0)
                leaderEnd = levelSpecs.LeaderStart;
            else
                leaderEnd = levelSpecs.LeaderEnd;

            Leader leaderEndMatch = levelToMatch.GetLeader(datumEnds, vMatch);

            if (leaderEnd != null)
            {
                XYZ elbowTemplate = leaderEnd.Elbow;
                XYZ endTemplate = leaderEnd.End;

                if (leaderEndMatch == null)
                {
                    leaderEndMatch = levelToMatch.AddLeader(datumEnds, vMatch);

                    leaderEndMatch.Elbow = new XYZ(elbowTemplate.X, elbowTemplate.Y, matchOrigin.Z);
                    leaderEndMatch.End = new XYZ(endTemplate.X, endTemplate.Y, matchOrigin.Z);
                    levelToMatch.SetLeader(datumEnds, vMatch, leaderEndMatch);
                }
                else
                {
                    leaderEndMatch.Elbow = new XYZ(elbowTemplate.X, elbowTemplate.Y, matchOrigin.Z);
                    leaderEndMatch.End = new XYZ(endTemplate.X, endTemplate.Y, matchOrigin.Z);
                    levelToMatch.SetLeader(datumEnds, vMatch, leaderEndMatch);
                }
            }
        }

        private Leader CalculateLeader(Leader leader, DatumEnds datumEnds)
        {
            XYZ end = leader.End;
            XYZ anchor = leader.Anchor;
            XYZ elbow = null;
            if (datumEnds == DatumEnds.End0)
                elbow = new XYZ(leader.Anchor.X + (leader.End.X - leader.Anchor.X) / 2,
                   leader.Anchor.Y + (leader.End.Y - leader.Anchor.Y) / 2,
                   leader.Anchor.Z + (leader.End.Z - leader.Anchor.Z) / 2);
            else if(datumEnds == DatumEnds.End1)
                elbow = new XYZ(leader.Anchor.X, leader.Anchor.Y, leader.Anchor.Z);

            leader.Elbow = elbow;
            return leader;
        }

        private XYZ GetPointInCurve(View view, DatumPlane grid)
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
