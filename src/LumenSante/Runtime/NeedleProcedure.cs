using System;

namespace LumenSante.Runtime
{
    internal sealed class NeedleProcedure
    {
        internal enum Step { Find, Insert, Aspirate, Remove, Done }
        internal Step Current { get; private set; }
        internal const float Stroke=.055f;
        const float SnapRadius=.010f;
        const float Limit=.013f;
        internal float Depth { get; private set; }
        internal float Extension { get; private set; }
        internal float Fill => Extension/Stroke;

        internal void Locate(float distance)
        {
            if(Current==Step.Find && distance<=SnapRadius) Current=Step.Insert;
        }

        internal void Pull(float outward)
        {
            if(Current!=Step.Aspirate) return;
            Extension=Math.Max(0,Math.Min(Stroke,Extension+outward));
            if(Extension==Stroke) Current=Step.Remove;
        }

        internal void Drag(float inward)
        {
            if(Current==Step.Insert)
            {
                Depth=Math.Max(0,Math.Min(Limit,Depth+inward));
                if(Depth==Limit) Current=Step.Aspirate;
            }
            else if(Current==Step.Remove)
            {
                Depth=Math.Max(-.035f,Math.Min(Limit,Depth+inward));
                if(Depth<=-.035f) Current=Step.Done;
            }
        }
    }
}
