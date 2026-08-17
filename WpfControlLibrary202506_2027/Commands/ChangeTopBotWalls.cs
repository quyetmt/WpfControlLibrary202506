using RevitTaskDialog = Autodesk.Revit.UI.TaskDialog;
using Audit.Core;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Azure;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Azure.Documents;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection.Emit;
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
using System.Xml.Linq;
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
            Autodesk.Revit.DB.Document doc = uidoc.Document;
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
        internal bool checkBox_Edit;
        public List<Wall> ListWalls_Selected { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;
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

                    Stopwatch sw = Stopwatch.StartNew();

                    List<ElementId> listId_Top = new List<ElementId>();
                    List<ElementId> listId_Bottom = new List<ElementId>();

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

                        if (geomElem != null)
                        {
                            foreach (var obj1 in geomElem)
                            {
                                if (obj1 is Solid solid && solid != null)
                                {
                                    // Start a new transaction for modifying the sketch content
                                    using (Transaction t1 = new Transaction(doc, "Change Top of Walls"))
                                    {
                                        t1.Start();

                                        if (checkBox_Top)
                                        {
                                            double topOffset_Origin = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET).AsDouble();

                                            try
                                            {
                                                // 🔹 Get the top constraint parameter
                                                Parameter topConstraintParam = wall.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE);
                                                if (topConstraintParam != null && topConstraintParam.HasValue)
                                                {
                                                    ElementId levelId = topConstraintParam.AsElementId();
                                                    Level topLevel = doc.GetElement(levelId) as Level;

                                                    if (topLevel != null)
                                                    {
                                                        string levelName = topLevel.Name;
                                                        var floors = new FilteredElementCollector(doc)
                                                            .OfClass(typeof(Floor))
                                                            .OfCategory(BuiltInCategory.OST_Floors)
                                                            .Cast<Floor>()
                                                            .Where(f => f.LevelId == levelId && f.WorksetId == SelectedWorksetFloor.Id)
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
                                                        double levelElevation = topLevel.Elevation; // in feet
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
                                                        BoundingBoxXYZ boundingBox = wall?.get_BoundingBox(null);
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

                                                            if (elesIntersect == null || elesIntersect.Count() == 0)
                                                            {
                                                                Parameter ttopOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                                                                ttopOffsetParam.Set(topOffset_Origin);
                                                            }

                                                            List<double> list_double = new List<double>();
                                                            foreach (Floor ele in elesIntersect)
                                                            {
                                                                // Level match
                                                                ElementId lvlId = ele.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                                // Workset match
                                                                if (lvlId == topLevel.Id && ele.WorksetId == SelectedWorksetFloor.Id)
                                                                {
                                                                    double floorBottomElevation = GetFloorBottomElevationGeometry(ele);
                                                                    //double floorBottomElevation = UnitUtils.ConvertFromInternalUnits(elevFt, UnitTypeId.Meters);
                                                                    list_double.Add(floorBottomElevation);
                                                                }
                                                                else
                                                                {
                                                                    Parameter ttopOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                                                                    ttopOffsetParam.Set(topOffset_Origin);
                                                                }
                                                            }
                                                            double maxBottomElevation = list_double.Max();

                                                            // Set wall top offset to match floor bottom elevation
                                                            //double levelElevation = targetLevel.Elevation; // in feet
                                                            double offset = maxBottomElevation - levelElevation;
                                                            double offset_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(offset, UnitTypeId.Millimeters));
                                                            double offset_Ft = offset_Mil / 304.8;
                                                            Parameter topOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                                                            if (topOffsetParam != null && !topOffsetParam.IsReadOnly)
                                                            {
                                                                topOffsetParam.Set(offset_Ft);
                                                            }
                                                            doc.Regenerate();

                                                            foreach (Floor floor in elesIntersect)
                                                            {
                                                                // Level match
                                                                ElementId lvlId = floor.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                                // Workset match
                                                                if (lvlId == topLevel.Id && floor.WorksetId == SelectedWorksetFloor.Id)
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
                                                        }

                                                        //RevitTaskDialog.Show("Floors Found", $"Floors at {topConstraintName} on {SelectedWorksetFloor.Name}: {floors.Count}");
                                                    }
                                                }
                                                else
                                                {
                                                    RevitTaskDialog.Show("Notes", "Id: " + wall.Id.ToString() + " have Top Constraint level not found.");
                                                }
                                            }
                                            catch
                                            {
                                                //RevitTaskDialog.Show("Error", "Id: " + wall.Id.ToString() + " does not intersect with the floors at Top");
                                                listId_Top.Add(wall.Id);
                                            }
                                        }

                                        t1.Commit();
                                    }

                                    using (Transaction t2 = new Transaction(doc, "Change Bottom of Walls"))
                                    {
                                        t2.Start();

                                        if (checkBox_Bot)
                                        {
                                            double baseOffset_Origin = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET).AsDouble();

                                            try
                                            {
                                                // 🔹 Get the top constraint parameter
                                                Parameter baseConstraintParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT);
                                                if (baseConstraintParam != null && baseConstraintParam.HasValue)
                                                {
                                                    ElementId levelId = baseConstraintParam.AsElementId();
                                                    Level baseLevel = doc.GetElement(levelId) as Level;

                                                    if (baseLevel != null)
                                                    {
                                                        string levelName = baseLevel.Name;
                                                        var floors = new FilteredElementCollector(doc)
                                                            .OfClass(typeof(Floor))
                                                            .OfCategory(BuiltInCategory.OST_Floors)
                                                            .Cast<Floor>()
                                                            .Where(f => f.LevelId == levelId && f.WorksetId == SelectedWorksetFloor.Id)
                                                            .ToList();

                                                        List<double> _list_double = new List<double>();
                                                        foreach (Floor ele in floors)
                                                        {
                                                            double floorTopElevation = GetFloorTopElevationByGeometry(ele);
                                                            //double floorBottomElevation = UnitUtils.ConvertFromInternalUnits(elevFt, UnitTypeId.Meters);
                                                            _list_double.Add(floorTopElevation);
                                                        }
                                                        double _minTopElevation = _list_double.Min();

                                                        // Set wall top offset to match floor bottom elevation
                                                        double levelElevation = baseLevel.Elevation; // in feet
                                                        double _offset = _minTopElevation - levelElevation;
                                                        double _offset_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(_offset, UnitTypeId.Millimeters));
                                                        double _offset_Ft = _offset_Mil / 304.8;
                                                        Parameter _baseOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
                                                        if (_baseOffsetParam != null && !_baseOffsetParam.IsReadOnly)
                                                        {
                                                            _baseOffsetParam.Set(_offset_Ft);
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
                                                        BoundingBoxXYZ boundingBox = wall?.get_BoundingBox(null);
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

                                                            //var elesIntersect = new FilteredElementCollector(doc)
                                                            //    .OfClass(typeof(Floor))
                                                            //    .WherePasses(filter)
                                                            //    .WhereElementIsNotElementType()
                                                            //    .ToElements();

                                                            //RevitTaskDialog.Show("Notes test", elesIntersect.Count().ToString());

                                                            if (elesIntersect == null || elesIntersect.Count() == 0)
                                                            {
                                                                Parameter bbaseOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
                                                                bbaseOffsetParam.Set(baseOffset_Origin);
                                                            }

                                                            List<double> list_double = new List<double>();
                                                            foreach (Floor ele in elesIntersect)
                                                            {
                                                                // Level match
                                                                ElementId lvlId = ele.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                                // Workset match
                                                                if (lvlId == baseLevel.Id && ele.WorksetId == SelectedWorksetFloor.Id)
                                                                {
                                                                    double floorTopElevation = GetFloorTopElevationByGeometry(ele);
                                                                    //double floorBottomElevation = UnitUtils.ConvertFromInternalUnits(elevFt, UnitTypeId.Meters);
                                                                    list_double.Add(floorTopElevation);
                                                                }
                                                                else
                                                                {
                                                                    Parameter bbaseOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
                                                                    bbaseOffsetParam.Set(baseOffset_Origin);
                                                                }
                                                            }
                                                            double minTopElevation = list_double.Min();

                                                            // Set wall top offset to match floor bottom elevation
                                                            //double levelElevation = targetLevel.Elevation; // in feet
                                                            double offset = minTopElevation - levelElevation;
                                                            double offset_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(offset, UnitTypeId.Millimeters));
                                                            double offset_Ft = offset_Mil/304.8;
                                                            Parameter baseOffsetParam = wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
                                                            if (baseOffsetParam != null && !baseOffsetParam.IsReadOnly)
                                                            {
                                                                baseOffsetParam.Set(offset_Ft);
                                                            }
                                                            doc.Regenerate();

                                                            foreach (Floor floor in elesIntersect)
                                                            {
                                                                // Level match
                                                                ElementId lvlId = floor.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId();
                                                                // Workset match
                                                                if (lvlId == baseLevel.Id && floor.WorksetId == SelectedWorksetFloor.Id)
                                                                {
                                                                    double thickness = GetFloorTopElevationByGeometry(floor) - minTopElevation;
                                                                    double thickness_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(thickness, UnitTypeId.Millimeters));
                                                                    //RevitTaskDialog.Show("Notes Test", thickness_Mil.ToString());
                                                                    double thickness_Ft = thickness_Mil / 304.8;

                                                                    double _thickness = GetFloorBottomElevationGeometry(floor) - minTopElevation;
                                                                    double _thickness_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(thickness, UnitTypeId.Millimeters));
                                                                    double _thickness_Ft = thickness_Mil / 304.8;

                                                                    double value = GetFloorTopElevationByGeometry(floor) - GetFloorBottomElevationGeometry(floor);
                                                                    double value_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(value, UnitTypeId.Millimeters));
                                                                    double value_Ft = thickness_Mil / 304.8;
                                                                    if (thickness > 0)
                                                                    {
                                                                        if (_thickness > 0)
                                                                        {
                                                                            double thickness1 = thickness + value;
                                                                            double thickness1_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(thickness1, UnitTypeId.Millimeters));
                                                                            double thickness1_Ft = thickness1_Mil / 304.8;
                                                                            // Create solid from floor profile
                                                                            // Get profile
                                                                            IList<CurveLoop> profileLoops = GetFloorProfile(floor);
                                                                            if (profileLoops == null) return;

                                                                            // Create solid
                                                                            Solid floorSolid = CreateSolidFromFloorProfile(profileLoops, thickness1_Ft);

                                                                            // Move it to correct elevation (bottom face position)
                                                                            Autodesk.Revit.DB.Transform move = Autodesk.Revit.DB.Transform.CreateTranslation(new XYZ(0, 0, -_thickness_Ft));
                                                                            Solid movedSolid = SolidUtils.CreateTransformed(floorSolid, move);

                                                                            ////get DirectShape
                                                                            //GeometryObject[] geosolid = new GeometryObject[] { movedSolid };
                                                                            //DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_GenericModel));
                                                                            //ds.SetShape(geosolid);

                                                                            allSolid2.Add(movedSolid);
                                                                        }
                                                                        if (_thickness <= 0)
                                                                        {
                                                                            double thickness1 = thickness + value;
                                                                            double thickness1_Mil = Math.Round(UnitUtils.ConvertFromInternalUnits(thickness1, UnitTypeId.Millimeters));
                                                                            double thickness1_Ft = thickness1_Mil / 304.8;
                                                                            // Create solid from floor profile
                                                                            // Get profile
                                                                            IList<CurveLoop> profileLoops = GetFloorProfile(floor);
                                                                            if (profileLoops == null) return;

                                                                            // Create solid
                                                                            Solid floorSolid = CreateSolidFromFloorProfile(profileLoops, thickness1_Ft);

                                                                            // Move it to correct elevation (bottom face position)
                                                                            Autodesk.Revit.DB.Transform move = Autodesk.Revit.DB.Transform.CreateTranslation(new XYZ(0, 0, -thickness_Ft));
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
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    RevitTaskDialog.Show("Notes", "Id: " + wall.Id.ToString() + " have Base Constraint level not found.");
                                                }
                                            }
                                            catch
                                            {
                                                //RevitTaskDialog.Show("Error", "Id: " + wall.Id.ToString() + " does not intersect with the floors at Bottom");
                                                listId_Bottom.Add(wall.Id);
                                            }
                                        }

                                        t2.Commit();
                                    }
                                }
                            }
                        }

                        //Edit Profile of Wall
                        if (checkBox_Edit)
                        {
                            // Step 3: Get wall solid
                            Solid wallSolid = GetSolid(wall);
                            if (wallSolid == null)
                            {
                                RevitTaskDialog.Show("Error", "Could not get wall solid.");
                                return;
                            }

                            // Combine them into one list
                            List<Solid> allSolid = allSolid1.Concat(allSolid2).ToList();

                            // Step 4: Subtract all floor solids
                            try
                            {
                                Solid floorAllSolid = UnionAllSolids(allSolid);
                                Solid resultSolid = BooleanOperationsUtils.ExecuteBooleanOperation(wallSolid, floorAllSolid, BooleanOperationsType.Difference);

                                ////get DirectShape
                                //GeometryObject[] geosolid = new GeometryObject[] { resultSolid };
                                //DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_Walls));
                                //ds.SetShape(geosolid);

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

                                    //double faceAreaFt2 = face.Area;
                                    //double faceAreaM2 = UnitUtils.ConvertFromInternalUnits(faceAreaFt2, UnitTypeId.SquareMeters);
                                    //RevitTaskDialog.Show("Check Face", faceAreaM2.ToString());

                                    //CurveLoop profile = GetProfileFromFace(face);

                                    profile = (List<CurveLoop>)face.GetEdgesAsCurveLoops();

                                }
                            }
                            catch { }

                            if (profile != null && profile.Count > 0)
                            {
                                EditWallProfile(wall, profile);
                            }
                        }
                    }
                    //Show warning if some walls fail to adjust top/bottom
                    if (listId_Top.Count > 0 || listId_Bottom.Count > 0)
                    {
                        string message_Top = string.Join(Environment.NewLine, listId_Top.Select(e => e.ToString()));
                        string message_Bottom = string.Join(Environment.NewLine, listId_Bottom.Select(e => e.ToString()));

                        RevitTaskDialog.Show("Element Ids Error", "The walls do not intersect the floors" + Environment.NewLine + "at the top:" 
                            + Environment.NewLine + message_Top + Environment.NewLine +"The walls do not intersect the floors" + Environment.NewLine + "at the bottom:" 
                            + Environment.NewLine + message_Bottom);
                    }
                    ////Show time
                    //sw.Stop();
                    //RevitTaskDialog.Show("Completed",$"Execution time: {sw.Elapsed.TotalSeconds} seconds");

                    break;
            }
        }

        public void EditWallProfile(Wall wall, List<CurveLoop> profile)
        {
            Autodesk.Revit.DB.Document doc = wall.Document;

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
                                Curve projected = CurveProjectionHelper.ProjectOntoPlane(curve, sketchPlane.GetPlane());
                                if (projected.Length > doc.Application.ShortCurveTolerance)
                                {
                                    // Create brand new curve
                                    Line cleanLine = Line.CreateBound(projected.GetEndPoint(0), projected.GetEndPoint(1));
                                    doc.Create.NewModelCurve(cleanLine, sketchPlane);
                                }
                            }
                        }

                        trans.Commit();
                    }
                    editscope.Commit(new SketchFailuresPreprocessor());
                }

            }
            catch (Exception ex)
            {
                RevitTaskDialog.Show("Error", $"Failed to edit wall profile: {ex.Message}");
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

        private static ModelCurve FindModelCurve(Autodesk.Revit.DB.Document doc,Curve curve,SketchPlane sketchPlane)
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

        //private Solid UnionAllSolids(List<Solid> solids)
        //{
        //    if (solids == null || solids.Count == 0)
        //        return null;

        //    Solid result = solids.First();

        //    foreach (Solid s in solids.Skip(1))
        //    {
        //        try
        //        {
        //            result = BooleanOperationsUtils.ExecuteBooleanOperation(
        //                result,
        //                s,
        //                BooleanOperationsType.Union);
        //        }
        //        catch
        //        {
        //            // Skip invalid or non-intersecting solids
        //        }
        //    }

        //    return result;
        //}

        private Solid UnionAllSolids(List<Solid> solids)
        {
            if (solids == null || solids.Count == 0)
                return null;

            Solid result = solids.First();

            foreach (Solid s in solids.Skip(1))
            {
                // Add validation before boolean operations
                if (s == null || s.Volume < 1e-6)
                    continue;

                try
                {
                    Solid temp = BooleanOperationsUtils.ExecuteBooleanOperation(
                        result,
                        s,
                        BooleanOperationsType.Union);

                    // Verify result is valid before updating
                    if (temp != null && temp.Volume > 1e-6)
                    {
                        result = temp;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Union failed: {ex.Message}");
                    // Skip invalid or non-intersecting solids
                }
            }

            return result;
        }

        //Solid CreateSolidFromFloorProfile(IList<CurveLoop> profileLoops, double thickness)
        //{
        //    if (profileLoops == null || profileLoops.Count == 0)
        //        return null;

        //    // Extrusion direction: Up (Z axis)
        //    XYZ extrusionDir = XYZ.BasisZ;

        //    // Create the solid by extruding the profile
        //    Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(profileLoops, extrusionDir, thickness);

        //    return solid;
        //}

        Solid CreateSolidFromFloorProfile(IList<CurveLoop> profileLoops, double thickness)
        {
            if (profileLoops == null || profileLoops.Count == 0)
                return null;

            // Validate thickness
            if (thickness <= 1e-6)
                return null;

            try
            {
                XYZ extrusionDir = XYZ.BasisZ;
                Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(profileLoops, extrusionDir, thickness);

                // Validate created solid
                if (solid == null || solid.Volume <= 1e-6)
                    return null;

                return solid;
            }
            catch
            {
                return null;
            }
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

        private IEnumerable<Solid> GetSolids(Element elem, Options opt)
        {
            GeometryElement geoElem = elem.get_Geometry(opt);
            if (geoElem == null)
                yield break;

            foreach (GeometryObject obj in geoElem)
            {
                if (obj is Solid solid && solid.Volume > 1e-6)
                {
                    yield return solid;
                }
                else if (obj is GeometryInstance gi)
                {
                    foreach (GeometryObject instObj in gi.GetInstanceGeometry())
                    {
                        if (instObj is Solid instSolid && instSolid.Volume > 1e-6)
                            yield return instSolid;
                    }
                }
            }
        }

        //private double GetFloorTopElevationByGeometry(Element elem)
        //{
        //    double maxZ = double.MinValue;

        //    Options options = new Options();
        //    options.DetailLevel = ViewDetailLevel.Fine;
        //    options.ComputeReferences = false;

        //    foreach (Solid solid in GetSolids(elem, options))
        //    {
        //        foreach (Face face in solid.Faces)
        //        {
        //            Mesh mesh = face.Triangulate();

        //            foreach (XYZ vertex in mesh.Vertices)
        //            {
        //                if (vertex.Z > maxZ)
        //                    maxZ = vertex.Z;
        //            }
        //        }
        //    }

        //    // Prevent returning double.MinValue
        //    if (maxZ == double.MinValue)
        //        return 0;

        //    return maxZ;
        //}

        private double GetFloorTopElevationByGeometry(Element elem)
        {
            double maxZ = double.MinValue;

            Options options = new Options();
            options.DetailLevel = ViewDetailLevel.Fine;
            options.ComputeReferences = false;

            try
            {
                foreach (Solid solid in GetSolids(elem, options))
                {
                    if (solid == null || solid.Faces.IsEmpty)
                        continue;

                    foreach (Face face in solid.Faces)
                    {
                        if (face == null)
                            continue;

                        try
                        {
                            Mesh mesh = face.Triangulate();
                            if (mesh == null || mesh.Vertices == null || mesh.Vertices.Count == 0)
                                continue;

                            foreach (XYZ vertex in mesh.Vertices)
                            {
                                if (vertex.Z > maxZ)
                                    maxZ = vertex.Z;
                            }
                        }
                        catch
                        {
                            // Skip faces that fail to triangulate
                            continue;
                        }
                    }
                }
            }
            catch
            {
                return 0;
            }

            return (maxZ == double.MinValue) ? 0 : maxZ;
        }

        private double GetFloorBottomElevationGeometry(Element elem)
        {
            double minZ = double.MaxValue;

            Options options = new Options();
            options.DetailLevel = ViewDetailLevel.Fine;
            options.ComputeReferences = false;

            foreach (Solid solid in GetSolids(elem, options))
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

            // Prevent returning double.MinValue
            if (minZ == double.MaxValue)
                return 0;

            return minZ;
        }

        //double GetFloorTopElevationByGeometry(Floor floor)
        //{
        //    Options options = new Options();
        //    options.DetailLevel = ViewDetailLevel.Fine;
        //    options.ComputeReferences = false;

        //    GeometryElement geomElem = floor.get_Geometry(options);
        //    double maxZ = double.MinValue;
        //    if (geomElem != null)
        //    {
        //        foreach (GeometryObject geomObj in geomElem)
        //        {
        //            Solid solid = geomObj as Solid;
        //            if (solid != null && solid.Volume > 1e-6)
        //            {
        //                foreach (Face face in solid.Faces)
        //                {
        //                    Mesh mesh = face.Triangulate();
        //                    foreach (XYZ vertex in mesh.Vertices)
        //                    {
        //                        if (vertex.Z > maxZ)
        //                            maxZ = vertex.Z;
        //                    }
        //                }
        //            }
        //            else if (geomObj is GeometryInstance geomInst)
        //            {
        //                foreach (GeometryObject instObj in geomInst.GetInstanceGeometry())
        //                {
        //                    Solid instSolid = instObj as Solid;
        //                    if (instSolid != null && instSolid.Volume > 1e-6)
        //                    {
        //                        foreach (Face face in instSolid.Faces)
        //                        {
        //                            Mesh mesh = face.Triangulate();
        //                            foreach (XYZ vertex in mesh.Vertices)
        //                            {
        //                                if (vertex.Z > maxZ)
        //                                    maxZ = vertex.Z;
        //                            }
        //                        }
        //                    }
        //                }
        //            }
        //        }
        //    }
        //    return maxZ; // internal units (feet)
        //}

        //double GetFloorBottomElevationGeometry(Floor floor)
        //{
        //    Options options = new Options();
        //    options.DetailLevel = ViewDetailLevel.Fine;
        //    options.ComputeReferences = false;

        //    GeometryElement geomElem = floor.get_Geometry(options);
        //    double minZ = double.MaxValue;
        //    if (geomElem != null)
        //    {
        //        foreach (GeometryObject geomObj in geomElem)
        //        {
        //            Solid solid = geomObj as Solid;
        //            if (solid != null && solid.Volume > 1e-6)
        //            {
        //                foreach (Face face in solid.Faces)
        //                {
        //                    Mesh mesh = face.Triangulate();
        //                    foreach (XYZ vertex in mesh.Vertices)
        //                    {
        //                        if (vertex.Z < minZ)
        //                            minZ = vertex.Z;
        //                    }
        //                }
        //            }
        //            else if (geomObj is GeometryInstance geomInst)
        //            {
        //                foreach (GeometryObject instObj in geomInst.GetInstanceGeometry())
        //                {
        //                    Solid instSolid = instObj as Solid;
        //                    if (instSolid != null && instSolid.Volume > 1e-6)
        //                    {
        //                        foreach (Face face in instSolid.Faces)
        //                        {
        //                            Mesh mesh = face.Triangulate();
        //                            foreach (XYZ vertex in mesh.Vertices)
        //                            {
        //                                if (vertex.Z < minZ)
        //                                    minZ = vertex.Z;
        //                            }
        //                        }
        //                    }
        //                }
        //            }
        //        }
        //    }
        //    return minZ; // in feet
        //}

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




