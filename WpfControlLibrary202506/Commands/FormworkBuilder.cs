using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace WpfControlLibrary202506.Commands
{
    public static class FormworkBuilder
    {
        public const string WallTypeName = "Formwork_20mm";
        public const string FloorTypeName = "Formwork_20mm";
        public const string WallFilterName = "WallA_Type Name_e_Formwork_20mm_kw";
        public const string FloorFilterName = "FloorA_Type Name_e_Formwork_20mm_kw";

        public static string Run(Document doc, View view, double thicknessMm)
        {
            StringBuilder log = new StringBuilder();
            if (doc == null || view == null)
                return "No active document/view.";

            double t = thicknessMm / 304.8;
            if (t < 1e-6)
                return "Invalid thickness.";

            int wallsCreated = 0;
            int floorsCreated = 0;
            int hosts = 0;
            int skipped = 0;

            using (Transaction tran = new Transaction(doc, "Create Formwork " + thicknessMm.ToString("0") + "mm"))
            {
                FailureHandlingOptions opts = tran.GetFailureHandlingOptions();
                opts.SetFailuresPreprocessor(new FormworkFailuresPreprocessor());
                opts.SetClearAfterRollback(true);
                tran.SetFailureHandlingOptions(opts);
                tran.Start();

                WallType wallType = GetOrCreateWallType(doc, WallTypeName, t, log);
                FloorType floorType = GetOrCreateFloorType(doc, FloorTypeName, t, log);
                if (wallType == null || floorType == null)
                {
                    tran.RollBack();
                    return log.ToString() + "Failed to create formwork types.";
                }

                List<Element> hostElements = CollectHosts(doc, view);
                log.AppendLine("Hosts in view: " + hostElements.Count);

                Solid clipSolid = TryCreateSectionBoxSolid(view);

                foreach (Element host in hostElements)
                {
                    try
                    {
                        List<Solid> solids = GetSolids(host);
                        if (solids.Count == 0)
                        {
                            skipped++;
                            log.AppendLine("Skip (no solid): " + Describe(host));
                            continue;
                        }

                        Solid workSolid = UnionAllSolids(solids);
                        if (workSolid == null)
                        {
                            skipped++;
                            continue;
                        }

                        if (clipSolid != null)
                        {
                            Solid clipped = TryBoolean(workSolid, clipSolid, BooleanOperationsType.Intersect);
                            if (clipped != null && clipped.Volume > 1e-6)
                                workSolid = clipped;
                        }

                        hosts++;
                        int w = CreateWallsFromVerticalFaces(doc, view, host, workSolid, wallType, t, log);
                        int f = CreateFloorsFromBottomFaces(doc, host, workSolid, floorType, log);
                        wallsCreated += w;
                        floorsCreated += f;
                        log.AppendLine("Host " + Describe(host) + " -> walls=" + w + " floors=" + f);
                    }
                    catch (Exception ex)
                    {
                        skipped++;
                        log.AppendLine("Error host " + Describe(host) + ": " + ex.Message);
                    }
                }

                ApplyGreenFilters(doc, view, wallType.Name, floorType.Name, log);
                tran.Commit();
            }

            log.AppendLine("DONE hosts=" + hosts + " walls=" + wallsCreated + " floors=" + floorsCreated + " skipped=" + skipped);
            log.AppendLine("Wall type=" + WallTypeName);
            log.AppendLine("Floor type=" + FloorTypeName);
            log.AppendLine("Filters=" + WallFilterName + " | " + FloorFilterName);
            return log.ToString();
        }

        private static List<Element> CollectHosts(Document doc, View view)
        {
            BuiltInCategory[] cats = new BuiltInCategory[]
            {
                BuiltInCategory.OST_StructuralColumns,
                BuiltInCategory.OST_StructuralFraming,
                BuiltInCategory.OST_Floors,
                BuiltInCategory.OST_StructuralFoundation,
                BuiltInCategory.OST_Walls
            };

            List<Element> result = new List<Element>();
            foreach (BuiltInCategory cat in cats)
            {
                IList<Element> elems = new FilteredElementCollector(doc, view.Id)
                    .OfCategory(cat)
                    .WhereElementIsNotElementType()
                    .ToElements();
                foreach (Element e in elems)
                {
                    if (e.Category == null)
                        continue;
                    if (IsFormworkElement(e))
                        continue;
                    result.Add(e);
                }
            }
            return result;
        }

        private static bool IsFormworkElement(Element e)
        {
            string typeName = e.Name ?? string.Empty;
            if (typeName.IndexOf("Formwork", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            Parameter cmt = e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
            if (cmt != null)
            {
                string v = cmt.AsString();
                if (!string.IsNullOrEmpty(v) && v.StartsWith("Formwork", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static WallType GetOrCreateWallType(Document doc, string name, double thickness, StringBuilder log)
        {
            foreach (WallType wt in new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<WallType>())
            {
                if (wt.Kind == WallKind.Basic && wt.Name == name)
                {
                    TrySetTypeThickness(wt, thickness);
                    return wt;
                }
            }

            WallType src = null;
            foreach (WallType wt in new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<WallType>())
            {
                if (wt.Kind != WallKind.Basic)
                    continue;
                CompoundStructure cs = wt.GetCompoundStructure();
                if (cs == null)
                    continue;
                src = wt;
                if (wt.Name.IndexOf("Generic", StringComparison.OrdinalIgnoreCase) >= 0)
                    break;
            }
            if (src == null)
            {
                log.AppendLine("No basic wall type to duplicate.");
                return null;
            }

            WallType created = src.Duplicate(name) as WallType;
            TrySetTypeThickness(created, thickness);
            log.AppendLine("Created wall type " + name + " from " + src.Name);
            return created;
        }

        private static FloorType GetOrCreateFloorType(Document doc, string name, double thickness, StringBuilder log)
        {
            foreach (FloorType ft in new FilteredElementCollector(doc).OfClass(typeof(FloorType)).Cast<FloorType>())
            {
                if (ft.Name == name && ft.GetCompoundStructure() != null)
                {
                    TrySetTypeThickness(ft, thickness);
                    return ft;
                }
            }

            FloorType src = null;
            foreach (FloorType ft in new FilteredElementCollector(doc).OfClass(typeof(FloorType)).Cast<FloorType>())
            {
                if (ft.GetCompoundStructure() == null)
                    continue;
                src = ft;
                if (ft.Name.IndexOf("Generic", StringComparison.OrdinalIgnoreCase) >= 0)
                    break;
            }
            if (src == null)
            {
                log.AppendLine("No floor type to duplicate.");
                return null;
            }

            FloorType created = src.Duplicate(name) as FloorType;
            TrySetTypeThickness(created, thickness);
            log.AppendLine("Created floor type " + name + " from " + src.Name);
            return created;
        }

        private static void TrySetTypeThickness(HostObjAttributes type, double thickness)
        {
            CompoundStructure cs = type.GetCompoundStructure();
            if (cs == null)
                return;
            ElementId matId = ElementId.InvalidElementId;
            IList<CompoundStructureLayer> layers = cs.GetLayers();
            if (layers != null && layers.Count > 0)
                matId = layers[0].MaterialId;

            CompoundStructure simple = CompoundStructure.CreateSimpleCompoundStructure(
                new List<CompoundStructureLayer>
                {
                    new CompoundStructureLayer(thickness, MaterialFunctionAssignment.Structure, matId)
                });
            if (simple != null)
                type.SetCompoundStructure(simple);
        }

        private static int CreateWallsFromVerticalFaces(Document doc, View view, Element host, Solid solid, WallType wallType, double thickness, StringBuilder log)
        {
            int count = 0;
            Level level = FindNearestLevel(doc, GetSolidMinZ(solid));
            if (level == null)
                return 0;

            foreach (Face face in solid.Faces)
            {
                PlanarFace pf = face as PlanarFace;
                if (pf == null)
                    continue;
                XYZ n = pf.FaceNormal;
                if (Math.Abs(n.Z) > 0.05)
                    continue;

                XYZ nXY = new XYZ(n.X, n.Y, 0);
                if (nXY.GetLength() < 1e-6)
                    continue;
                nXY = nXY.Normalize();

                IList<CurveLoop> loops = pf.GetEdgesAsCurveLoops();
                if (loops == null || loops.Count == 0)
                    continue;

                Curve baseCurve = GetBottomHorizontalCurve(loops[0]);
                if (baseCurve == null)
                    continue;

                double height = GetFaceHeight(pf);
                if (height < 20.0 / 304.8)
                    continue;

                XYZ p0 = baseCurve.GetEndPoint(0);
                XYZ p1 = baseCurve.GetEndPoint(1);
                XYZ offset = nXY.Multiply(thickness * 0.5);
                XYZ a = new XYZ(p0.X, p0.Y, p0.Z) + offset;
                XYZ b = new XYZ(p1.X, p1.Y, p1.Z) + offset;
                if (a.DistanceTo(b) < doc.Application.ShortCurveTolerance)
                    continue;

                try
                {
                    Line loc = Line.CreateBound(a, b);
                    double baseOff = Math.Min(p0.Z, p1.Z) - level.Elevation;
                    Wall wall = Wall.Create(doc, loc, wallType.Id, level.Id, height, baseOff, false, false);
                    WallUtils.DisallowWallJoinAtEnd(wall, 0);
                    WallUtils.DisallowWallJoinAtEnd(wall, 1);
                    Parameter locLine = wall.get_Parameter(BuiltInParameter.WALL_KEY_REF_PARAM);
                    if (locLine != null && !locLine.IsReadOnly)
                        locLine.Set((int)WallLocationLine.WallCenterline);
                    SetComment(wall, "Formwork " + Describe(host));
                    count++;
                }
                catch (Exception ex)
                {
                    log.AppendLine("  wall fail: " + ex.Message);
                }
            }
            return count;
        }

        private static int CreateFloorsFromBottomFaces(Document doc, Element host, Solid solid, FloorType floorType, StringBuilder log)
        {
            int count = 0;
            foreach (Face face in solid.Faces)
            {
                PlanarFace pf = face as PlanarFace;
                if (pf == null)
                    continue;
                XYZ n = pf.FaceNormal.Normalize();
                if (n.Z > -0.95)
                    continue;

                IList<CurveLoop> loops = pf.GetEdgesAsCurveLoops();
                if (loops == null || loops.Count == 0)
                    continue;

                List<CurveLoop> flatLoops = new List<CurveLoop>();
                double z = 0;
                bool first = true;
                foreach (CurveLoop loop in loops)
                {
                    CurveLoop flat;
                    double loopZ;
                    if (!TryFlattenLoop(loop, out flat, out loopZ))
                        continue;
                    if (first)
                    {
                        z = loopZ;
                        first = false;
                    }
                    flatLoops.Add(flat);
                }
                if (flatLoops.Count == 0)
                    continue;

                Level level = FindNearestLevel(doc, z);
                if (level == null)
                    continue;

                try
                {
                    Floor floor = Floor.Create(doc, flatLoops, floorType.Id, level.Id);
                    Parameter off = floor.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM);
                    if (off != null && !off.IsReadOnly)
                        off.Set(z - level.Elevation);
                    SetComment(floor, "Formwork " + Describe(host));
                    count++;
                }
                catch (Exception ex)
                {
                    log.AppendLine("  floor fail: " + ex.Message);
                }
            }
            return count;
        }

        private static bool TryFlattenLoop(CurveLoop loop, out CurveLoop flat, out double z)
        {
            flat = new CurveLoop();
            z = 0;
            List<XYZ> pts = new List<XYZ>();
            foreach (Curve c in loop)
            {
                pts.Add(c.GetEndPoint(0));
                z += c.GetEndPoint(0).Z;
            }
            if (pts.Count < 3)
                return false;
            z /= pts.Count;

            for (int i = 0; i < pts.Count; i++)
            {
                XYZ a = pts[i];
                XYZ b = pts[(i + 1) % pts.Count];
                XYZ a0 = new XYZ(a.X, a.Y, 0);
                XYZ b0 = new XYZ(b.X, b.Y, 0);
                if (a0.DistanceTo(b0) < 1e-5)
                    continue;
                try
                {
                    flat.Append(Line.CreateBound(a0, b0));
                }
                catch
                {
                    return false;
                }
            }
            return flat.NumberOfCurves() >= 3;
        }

        private static void ApplyGreenFilters(Document doc, View view, string wallTypeName, string floorTypeName, StringBuilder log)
        {
            Color green = new Color(0, 255, 0);
            FillPatternElement solid = FindSolidFill(doc);
            OverrideGraphicSettings ogs = BuildGreenOverride(green, solid);

            ElementId wallTypeNameParam = FindTypeNameParameter(doc, BuiltInCategory.OST_Walls);
            ElementId floorTypeNameParam = FindTypeNameParameter(doc, BuiltInCategory.OST_Floors);

            ParameterFilterElement wallFilter = GetOrCreateTypeNameFilter(
                doc, WallFilterName, BuiltInCategory.OST_Walls, wallTypeNameParam, wallTypeName, log);
            ParameterFilterElement floorFilter = GetOrCreateTypeNameFilter(
                doc, FloorFilterName, BuiltInCategory.OST_Floors, floorTypeNameParam, floorTypeName, log);

            ApplyFilterToView(view, wallFilter, ogs, log);
            ApplyFilterToView(view, floorFilter, ogs, log);
        }

        private static ParameterFilterElement GetOrCreateTypeNameFilter(
            Document doc, string filterName, BuiltInCategory cat, ElementId paramId, string typeName, StringBuilder log)
        {
            foreach (ParameterFilterElement existing in new FilteredElementCollector(doc).OfClass(typeof(ParameterFilterElement)).Cast<ParameterFilterElement>())
            {
                if (existing.Name == filterName)
                    return existing;
            }

            List<ElementId> cats = new List<ElementId> { new ElementId(cat) };
            ParameterFilterElement filter = ParameterFilterElement.Create(doc, filterName, cats);
            if (paramId != null && paramId != ElementId.InvalidElementId)
            {
#if REVIT2022
                FilterRule rule = ParameterFilterRuleFactory.CreateEqualsRule(paramId, typeName, false);
#else
                FilterRule rule = ParameterFilterRuleFactory.CreateEqualsRule(paramId, typeName);
#endif
                filter.SetElementFilter(new ElementParameterFilter(rule));
            }
            log.AppendLine("Created filter " + filterName);
            return filter;
        }

        private static void ApplyFilterToView(View view, ParameterFilterElement filter, OverrideGraphicSettings ogs, StringBuilder log)
        {
            if (filter == null)
                return;
            ICollection<ElementId> applied = view.GetFilters();
            bool has = false;
            foreach (ElementId id in applied)
            {
                if (id == filter.Id)
                {
                    has = true;
                    break;
                }
            }
            if (!has)
            {
                try
                {
                    view.AddFilter(filter.Id);
                }
                catch (Exception ex)
                {
                    log.AppendLine("Add filter failed: " + ex.Message);
                    return;
                }
            }
            view.SetFilterOverrides(filter.Id, ogs);
            view.SetFilterVisibility(filter.Id, true);
        }

        private static OverrideGraphicSettings BuildGreenOverride(Color green, FillPatternElement solid)
        {
            OverrideGraphicSettings ogs = new OverrideGraphicSettings();
            ogs.SetProjectionLineColor(green);
            ogs.SetCutLineColor(green);
            ogs.SetSurfaceForegroundPatternColor(green);
            ogs.SetCutForegroundPatternColor(green);
            ogs.SetSurfaceForegroundPatternVisible(true);
            ogs.SetCutForegroundPatternVisible(true);
            ogs.SetSurfaceTransparency(30);
            if (solid != null)
            {
                ogs.SetSurfaceForegroundPatternId(solid.Id);
                ogs.SetCutForegroundPatternId(solid.Id);
            }
            return ogs;
        }

        private static ElementId FindTypeNameParameter(Document doc, BuiltInCategory cat)
        {
            ICollection<ElementId> ids = ParameterFilterUtilities.GetFilterableParametersInCommon(
                doc, new List<ElementId> { new ElementId(cat) });
            foreach (ElementId id in ids)
            {
                string name = GetParameterName(doc, id);
                if (string.Equals(name, "Type Name", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "Type", StringComparison.OrdinalIgnoreCase))
                    return id;
            }

            ElementId fallback = new ElementId(BuiltInParameter.ALL_MODEL_TYPE_NAME);
            if (ids.Contains(fallback))
                return fallback;
            fallback = new ElementId(BuiltInParameter.SYMBOL_NAME_PARAM);
            if (ids.Contains(fallback))
                return fallback;
            foreach (ElementId id in ids)
            {
                string name = GetParameterName(doc, id);
                if (!string.IsNullOrEmpty(name) && name.IndexOf("Type Name", StringComparison.OrdinalIgnoreCase) >= 0)
                    return id;
            }
            return ElementId.InvalidElementId;
        }

        private static string GetParameterName(Document doc, ElementId id)
        {
            Element e = doc.GetElement(id);
            if (e != null)
                return e.Name;
            try
            {
#if REVIT2022
                int raw = id.IntegerValue;
#else
                long raw = id.Value;
#endif
                return LabelUtils.GetLabelFor((BuiltInParameter)raw);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static FillPatternElement FindSolidFill(Document doc)
        {
            foreach (FillPatternElement fp in new FilteredElementCollector(doc).OfClass(typeof(FillPatternElement)).Cast<FillPatternElement>())
            {
                FillPattern pattern = fp.GetFillPattern();
                if (pattern != null && pattern.IsSolidFill)
                    return fp;
            }
            return null;
        }

        private static Solid TryCreateSectionBoxSolid(View view)
        {
            View3D v3 = view as View3D;
            if (v3 == null || !v3.IsSectionBoxActive)
                return null;
            try
            {
                BoundingBoxXYZ bb = v3.GetSectionBox();
                Transform tf = bb.Transform;
                XYZ min = bb.Min;
                XYZ max = bb.Max;
                XYZ[] corners = new XYZ[]
                {
                    tf.OfPoint(new XYZ(min.X, min.Y, min.Z)),
                    tf.OfPoint(new XYZ(max.X, min.Y, min.Z)),
                    tf.OfPoint(new XYZ(max.X, max.Y, min.Z)),
                    tf.OfPoint(new XYZ(min.X, max.Y, min.Z))
                };
                CurveLoop loop = new CurveLoop();
                for (int i = 0; i < 4; i++)
                    loop.Append(Line.CreateBound(corners[i], corners[(i + 1) % 4]));
                XYZ zDir = tf.OfVector(XYZ.BasisZ);
                if (zDir.GetLength() < 1e-6)
                    return null;
                zDir = zDir.Normalize();
                double height = max.Z - min.Z;
                if (height < 1e-6)
                    return null;
                return GeometryCreationUtilities.CreateExtrusionGeometry(new List<CurveLoop> { loop }, zDir, height);
            }
            catch
            {
                return null;
            }
        }

        private static Level FindNearestLevel(Document doc, double z)
        {
            Level best = null;
            double bestDist = double.MaxValue;
            foreach (Level lv in new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>())
            {
                double d = Math.Abs(lv.Elevation - z);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = lv;
                }
            }
            return best;
        }

        private static Curve GetBottomHorizontalCurve(CurveLoop loop)
        {
            Curve result = null;
            double minZ = double.MaxValue;
            foreach (Curve curve in loop)
            {
                XYZ p1 = curve.GetEndPoint(0);
                XYZ p2 = curve.GetEndPoint(1);
                if (Math.Abs(p1.Z - p2.Z) > 0.02)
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

        private static double GetFaceHeight(PlanarFace face)
        {
            BoundingBoxUV bb = face.GetBoundingBox();
            XYZ a = face.Evaluate(bb.Min);
            XYZ b = face.Evaluate(bb.Max);
            XYZ c = face.Evaluate(new UV(bb.Min.U, bb.Max.V));
            XYZ d = face.Evaluate(new UV(bb.Max.U, bb.Min.V));
            double minZ = Math.Min(Math.Min(a.Z, b.Z), Math.Min(c.Z, d.Z));
            double maxZ = Math.Max(Math.Max(a.Z, b.Z), Math.Max(c.Z, d.Z));
            return maxZ - minZ;
        }

        private static double GetSolidMinZ(Solid solid)
        {
            double minZ = double.MaxValue;
            foreach (Edge edge in solid.Edges)
            {
                Curve c = edge.AsCurve();
                minZ = Math.Min(minZ, c.GetEndPoint(0).Z);
                minZ = Math.Min(minZ, c.GetEndPoint(1).Z);
            }
            return minZ;
        }

        private static void SetComment(Element e, string text)
        {
            Parameter p = e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
            if (p != null && !p.IsReadOnly)
                p.Set(text);
        }

        private static string Describe(Element e)
        {
            string cat = e.Category != null ? e.Category.Name : "?";
#if REVIT2022
            string id = e.Id.IntegerValue.ToString();
#else
            string id = e.Id.Value.ToString();
#endif
            return cat + " " + e.Name + " [" + id + "]";
        }

        private static List<Solid> GetSolids(Element element)
        {
            List<Solid> solids = new List<Solid>();
            if (element == null)
                return solids;
            Options opt = new Options();
            opt.DetailLevel = ViewDetailLevel.Fine;
            opt.ComputeReferences = false;
            opt.IncludeNonVisibleObjects = false;
            GeometryElement geo = element.get_Geometry(opt);
            if (geo == null)
                return solids;
            CollectSolids(geo, solids);
            return solids;
        }

        private static void CollectSolids(GeometryElement geoElement, List<Solid> solids)
        {
            foreach (GeometryObject geoObj in geoElement)
            {
                Solid solid = geoObj as Solid;
                if (solid != null && solid.Volume > 1e-6 && solid.Faces.Size > 0)
                {
                    solids.Add(solid);
                    continue;
                }
                GeometryInstance gi = geoObj as GeometryInstance;
                if (gi != null)
                {
                    GeometryElement inst = gi.GetInstanceGeometry();
                    if (inst != null)
                        CollectSolids(inst, solids);
                }
            }
        }

        private static Solid UnionAllSolids(List<Solid> solids)
        {
            if (solids == null || solids.Count == 0)
                return null;
            Solid result = solids[0];
            for (int i = 1; i < solids.Count; i++)
            {
                Solid next = TryBoolean(result, solids[i], BooleanOperationsType.Union);
                if (next != null)
                    result = next;
            }
            return result;
        }

        private static Solid TryBoolean(Solid a, Solid b, BooleanOperationsType op)
        {
            if (a == null || b == null)
                return null;
            try
            {
                Solid s = BooleanOperationsUtils.ExecuteBooleanOperation(a, b, op);
                if (s != null && s.Volume > 1e-6)
                    return s;
            }
            catch
            {
            }
            return null;
        }
    }

    internal class FormworkFailuresPreprocessor : IFailuresPreprocessor
    {
        public FailureProcessingResult PreprocessFailures(FailuresAccessor a)
        {
            IList<FailureMessageAccessor> fails = a.GetFailureMessages();
            foreach (FailureMessageAccessor f in fails)
            {
                if (f.GetSeverity() == FailureSeverity.Warning)
                    a.DeleteWarning(f);
            }
            return FailureProcessingResult.Continue;
        }
    }
}
