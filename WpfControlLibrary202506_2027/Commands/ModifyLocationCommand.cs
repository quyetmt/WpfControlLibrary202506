using RevitTaskDialog = Autodesk.Revit.UI.TaskDialog;
using Audit.Core;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Azure;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Azure.Documents;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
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
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static WpfControlLibrary202506.Commands.RequestHandler_ModifyLocation;
using Grid = Autodesk.Revit.DB.Grid;
using Line = Autodesk.Revit.DB.Line;
using MessageBox = System.Windows.Forms.MessageBox;
using Path = System.IO.Path;
using Transform = Autodesk.Revit.DB.Transform;

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    internal class ModifyLocationCommand : IExternalCommand
    {
        public static ExternalEvent externalEvent; //Not change
        public static RequestHandler_ModifyLocation handler_ModifyLocation;
        public static ModifyLocation modifyLocation;
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;
            Autodesk.Revit.DB.View activeView = uidoc.ActiveView;

            if (modifyLocation != null && modifyLocation.IsVisible)
            {
                modifyLocation.Focus();
                return Result.Succeeded;
            }

            handler_ModifyLocation = new RequestHandler_ModifyLocation();
            externalEvent = ExternalEvent.Create(handler_ModifyLocation);
            modifyLocation = new ModifyLocation(externalEvent, handler_ModifyLocation, commandData);
            modifyLocation.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler_ModifyLocation : IExternalEventHandler
    {
        public Request_ModifyLocation Request_ModifyLocation { get; set; } = new Request_ModifyLocation();
        public ExternalCommandData CommandData { get; set; } //Not change
        public List<Element> list_Elements { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;

            switch (Request_ModifyLocation.Take())
            {
                //Use to pick Model In-Place in model
                case RequestId_ModifyLocation.SelectModel:

                    list_Elements.Clear();
                    using (Transaction tran = new Transaction(doc, "Select Elements"))
                    {
                        tran.Start();
                        //Get Element by PickObject follow Category
                        IList<Reference> pickObjects = uidoc.Selection.PickObjects(ObjectType.Element, new ModelElementSelectionFilter(), "Pick Elements");

                        foreach (Reference pickElement in pickObjects)
                        {
                            Element elem = doc.GetElement(pickElement);
                            Category category = elem.Category;

                            list_Elements.Add(elem);
                            //RevitTaskDialog.Show("Element Name", $"Id: {elem.Id}\nName: {elem.Name}");
                        }

                        tran.Commit();
                    }
                    break;

                //Use to convert Model In-Place to Family Revit
                case RequestId_ModifyLocation.Modify:

                    using (Transaction tran = new Transaction(doc, "Modify Location Point"))
                    {
                        tran.Start();

                        List<Grid> grids = new FilteredElementCollector(doc)
                            .OfClass(typeof(Grid))
                            .Cast<Grid>()
                            .ToList();

                        //Create Name for Family
                        ModifyLocation modifyLocation = ModifyLocationCommand.modifyLocation;
                        string modifyLocation_X = modifyLocation.txt_XDir.Text;
                        string modifyLocation_Y = modifyLocation.txt_YDir.Text;

                        double.TryParse(modifyLocation.txt_Limit.Text,out double limit);

                        const double tolerance = 1e-6;

                        //double min_Distance = -2000/304.8;
                        //double max_Distance = 2000/304.8;

                        double min_Distance = UnitUtils.ConvertToInternalUnits(-limit, UnitTypeId.Millimeters);
                        double max_Distance = UnitUtils.ConvertToInternalUnits(limit, UnitTypeId.Millimeters);

                        try
                        {
                            foreach (Element ele in list_Elements)
                            {
                                //Check if the element has the specified parameters
                                Parameter param_X = ele.LookupParameter(modifyLocation_X);
                                Parameter param_Y = ele.LookupParameter(modifyLocation_Y);

                                LocationPoint locationPoint = ele.Location as LocationPoint;
                                XYZ currentPoint = locationPoint.Point;

                                if (param_X != null && param_Y != null)
                                {
                                    if (locationPoint != null)
                                    {
                                        XYZ p = locationPoint.Point;

                                        Grid closestGridX = null;
                                        Grid closestGridY = null;

                                        double minX = double.MaxValue;
                                        double minY = double.MaxValue;

                                        foreach (Grid grid in grids)
                                        {
                                            Line line = grid.Curve as Line;
                                            if (line == null) continue;

                                            XYZ dir = line.Direction.Normalize();

                                            double distance = line.Distance(p);

                                            if (Math.Abs(dir.Y) > Math.Abs(dir.X))
                                            {
                                                // Grid X
                                                if (distance < minX)
                                                {
                                                    minX = distance;
                                                    closestGridX = grid;
                                                }
                                            }
                                            else
                                            {
                                                // Grid Y
                                                if (distance < minY)
                                                {
                                                    minY = distance;
                                                    closestGridY = grid;
                                                }
                                            }
                                        }

                                        // Move the element to the intersection point of the closest grids
                                        XYZ new_TargetPoint = GetGridIntersection(closestGridX, closestGridY);
                                        if (new_TargetPoint == null)
                                            continue; // Skip moving the element if the grids do not intersect

                                        // Calculate the signed distance from the element's location to the closest grids
                                        double offsetX = GetSignedDistanceToGrid(closestGridX, p);
                                        double offsetY = GetSignedDistanceToGrid(closestGridY, p);

                                        bool hasOffsetX = Math.Abs(offsetX) > tolerance;
                                        bool hasOffsetY = Math.Abs(offsetY) > tolerance;

                                        // Already aligned
                                        if (!hasOffsetX && !hasOffsetY)
                                            continue;

                                        // Check offset limits using absolute values
                                        bool validX = !hasOffsetX || (Math.Abs(offsetX) <= max_Distance && Math.Abs(offsetX) >= min_Distance);

                                        bool validY = !hasOffsetY || (Math.Abs(offsetY) <= max_Distance && Math.Abs(offsetY) >= min_Distance);

                                        if (!validX || !validY)
                                            continue;

                                        // Build target point
                                        XYZ targetPoint = new XYZ(hasOffsetX ? new_TargetPoint.X : currentPoint.X, hasOffsetY ? new_TargetPoint.Y : currentPoint.Y, currentPoint.Z);

                                        // Move element
                                        XYZ translation = targetPoint - currentPoint;

                                        if (translation.GetLength() > tolerance)
                                        {
                                            ElementTransformUtils.MoveElement(doc, ele.Id, translation);
                                        }

                                        // Store offsets (internal units)
                                        Parameter paramX = ele.LookupParameter(modifyLocation_X.ToString());
                                        if (paramX != null && !paramX.IsReadOnly && hasOffsetX)
                                        {
                                            paramX.Set(offsetX);
                                        }

                                        Parameter paramY = ele.LookupParameter(modifyLocation_Y.ToString());
                                        if (paramY != null && !paramY.IsReadOnly && hasOffsetY)
                                        {
                                            paramY.Set(-offsetY); // Keep if project convention requires it
                                        }

                                        // Optional: display values in mm
                                        double offsetXmm = UnitUtils.ConvertFromInternalUnits(offsetX,UnitTypeId.Millimeters);

                                        double offsetYmm = UnitUtils.ConvertFromInternalUnits(offsetY,UnitTypeId.Millimeters);

                                        //if (offsetX == 0 && offsetY == 0)
                                        //{
                                        //    //RevitTaskDialog.Show("Offset Information", $"Element: {ele.Name}\nOffset X: {offsetX:F2} mm\nOffset Y: {offsetY:F2} mm");
                                        //    continue; // Skip moving the element if it's already at the intersection
                                        //}
                                        //if (offsetX != 0 && offsetY != 0 && offsetX <= max_Distance && offsetY <= max_Distance && offsetX >= min_Distance && offsetY >= min_Distance)
                                        //{
                                        //    XYZ targetPoint = new XYZ(new_TargetPoint.X, new_TargetPoint.Y, currentPoint.Z);
                                        //    XYZ translation = targetPoint - currentPoint;
                                        //    ElementTransformUtils.MoveElement(doc, ele.Id, translation);

                                        //    // Convert the offsets from internal units (feet) to millimeters
                                        //    double offsetXmm = UnitUtils.ConvertFromInternalUnits(offsetX, UnitTypeId.Millimeters);
                                        //    double offsetYmm = UnitUtils.ConvertFromInternalUnits(offsetY, UnitTypeId.Millimeters);

                                        //    ele.LookupParameter(modifyLocation_X.ToString())?.Set(offsetX);
                                        //    ele.LookupParameter(modifyLocation_Y.ToString())?.Set(-offsetY);

                                        //    //RevitTaskDialog.Show("Offset Information", $"Element: {ele.Name}\nOffset X: {offsetXmm:F2} mm\nOffset Y: {offsetYmm:F2} mm");
                                        //}
                                        //if (offsetX != 0 && offsetY == 0 && offsetX <= max_Distance && offsetX >= min_Distance)
                                        //{
                                        //    XYZ targetPoint = new XYZ(new_TargetPoint.X, currentPoint.Y, currentPoint.Z);
                                        //    XYZ translation = targetPoint - currentPoint;
                                        //    ElementTransformUtils.MoveElement(doc, ele.Id, translation);

                                        //    // Convert the offsets from internal units (feet) to millimeters
                                        //    double offsetXmm = UnitUtils.ConvertFromInternalUnits(offsetX, UnitTypeId.Millimeters);
                                        //    ele.LookupParameter(modifyLocation_X.ToString())?.Set(offsetX);
                                        //    //RevitTaskDialog.Show("Offset Information", $"Element: {ele.Name}\nOffset X: {offsetXmm:F2} mm\nOffset Y: {0:F2} mm");
                                        //}
                                        //if (offsetX == 0 && offsetY != 0 && offsetY <= max_Distance && offsetY >= min_Distance)
                                        //{
                                        //    XYZ targetPoint = new XYZ(currentPoint.X, new_TargetPoint.Y, currentPoint.Z);
                                        //    XYZ translation = targetPoint - currentPoint;
                                        //    ElementTransformUtils.MoveElement(doc, ele.Id, translation);

                                        //    // Convert the offsets from internal units (feet) to millimeters
                                        //    double offsetYmm = UnitUtils.ConvertFromInternalUnits(offsetY, UnitTypeId.Millimeters);
                                        //    ele.LookupParameter(modifyLocation_Y.ToString())?.Set(-offsetY);
                                        //    //RevitTaskDialog.Show("Offset Information", $"Element: {ele.Name}\nOffset X: {0:F2} mm\nOffset Y: {offsetYmm:F2} mm");
                                        //}

                                        //XYZ targetPoint = new XYZ(new_TargetPoint.X, new_TargetPoint.Y, currentPoint.Z);
                                        //XYZ translation = targetPoint - currentPoint;
                                        //ElementTransformUtils.MoveElement(doc, ele.Id, translation);

                                        //// Convert the offsets from internal units (feet) to millimeters
                                        //double offsetXmm = UnitUtils.ConvertFromInternalUnits(offsetX, UnitTypeId.Millimeters);
                                        //double offsetYmm = UnitUtils.ConvertFromInternalUnits(offsetY, UnitTypeId.Millimeters);

                                        //ele.LookupParameter(modifyLocation_X.ToString())?.Set(offsetX);
                                        //ele.LookupParameter(modifyLocation_Y.ToString())?.Set(-offsetY);



                                        //RevitTaskDialog.Show("Offset Information", $"Element: {ele.Name}\nOffset X: {offsetXmm:F2} mm\nOffset Y: {offsetYmm:F2} mm");

                                        //string gridX = closestGridX?.Name;
                                        //string gridY = closestGridY?.Name;

                                        //RevitTaskDialog.Show("Closest Grids", $"Element: {ele.Name}\nGrid X: {gridX}\nGrid Y: {gridY}");
                                        //RevitTaskDialog.Show("Element Location", $"Element: {ele.Name}\nLocation Point: {p.X}, {p.Y}, {p.Z}");
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            RevitTaskDialog.Show("Error", $"An error occurred: {ex.Message}");
                        }

                        tran.Commit();
                    }
                    break;
            }
        }

        private XYZ GetGridIntersection(Grid grid1, Grid grid2)
        {
            Curve curve1 = grid1.Curve;
            Curve curve2 = grid2.Curve;

            if (curve1 == null || curve2 == null)
                return null;

            if (curve1 is Line line1 && curve2 is Line line2)
            {
                XYZ p1 = line1.GetEndPoint(0);
                XYZ p2 = line1.GetEndPoint(1);

                XYZ q1 = line2.GetEndPoint(0);
                XYZ q2 = line2.GetEndPoint(1);

                double x1 = p1.X;
                double y1 = p1.Y;

                double x2 = p2.X;
                double y2 = p2.Y;

                double x3 = q1.X;
                double y3 = q1.Y;

                double x4 = q2.X;
                double y4 = q2.Y;

                double denominator =
                    (x1 - x2) * (y3 - y4) -
                    (y1 - y2) * (x3 - x4);

                // Parallel lines
                if (Math.Abs(denominator) < 1e-9)
                    return null;

                double determinant1 =
                    x1 * y2 - y1 * x2;

                double determinant2 =
                    x3 * y4 - y3 * x4;

                double x =
                    (determinant1 * (x3 - x4) -
                     (x1 - x2) * determinant2)
                    / denominator;

                double y =
                    (determinant1 * (y3 - y4) -
                     (y1 - y2) * determinant2)
                    / denominator;

                double z = p1.Z;

                XYZ intersection = new XYZ(x, y, z);

                if (!IsPointOnLineSegment(intersection, p1, p2))
                    return null;

                if (!IsPointOnLineSegment(intersection, q1, q2))
                    return null;

                return intersection;
            }

            return null;
        }

        private bool IsPointOnLineSegment(XYZ point, XYZ start, XYZ end)
        {
            const double tolerance = 1e-6;

            double minX = Math.Min(start.X, end.X) - tolerance;
            double maxX = Math.Max(start.X, end.X) + tolerance;

            double minY = Math.Min(start.Y, end.Y) - tolerance;
            double maxY = Math.Max(start.Y, end.Y) + tolerance;

            return point.X >= minX &&
                   point.X <= maxX &&
                   point.Y >= minY &&
                   point.Y <= maxY;
        }

        private double GetSignedDistanceToGrid(Grid grid, XYZ point)
        {
            Line line = grid.Curve as Line;
            if (line == null)
                return 0;

            XYZ p0 = line.GetEndPoint(0);
            XYZ dir = line.Direction.Normalize();

            // Vector from grid origin to point
            XYZ v = point - p0;

            // Perpendicular vector in XY plane
            XYZ perp = XYZ.BasisZ.CrossProduct(dir).Normalize();

            return v.DotProduct(perp);
        }

        private List<Solid> GetSolids(Element element)
        {
            List<Solid> solids = new List<Solid>();

            Options opt = new Options();

            opt.DetailLevel = ViewDetailLevel.Fine;

            GeometryElement geoElement = element.get_Geometry(opt);

            foreach (GeometryObject geoObj in geoElement)
            {
                if (geoObj is Solid solid && solid.Volume > 0)
                {
                    solids.Add(solid);
                }

                else if (geoObj is GeometryInstance geoInst)
                {
                    GeometryElement instGeo = geoInst.GetInstanceGeometry();

                    foreach (GeometryObject instObj in instGeo)
                    {
                        if (instObj is Solid instSolid && instSolid.Volume > 0)
                        {
                            solids.Add(instSolid);
                        }
                    }
                }
            }

            return solids;
        }

        public class ModelElementSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem)
            {
                if (elem is Grid ||
                    elem is Level ||
                    elem is Dimension)
                    return false;

                if (elem.Category != null &&
                    elem.Category.CategoryType == CategoryType.Annotation)
                    return false;

                return true;
            }

            public bool AllowReference(Reference reference, XYZ point)
            {
                return false;
            }
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId_ModifyLocation
    {
        None,
        SelectModel,
        Modify
    }

    public class Request_ModifyLocation
    {
        private volatile RequestId_ModifyLocation _request = RequestId_ModifyLocation.None;

        public void Make(RequestId_ModifyLocation request) => _request = request;
        public RequestId_ModifyLocation Take()
        {
            RequestId_ModifyLocation result = _request;
            _request = RequestId_ModifyLocation.None;
            return result;
        }
    }
 }



