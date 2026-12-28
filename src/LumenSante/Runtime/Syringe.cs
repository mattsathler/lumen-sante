using System;
using GTA;
using GTA.Native;
using GTA.UI;
using V = GTA.Math.Vector3;
using P = System.Numerics.Vector2;

namespace LumenSante.Runtime
{
    internal sealed class Syringe
    {
        readonly NeedleProcedure procedure=new NeedleProcedure();
        readonly V planeRight, planeUp, normal, focus, axis;
        V right, up, eye, look, tip, target;
        readonly float initialYaw;
        float yaw, pitch=Pitch, x=-.055f, y=-.028f;
        P previous;
        bool held, dragging, orbiting;
        internal readonly V InitialTarget;
        readonly Prop body, piston;
        // Source mesh stations in metres. Both YDRs share the same origin.
        const float Pivot=.132324219f, Length=Pivot+.067871094f;
        // The extreme vertex of the bevel sits off the shaft's centre line.
        static readonly V NeedleTip=new V(-.0009765625f,0,-Pivot);
        const float SealRim=-.04638672f, SealNose=-.05029297f;
        readonly SyringeMesh embedded;
        V origin;
        readonly GTA.Math.Quaternion rotation;
        internal bool Complete => procedure.Current==NeedleProcedure.Step.Done;

        internal const float Pitch=46f, Fov=44f, Range=.47f;
        internal static readonly float CosPitch=(float)Math.Cos(Pitch*Math.PI/180);
        internal static readonly float SinPitch=(float)Math.Sin(Pitch*Math.PI/180);
        static readonly float ViewHeight=2f*(float)Math.Tan(Fov*Math.PI/360);

        internal Syringe(V right,V front,V elbow,V eye,Prop body,Prop piston,V outward)
        {
            this.eye=eye;
            look=front*CosPitch-V.WorldUp*SinPitch;
            this.right=right;
            up=V.Cross(right,look);
            InitialTarget=target=elbow;
            planeRight=right;
            planeUp=up;
            normal=look;
            focus=eye+look*Range;
            initialYaw=(float)Math.Atan2(-front.X,front.Y);
            this.body=body;
            this.piston=piston;
            // Keep the barrel on the exposed side even after full insertion.
            var tangent=right*(-.80f)-up*.43f-look*.46f;
            tangent-=outward*V.Dot(tangent,outward);
            axis=tangent+outward*.72f;
            axis.Normalize();
            var hinge=V.Cross(V.WorldUp,axis);
            hinge.Normalize();
            rotation=GTA.Math.Quaternion.RotationAxis(hinge,(float)Math.Acos(axis.Z));
            if(body==null) embedded=new SyringeMesh(rotation);
        }

        internal void Align(V elbow)
        {
            target=elbow;
            Place();
        }

        void Place()
        {
            tip=procedure.Current==NeedleProcedure.Step.Find
                ? target+planeRight*x+planeUp*y
                : target-axis*procedure.Depth;
            origin=tip-rotation*NeedleTip;
            if(embedded!=null) return;
            body.Quaternion=rotation;
            body.PositionNoOffset=origin;
            piston.Quaternion=rotation;
            piston.PositionNoOffset=body.GetOffsetPosition(V.WorldUp*procedure.Extension);
        }

