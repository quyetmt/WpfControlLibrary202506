using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfControlLibrary202506.Commands
{
    internal class LevelSpecsInView
    {
        public bool StartBubble { get; }
        public bool EndBubble { get; }
        public Level SelectedLevel { get; }
        public ElementId LevelId { get; }
        public IList<Curve> ListCurve { get; }
        public Leader LeaderStart { get; }
        public Leader LeaderEnd { get; }

        public LevelSpecsInView(Level level, View view)
        {
            LevelId = level.Id;
            ListCurve = level.GetCurvesInView(DatumExtentType.ViewSpecific, view);
            SelectedLevel = level;
            StartBubble = level.IsBubbleVisibleInView(DatumEnds.End0, view);
            EndBubble = level.IsBubbleVisibleInView(DatumEnds.End1, view);
            LeaderStart = level.GetLeader(DatumEnds.End0, view);
            LeaderEnd = level.GetLeader(DatumEnds.End1, view);
        }
    }
}
