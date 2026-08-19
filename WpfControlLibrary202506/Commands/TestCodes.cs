using Autodesk.Revit.Attributes;
using TaskDialog = Autodesk.Revit.UI.TaskDialog;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections;
using System.Collections.Generic;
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
using Document = Autodesk.Revit.DB.Document;
using Line = Autodesk.Revit.DB.Line;
using MessageBox = System.Windows.Forms.MessageBox;
using Path = System.IO.Path;
using Transform = Autodesk.Revit.DB.Transform;
using View = Autodesk.Revit.DB.View;

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class TestCodes : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;
            try
            {
                string result = FormworkBuilder.Run(doc, activeView, 20.0);
                TaskDialog.Show("Formwork 20mm", result);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
                return Result.Failed;
            }
        }

        private Result ExecuteLegacyLinkFormwork(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            View activeView = uidoc.ActiveView;
            try
            {
                Reference reference = uidoc.Selection.PickObject(ObjectType.Element, "Pick Revit Link");
                RevitLinkInstance link = doc.GetElement(reference) as RevitLinkInstance;
                if (link == null)
                    return Result.Failed;

                Document linkDoc = link.GetLinkDocument();

                if (linkDoc == null)
                {
                    TaskDialog.Show("Error", "Linked document is not loaded.");
                    return Result.Failed;
                }

                // Revit 2027 compatible
                BoundingBoxXYZ viewBox = activeView.CropBox;
                Outline viewOutline = new Outline(viewBox.Min, viewBox.Max);

                BoundingBoxIntersectsFilter viewFilter =
                    new BoundingBoxIntersectsFilter(viewOutline);

                IList<Element> visibleLinkedElements =
                    new FilteredElementCollector(linkDoc)
                        .WherePasses(viewFilter)
                        .WhereElementIsNotElementType()
                        .ToElements();

                TaskDialog.Show("Info", $"Visible linked elements: {visibleLinkedElements.Count}");


                using (Transaction tran = new Transaction(doc, "Creating Formworks"))
                {
                    tran.Start();

                    foreach (Element element in visibleLinkedElements)
                    {
                        List<Solid> resultSolids = new List<Solid>();
                        List<Element> otherElements = visibleLinkedElements.Where(x => x.Id != element.Id).ToList();

                        //var boundingBox = element.get_BoundingBox(activeView);
                        BoundingBoxXYZ boundingBox = element.get_BoundingBox(null);
                        if (boundingBox == null)
                            continue;
                        var outline = new Outline(boundingBox.Min, boundingBox.Max);
                        var filter = new BoundingBoxIntersectsFilter(outline);

                        ////Get elements of Category
                        //IList<ElementId> otherElementIds = visibleLinkedElements
                        //    .Where(x => x.Id != element.Id)
                        //    .Select(x => x.Id)
                        //    .ToList();
                        //ElementFilter allelement = new ElementIdSetFilter(otherElementIds);

                        ////Get elements with 2 condition
                        //IList<ElementId> otherElementIds = otherElements.Select(x => x.Id).ToList();
                        //ElementFilter allelement = new ElementIdSetFilter(otherElementIds);

                        //var combine = new LogicalAndFilter(new List<ElementFilter>
                        //{
                        //    allelement,
                        //    filter
                        //});

                        //var intersectingElements = new FilteredElementCollector(linkDoc, activeView.Id)
                        //    .WherePasses(filter)
                        //    .WhereElementIsNotElementType()
                        //    .ToList();

                        var intersectingElements = new FilteredElementCollector(linkDoc)
                            .WherePasses(filter)
                            .WhereElementIsNotElementType()
                            .ToElements()
                            .ToList();

                        //TaskDialog.Show("Visible Elements", $"Number of visible elements in the link: {intersectingElements.Count}");

                        foreach (Element intersect in intersectingElements)
                        {
                            List<Solid> solids = GetSolids(intersect);
                            foreach (Solid solid in solids)
                            {
                                if (solid != null && solid.Volume > 0)
                                {
                                    resultSolids.Add(solid);
                                }
                            }
                        }
                        Solid union = UnionAllSolids(resultSolids);

                        Solid solid_Formwork = GetSolid(element);

                        Solid formwork = BooleanOperationsUtils.ExecuteBooleanOperation(solid_Formwork, union, BooleanOperationsType.Intersect);

                        //get DirectShape
                        GeometryObject[] geosolid = new GeometryObject[] { formwork };
                        DirectShape ds = DirectShape.CreateElement(doc, new ElementId(BuiltInCategory.OST_GenericModel));
                        ds.SetShape(geosolid);

                        List<Face> faces = new List<Face>();

                        foreach (Face face in formwork.Faces)
                        {
                            faces.Add(face);
                        }

                        try
                        {
                            List<PlanarFace> verticalFaces = new List<PlanarFace>();

                            foreach (Face face in formwork.Faces)
                            {
                                PlanarFace pf = face as PlanarFace;

                                if (pf == null)
                                    continue;

                                XYZ normal = pf.FaceNormal.Normalize();

                                // Vertical face
                                if (Math.Abs(normal.Z) < 0.01)
                                {
                                    verticalFaces.Add(pf);
                                }
                            }
                        }
                        catch
                        {
                            continue;
                        }

                        //TaskDialog.Show("Union Solid", $"Union solid created with {faces.Count} faces.");
                    }





                    //// Copy visible elements from the linked document to the current document
                    //ICollection<ElementId> elementIdsToCopy = visibleLinkedElements.Select(e => e.Id).ToList();
                    //ICollection<ElementId> copiedIds = ElementTransformUtils.CopyElements(linkDoc, elementIdsToCopy, doc, link.GetTransform(), new CopyPasteOptions());
                    //// Create parts for the copied elements
                    //PartUtils.CreateParts(doc, copiedIds);

                    tran.Commit();
                }

                //using (Transaction tran = new Transaction(doc, "Creating Parts for Elements"))
                //{
                //    tran.Start();

                //    foreach (Element ele in visibleLinkedElements)
                //    {
                //        ICollection<ElementId> ids = new List<ElementId> { ele.Id };

                //        if (PartUtils.AreElementsValidForCreateParts(doc, ids))
                //        {
                //            PartUtils.CreateParts(doc, ids);

                //            doc.Regenerate();
                //        }
                //    }

                //    tran.Commit();
                //}

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
                return Result.Failed;
            }
        }

        // Helper method to get the first solid from an element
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

        // Helper method to get solids from an element
        //private List<Solid> GetSolids(Element element)
        //{
        //    List<Solid> solids = new List<Solid>();

        //    Options opt = new Options();

        //    opt.DetailLevel = ViewDetailLevel.Fine;

        //    GeometryElement geoElement = element.get_Geometry(opt);

        //    foreach (GeometryObject geoObj in geoElement)
        //    {
        //        if (geoObj is Solid solid && solid.Volume > 0)
        //        {
        //            solids.Add(solid);
        //        }

        //        else if (geoObj is GeometryInstance geoInst)
        //        {
        //            GeometryElement instGeo = geoInst.GetInstanceGeometry();

        //            foreach (GeometryObject instObj in instGeo)
        //            {
        //                if (instObj is Solid instSolid && instSolid.Volume > 0)
        //                {
        //                    solids.Add(instSolid);
        //                }
        //            }
        //        }
        //    }
        //    return solids;
        //}

        private List<Solid> GetSolids(Element element)
        {
            List<Solid> solids = new List<Solid>();

            if (element == null)
                return solids;

            Options opt = new Options
            {
                DetailLevel = ViewDetailLevel.Fine,
                ComputeReferences = false,
                IncludeNonVisibleObjects = false
            };

            GeometryElement geoElement = element.get_Geometry(opt);

            if (geoElement == null)
                return solids;

            CollectSolids(geoElement, solids);

            return solids;
        }

        private void CollectSolids(GeometryElement geoElement, List<Solid> solids)
        {
            foreach (GeometryObject geoObj in geoElement)
            {
                if (geoObj is Solid solid)
                {
                    if (solid.Volume > 1e-6 &&
                        solid.Faces.Size > 0)
                    {
                        solids.Add(solid);
                    }
                }
                else if (geoObj is GeometryInstance geoInst)
                {
                    GeometryElement instGeo =
                        geoInst.GetInstanceGeometry();

                    if (instGeo != null)
                    {
                        CollectSolids(instGeo, solids);
                    }
                }
            }
        }

        // Helper method to union all solids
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


        public void CreateWallsFromExteriorFaces(Document doc, View view, Solid sourceSolid, Element sourceElement)
        {
            List<PlanarFace> faces = GetExteriorVerticalFaces(doc, view, sourceSolid, sourceElement);

            foreach (PlanarFace face in faces)
            {
                CreateWallFromFace(doc, face);
            }
        }

        private List<PlanarFace> GetExteriorVerticalFaces(Document doc, View view, Solid sourceSolid, Element sourceElement)
        {
            List<PlanarFace> result =
                new List<PlanarFace>();

            ReferenceIntersector intersector = new ReferenceIntersector(new ElementClassFilter(typeof(Element)), FindReferenceTarget.Element, (View3D)view);

            foreach (Face face in sourceSolid.Faces)
            {
                PlanarFace pf = face as PlanarFace;

                if (pf == null)
                    continue;

                XYZ normal = pf.FaceNormal.Normalize();

                // keep only vertical faces
                if (Math.Abs(normal.Z) > 0.01)
                    continue;

                BoundingBoxUV bb = pf.GetBoundingBox();

                UV centerUV = new UV((bb.Min.U + bb.Max.U) * 0.5, (bb.Min.V + bb.Max.V) * 0.5);

                XYZ center = pf.Evaluate(centerUV);

                XYZ rayStart = center + normal * (5.0 / 304.8);

                bool exterior = true;

                try
                {
                    ReferenceWithContext hit = intersector.FindNearest(rayStart, normal);

                    if (hit != null)
                    {
                        Reference reference = hit.GetReference();

                        if (reference.ElementId != sourceElement.Id)
                        {
                            if (hit.Proximity < 0.05)
                            {
                                exterior = false;
                            }
                        }
                    }
                }
                catch
                {
                }

                if (exterior)
                {
                    result.Add(pf);
                }
            }

            return result;
        }

        private void CreateWallFromFace(Document doc, PlanarFace face)
        {
            CurveLoop loop = face.GetEdgesAsCurveLoops().FirstOrDefault();

            if (loop == null)
                return;

            Curve baseCurve = GetBottomHorizontalCurve(loop);

            if (baseCurve == null)
                return;

            WallType wallType = new FilteredElementCollector(doc)
                .OfClass(typeof(WallType))
                .Cast<WallType>()
                .First();

            Level level = new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .OrderBy(x => x.Elevation)
                .First();

            double wallHeight = GetFaceHeight(face);

            Wall.Create(
                doc,
                baseCurve,
                wallType.Id,
                level.Id,
                wallHeight,
                0,
                false,
                false);
        }

        private Curve GetBottomHorizontalCurve(CurveLoop loop)
        {
            Curve result = null;

            double minZ = double.MaxValue;

            foreach (Curve curve in loop)
            {
                XYZ p1 = curve.GetEndPoint(0);

                XYZ p2 = curve.GetEndPoint(1);

                if (Math.Abs(p1.Z - p2.Z) > 0.001)
                    continue;

                double z = (p1.Z + p2.Z) * 0.5;

                if (z < minZ)
                {
                    minZ = z;
                    result = curve;
                }
            }

            return result;
        }

        private double GetFaceHeight(PlanarFace face)
        {
            Mesh mesh = face.Triangulate();

            double minZ = double.MaxValue;

            double maxZ = double.MinValue;

            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                XYZ p = mesh.Vertices[i];

                minZ = Math.Min(minZ, p.Z);

                maxZ = Math.Max(maxZ, p.Z);
            }

            return maxZ - minZ;
        }


        //private void CreateWallFromFace(PlanarFace face, Transform tf, Document doc)
        //{
        //    CurveLoop loop = face.GetEdgesAsCurveLoops().First();

        //    Curve baseCurve = GetBottomCurve(loop);
        //    if (baseCurve == null) return;

        //    Curve hostCurve = baseCurve.CreateTransformed(tf);

        //    WallType wallType = new FilteredElementCollector(doc)
        //        .OfClass(typeof(WallType))
        //        .Cast<WallType>()
        //        .First();

        //    Level level = new FilteredElementCollector(doc)
        //        .OfClass(typeof(Level))
        //        .Cast<Level>()
        //        .OrderBy(x => x.Elevation)
        //        .First();

        //    Wall.Create(
        //        doc,
        //        hostCurve,
        //        wallType.Id,
        //        level.Id,
        //        3000 / 304.8,
        //        0,
        //        false,
        //        false);
        //}

        //private void CreateFloorFromFace(PlanarFace face, Transform tf, Document doc)
        //{
        //    CurveLoop original = face.GetEdgesAsCurveLoops().First();

        //    CurveLoop flat = new CurveLoop();

        //    foreach (Curve c in original)
        //    {
        //        XYZ p1 = tf.OfPoint(c.GetEndPoint(0));
        //        XYZ p2 = tf.OfPoint(c.GetEndPoint(1));

        //        XYZ q1 = new XYZ(p1.X, p1.Y, 0);
        //        XYZ q2 = new XYZ(p2.X, p2.Y, 0);

        //        flat.Append(Autodesk.Revit.DB.Line.CreateBound(q1, q2));
        //    }

        //    FloorType floorType = new FilteredElementCollector(doc)
        //        .OfClass(typeof(FloorType))
        //        .Cast<FloorType>()
        //        .First();

        //    Level level = new FilteredElementCollector(doc)
        //        .OfClass(typeof(Level))
        //        .Cast<Level>()
        //        .First();

        //    Floor.Create(doc, new List<CurveLoop> { flat }, floorType.Id, level.Id);
        //}

        //private Curve GetBottomCurve(CurveLoop loop)
        //{
        //    Curve best = null;
        //    double minZ = double.MaxValue;

        //    foreach (Curve c in loop)
        //    {
        //        XYZ p1 = c.GetEndPoint(0);
        //        XYZ p2 = c.GetEndPoint(1);

        //        if (Math.Abs(p1.Z - p2.Z) > 0.001)
        //            continue;

        //        double z = (p1.Z + p2.Z) * 0.5;

        //        if (z < minZ)
        //        {
        //            minZ = z;
        //            best = c;
        //        }
        //    }

        //    return best;
        //}
    }
}
