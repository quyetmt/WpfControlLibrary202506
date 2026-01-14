////using Autodesk.Revit.UI.Selection;
////using Autodesk.Revit.UI;
////using System;
////using System.Collections.Generic;
////using System.Linq;
////using System.Text;
////using System.Threading.Tasks;
////using Autodesk.Revit.DB;
////using Autodesk.Revit.UI;

////namespace WpfControlLibrary202506.Commands
////{

////    public class RequestHandler : IExternalEventHandler
////    {
////        public Request Request { get; set; } = new Request();
////        public ExternalCommandData CommandData { get; set; }

////        public void Execute(UIApplication app)
////        {
////            UIDocument uidoc = app.ActiveUIDocument;
////            Document doc = uidoc.Document;

////            switch (Request.Take())
////            {
////                case RequestId.SelectElement:
////                    //Get Element by PickObject
////                    Reference r = uidoc.Selection.PickObject(ObjectType.Element);

////                    using (Transaction tran = new Transaction(doc, "Delete Element Id: " + r.ElementId))
////                    {
////                        tran.Start();
////                        if (r != null)
////                        {
////                            //TaskDialog.Show("Element Id: ", r.ElementId.ToString());
////                            //doc.Delete(r.ElementId);

////                            TaskDialog taskDialog = new TaskDialog("Delete Element Selected");
////                            taskDialog.MainContent = "Do you want to delete this object";
////                            taskDialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;

////                            if (taskDialog.Show() == TaskDialogResult.Ok)
////                            {
////                                doc.Delete(r.ElementId);
////                                TaskDialog.Show("Delete Element Selected", "You deleted this object, Id: " + r.ElementId.ToString());
////                                tran.Commit();
////                            }
////                            else
////                            {
////                                TaskDialog.Show("Delete Element Selected", "This object, Id: " + r.ElementId.ToString() + " have not deleted");
////                                tran.RollBack();
////                            }
////                        }
////                        //tran.Commit();
////                    }


////                    TaskDialog.Show("Modeless", "Revit is ready to select elements.");
////                    break;
////            }
////        }


////        public string GetName() => "Modeless WPF RequestHandler";
////    }
////    public class ABC
////    {
////        public void GetABC()
////        {

////        }
////    }


////// Collect levels visible in view
////FilteredElementCollector _levelsInViewTempCollector = new FilteredElementCollector(doc, _selectedViewTemp.Id)
////                                        .OfCategory(BuiltInCategory.OST_Levels)
////                                        .WhereElementIsNotElementType();
////// Level Ids
////ICollection<ElementId> _levelIds = _levelsInViewTempCollector.ToElementIds();

////// List to store level display settings
////IEnumerable<DatumPlaneSpecsInView> levelsTemplates = _levelsInViewTempCollector.Select(e => new DatumPlaneSpecsInView((e as Level), _selectedViewTemp));

////// Collect grids visible in view
////FilteredElementCollector levelsMatchCollector = new FilteredElementCollector(doc, view_Target.Id)
////                                        .OfCategory(BuiltInCategory.OST_Levels)
////                                        .WhereElementIsNotElementType();

//using Autodesk.Revit.DB;
//using System.Collections.Generic;
//using System.Windows.Controls;

//var levels = new FilteredElementCollector(doc, ViewSelected.Id)
//    .OfClass(typeof(Level))
//    .Cast<Level>()
//    .ToList();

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
//        XYZ originPoint = (level.GetCurvesInView(DatumExtentType.ViewSpecific, ViewSelected).FirstOrDefault() as Line).Origin;

//        // Match grid guide line to view direction
//        XYZ viewDir = ViewSelected.ViewDirection;
//        XYZ dist;

//        if (viewDir.X == 1 || viewDir.X == -1)
//            dist = new XYZ(matchOrigin.X - originPoint.X, 0, 0);
//        else if (viewDir.Y == 1 || viewDir.Y == -1)
//            dist = new XYZ(0, matchOrigin.Y - originPoint.Y, 0);
//        else
//            dist = new XYZ(0, 0, matchOrigin.Z - originPoint.Z);