        static float Clamp(float n,float min,float max)=>Math.Max(min,Math.Min(n,max));
        static float Input(Control c)=>Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)c);
        static bool Pressed(Control c)=>Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,0,(int)c);

        void Orbit(int camera,P delta)
        {
            yaw=Clamp(yaw-delta.X*2.7f,-.82f,.82f);
            pitch=Clamp(pitch+delta.Y*85f,30f,72f);
            double a=initialYaw+yaw, p=pitch*Math.PI/180;
            right=new V((float)Math.Cos(a),(float)Math.Sin(a),0);
            look=V.Cross(V.WorldUp,right)*(float)Math.Cos(p)-V.WorldUp*(float)Math.Sin(p);
            up=V.Cross(right,look);
            eye=focus-look*Range;
            Function.Call(Hash.SET_CAM_COORD,camera,eye.X,eye.Y,eye.Z);
            Function.Call(Hash.SET_CAM_ROT,camera,-pitch,0f,(float)(a*180/Math.PI),2);
        }

        V Ray(P cursor)
        {
            var size=Screen.Resolution;
            return look+(right*((cursor.X-.5f)*size.Width/size.Height)+up*(.5f-cursor.Y))*ViewHeight;
        }

        float Disc => Length+procedure.Extension;

        bool Hit(V ray)
        {
            ray.Normalize();
            var offset=tip-eye;
            if(procedure.Current==NeedleProcedure.Step.Aspirate)
            {
                var end=origin+axis*(Disc-Pivot)-eye;
                return V.Dot(end,ray)>0 && V.Cross(end,ray).LengthSquared()<=.017f*.017f;
            }
            var across=axis-ray*V.Dot(axis,ray);
            float t=Clamp(-V.Dot(offset,across)/Math.Max(.0001f,across.LengthSquared()),0,Disc);
            return V.Dot(offset,ray)>0 && V.Cross(offset+axis*t,ray).LengthSquared()<.017f*.017f;
        }

        // Intersect the cursor with the original movement plane even after orbiting.
        V OnPlane(V ray) => eye+ray*(V.Dot(target-eye,normal)/V.Dot(ray,normal));

        float Along(V ray)
        {
            ray.Normalize();
            var across=axis-ray*V.Dot(axis,ray);
            return V.Dot(eye-tip,across)/Math.Max(.01f,across.LengthSquared());
        }

        internal void Update(int camera,string name)
        {
            Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
            var step=procedure.Current;
            string help=step==NeedleProcedure.Step.Find ? "Use the needle to locate "+name+"'s vein." :
                step==NeedleProcedure.Step.Aspirate ? "Pull the plunger to collect the sample." :
                step==NeedleProcedure.Step.Insert ? "Insert the needle into the vein." : "Remove the needle.";
            Screen.ShowHelpTextThisFrame(help);
            var mouse=new P(Input(Control.CursorX),Input(Control.CursorY));
            var old=previous;
            previous=mouse;
            bool down=Pressed(Control.CursorAccept) || Pressed(Control.Attack);
            bool orbit=Pressed(Control.Aim) || Pressed(Control.CursorCancel);
            if(orbit && orbiting && mouse!=old) Orbit(camera,mouse-old);
            orbiting=orbit;
            if(orbit || !down)
            {
                dragging=false;
                held=down;
                return;
            }
            if(!held)
            {
                held=true;
                dragging=Hit(Ray(mouse));
                return;
            }
            if(!dragging || old==mouse) return;
            if(step==NeedleProcedure.Step.Find)
            {
                var currentRay=Ray(mouse);
                var previousRay=Ray(old);
                if(V.Dot(currentRay,normal)<.12f || V.Dot(previousRay,normal)<.12f) return;
                var delta=OnPlane(currentRay)-OnPlane(previousRay);
                x=Clamp(x+V.Dot(delta,planeRight),-.11f,.10f);
                y=Clamp(y+V.Dot(delta,planeUp),-.07f,.10f);
                procedure.Locate((float)Math.Sqrt(x*x+y*y));
            }
            else
            {
                float inward=Clamp(Along(Ray(old))-Along(Ray(mouse)),-.009f,.009f);
                if(step==NeedleProcedure.Step.Aspirate) procedure.Pull(-inward);
                else procedure.Drag(inward);
            }
            if(step!=procedure.Current) dragging=false;
            Place();
        }

        internal void Render()
        {
            if(procedure.Extension>0) DrawBlood();
            embedded?.Draw(origin,axis*procedure.Extension,eye);
        }

        void DrawBlood()
        {
            // Match the barrel frame and the conical rubber face of the moving piston.
            V forward=axis, radial=rotation*V.WorldEast;
            V front=origin+axis*(-.06445f);
            V rim=origin+axis*(SealRim+procedure.Extension);
            if(embedded==null)
            {
                forward=body.UpVector;
                radial=body.RightVector;
                front=body.GetOffsetPosition(V.WorldUp*(-.06445f));
                rim=piston.GetOffsetPosition(V.WorldUp*SealRim);
            }
            var nose=rim+forward*(SealNose-SealRim);
            var tangent=V.Cross(forward,radial);
            // Enter from the nozzle; keep the surface inside the 8.3 mm inner wall.
            float radius=.00715f*Math.Min(1f,procedure.Extension/.003f);
            var last=radial*radius;
            const int sides=24;
            for(int i=1;i<=sides;i++)
            {
                double angle=i*2*Math.PI/sides;
                var next=(radial*(float)Math.Cos(angle)+tangent*(float)Math.Sin(angle))*radius;
                float light=.78f+.2f*(float)Math.Cos(angle);
                void Face(V p,V q,V r) => Function.Call(Hash.DRAW_POLY,p.X,p.Y,p.Z,q.X,q.Y,q.Z,r.X,r.Y,r.Z,
                    (int)(126*light),(int)(14*light),(int)(26*light),255);
                Face(front+last,front+next,rim+next);
                Face(front+last,rim+next,rim+last);
                Face(front,front+next,front+last);
                Face(nose,rim+last,rim+next);
                last=next;
            }
        }
    }
}
