using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfControlLibrary202506.Commands
{
    internal class DatumPlaneSpecsInView
    {
        public bool StartBubble { get; }
        public bool EndBubble { get; }
        public DatumPlane SelectedDatumPlane { get; }
        public ElementId DatumPlaneId { get; }
        public IList<Curve> ListCurve { get; }
        public Leader LeaderStart { get; }
        public Leader LeaderEnd { get; }

        public DatumPlaneSpecsInView(DatumPlane datumPlane, View view)
        {
            DatumPlaneId = datumPlane.Id;
            ListCurve = datumPlane.GetCurvesInView(DatumExtentType.ViewSpecific, view);
            SelectedDatumPlane = datumPlane;
            StartBubble = datumPlane.IsBubbleVisibleInView(DatumEnds.End0, view);
            EndBubble = datumPlane.IsBubbleVisibleInView(DatumEnds.End1, view);
            LeaderStart = datumPlane.GetLeader(DatumEnds.End0, view);
            LeaderEnd = datumPlane.GetLeader(DatumEnds.End1, view);
        }
    }
}