//        // Get curve in the view selected
//        IList<Curve> sourceCurves = level.GetCurvesInView(DatumExtentType.ViewSpecific, ViewSelected);
//        if (sourceCurves == null || sourceCurves.Count == 0) continue;
//        Curve curve = sourceCurves.FirstOrDefault();

//        // Move level guide line to plane of the view
//        Transform trans = Transform.CreateTranslation(dist);
//        Curve transCurve = curve.CreateTransformed(trans);
//        // Set level line extensions in view
//        level.SetCurveInView(DatumExtentType.ViewSpecific, view_Target, transCurve);

//        if (level.GetLeader(DatumEnds.End0, ViewSelected) != level.GetLeader(DatumEnds.End0, view_Target))
//        {
//            level.AddLeader(DatumEnds.End0, view_Target);

//            if (level.GetLeader(DatumEnds.End0, ViewSelected) != null)
//            {
//                Leader leader0 = level.GetLeader(DatumEnds.End0, ViewSelected);
//                leader0.Elbow = new XYZ(leader0.Elbow.X, leader0.Elbow.Y, originPoint.Z);
//                leader0.End = new XYZ(leader0.End.X, leader0.End.Y, originPoint.Z);

//                // Apply the same endpoint
//                level.SetLeader(DatumEnds.End0, view_Target, leader0);
//            }
//        }


//        if (level.GetLeader(DatumEnds.End1, ViewSelected) != level.GetLeader(DatumEnds.End1, view_Target))
//        {
//            level.AddLeader(DatumEnds.End1, view_Target);

//            if (level.GetLeader(DatumEnds.End1, ViewSelected) != null)
//            {
//                Leader leader1 = level.GetLeader(DatumEnds.End1, ViewSelected);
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

//using Autodesk.Revit.DB;

//if (gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End0, ViewSelected) != gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End0, view_Target))
//{
//    gridSpecs.SelectedDatumPlane.AddLeader(DatumEnds.End0, view_Target);
//    if (gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End0, ViewSelected) != null)
//    {
//        Leader leader0 = gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End0, ViewSelected);
//        leader0.Elbow = new XYZ(leader0.Elbow.X, leader0.Elbow.Y, matchOrigin.Z);
//        leader0.End = new XYZ(leader0.End.X, leader0.End.Y, matchOrigin.Z);
//        // Apply the same endpoint
//        gMatch.SetLeader(DatumEnds.End0, view_Target, leader0);
//    }
//}
//if (gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End1, ViewSelected) != gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End1, view_Target))
//{
//    gridSpecs.SelectedDatumPlane.AddLeader(DatumEnds.End1, view_Target);
//    if (gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End1, ViewSelected) != null)
//    {
//        Leader leader1 = gridSpecs.SelectedDatumPlane.GetLeader(DatumEnds.End1, ViewSelected);
//        leader1.Elbow = new XYZ(leader1.Elbow.X, leader1.Elbow.Y, matchOrigin.Z);
//        leader1.End = new XYZ(leader1.End.X, leader1.End.Y, matchOrigin.Z);
//        // Apply the same endpoint
//        gMatch.SetLeader(DatumEnds.End1, view_Target, leader1);
//    }
//}

//// Get wall location and orientation
//LocationCurve locationCurve = wall.Location as LocationCurve;
//Curve wallCurve = locationCurve.Curve;
//XYZ startPoint = wallCurve.GetEndPoint(0);
//XYZ endPoint = wallCurve.GetEndPoint(1);
//// Get wall parameters
//Parameter baseOffset = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
//Parameter topOffset = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
//Parameter baseConstraint = wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT);
//Parameter topConstraint = wall.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE);
//double baseOffsetValue = baseOffset?.AsDouble() ?? 0;
//double topOffsetValue = topOffset?.AsDouble() ?? 0;
//// Get wall height
//double wallHeight = wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM).AsDouble();
//// Create sketch plane for profile
//XYZ wallDirection = (endPoint - startPoint).Normalize();
//XYZ wallNormal = XYZ.BasisZ.CrossProduct(wallDirection).Normalize();
////Plane plane = Plane.CreateByNormalAndOrigin(wallNormal, startPoint);
//Plane plane = sketch.SketchPlane.GetPlane();
//SketchPlane sketchPlane = SketchPlane.Create(doc, plane);
