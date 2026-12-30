using System;

namespace LumenSante.Runtime
{
    internal static class ShowerSequence
    {
        internal static bool Finished(int elapsed,bool finish,bool calibrating=false) =>
            finish || (!calibrating && elapsed>=12000);

        internal static float NozzleOffset(string layout) => layout=="high" || layout=="stilt" ? 0f : layout=="mid" ? .08f : .35f;

        // Use the exported center, not the transient ped position during the animation.
        internal static (float X,float Y) ActorOffset(string layout,float idleX,float idleY) =>
            layout=="mid" ? (346.81280f-idleX,-995.57480f-idleY)
                          : (254.54950f-idleX,-1000.74000f-idleY);

        internal const float CameraHeight=.60f;
        internal static float WashFov(float distance)
        {
            // Frame the head and shoulders, with the optical axis level behind the actor.
            float degrees=(float)(2*Math.Atan2(.34f,distance)*180/Math.PI);
            return Math.Max(12f,Math.Min(50f,degrees));
        }

        // In the mid bathroom the opening faces north, while the door pivot faces west.
        internal static float ActorHeading(string layout,float heading) => layout=="mid" ? heading-90f : heading;

        internal static (float X,float Y) RotateAroundTray(string layout,float x,float y,float cx,float cy)
        {
            float angle=ActorHeading(layout,0f)*(float)Math.PI/180f;
            float cos=(float)Math.Cos(angle), sin=(float)Math.Sin(angle);
            return (cx+(x-cx)*cos-(y-cy)*sin,cy+(x-cx)*sin+(y-cy)*cos);
        }

        // Standing ped height on the raised shower tray, independent of the door pivot.
        internal static float HeightCorrection(string layout, float idleZ)
        {
            float standingZ=layout=="mid" ? -99.08958f : -99.01f;
            float correction=standingZ-idleZ;
            if (Math.Abs(correction)>1.6f) throw new InvalidOperationException("Unexpected shower height");
            return correction;
        }

        internal static bool InReach(float dx,float dy,float dz) =>
            dx*dx+dy*dy<=1.65f*1.65f && Math.Abs(dz)<=1.5f;
    }
}
