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
using System.Windows.Media;
using Grid = Autodesk.Revit.DB.Grid;
using System.Windows.Controls.Primitives;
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
        public bool CopyDimensions { get; set; }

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

                        //View _selectedViewTemp = doc.GetElement(ViewSelected.Id) as View;

                        //Get CropBox of Source View
                        BoundingBoxXYZ cropBox = ViewSelected.CropBox;
                        //Apply Crop Box
                        foreach (View view_Target in ViewTargets)
                        {
                            view_Target.CropBox = cropBox;
                            view_Target.CropBoxActive = true;
                            view_Target.CropBoxVisible = true;

                            foreach (Grid grid in grids)
                            {
                                try
                                {
                                    if (!grid.CanBeHidden(view_Target)) continue;

                                    DatumPlaneSpecsInView gridSpecs = new DatumPlaneSpecsInView(grid, ViewSelected);

                                    ////Switch to 2D in both views
                                    //gridSpecs.SelectedDatumPlane.SetDatumExtentType(DatumEnds.End0, ViewSelected, DatumExtentType.ViewSpecific);
                                    //gridSpecs.SelectedDatumPlane.SetDatumExtentType(DatumEnds.End1, ViewSelected, DatumExtentType.ViewSpecific);
                                    //grid.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                                    //grid.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);



                                    // Points from datum plane in grid template and destination grid
                                    XYZ matchOrigin = GetPointInCurve(view_Target, grid);
                                    XYZ originPoint = GetPointInCurve(ViewSelected, gridSpecs.SelectedDatumPlane);

                                    // Match grid guide line to view direction
                                    XYZ viewDir = ViewSelected.ViewDirection;
                                    XYZ dist;

                                    if (viewDir.Z == 1 || viewDir.Z == -1)
                                        dist = new XYZ(0, 0, matchOrigin.Z - originPoint.Z);
                                    else if (viewDir.Y == 1 || viewDir.Y == -1)
                                        dist = new XYZ(0, matchOrigin.Y - originPoint.Y, 0);
                                    else
                                        dist = new XYZ(matchOrigin.X - originPoint.X, 0, 0);

                                    // Get curve in the view selected
                                    IList<Curve> sourceCurves = gridSpecs.SelectedDatumPlane.GetCurvesInView(DatumExtentType.ViewSpecific, ViewSelected);
                                    if (sourceCurves == null || sourceCurves.Count == 0) continue;
                                    //Curve curve = sourceCurves.FirstOrDefault();

                                    //// Move grid guide line to plane of the view
                                    //Transform trans = Transform.CreateTranslation(dist);
                                    //Curve transCurve = curve.CreateTransformed(trans);
                                    //// Set grid line extensions in view
                                    //gMatch.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);

                                    // Set curve in target view
                                    foreach (Curve curve in sourceCurves)
                                    {
                                        // Move grid guide line to plane of the view
                                        Transform trans = Transform.CreateTranslation(dist);
                                        Curve transCurve = curve.CreateTransformed(trans);

                                        // Set grid line extensions in view
                                        grid.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);
                                    }

                                    // Match start and end bubble
                                    MatchDatumPlaneBubble(gridSpecs, view_Target, grid, DatumEnds.End0);
                                    MatchDatumPlaneBubble(gridSpecs, view_Target, grid, DatumEnds.End1);

                                    // Match start and end leader 
                                    MatchDatumPlaneLeader(gridSpecs, view_Target, grid, matchOrigin, DatumEnds.End0);
                                    MatchDatumPlaneLeader(gridSpecs, view_Target, grid, matchOrigin, DatumEnds.End1);

                                    // Match 2D extension
                                    MatchDatumPlane2DExtents(gridSpecs, view_Target, grid, DatumEnds.End0);
                                    MatchDatumPlane2DExtents(gridSpecs, view_Target, grid, DatumEnds.End1);
                                }
                                catch
                                {
                                    // continue on any failure
                                    continue;
                                }
                            }

                            foreach (Level level in levels)
                            {
                                if (!level.CanBeHidden(view_Target)) continue;

                                ////Switch to 2D in both views
                                //level.SetDatumExtentType(DatumEnds.End0, ViewSelected, DatumExtentType.ViewSpecific);
                                //level.SetDatumExtentType(DatumEnds.End1, ViewSelected, DatumExtentType.ViewSpecific);
                                //level.SetDatumExtentType(DatumEnds.End0, view_Target, DatumExtentType.ViewSpecific);
                                //level.SetDatumExtentType(DatumEnds.End1, view_Target, DatumExtentType.ViewSpecific);

                                //// Only proceed if the grid has 2D extents in the source view
                                //if (level.GetDatumExtentTypeInView(DatumEnds.End0, ViewSelected) != DatumExtentType.ViewSpecific ||
                                //    level.GetDatumExtentTypeInView(DatumEnds.End1, ViewSelected) != DatumExtentType.ViewSpecific)
                                //    continue;

                                DatumPlaneSpecsInView levelSpecs = new DatumPlaneSpecsInView(level, ViewSelected);

                                // Check bubble visibility on both ends in source view
                                bool bubbleEnd0 = level.IsBubbleVisibleInView(DatumEnds.End0, ViewSelected);
                                bool bubbleEnd1 = level.IsBubbleVisibleInView(DatumEnds.End1, ViewSelected);

                                // Find the same grid in target view
                                if (level != null)
                                {
                                    // Apply bubble visibility for End0
                                    if (bubbleEnd0)
                                        level.ShowBubbleInView(DatumEnds.End0, view_Target);
                                    else
                                        level.HideBubbleInView(DatumEnds.End0, view_Target);

                                    // Apply bubble visibility for End1
                                    if (bubbleEnd1)
                                        level.ShowBubbleInView(DatumEnds.End1, view_Target);
                                    else
                                        level.HideBubbleInView(DatumEnds.End1, view_Target);
                                }

                                // Copy curve position
                                try
                                {
                                    // Points from datum plane in level template and destination level
                                    XYZ matchOrigin = (level.GetCurvesInView(DatumExtentType.ViewSpecific, view_Target).FirstOrDefault() as Line).Origin;
                                    XYZ originPoint = (level.GetCurvesInView(DatumExtentType.ViewSpecific, ViewSelected).FirstOrDefault() as Line).Origin;

                                    // Match grid guide line to view direction
                                    XYZ viewDir = ViewSelected.ViewDirection;
                                    XYZ dist;

                                    if (viewDir.Z == 1 || viewDir.Z == -1)
                                        dist = new XYZ(0, 0, matchOrigin.Z - originPoint.Z);
                                    else if (viewDir.Y == 1 || viewDir.Y == -1)
                                        dist = new XYZ(0, matchOrigin.Y - originPoint.Y, 0);
                                    else
                                        dist = new XYZ(matchOrigin.X - originPoint.X, 0, 0);

                                    // Get curve in the view selected
                                    IList<Curve> sourceCurves = levelSpecs.SelectedDatumPlane.GetCurvesInView(DatumExtentType.ViewSpecific, ViewSelected);
                                    if (sourceCurves == null || sourceCurves.Count == 0) continue;
                                    Curve curve = sourceCurves.FirstOrDefault();

                                    // Move level guide line to plane of the view
                                    Transform trans = Transform.CreateTranslation(dist);
                                    Curve transCurve = curve.CreateTransformed(trans);
                                    // Set level line extensions in view
                                    level.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);

                                    // Match start and end bubble
                                    MatchDatumPlaneBubble(new DatumPlaneSpecsInView(level, ViewSelected), view_Target, level, DatumEnds.End0);
                                    MatchDatumPlaneBubble(new DatumPlaneSpecsInView(level, ViewSelected), view_Target, level, DatumEnds.End1);

                                    // Match start and end leader
                                    MatchDatumPlaneLeader(new DatumPlaneSpecsInView(level, ViewSelected), view_Target, level, matchOrigin, DatumEnds.End0);
                                    MatchDatumPlaneLeader(new DatumPlaneSpecsInView(level, ViewSelected), view_Target, level, matchOrigin, DatumEnds.End1);

                                    // Match 2D extension
                                    MatchDatumPlane2DExtents(new DatumPlaneSpecsInView(level, ViewSelected), view_Target, level, DatumEnds.End0);
                                    MatchDatumPlane2DExtents(new DatumPlaneSpecsInView(level, ViewSelected), view_Target, level, DatumEnds.End1);
                                }
                                catch
                                {
                                    // continue on any failure
                                    continue;
                                }
                            }
                        }

                        try
                        {
                            if (CopyDimensions)
                            {
                                // Collect dimensions in selected view
                                FilteredElementCollector dimensionsCollector = new FilteredElementCollector(doc, ViewSelected.Id)
                                                        .OfCategory(BuiltInCategory.OST_Dimensions)
                                                        .WhereElementIsNotElementType();

                                // A dependent view can display dimensions owned by its primary view.
                                // Keep only dimensions visible in the selected source view, then
                                // copy each group from the view that actually owns it.
                                Dictionary<ElementId, List<ElementId>> dimsByOwner =
                                    new Dictionary<ElementId, List<ElementId>>();
                                int visibleDimensionCount = 0;

                                foreach (Element element in dimensionsCollector)
                                {
                                    Dimension d = element as Dimension;
                                    if (d == null)
                                        continue;

                                    visibleDimensionCount++;

                                    ReferenceArray dReferences;
                                    try
                                    {
                                        dReferences = d.References;
                                    }
                                    catch
                                    {
                                        continue;
                                    }

                                    if (dReferences == null || dReferences.Size < 2)
                                        continue;

                                    bool gridDim = true;
                                    bool levelDim = true;

                                    foreach (Reference dRef in dReferences)
                                    {
                                        if (dRef == null)
                                        {
                                            gridDim = false;
                                            levelDim = false;
                                            break;
                                        }

                                        ElementId refId = dRef.ElementId;
                                        if (!(doc.GetElement(refId) is Grid))
                                            gridDim = false;
                                        if (!(doc.GetElement(refId) is Level))
                                            levelDim = false;
                                    }

                                    if (!gridDim && !levelDim)
                                        continue;

                                    ElementId ownerViewId = d.OwnerViewId;
                                    if (ownerViewId.Equals(ElementId.InvalidElementId))
                                        continue;

                                    if (!dimsByOwner.TryGetValue(ownerViewId, out List<ElementId> ownerDims))
                                    {
                                        ownerDims = new List<ElementId>();
                                        dimsByOwner.Add(ownerViewId, ownerDims);
                                    }

                                    ownerDims.Add(d.Id);
                                }

                                if (dimsByOwner.Count == 0)
                                {
                                    TaskDialog.Show("Match Grids - Copy Dimensions",
                                        $"No Grid or Level dimensions qualified in {ViewSelected.Name}. " +
                                        $"Visible dimensions checked: {visibleDimensionCount}.");
                                }
                                else
                                {
                                    CopyPasteOptions cp = new CopyPasteOptions();
                                    int copiedCount = 0;

                                    foreach (View view_Target in ViewTargets)
                                    {
                                        // Annotations in a dependent target are shared through its primary view.
                                        ElementId targetPrimaryId = view_Target.GetPrimaryViewId();
                                        View destinationView = targetPrimaryId.Equals(ElementId.InvalidElementId)
                                            ? view_Target
                                            : doc.GetElement(targetPrimaryId) as View;

                                        if (destinationView == null)
                                            throw new InvalidOperationException(
                                                $"Cannot find the primary view of {view_Target.Name}.");

                                        foreach (KeyValuePair<ElementId, List<ElementId>> ownerGroup in dimsByOwner)
                                        {
                                            View sourceOwnerView = doc.GetElement(ownerGroup.Key) as View;
                                            if (sourceOwnerView == null)
                                                continue;

                                            try
                                            {
                                                ICollection<ElementId> copiedIds = ElementTransformUtils.CopyElements(
                                                    sourceOwnerView, ownerGroup.Value, destinationView,
                                                    Transform.Identity, cp);
                                                copiedCount += copiedIds.Count;
                                            }
                                            catch (Exception ex)
                                            {
                                                throw new InvalidOperationException(
                                                    $"Could not copy dimensions from owner view {sourceOwnerView.Name} " +
                                                    $"(ID {sourceOwnerView.Id}) to {destinationView.Name} " +
                                                    $"(ID {destinationView.Id}).",
                                                    ex);
                                            }
                                        }
                                    }

                                    TaskDialog.Show("Match Grids - Copy Dimensions",
                                        $"Copied {copiedCount} dimensions from {ViewSelected.Name} " +
                                        $"to {ViewTargets.Count} target view(s).");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            TaskDialog.Show("Match Grids - Copy Dimensions", ex.ToString());
                        }

                        tran.Commit();
                    }
                    //TaskDialog.Show("Modeless", "Revit is ready to run unhide framing tags.");
                    break;
            }
        }

        private Transform GetTransformBetweenViews(View sourceView, View targetView)
        {
            Transform sourceCS = Transform.Identity;
            sourceCS.Origin = sourceView.Origin;
            sourceCS.BasisX = sourceView.RightDirection;
            sourceCS.BasisY = sourceView.UpDirection;
            sourceCS.BasisZ = sourceView.ViewDirection;

            Transform targetCS = Transform.Identity;
            targetCS.Origin = targetView.Origin;
            targetCS.BasisX = targetView.RightDirection;
            targetCS.BasisY = targetView.UpDirection;
            targetCS.BasisZ = targetView.ViewDirection;

            return targetCS.Inverse.Multiply(sourceCS);
        }

        private List<Dimension> GetDimensionsInView(Document doc, View view)
        {
            return new FilteredElementCollector(doc, view.Id)
                .OfClass(typeof(Dimension))
                .Cast<Dimension>()
                .ToList();
        }

        private void CopyDimensionsToView(Document doc, View sourceView, View targetView)
        {
            List<Dimension> dims = GetDimensionsInView(doc, sourceView);
            Transform tf = GetTransformBetweenViews(sourceView, targetView);

            using (Transaction t = new Transaction(doc, $"Copy Dimensions to {targetView.Name}"))
            {
                t.Start();

                int count = 0;

                foreach (Dimension dim in dims)
                {
                    // Transform the dimension line
                    if (!(dim.Curve is Line line)) continue;

                    Line targetLine = Line.CreateBound(
                        tf.OfPoint(line.GetEndPoint(0)),
                        tf.OfPoint(line.GetEndPoint(1))
                    );

                    // Build reference array from referenced elements
                    ReferenceArray refArray = new ReferenceArray();
                    foreach (Reference r in dim.References)
                    {
                        Element e = doc.GetElement(r.ElementId);
                        if (e == null) continue;

                        // Get a valid reference in the target view
                        Reference newRef = GetReferenceForView(e, targetView);
                        if (newRef != null)
                            refArray.Append(newRef);
                    }

                    // Skip if fewer than 2 references
                    if (refArray.Size < 2)
                        continue;

                    Dimension newDim = doc.Create.NewDimension(targetView, targetLine, refArray);

                    // Copy dimension style if valid
                    if (dim.DimensionType != null && dim.DimensionType.IsValidType(targetView.Id))
                        newDim.DimensionType = dim.DimensionType;

                    count++;
                }
                t.Commit();
                TaskDialog.Show("Copy Dimensions", $"Copied {count} dimensions to {targetView.Name}");
            }
        }

        private Reference GetReferenceForView(Element elem, View targetView)
        {
            Options opt = new Options
            {
                View = targetView,
                ComputeReferences = true
            };

            GeometryElement geom = elem.get_Geometry(opt);
            if (geom == null) return null;

            foreach (GeometryObject obj in geom)
            {
                if (obj is GeometryInstance gi)
                {
                    foreach (GeometryObject sub in gi.GetInstanceGeometry())
                    {
                        if (sub is Face f && f.Reference != null)
                            return f.Reference;
                    }
                }
                else if (obj is Face f && f.Reference != null)
                {
                    return f.Reference;
                }
            }

            return null;
        }

        private void MatchDatumPlaneBubble(DatumPlaneSpecsInView datumPlaneSpecs, View vMatch, DatumPlane datumPlaneToMatch, DatumEnds datumEnds)
        {
            bool hasBubble;
            bool hasBubbleGridToMatch = datumPlaneToMatch.IsBubbleVisibleInView(datumEnds, vMatch);

            if (datumEnds == DatumEnds.End0)
                hasBubble = datumPlaneSpecs.StartBubble;
            else
                hasBubble = datumPlaneSpecs.EndBubble;

            if (hasBubble && !hasBubbleGridToMatch)
            {
                datumPlaneToMatch.ShowBubbleInView(datumEnds, vMatch);
            }
            else if (!hasBubble && hasBubbleGridToMatch)
            {
                datumPlaneToMatch.HideBubbleInView(datumEnds, vMatch);
            }
        }

        private void MatchDatumPlane2DExtents(DatumPlaneSpecsInView datumPlaneSpecs, View vMatch, DatumPlane datumPlaneToMatch, DatumEnds datumEnds)
        {
            DatumExtentType datumExtent = datumPlaneSpecs.SelectedDatumPlane.GetDatumExtentTypeInView(datumEnds, vMatch);
            datumPlaneToMatch.SetDatumExtentType(datumEnds, vMatch, datumExtent);
        }

        private void MatchDatumPlaneLeader(DatumPlaneSpecsInView datumPlaneSpecs, View vMatch, DatumPlane datumPlaneToMatch, XYZ matchOrigin, DatumEnds datumEnds)
        {
            Leader leaderEnd;
            Leader leaderEndMatch = datumPlaneToMatch.GetLeader(datumEnds, vMatch);

            if (datumEnds == DatumEnds.End0)
            {
                leaderEnd = datumPlaneSpecs.LeaderStart;
            }
            else
            {
                leaderEnd = datumPlaneSpecs.LeaderEnd;
            }

            try
            {
                if (leaderEnd != null)
                {
                    if (vMatch.ViewType.ToString().Contains("Elevation") || vMatch.ViewType.ToString().Contains("Section"))
                    {
                        if (leaderEndMatch == null)
                        {
                            leaderEndMatch = datumPlaneToMatch.AddLeader(datumEnds, vMatch);

                            leaderEndMatch.Elbow = new XYZ(leaderEnd.Elbow.X, leaderEnd.Elbow.Y, leaderEnd.Elbow.Z);
                            leaderEndMatch.End = new XYZ(leaderEnd.End.X, leaderEnd.End.Y, leaderEnd.End.Z);
                        }
                        else
                        {
                            leaderEndMatch.Elbow = new XYZ(leaderEnd.Elbow.X, leaderEnd.Elbow.Y, leaderEnd.Elbow.Z);
                            leaderEndMatch.End = new XYZ(leaderEnd.End.X, leaderEnd.End.Y, leaderEnd.End.Z);
                        }
                        datumPlaneToMatch.SetLeader(datumEnds, vMatch, leaderEndMatch);
                    }
                    else
                    {
                        if (leaderEndMatch == null)
                        {
                            leaderEndMatch = datumPlaneToMatch.AddLeader(datumEnds, vMatch);

                            leaderEndMatch.Elbow = new XYZ(leaderEnd.Elbow.X, leaderEnd.Elbow.Y, matchOrigin.Z);
                            leaderEndMatch.End = new XYZ(leaderEnd.End.X, leaderEnd.End.Y, matchOrigin.Z);
                        }
                        else
                        {
                            leaderEndMatch.Elbow = new XYZ(leaderEnd.Elbow.X, leaderEnd.Elbow.Y, matchOrigin.Z);
                            leaderEndMatch.End = new XYZ(leaderEnd.End.X, leaderEnd.End.Y, matchOrigin.Z);
                        }
                        datumPlaneToMatch.SetLeader(datumEnds, vMatch, leaderEndMatch);
                    }
                }
            }
            catch
            {
                leaderEnd = null;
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
            else
                elbow = new XYZ(leader.Anchor.X, leader.Anchor.Y, leader.Anchor.Z);

            leader.Elbow = elbow;
            return leader;
        }

        private XYZ GetPointInCurve(View view, DatumPlane datum)
        {
            Options optMatch = new Options { View = view };
            GeometryElement geoEleMatch = datum.get_Geometry(optMatch);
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
