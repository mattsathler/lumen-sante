using System;
using System.Linq;

namespace LumenSante.Apps
{
    // Only publish committed work. Opening the phone must never advance the clinical ledger.
    internal sealed class LshpShift
    {
        internal readonly string Owner, Rank;
        internal readonly int Points, Goal;
        internal readonly DateTime? End;
        internal readonly ClinicalBoardTask[] Tasks;

        internal LshpShift(ClinicalCareer career, DutyBook book)
        {
            Owner = career.Owner;
            Rank = ClinicalCareer.Titles[career.Rank];
            Points = career.Points;
            Goal = Math.Max(ClinicalCareer.ScoreGoal, career.PeakPoints);
            if (!career.Extra && !career.RegularPoints.HasValue)
                End = book.Days.First(day => day.In == career.Started).End;
            Tasks = career.Board().Select(task => task.Copy()).ToArray();
        }

        internal static string TaskName(ClinicalBoardTask task)
        {
            switch (task.Kind)
            {
                case "collect": return "Collect blood";
                case "xray": return "X-ray";
                case "mri": return "MRI";
                case "treat": return "Treat a patient";
                default: return task.Title;
            }
        }
    }
}
