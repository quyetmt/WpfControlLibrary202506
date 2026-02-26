using Audit.Core;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Azure;
using Microsoft.Azure.Cosmos.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using System.Xml;
using WpfControlLibrary202506.Filters;
using WpfControlLibrary202506.Windows;
using static System.Windows.Forms.LinkLabel;
using Line = Autodesk.Revit.DB.Line;
using Plane = Autodesk.Revit.DB.Plane;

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
            Autodesk.Revit.DB.View activeView = uidoc.ActiveView;

            // Get all workset used for walls
            // Collect all walls in the document
            FilteredElementCollector wallCollector = new FilteredElementCollector(doc)
                .OfClass(typeof(Wall))
                .WhereElementIsNotElementType();

            WorksetTable wsTable = doc.GetWorksetTable();
            // HashSet to store unique workset IDs
            HashSet<int> uniqueWorksetIds = new HashSet<int>();
            foreach (Wall wall in wallCollector)
            {
                Parameter wsParam = wall.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM);
                if (wsParam == null) continue;

                int wsIdInt = wsParam.AsInteger();
                if (!uniqueWorksetIds.Contains(wsIdInt))
                {
                    uniqueWorksetIds.Add(wsIdInt);
                }
            }
            // Convert to Workset list
            List<Workset> workset_Walls = new List<Workset>();
            foreach (int wsId in uniqueWorksetIds)
            {
                Workset ws = wsTable.GetWorkset(new WorksetId(wsId));
                if (ws != null)
                    workset_Walls.Add(ws);
            }
            workset_Walls = workset_Walls.OrderBy(ws => ws.Name).ToList();

            // Get all workset used for floors
            // Collect all floors in the document
            FilteredElementCollector floorCollector = new FilteredElementCollector(doc)
                .OfClass(typeof(Floor))
                .WhereElementIsNotElementType();

            foreach (Floor floor in floorCollector)
            {
                Parameter wsParam = floor.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM);
                if (wsParam == null) continue;

                int wsIdInt = wsParam.AsInteger();
                if (!uniqueWorksetIds.Contains(wsIdInt))
                {
                    uniqueWorksetIds.Add(wsIdInt);
                }
            }
            // Convert to Workset list
            List<Workset> workset_Floors = new List<Workset>();
            foreach (int wsId in uniqueWorksetIds)
            {
                Workset ws = wsTable.GetWorkset(new WorksetId(wsId));
                if (ws != null)
                    workset_Floors.Add(ws);
            }
            workset_Floors = workset_Floors.OrderBy(ws => ws.Name).ToList();

            if (wpf_ChangeTopBotWalls != null && wpf_ChangeTopBotWalls.IsVisible)
            {
                wpf_ChangeTopBotWalls.Focus();
                return Result.Succeeded;
            }

            handler_ChangeTopBotWalls = new RequestHandler_ChangeTopBotWalls();
            externalEvent = ExternalEvent.Create(handler_ChangeTopBotWalls);
            wpf_ChangeTopBotWalls = new WPF_ChangeTopBotWalls(externalEvent, handler_ChangeTopBotWalls, commandData, workset_Floors, workset_Walls);
            wpf_ChangeTopBotWalls.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler_ChangeTopBotWalls : IExternalEventHandler
    {
        public Request_ChangeTopBotWalls Request_ChangeTopBotWalls { get; set; } = new Request_ChangeTopBotWalls();
        public ExternalCommandData CommandData { get; set; } //Not change
        public Workset SelectedWorksetFloor { get; set; }
        public Workset SelectedWorksetWall { get; set; }
        internal bool checkBox_Bot;
        internal bool checkBox_Top;
        public List<Wall> ListWalls_Selected { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Document doc = uidoc.Document;
            Autodesk.Revit.DB.View activeView = uidoc.ActiveView;

            switch (Request_ChangeTopBotWalls.Take())
            {
                //Use to Cloud framing tags error
                case RequestId_ChangeTopBotWalls.SelectWalls:

                    using (Transaction tran = new Transaction(doc, "Select Walls"))
                    {
                        tran.Start();

                        //Get Element by PickObject follow Category
                        IList<Reference> pickWalls = uidoc.Selection.PickObjects(ObjectType.Element, new ArchitecturalWallFilter(doc, SelectedWorksetWall.Name.ToString()), "Pick Walls");
                        List<Element> list_Walls = pickWalls
                            .Select(r => doc.GetElement(r.ElementId))
                            .Where(e => e != null)
                            .ToList();
                        ListWalls_Selected = list_Walls.Cast<Wall>().ToList();

                        tran.Commit();
                    }
                    break;

                //Use to Cloud framing tags error
                case RequestId_ChangeTopBotWalls.ChangeTopBotWalls:

                    foreach (Wall wall in ListWalls_Selected)
                    {
                        List<CurveLoop> profile = new List<CurveLoop>();
                        profile.Clear();

                        Options options = new Options();
                        options.DetailLevel = ViewDetailLevel.Fine;
                        options.ComputeReferences = false;

                        //List<Solid> allSolid = new List<Solid>();
                        List<Solid> allSolid1 = new List<Solid>();
                        List<Solid> allSolid2 = new List<Solid>();

                        GeometryElement geomElem = wall.get_Geometry(options);

                        // Start a new transaction for modifying the sketch content
                        using (Transaction t = new Transaction(doc, "Change Top & Bottom of Walls"))
                        {
                            t.Start();

                            if (geomElem != null)
                            {
                                if (checkBox_Top)
                                {
                                    try
                                    {
                                        // 🔹 Get the top constraint parameter
                                        Parameter topConstraintParam = wall.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE);
                                        ElementId topConstraintId = topConstraintParam.AsElementId();
                                        string topConstraintName;
                                        if (topConstraintId != ElementId.InvalidElementId)
                                        {
                                            Element level = doc.GetElement(topConstraintId);
                                            if (level != null)
                                            {
                                                topConstraintName = level.Name;
                                                Level targetLevel = new FilteredElementCollector(doc)
                                                    .OfClass(typeof(Level))
                                                    .Cast<Level>()
                                                    .FirstOrDefault(l => l.Name.Equals(topConstraintName, StringComparison.OrdinalIgnoreCase));
                                                if (targetLevel != null)
                                                {
                                                    var floors = new FilteredElementCollector(doc)
                                                        .OfClass(typeof(Floor))
                                                        .OfCategory(BuiltInCategory.OST_Floors)
                                                        .Cast<Floor>()
                                                        .Where(f =>
                                                        {
                                                            // Level match
                                                            ElementId lvlId = f.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                            if (lvlId != targetLevel.Id) return false;

                                                            // Workset match
                                                            Workset ws = doc.GetWorksetTable().GetWorkset(f.WorksetId);
                                                            return ws != null && ws.Name.Equals(SelectedWorksetFloor.Name, StringComparison.OrdinalIgnoreCase);
                                                        })
                                                        .ToList();

                                                    List<double> _list_double = new List<double>();
                                                    foreach (Floor ele in floors)
                                                    {
                                                        double floorBottomElevation = GetFloorBottomElevationGeometry(ele);
                                                        //double floorBottomElevation = UnitUtils.ConvertFromInternalUnits(elevFt, UnitTypeId.Meters);
                                                        _list_double.Add(floorBottomElevation);
                                                    }
                                                    double _maxBottomElevation = _list_double.Max();

                                                    // Set wall top offset to match floor bottom elevation
                                                    double levelElevation = targetLevel.Elevation; // in feet
                                                    double _offset = _maxBottomElevation - levelElevation;
                                                    Parameter _topOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                                                    if (_topOffsetParam != null && !_topOffsetParam.IsReadOnly)
                                                    {
                                                        _topOffsetParam.Set(_offset);
                                                    }
                                                    doc.Regenerate();

                                                    //Get elements of Category
                                                    var allelement = new LogicalOrFilter(new List<ElementFilter>()
                                                    {
                                                        new ElementCategoryFilter(BuiltInCategory.OST_Floors),
                                                    });
                                                    var eles = new FilteredElementCollector(doc)
                                                        .WherePasses(allelement)
                                                        .WhereElementIsNotElementType()
                                                        .ToElements();

                                                    //Get element intersection
                                                    var boundingBox = wall.get_BoundingBox(activeView);
                                                    if (boundingBox != null)
                                                    {
                                                        //var solids = ele.GetSolids();
                                                        var outline = new Outline(boundingBox.Min, boundingBox.Max);
                                                        var filter = new BoundingBoxIntersectsFilter(outline);

                                                        //Get elements with 2 condition
                                                        var combine = new LogicalAndFilter(new List<ElementFilter>()
                                                        {
                                                            allelement,filter
                                                        });

                                                        var elesIntersect = new FilteredElementCollector(doc)
                                                            .WhereElementIsNotElementType()
                                                            .WherePasses(combine)
                                                            .ToElements();

                                                        List<double> list_double = new List<double>();
                                                        foreach (Floor ele in elesIntersect)
                                                        {
                                                            // Level match
                                                            ElementId lvlId = ele.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                            // Workset match
                                                            Workset ws = doc.GetWorksetTable().GetWorkset(ele.WorksetId);
                                                            if (lvlId == targetLevel.Id && ws != null && ws.Name.Equals(SelectedWorksetFloor.Name))
                                                            {
                                                                double floorBottomElevation = GetFloorBottomElevationGeometry(ele);
                                                                //double floorBottomElevation = UnitUtils.ConvertFromInternalUnits(elevFt, UnitTypeId.Meters);
                                                                list_double.Add(floorBottomElevation);
                                                            }
                                                        }
                                                        double maxBottomElevation = list_double.Max();

                                                        // Set wall top offset to match floor bottom elevation
                                                        //double levelElevation = targetLevel.Elevation; // in feet
                                                        double offset = maxBottomElevation - levelElevation;
                                                        Parameter topOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                                                        if (topOffsetParam != null && !topOffsetParam.IsReadOnly)
                                                        {
                                                            topOffsetParam.Set(offset);
                                                        }
                                                        doc.Regenerate();

                                                        //CutWallByMultipleFloors(doc, wall, floors);


                                                        foreach (Floor floor in elesIntersect)
                                                        {
                                                            // Level match
                                                            ElementId lvlId = floor.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                            // Workset match
                                                            Workset ws = doc.GetWorksetTable().GetWorkset(floor.WorksetId);
                                                            if (lvlId == targetLevel.Id && ws != null && ws.Name.Equals(SelectedWorksetFloor.Name))
                                                            {
                                                                double thickness = maxBottomElevation - GetFloorBottomElevationGeometry(floor);
                                                                if (thickness > 0)
                                                                {
                                                                    // Create solid from floor profile
                                                                    // Get profile
                                                                    IList<CurveLoop> profileLoops = GetFloorProfile(floor);
                                                                    if (profileLoops == null) return;

                                                                    // Create solid
                                                                    Solid floorSolid = CreateSolidFromFloorProfile(profileLoops, thickness);

                                                                    // Move it to correct elevation (bottom face position)
                                                                    Autodesk.Revit.DB.Transform move = Autodesk.Revit.DB.Transform.CreateTranslation(new XYZ(0, 0, maxBottomElevation));
                                                                    Solid movedSolid = SolidUtils.CreateTransformed(floorSolid, move);

                                                                    ////get DirectShape
                                                                    //GeometryObject[] geosolid = new GeometryObject[] { floorSolid };
                                                                    //DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_GenericModel));
                                                                    //ds.SetShape(geosolid);

                                                                    allSolid1.Add(floorSolid);
                                                                }
                                                            }
                                                        }

                                                        //Solid floorAllSolid = UnionAllSolids(allSolid);

                                                        //doc.Regenerate();

                                                        //// Step 4: Subtract all floor solids
                                                        //try
                                                        //{
                                                        //    Solid resultSolid = BooleanOperationsUtils.ExecuteBooleanOperation(wallSolid, floorAllSolid, BooleanOperationsType.Difference);

                                                        //    //get DirectShape
                                                        //    GeometryObject[] geosolid = new GeometryObject[] { resultSolid };
                                                        //    DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_GenericModel));
                                                        //    ds.SetShape(geosolid);

                                                        //    if (resultSolid != null)
                                                        //    {
                                                        //        //Face targetFace = null;

                                                        //        //foreach (Face face in resultSolid.Faces)
                                                        //        //{
                                                        //        //    if (face is PlanarFace pf)
                                                        //        //    {
                                                        //        //        //if (pf.FaceNormal.IsAlmostEqualTo(XYZ.BasisY) || pf.FaceNormal.IsAlmostEqualTo(-XYZ.BasisY))
                                                        //        //        //{
                                                        //        //        //    targetFace = pf;
                                                        //        //        //    break;
                                                        //        //        //}
                                                        //        //        // Vertical face
                                                        //        //        if (Math.Abs(pf.FaceNormal.Z) < 1e-6)
                                                        //        //        {
                                                        //        //            targetFace = face;
                                                        //        //            break;
                                                        //        //        }
                                                        //        //    }
                                                        //        //}
                                                        //        //IList<CurveLoop> loops = targetFace.GetEdgesAsCurveLoops();

                                                        //        //// OUTER loop only
                                                        //        //CurveLoop profile = loops.OrderByDescending(l => l.GetExactLength()).First();

                                                        //        // 3. Extract the face that represents the new wall profile
                                                        //        // We look for a face parallel to the wall's location line
                                                        //        PlanarFace face = FindWallFace(wall, resultSolid);
                                                        //        if (face == null) return;

                                                        //        //PlanarFace face = GetWallProfileFace(resultSolid);

                                                        //        double faceAreaFt2 = face.Area;
                                                        //        double faceAreaM2 = UnitUtils.ConvertFromInternalUnits(faceAreaFt2, UnitTypeId.SquareMeters);
                                                        //        TaskDialog.Show("Check Face", faceAreaM2.ToString());

                                                        //        CurveLoop profile = GetProfileFromFace(face);

                                                        //        // Check if the wall supports profile editing (e.g., not an arc wall)
                                                        //        if (!wall.CanHaveProfileSketch())
                                                        //        {
                                                        //            TaskDialog.Show("Error", "Selected wall does not support profile editing.");
                                                        //            return;
                                                        //        }

                                                        //        using (Transaction t = new Transaction(doc, "Edit Wall Profile"))
                                                        //        {
                                                        //            t.Start();

                                                        //            // 1. Get the existing sketch
                                                        //            //Sketch sketch = wall.CreateProfileSketch(); // Creates a default sketch if none exists
                                                        //            //Sketch sketch = doc.GetElement(wall.SketchId) as Sketch;

                                                        //            //// Check if the wall already has a profile sketch
                                                        //            //Sketch sketch = doc.GetElement(wall.SketchId) as Sketch;

                                                        //            //if (sketch == null)
                                                        //            //{
                                                        //            //    // This method converts the parametric wall into a sketch-based wall
                                                        //            //    // Note: This method was introduced in Revit 2022
                                                        //            //    sketch = wall.CreateProfileSketch();
                                                        //            //}

                                                        //            // Ensure sketch exists
                                                        //            Sketch sketch = (wall.SketchId == ElementId.InvalidElementId)
                                                        //                            ? wall.CreateProfileSketch()
                                                        //                            : doc.GetElement(wall.SketchId) as Sketch;

                                                        //            ElementId sketchId = sketch.Id;

                                                        //            // 2. Start the SketchEditScope
                                                        //            SketchEditScope sketchEditScope = new SketchEditScope(doc, "Edit Wall Profile Scope");
                                                        //            sketchEditScope.Start(sketchId);

                                                        //            // 3. Delete existing sketch lines within a sub-transaction
                                                        //            using (Transaction t2 = new Transaction(doc, "Delete Existing Lines"))
                                                        //            {
                                                        //                t2.Start();
                                                        //                //ICollection<ElementId> existingElements = sketch.GetAllElements();
                                                        //                //foreach (ElementId elId in existingElements)
                                                        //                //{
                                                        //                //    doc.Delete(elId);
                                                        //                //}

                                                        //                // Delete existing profile curves
                                                        //                foreach (CurveArray curveArray in sketch.Profile)
                                                        //                {
                                                        //                    foreach (Curve curve in curveArray)
                                                        //                    {
                                                        //                        ModelCurve mc = FindModelCurve(doc, curve, sketch.SketchPlane);
                                                        //                        if (mc != null) doc.Delete(mc.Id);
                                                        //                        TaskDialog.Show("Check Line", UnitUtils.ConvertFromInternalUnits(mc.GeometryCurve.Length, UnitTypeId.Millimeters).ToString());
                                                        //                    }
                                                        //                }
                                                        //                t2.Commit();
                                                        //            }

                                                        //            // 4. Create new model curves from the calculated profile loops
                                                        //            using (Transaction t3 = new Transaction(doc, "Create New Lines"))
                                                        //            {
                                                        //                t3.Start();
                                                        //                // Get the Plane from the Wall's Sketch
                                                        //                SketchPlane sketchPlane = sketch.SketchPlane;
                                                        //                Plane wallPlane = sketchPlane.GetPlane();

                                                        //                // Create curves in the sketch
                                                        //                //foreach (CurveLoop curveLoop in loops)
                                                        //                //{
                                                        //                //    foreach (Curve curve in curveLoop)
                                                        //                //    {
                                                        //                //        // Create.NewModelCurve automatically puts the curve into the active sketch scope
                                                        //                //        doc.Create.NewModelCurve(curve, sketch.SketchPlane);
                                                        //                //    }
                                                        //                //}

                                                        //                //foreach (Curve curve in profile)
                                                        //                //{
                                                        //                //    // Create.NewModelCurve automatically puts the curve into the active sketch scope
                                                        //                //    doc.Create.NewModelCurve(curve, sketch.SketchPlane);
                                                        //                //    //ModelCurve mc = doc.Create.NewModelCurve(curve, sketch.SketchPlane);
                                                        //                //}

                                                        //                foreach (Curve curve in profile)
                                                        //                {
                                                        //                    // Project the curve onto the wall plane to ensure it's perfectly planar
                                                        //                    // We use the distance from the plane to shift the curve points
                                                        //                    Curve projectedCurve = ProjectCurveToPlane(curve, wallPlane);

                                                        //                    if (projectedCurve != null && projectedCurve.Length > doc.Application.ShortCurveTolerance)
                                                        //                    {
                                                        //                        doc.Create.NewModelCurve(projectedCurve, sketchPlane);
                                                        //                    }
                                                        //                }
                                                        //                t3.Commit();
                                                        //            }

                                                        //            // 5. Commit the SketchEditScope
                                                        //            //sketchEditScope.Commit(new FailureHandler()); // Custom failure handler might be needed
                                                        //            //sketchEditScope.Commit(new FailuresPreprocessor());
                                                        //            sketchEditScope.Commit(new SketchFailuresPreprocessor());

                                                        //            t.Commit();
                                                        //        }

                                                        //        //using (SketchEditScope ses =new SketchEditScope(doc, "Apply Wall Profile"))
                                                        //        //{
                                                        //        //    // 1️ Open wall sketch
                                                        //        //    ses.Start(wall.Id);

                                                        //        //    using (Transaction tx = new Transaction(doc, "Replace Profile"))
                                                        //        //    {
                                                        //        //        tx.Start();

                                                        //        //        //Sketch sketch = doc.GetElement(wall.SketchId) as Sketch;
                                                        //        //        Sketch sketch = wall.CreateProfileSketch();
                                                        //        //        SketchPlane sp = sketch.SketchPlane;

                                                        //        //        if (sketch == null)
                                                        //        //        {
                                                        //        //            TaskDialog.Show("Error", "This wall does not have an Edit Profile.");
                                                        //        //            return;
                                                        //        //        }

                                                        //        //        // Delete existing profile curves
                                                        //        //        foreach (CurveArray curveArray in sketch.Profile)
                                                        //        //        {
                                                        //        //            foreach (Curve curve in curveArray)
                                                        //        //            {
                                                        //        //                ModelCurve mc = FindModelCurve(doc, curve, sketch.SketchPlane);
                                                        //        //                if (mc != null)
                                                        //        //                    doc.Delete(mc.Id);
                                                        //        //            }
                                                        //        //        }

                                                        //        //        // Create sketch plane on wall
                                                        //        //        LocationCurve lc = wall.Location as LocationCurve;
                                                        //        //        Curve line = lc.Curve;

                                                        //        //        XYZ p0 = line.GetEndPoint(0);
                                                        //        //        XYZ p1 = line.GetEndPoint(1);

                                                        //        //        XYZ wallDir = (p1 - p0).Normalize();
                                                        //        //        XYZ normal = wallDir.CrossProduct(XYZ.BasisZ).Normalize();

                                                        //        //        Plane plane = Plane.CreateByNormalAndOrigin(normal, p0);
                                                        //        //        SketchPlane sketchPlane = SketchPlane.Create(doc, plane);

                                                        //        //        Autodesk.Revit.DB.Transform toSketchPlane = Autodesk.Revit.DB.Transform.CreateTranslation(plane.Origin - XYZ.Zero);
                                                        //        //        CurveLoop alignedLoop = CurveLoop.CreateViaTransform(profile, toSketchPlane );

                                                        //        //        // Check if the loop is counterclockwise with respect to the sketch plane's normal
                                                        //        //        // The correct usage is: alignedLoop.IsCounterclockwise(sketchPlane.Normal)
                                                        //        //        if (!alignedLoop.IsCounterclockwise(plane.Normal))
                                                        //        //        {
                                                        //        //            //alignedLoop = CurveLoop.CreateViaReverse(alignedLoop);
                                                        //        //            List<Curve> reversedCurves = alignedLoop.Reverse().Select(c => c.CreateReversed()).ToList();
                                                        //        //            CurveLoop reversedLoop = CurveLoop.Create(reversedCurves);
                                                        //        //            alignedLoop = reversedLoop;
                                                        //        //        }

                                                        //        //        // Apply profile
                                                        //        //        sketch = wall.CreateProfileSketch();
                                                        //        //        // If wall already has Edit Profile → remove old sketch
                                                        //        //        //sketch.Profile.Clear();
                                                        //        //        // Create new curves
                                                        //        //        foreach (Curve c in alignedLoop)
                                                        //        //        {
                                                        //        //            doc.Create.NewModelCurve(c, sketchPlane);
                                                        //        //        }

                                                        //        //        tx.Commit();
                                                        //        //    }

                                                        //        //    ses.Commit(new FailuresPreprocessor());
                                                        //        //}
                                                        //    }
                                                        //}
                                                        //catch { }
                                                    }

                                                    //TaskDialog.Show("Floors Found", $"Floors at {topConstraintName} on {SelectedWorksetFloor.Name}: {floors.Count}");
                                                }
                                            }
                                        }
                                        else
                                        {
                                            TaskDialog.Show("Notes", "Id: " + wall.Id.ToString() + " have Top Constraint level not found.");
                                        }
                                    }
                                    catch
                                    {
                                        TaskDialog.Show("Error", "Id: " + wall.Id.ToString() + " does not intersect with the floors at Top");

                                    }
                                }

                                if (checkBox_Bot)
                                {
                                    try
                                    {
                                        // 🔹 Get the top constraint parameter
                                        Parameter baseConstraintParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT);
                                        ElementId baseConstraintId = baseConstraintParam.AsElementId();
                                        string baseConstraintName;
                                        if (baseConstraintId != ElementId.InvalidElementId)
                                        {
                                            Element level = doc.GetElement(baseConstraintId);
                                            if (level != null)
                                            {
                                                baseConstraintName = level.Name;
                                                Level targetLevel = new FilteredElementCollector(doc)
                                                    .OfClass(typeof(Level))
                                                    .Cast<Level>()
                                                    .FirstOrDefault(l => l.Name.Equals(baseConstraintName, StringComparison.OrdinalIgnoreCase));
                                                if (targetLevel != null)
                                                {
                                                    var floors = new FilteredElementCollector(doc)
                                                        .OfClass(typeof(Floor))
                                                        .OfCategory(BuiltInCategory.OST_Floors)
                                                        .Cast<Floor>()
                                                        .Where(f =>
                                                        {
                                                            // Level match
                                                            ElementId lvlId = f.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                            if (lvlId != targetLevel.Id) return false;

                                                            // Workset match
                                                            Workset ws = doc.GetWorksetTable().GetWorkset(f.WorksetId);
                                                            return ws != null && ws.Name.Equals(SelectedWorksetFloor.Name, StringComparison.OrdinalIgnoreCase);
                                                        })
                                                        .ToList();

                                                    List<double> _list_double = new List<double>();
                                                    foreach (Floor ele in floors)
                                                    {
                                                        // Level match
                                                        ElementId lvlId = ele.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                        // Workset match
                                                        Workset ws = doc.GetWorksetTable().GetWorkset(ele.WorksetId);
                                                        if (lvlId == targetLevel.Id && ws != null && ws.Name.Equals(SelectedWorksetFloor.Name))
                                                        {
                                                            double floorTopElevation = GetFloorTopElevationByGeometry(ele);
                                                            //double floorBottomElevation = UnitUtils.ConvertFromInternalUnits(elevFt, UnitTypeId.Meters);
                                                            _list_double.Add(floorTopElevation);
                                                        }
                                                    }
                                                    double _minTopElevation = _list_double.Min();

                                                    // Set wall top offset to match floor bottom elevation
                                                    double levelElevation = targetLevel.Elevation; // in feet
                                                    double _offset = _minTopElevation - levelElevation;
                                                    Parameter _baseOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
                                                    if (_baseOffsetParam != null && !_baseOffsetParam.IsReadOnly)
                                                    {
                                                        _baseOffsetParam.Set(_offset);
                                                    }
                                                    //doc.Regenerate();

                                                    //Get elements of Category
                                                    var allelement = new LogicalOrFilter(new List<ElementFilter>()
                                                    {
                                                        new ElementCategoryFilter(BuiltInCategory.OST_Floors),
                                                    });
                                                    var eles = new FilteredElementCollector(doc)
                                                        .WherePasses(allelement)
                                                        .WhereElementIsNotElementType()
                                                        .ToElements();

                                                    //Get element intersection
                                                    var boundingBox = wall.get_BoundingBox(null);
                                                    if (boundingBox != null)
                                                    {
                                                        //var solids = ele.GetSolids();
                                                        var outline = new Outline(boundingBox.Min, boundingBox.Max);
                                                        var filter = new BoundingBoxIntersectsFilter(outline);

                                                        //Get elements with 2 condition
                                                        var combine = new LogicalAndFilter(new List<ElementFilter>()
                                                        {
                                                            allelement,filter
                                                        });

                                                        var elesIntersect = new FilteredElementCollector(doc)
                                                            .WhereElementIsNotElementType()
                                                            .WherePasses(combine)
                                                            .ToElements();

                                                        List<double> list_double = new List<double>();
                                                        foreach (Floor ele in elesIntersect)
                                                        {
                                                            // Level match
                                                            ElementId lvlId = ele.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                            // Workset match
                                                            Workset ws = doc.GetWorksetTable().GetWorkset(ele.WorksetId);
                                                            if (lvlId == targetLevel.Id && ws != null && ws.Name.Equals(SelectedWorksetFloor.Name))
                                                            {
                                                                double floorTopElevation = GetFloorTopElevationByGeometry(ele);
                                                                //double floorBottomElevation = UnitUtils.ConvertFromInternalUnits(elevFt, UnitTypeId.Meters);
                                                                list_double.Add(floorTopElevation);
                                                            }
                                                        }
                                                        double minTopElevation = list_double.Min();
                                                        double maxTopElevation = list_double.Max();

                                                        if (minTopElevation != _minTopElevation)
                                                        {
                                                            continue;
                                                        }
                                                        // Set wall top offset to match floor bottom elevation
                                                        //double levelElevation = targetLevel.Elevation; // in feet
                                                        double offset = minTopElevation - levelElevation;
                                                        Parameter baseOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
                                                        if (baseOffsetParam != null && !baseOffsetParam.IsReadOnly)
                                                        {
                                                            baseOffsetParam.Set(offset);
                                                        }

                                                        //CutWallByMultipleFloors(doc, wall, floors);


                                                        foreach (Floor floor in elesIntersect)
                                                        {
                                                            // Level match
                                                            ElementId lvlId = floor.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                            // Workset match
                                                            Workset ws = doc.GetWorksetTable().GetWorkset(floor.WorksetId);
                                                            if (lvlId == targetLevel.Id && ws != null && ws.Name.Equals(SelectedWorksetFloor.Name))
                                                            {
                                                                double thickness = GetFloorTopElevationByGeometry(floor) - minTopElevation;
                                                                double value = GetFloorTopElevationByGeometry(floor) - GetFloorBottomElevationGeometry(floor);
                                                                if (thickness > 0)
                                                                {
                                                                    // Create solid from floor profile
                                                                    // Get profile
                                                                    IList<CurveLoop> profileLoops = GetFloorProfile(floor);
                                                                    if (profileLoops == null) return;

                                                                    // Create solid
                                                                    Solid floorSolid = CreateSolidFromFloorProfile(profileLoops, thickness);

                                                                    // Move it to correct elevation (bottom face position)
                                                                    Autodesk.Revit.DB.Transform move = Autodesk.Revit.DB.Transform.CreateTranslation(new XYZ(0, 0, -thickness + value));
                                                                    Solid movedSolid = SolidUtils.CreateTransformed(floorSolid, move);

                                                                    ////get DirectShape
                                                                    //GeometryObject[] geosolid = new GeometryObject[] { movedSolid };
                                                                    //DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_GenericModel));
                                                                    //ds.SetShape(geosolid);

                                                                    allSolid2.Add(movedSolid);
                                                                }
                                                            }
                                                        }
                                                    }

                                                    //TaskDialog.Show("Floors Found", $"Floors at {topConstraintName} on {SelectedWorksetFloor.Name}: {floors.Count}");
                                                }
                                            }
                                        }
                                        else
                                        {
                                            TaskDialog.Show("Notes", "Id: " + wall.Id.ToString() + " have Base Constraint level not found.");
                                        }
                                    }
                                    catch
                                    {
                                        TaskDialog.Show("Error", "Id: " + wall.Id.ToString() + " does not intersect with the floors at Bottom");

                                    }
                                }
                                doc.Regenerate();

                                // Step 3: Get wall solid
                                Solid wallSolid = GetSolid(wall);
                                if (wallSolid == null)
                                {
                                    TaskDialog.Show("Error", "Could not get wall solid.");
                                    return;
                                }

                                // Combine them into one list
                                List<Solid> allSolid = allSolid1.Concat(allSolid2).ToList();

                                // Step 4: Subtract all floor solids
                                try
                                {
                                    Solid floorAllSolid = UnionAllSolids(allSolid);
                                    Solid resultSolid = BooleanOperationsUtils.ExecuteBooleanOperation(wallSolid, floorAllSolid, BooleanOperationsType.Difference);

                                    //get DirectShape
                                    GeometryObject[] geosolid = new GeometryObject[] { resultSolid };
                                    DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_Walls));
                                    ds.SetShape(geosolid);

                                    if (resultSolid != null)
                                    {
                                        // 3. Extract the face that represents the new wall profile
                                        // We look for a face parallel to the wall's location line
                                        PlanarFace face = FindWallFace(wall, resultSolid);
                                        if (face == null) return;

                                        //// Create DirectShape as visual representation
                                        //DirectShape dss = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_Walls));
                                        //dss.ApplicationId = "ModifiedWallProfile";
                                        //dss.ApplicationDataId = wall.Id.ToString();
                                        //dss.SetShape(new List<GeometryObject> { resultSolid });
                                        //dss.Name = $"Modified Profile - Wall {wall.Id}";
                                        //// Hide original wall
                                        //wall.get_Parameter(BuiltInParameter.IS_VISIBLE_PARAM)?.Set(0);

                                        //PlanarFace face = GetWallProfileFace(resultSolid);

                                        double faceAreaFt2 = face.Area;
                                        double faceAreaM2 = UnitUtils.ConvertFromInternalUnits(faceAreaFt2, UnitTypeId.SquareMeters);
                                        TaskDialog.Show("Check Face", faceAreaM2.ToString());

                                        //CurveLoop profile = GetProfileFromFace(face);

                                        profile = (List<CurveLoop>)face.GetEdgesAsCurveLoops();

                                        //EditWallProfile(wall, profile);

                                        //// Start a new transaction for modifying the sketch content
                                        //using (Transaction t = new Transaction(doc, "Creating Wall from new profile"))
                                        //{
                                        //    t.Start();

                                        //    Level level = doc.GetElement(wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT).AsElementId()) as Level;
                                        //    WallType wallType = doc.GetElement(wall.GetTypeId()) as WallType;
                                        //    Wall wall_Created = Wall.Create(doc, profile.SelectMany(cl => cl).ToList(), wallType.Id, level.Id, false);

                                        //    t.Commit();
                                        //}

                                        //// 1. Convert wall to sketch-based (or get existing sketch)
                                        //// If SketchId is -1, the wall is still parametric (no profile yet)
                                        //Sketch sketch = (wall.SketchId == ElementId.InvalidElementId)
                                        //                ? wall.CreateProfileSketch()
                                        //                : doc.GetElement(wall.SketchId) as Sketch;

                                        //// Clear existing sketch curves
                                        //var oldCurveIds = sketch.GetAllElements()
                                        //    .Select(id => doc.GetElement(id))
                                        //    .OfType<ModelCurve>()
                                        //    .Select(mc => mc.Id)
                                        //    .ToList();
                                        //foreach (ElementId id in oldCurveIds) doc.Delete(id);

                                        //foreach (CurveLoop loop in profile)
                                        //{
                                        //    foreach (Curve curve in loop)
                                        //    {
                                        //        //doc.Create.NewModelCurve(curve, sketch.SketchPlane);

                                        //        SketchPlane sketchPlane = sketch.SketchPlane;
                                        //        Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketchPlane.GetPlane());
                                        //        if (projected.Length > doc.Application.ShortCurveTolerance)
                                        //        {
                                        //            CurveElement newSketchCurve = doc.Create.NewModelCurve(projected.Clone(), sketchPlane);
                                        //            newSketchCurve.SetSketchPlaneAndCurve(sketchPlane, projected);
                                        //        }
                                        //    }
                                        //}

                                        //using (SketchEditScope editscope = new SketchEditScope(doc, "Edit Wall Profile"))
                                        //{
                                        //    // Begin Editing profile sketch of the wall
                                        //    editscope.Start(wall.SketchId);

                                        //    using (Transaction trans = new Transaction(doc, "Replace Profile"))
                                        //    {
                                        //        trans.Start();

                                        //        //// Clear existing sketch curves
                                        //        //var oldCurveIds = sketch.GetAllElements()
                                        //        //    .Select(id => doc.GetElement(id))
                                        //        //    .OfType<ModelCurve>()
                                        //        //    .Select(mc => mc.Id)
                                        //        //    .ToList();
                                        //        //foreach (ElementId id in oldCurveIds) doc.Delete(id);

                                        //        //foreach (CurveLoop loop in profile)
                                        //        //{
                                        //        //    foreach (Curve curve in loop)
                                        //        //    {
                                        //        //        //doc.Create.NewModelCurve(curve, sketch.SketchPlane);

                                        //        //        SketchPlane sketchPlane = sketch.SketchPlane;
                                        //        //        Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketchPlane.GetPlane());
                                        //        //        if (projected.Length > doc.Application.ShortCurveTolerance)
                                        //        //        {
                                        //        //            CurveElement newSketchCurve = doc.Create.NewModelCurve(projected.Clone(), sketchPlane);
                                        //        //            newSketchCurve.SetSketchPlaneAndCurve(sketchPlane, projected);
                                        //        //        }
                                        //        //    }
                                        //        //}

                                        //        trans.Commit();
                                        //    }
                                        //    editscope.Commit(new SketchFailuresPreprocessor());
                                        //}

                                        //// 1. Convert wall to sketch-based (or get existing sketch)
                                        //// If SketchId is -1, the wall is still parametric (no profile yet)
                                        //Sketch sketch = (wall.SketchId == ElementId.InvalidElementId)
                                        //                ? wall.CreateProfileSketch()
                                        //                : doc.GetElement(wall.SketchId) as Sketch;

                                        //Sketch sketch = doc.GetElement(wall.SketchId) as Sketch;

                                        //// 3. Clear existing sketch curves
                                        //var oldCurveIds = sketch.GetAllElements()
                                        //    .Select(id => doc.GetElement(id))
                                        //    .OfType<ModelCurve>()
                                        //    .Select(mc => mc.Id)
                                        //    .ToList();
                                        //foreach (ElementId id in oldCurveIds) doc.Delete(id);

                                        //EditWallProfile(wall, profile);

                                        ////IMPORTANT: Curves must be on the Sketch Plane of the wall
                                        //SketchPlane sketchPlane = sketch.SketchPlane;

                                        //foreach (CurveLoop loop in profile)
                                        //{
                                        //    foreach (Curve curve in loop)
                                        //    {
                                        //        // Revit requires curves to be on the SketchPlane
                                        //        // We project the curve to the plane to ensure mathematical alignment
                                        //        Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketchPlane.GetPlane());

                                        //        if (projected.Length > doc.Application.ShortCurveTolerance)
                                        //        {
                                        //            CurveElement newSketchCurve = doc.Create.NewModelCurve(projected.Clone(), sketchPlane);
                                        //            //newSketchCurve.SetSketchPlaneAndCurve(sketchPlane, projected);

                                        //            //Curve c = newSketchCurve.GeometryCurve.Clone();
                                        //            //sketch.AddGeometry(projected.Clone());
                                        //        }
                                        //    }
                                        //}

                                        //// Start a SketchEditScope to enter the sketch editing environment
                                        //using (SketchEditScope sketchEditScope = new SketchEditScope(doc, "Edit Wall Profile"))
                                        //{
                                        //    //sketchEditScope.StartWithNewSketch(wall.Id);
                                        //    sketchEditScope.Start(wall.SketchId);

                                        //    SketchPlane sketchPlane = sketch.SketchPlane;

                                        //    // 3. Clear existing sketch curves
                                        //    var oldCurveIds = sketch.GetAllElements()
                                        //        .Select(id => doc.GetElement(id))
                                        //        .OfType<ModelCurve>()
                                        //        .Select(mc => mc.Id)
                                        //        .ToList();
                                        //    foreach (ElementId id in oldCurveIds) doc.Delete(id);

                                        //    // Start a new transaction for modifying the sketch content
                                        //    using (Transaction t = new Transaction(doc, "Modify Sketch Curves"))
                                        //    {
                                        //        t.Start();

                                        //        foreach (CurveLoop loop in profile)
                                        //        {
                                        //            foreach (Curve curve in loop)
                                        //            {
                                        //                // Revit requires curves to be on the SketchPlane
                                        //                // We project the curve to the plane to ensure mathematical alignment
                                        //                Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketch.SketchPlane.GetPlane());
                                        //                if (projected.Length > doc.Application.ShortCurveTolerance)
                                        //                {
                                        //                    CurveElement newSketchCurve = doc.Create.NewModelCurve(projected, sketch.SketchPlane);

                                        //                }
                                        //            }
                                        //        }

                                        //        t.Commit();
                                        //    }
                                        //    //sketchEditScope.Commit(new SketchFailuresPreprocessor());
                                        //    sketchEditScope.Commit(new EmptyFailuresPreprocessor());
                                        //}

                                        //// Start a SketchEditScope to enter the sketch editing environment
                                        //using (SketchEditScope sketchEditScope = new SketchEditScope(doc, "Edit Wall Profile"))
                                        //{
                                        //    //sketchEditScope.StartWithNewSketch(wall.Id);
                                        //    sketchEditScope.Start(wall.SketchId);

                                        //    // 1. Convert wall to sketch-based (or get existing sketch)
                                        //    // If SketchId is -1, the wall is still parametric (no profile yet)
                                        //    Sketch sketch = (wall.SketchId == ElementId.InvalidElementId)
                                        //                    ? wall.CreateProfileSketch()
                                        //                    : doc.GetElement(wall.SketchId) as Sketch;

                                        //    //Sketch sketch = doc.GetElement(wall.SketchId) as Sketch;
                                        //    //wall.CreateProfileSketch();

                                        //    // Start a new transaction for modifying the sketch content
                                        //    using (Transaction t = new Transaction(doc, "Modify Sketch Curves"))
                                        //    {
                                        //        t.Start();

                                        //        // 3. Clear existing sketch curves
                                        //        var oldCurveIds = sketch.GetAllElements()
                                        //            .Select(id => doc.GetElement(id))
                                        //            .OfType<ModelCurve>()
                                        //            .Select(mc => mc.Id)
                                        //            .ToList();
                                        //        foreach (ElementId id in oldCurveIds) doc.Delete(id);

                                        //        // IMPORTANT: Curves must be on the Sketch Plane of the wall
                                        //        SketchPlane sketchPlane = sketch.SketchPlane;

                                        //        foreach (CurveLoop loop in profile)
                                        //        {
                                        //            foreach (Curve curve in loop)
                                        //            {
                                        //                // Revit requires curves to be on the SketchPlane
                                        //                // We project the curve to the plane to ensure mathematical alignment
                                        //                Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketch.SketchPlane.GetPlane());
                                        //                if (projected.Length > doc.Application.ShortCurveTolerance)
                                        //                {
                                        //                    CurveElement newSketchCurve = doc.Create.NewModelCurve(projected, sketch.SketchPlane);
                                        //                    //newSketchCurve.SetSketchPlaneAndCurve(sketch.SketchPlane, projected);
                                        //                    //doc.Create.NewModelCurve(projected, sketch.SketchPlane);

                                        //                    Curve c = newSketchCurve.GeometryCurve.Clone();
                                        //                    //sketch.AddGeometry(c);
                                        //                }
                                        //                //doc.Create.NewModelCurve(curve, sketch.SketchPlane);
                                        //            }
                                        //        }

                                        //        t.Commit();
                                        //    }
                                        //    //sketchEditScope.Commit(new SketchFailuresPreprocessor());
                                        //    sketchEditScope.Commit(new EmptyFailuresPreprocessor());
                                        //}
                                    }
                                }
                                catch { }
                            }

                            t.Commit();
                        }

                        //// Start a new transaction for modifying the sketch content
                        //using (Transaction tran = new Transaction(doc, "Creating Wall from new profile"))
                        //{
                        //    tran.Start();

                        //    //Level level = doc.GetElement(wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT).AsElementId()) as Level;
                        //    //WallType wallType = doc.GetElement(wall.GetTypeId()) as WallType;
                        //    //Wall wall_Created = Wall.Create(doc, profile.SelectMany(cl => cl).ToList(), wallType.Id, level.Id, false);

                        //    EditWallProfile(wall, profile);

                        //    tran.Commit();
                        //}

                        EditWallProfile(wall, profile);

                    }
                    break;
            }
        }

        public void EditWallProfile(Wall wall, List<CurveLoop> profile)
        {
            Document doc = wall.Document;

            using (Transaction trans = new Transaction(doc, "Check to Edit Wall Profile"))
            {
                trans.Start();

                if (wall.SketchId == ElementId.InvalidElementId)
                {
                    wall.CreateProfileSketch();
                }

                trans.Commit();
            }

            try
            {
                using (SketchEditScope editscope = new SketchEditScope(doc, "Changing Profile"))
                {
                    // Begin Editing profile sketch of the wall
                    editscope.Start(wall.SketchId);

                    //// 1. Convert wall to sketch-based (or get existing sketch)
                    //// If SketchId is -1, the wall is still parametric (no profile yet)
                    //Sketch sketch = (wall.SketchId == ElementId.InvalidElementId)
                    //                ? wall.CreateProfileSketch()
                    //                : doc.GetElement(wall.SketchId) as Sketch;

                    Sketch sketch = doc.GetElement(wall.SketchId) as Sketch;

                    using (Transaction trans = new Transaction(doc, "Edit Wall Profile"))
                    {
                        trans.Start();

                        // Clear existing sketch curves
                        var oldCurveIds = sketch.GetAllElements()
                            .Select(id => doc.GetElement(id))
                            .OfType<ModelCurve>()
                            .Select(mc => mc.Id)
                            .ToList();
                        foreach (ElementId id in oldCurveIds) doc.Delete(id);

                        SketchPlane sketchPlane = sketch.SketchPlane;
                        foreach (CurveLoop loop in profile)
                        {
                            foreach (Curve curve in loop)
                            {

                                //Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketchPlane.GetPlane());
                                //if (projected.Length > doc.Application.ShortCurveTolerance)
                                //{
                                //    CurveElement newSketchCurve = doc.Create.NewModelCurve(projected.Clone(), sketchPlane);
                                //    newSketchCurve.SetSketchPlaneAndCurve(sketchPlane, projected);
                                //}

                                Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketchPlane.GetPlane());
                                if (projected.Length > doc.Application.ShortCurveTolerance)
                                {
                                    // Create brand new curve
                                    Line cleanLine = Line.CreateBound(projected.GetEndPoint(0), projected.GetEndPoint(1));
                                    doc.Create.NewModelCurve(cleanLine, sketchPlane);
                                }

                                //doc.Create.NewModelCurve(curve.Clone(), sketchPlane);
                            }
                        }

                        trans.Commit();
                    }
                    editscope.Commit(new SketchFailuresPreprocessor());
                    //editscope.Commit(new EmptyFailuresPreprocessor());
                }

            }
            catch (Exception ex)
            {
                TaskDialog.Show("Error", $"Failed to edit wall profile: {ex.Message}");
            }
        }

        /// <summary>
        /// Convert CurveLoop to CurveArray
        /// </summary>
        private CurveArray ConvertCurveLoopToCurveArray(CurveLoop curveLoop)
        {
            CurveArray curveArray = new CurveArray();

            foreach (Curve curve in curveLoop)
            {
                curveArray.Append(curve);
            }

            return curveArray;
        }

        // Helper: Find the face matching the wall's vertical plane
        private PlanarFace FindWallFace(Wall wall, Solid solid)
        {
            Autodesk.Revit.DB.Line line = (wall.Location as LocationCurve).Curve as Autodesk.Revit.DB.Line;
            XYZ wallDir = line.Direction;
            XYZ wallNormal = new XYZ(-wallDir.Y, wallDir.X, 0).Normalize();

            return solid.Faces.OfType<PlanarFace>()
                .FirstOrDefault(f => f.FaceNormal.IsAlmostEqualTo(wallNormal) || f.FaceNormal.IsAlmostEqualTo(-wallNormal));
        }

        PlanarFace GetWallProfileFace(Solid solid)
        {
            return solid.Faces
                .OfType<PlanarFace>()
                .Where(f => f.FaceNormal.IsAlmostEqualTo(XYZ.BasisX)
                         || f.FaceNormal.IsAlmostEqualTo(-XYZ.BasisX)
                         || f.FaceNormal.IsAlmostEqualTo(XYZ.BasisY)
                         || f.FaceNormal.IsAlmostEqualTo(-XYZ.BasisY))
                .OrderByDescending(f => f.Area)
                .First();
        }

        CurveLoop GetProfileFromFace(PlanarFace face)
        {
            EdgeArrayArray loops = face.EdgeLoops;

            // Outer loop is always first
            EdgeArray outer = loops.get_Item(0);

            CurveLoop curveLoop = new CurveLoop();

            foreach (Edge e in outer)
                curveLoop.Append(e.AsCurve());

            return curveLoop;
        }

        private static ModelCurve FindModelCurve(Document doc,Curve curve,SketchPlane sketchPlane)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ModelCurve))
                .Cast<ModelCurve>()
                .FirstOrDefault(mc =>
                    mc.SketchPlane.Id == sketchPlane.Id &&
                    mc.GeometryCurve.IsAlmostEqualTo(curve));
        }

        class EmptyFailuresPreprocessor : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                return FailureProcessingResult.Continue;
            }

        }

        // A simple FailureHandler class for SketchEditScope.Commit()
        public class FailureHandler : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                failuresAccessor.DeleteAllWarnings();
                return FailureProcessingResult.Continue;
            }
        }

        public class SketchFailuresPreprocessor : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                IList<FailureMessageAccessor> failures = failuresAccessor.GetFailureMessages();

                foreach (FailureMessageAccessor f in failures)
                {
                    FailureSeverity severity = f.GetSeverity();

                    // If it's just a warning (e.g., "Line is slightly off axis"), delete it and continue
                    if (severity == FailureSeverity.Warning)
                    {
                        failuresAccessor.DeleteWarning(f);
                    }
                    // If it's a critical error (e.g., "Loop is not closed"), we must roll back
                    else if (severity == FailureSeverity.Error)
                    {
                        return FailureProcessingResult.ProceedWithRollBack;
                    }
                }

                return FailureProcessingResult.Continue;
            }
        }

        //public class SketchFailuresPreprocessor : IFailuresPreprocessor
        //{
        //    public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
        //    {
        //        IList<FailureMessageAccessor> failList = failuresAccessor.GetFailureMessages();
        //        foreach (FailureMessageAccessor failure in failList)
        //        {
        //            FailureSeverity severity = failure.GetSeverity();
        //            if (severity == FailureSeverity.Warning)
        //            {
        //                failuresAccessor.DeleteWarning(failure);
        //            }
        //            else
        //            {
        //                return FailureProcessingResult.ProceedWithRollBack;
        //            }
        //        }
        //        return FailureProcessingResult.Continue;
        //    }
        //}

        // A simple FailuresPreprocessor class to handle potential regeneration failures
        public class FailuresPreprocessor : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                return FailureProcessingResult.Continue; // Continue processing even if warnings occur
            }
        }

        private Solid UnionAllSolids(List<Solid> solids)
        {
            if (solids == null || solids.Count == 0)
                return null;

            Solid result = solids.First();

            foreach (Solid s in solids.Skip(1))
            {
                try
                {
                    result = BooleanOperationsUtils.ExecuteBooleanOperation(
                        result,
                        s,
                        BooleanOperationsType.Union);
                }
                catch
                {
                    // Skip invalid or non-intersecting solids
                }
            }

            return result;
        }

        Solid CreateSolidFromFloorProfile(IList<CurveLoop> profileLoops, double thickness)
        {
            if (profileLoops == null || profileLoops.Count == 0)
                return null;

            // Extrusion direction: Up (Z axis)
            XYZ extrusionDir = XYZ.BasisZ;

            // Create the solid by extruding the profile
            Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(profileLoops, extrusionDir, thickness);

            return solid;
        }
        IList<CurveLoop> GetFloorProfile(Floor floor)
        {
            Options opt = new Options();
            opt.ComputeReferences = false;
            opt.IncludeNonVisibleObjects = false;

            GeometryElement geomElem = floor.get_Geometry(opt);
            if (geomElem == null) return null;

            foreach (GeometryObject geomObj in geomElem)
            {
                Solid solid = geomObj as Solid;
                if (solid == null || solid.Faces.IsEmpty) continue;

                // Find the bottom face (horizontal face facing down)
                PlanarFace bottomFace = solid.Faces
                    .OfType<PlanarFace>()
                    .Where(f => f.FaceNormal.IsAlmostEqualTo(-XYZ.BasisZ))
                    .OrderBy(f => f.Origin.Z)
                    .FirstOrDefault();

                if (bottomFace != null)
                    return bottomFace.GetEdgesAsCurveLoops();
            }

            return null;
        }

        bool CheckSurfaceIntersection(Element elem1, Element elem2)
        {
            Options opt = new Options();
            opt.ComputeReferences = true;
            opt.IncludeNonVisibleObjects = false;

            // Get solids
            Solid solid1 = GetSolid(elem1, opt);
            Solid solid2 = GetSolid(elem2, opt);

            if (solid1 == null || solid2 == null)
                return false;

            // Compute intersection
            Solid intersectSolid = BooleanOperationsUtils.ExecuteBooleanOperation(
                solid1, solid2, BooleanOperationsType.Intersect);

            if (intersectSolid == null)
                return false;

            // If intersection has nonzero volume → intersect in 3D
            if (intersectSolid.Volume > 1e-6)
                return true;

            // Optional: surface (face contact only) check
            return CheckFaceIntersection(solid1, solid2);
        }

        // --- Helper: Get main solid of an element ---
        Solid GetSolid(Element elem, Options opt)
        {
            GeometryElement geoElem = elem.get_Geometry(opt);
            if (geoElem == null) return null;

            foreach (GeometryObject obj in geoElem)
            {
                if (obj is Solid solid && solid.Volume > 1e-6)
                    return solid;
            }
            return null;
        }

        // --- Optional: check if any faces are coplanar (surface touching only) ---
        bool CheckFaceIntersection(Solid solid1, Solid solid2)
        {
            foreach (Face face1 in solid1.Faces)
            {
                PlanarFace pf1 = face1 as PlanarFace;
                if (pf1 == null) continue;

                foreach (Face face2 in solid2.Faces)
                {
                    PlanarFace pf2 = face2 as PlanarFace;
                    if (pf2 == null) continue;

                    // Check if two faces are nearly coplanar
                    if (pf1.FaceNormal.IsAlmostEqualTo(-pf2.FaceNormal))
                    {
                        double dist = Math.Abs(pf1.Origin.Z - pf2.Origin.Z);
                        if (dist < 1e-4)
                            return true; // surfaces touch
                    }
                }
            }
            return false;
        }


        double GetFloorTopElevationByGeometry(Floor floor)
        {
            Options opt = new Options();
            opt.ComputeReferences = false;
            opt.IncludeNonVisibleObjects = false;

            GeometryElement geomElem = floor.get_Geometry(opt);
            double maxZ = double.MinValue;

            foreach (GeometryObject geomObj in geomElem)
            {
                Solid solid = geomObj as Solid;
                if (solid != null && solid.Volume > 0)
                {
                    foreach (Face face in solid.Faces)
                    {
                        Mesh mesh = face.Triangulate();
                        foreach (XYZ vertex in mesh.Vertices)
                        {
                            if (vertex.Z > maxZ)
                                maxZ = vertex.Z;
                        }
                    }
                }
                else if (geomObj is GeometryInstance geomInst)
                {
                    foreach (GeometryObject instObj in geomInst.GetInstanceGeometry())
                    {
                        Solid instSolid = instObj as Solid;
                        if (instSolid != null && instSolid.Volume > 0)
                        {
                            foreach (Face face in instSolid.Faces)
                            {
                                Mesh mesh = face.Triangulate();
                                foreach (XYZ vertex in mesh.Vertices)
                                {
                                    if (vertex.Z > maxZ)
                                        maxZ = vertex.Z;
                                }
                            }
                        }
                    }


                }
            }
            return maxZ; // internal units (feet)
        }

        double GetFloorBottomElevationGeometry(Floor floor)
        {
            Options opt = new Options
            {
                ComputeReferences = false,
                IncludeNonVisibleObjects = false,
                DetailLevel = ViewDetailLevel.Fine
            };

            GeometryElement geomElem = floor.get_Geometry(opt);
            if (geomElem == null) return double.MaxValue;

            double minZ = double.MaxValue;

            foreach (GeometryObject geomObj in geomElem)
            {
                Solid solid = geomObj as Solid;
                if (solid != null && solid.Volume > 0)
                {
                    foreach (Face face in solid.Faces)
                    {
                        Mesh mesh = face.Triangulate();
                        foreach (XYZ vertex in mesh.Vertices)
                        {
                            if (vertex.Z < minZ)
                                minZ = vertex.Z;
                        }
                    }
                }
                else if (geomObj is GeometryInstance geomInst)
                {
                    foreach (GeometryObject instObj in geomInst.GetInstanceGeometry())
                    {
                        Solid instSolid = instObj as Solid;
                        if (instSolid != null && instSolid.Volume > 0)
                        {
                            foreach (Face face in instSolid.Faces)
                            {
                                Mesh mesh = face.Triangulate();
                                foreach (XYZ vertex in mesh.Vertices)
                                {
                                    if (vertex.Z < minZ)
                                        minZ = vertex.Z;
                                }
                            }
                        }
                    }
                }
            }

            return minZ; // in feet
        }

        bool CheckSolidIntersection(Element e1, Element e2)
        {
            Solid s1 = GetSolid(e1);
            Solid s2 = GetSolid(e2);

            if (s1 == null || s2 == null)
                return false;

            Solid intersectSolid = BooleanOperationsUtils.ExecuteBooleanOperation(
                s1, s2, BooleanOperationsType.Intersect);

            return (intersectSolid != null && intersectSolid.Volume > 1e-6);
        }

        Solid GetSolid(Element elem)
        {
            Options opt = new Options { DetailLevel = ViewDetailLevel.Fine, ComputeReferences = false };
            GeometryElement geoElem = elem.get_Geometry(opt);
            if (geoElem == null) return null;

            foreach (GeometryObject geo in geoElem)
            {
                if (geo is Solid solid && solid.Volume > 0)
                    return solid;

                if (geo is GeometryInstance gi)
                {
                    foreach (GeometryObject instGeo in gi.GetInstanceGeometry())
                    {
                        if (instGeo is Solid s && s.Volume > 0)
                            return s;
                    }
                }
            }
            return null;
        }


        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId_ChangeTopBotWalls
    {
        None,
        SelectWalls,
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

    // Add this extension method class to your file (or a suitable shared location)
    public static class CurveExtensions
    {
        /// <summary>
        /// Checks if two curves are almost equal by comparing their tessellated points.
        /// </summary>
        public static bool IsAlmostEqualTo(this Curve curve1, Curve curve2, double tolerance = 1e-6)
        {
            if (curve1 == null || curve2 == null)
                return false;

            var points1 = curve1.Tessellate();
            var points2 = curve2.Tessellate();

            if (points1.Count != points2.Count)
                return false;

            for (int i = 0; i < points1.Count; i++)
            {
                if (!points1[i].IsAlmostEqualTo(points2[i], tolerance))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Checks if two XYZ points are almost equal within a given tolerance.
        /// </summary>
        public static bool IsAlmostEqualTo(this Autodesk.Revit.DB.XYZ p1, Autodesk.Revit.DB.XYZ p2, double tolerance = 1e-6)
        {
            return p1.DistanceTo(p2) < tolerance;
        }
    }

    internal static class CurveProjectionHelper
    {
        public static Curve ProjectOntoPlane(this Curve curve, Plane plane)
        {
            if (curve == null || plane == null)
                throw new ArgumentNullException();

            // Project endpoints
            XYZ p0 = ProjectPointToPlane(curve.GetEndPoint(0), plane);
            XYZ p1 = ProjectPointToPlane(curve.GetEndPoint(1), plane);

            // If the curve is a Line, return a new Line
            if (curve is Autodesk.Revit.DB.Line)
                return Autodesk.Revit.DB.Line.CreateBound(p0, p1);

            // If the curve is an Arc, try to project the mid-point and create a new Arc
            if (curve is Arc arc)
            {
                XYZ pm = ProjectPointToPlane(arc.Evaluate(0.5, true), plane);
                return Arc.Create(p0, pm, p1);
            }

            // For other curve types, fallback to a straight line between projected endpoints
            return Autodesk.Revit.DB.Line.CreateBound(p0, p1);
        }

        public static XYZ ProjectPointToPlane(XYZ point, Plane plane)
        {
            XYZ v = point - plane.Origin;
            double d = v.DotProduct(plane.Normal);
            return point - d * plane.Normal;
        }
    }
}

