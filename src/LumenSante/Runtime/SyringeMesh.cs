using System;
using System.IO;
using GTA.Native;
using V = GTA.Math.Vector3;
using Q = GTA.Math.Quaternion;

namespace LumenSante.Runtime
{
    // Same five source islands as the two YDRs, with diffuse colours baked per face.
    internal sealed class SyringeMesh
    {
        struct Face
        {
            public int A,B,C,R,G,Blue,Alpha;
        }

        sealed class Part
        {
            public bool Moving;
            public V[] Points, World;
            public Face[] Faces;
        }

        readonly Part[] parts=new Part[5];

        internal SyringeMesh(Q rotation)
        {
            using(var input=new BinaryReader(typeof(SyringeMesh).Assembly.GetManifestResourceStream("Syringe.mesh")))
            {
                for(int i=0;i<parts.Length;i++)
                {
                    var p=parts[i]=new Part { Moving=input.ReadBoolean() };
                    int count=input.ReadUInt16();
                    p.Points=new V[count];
                    p.World=new V[count];
                    p.Faces=new Face[input.ReadUInt16()];
                    for(int j=0;j<count;j++)
                        p.Points[j]=rotation*new V(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    for(int j=0;j<p.Faces.Length;j++)
                        p.Faces[j]=new Face {
                            A=input.ReadUInt16(), B=input.ReadUInt16(), C=input.ReadUInt16(),
                            R=input.ReadByte(), G=input.ReadByte(), Blue=input.ReadByte(), Alpha=input.ReadByte()
                        };
                }
            }
        }

        internal void Draw(V origin,V displacement,V eye)
        {
            foreach(var p in parts)
            {
                var basePoint=p.Moving ? origin+displacement : origin;
                for(int i=0;i<p.Points.Length;i++) p.World[i]=basePoint+p.Points[i];
                foreach(var f in p.Faces)
                {
                    var a=p.World[f.A];
                    var b=p.World[f.B];
                    var c=p.World[f.C];
                    var normal=V.Cross(p.Points[f.B]-p.Points[f.A],p.Points[f.C]-p.Points[f.A]);
                    if(V.Dot(normal,eye-a)<=0) continue;
                    float shade=1f+.28f*normal.Z/Math.Max(1e-10f,normal.Length());
                    Function.Call(Hash.DRAW_POLY,a.X,a.Y,a.Z,b.X,b.Y,b.Z,c.X,c.Y,c.Z,
                        (int)(f.R*shade),(int)(f.G*shade),(int)(f.Blue*shade),f.Alpha);
                }
            }
        }
    }
}
