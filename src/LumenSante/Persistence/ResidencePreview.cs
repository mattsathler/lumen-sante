using System;
using System.IO;
using System.Web.Script.Serialization;

namespace LumenSante.Persistence
{
    // Each home has its own measurements. The street belongs to one visit.
    internal sealed class ResidencePreview
    {
        internal static float[] Probe(string id) => id=="stilt" ? new[]{-169.286f,486.4938f,137.4436f,0f} : new[]{-35.31277f,-580.4199f,88.71221f,0f};
        internal static InteriorLayout Default(string id) => new InteriorLayout {Id=id,Entry=Probe(id)};
        internal enum Point { Entry, Exit, Bed, Shower }
        readonly string path;
        readonly Action<string> log;
        readonly InteriorLayout defaults;
        internal InteriorLayout Layout { get; private set; }
        internal EstateOffer Visit { get; private set; }
        string owner;

        static bool ValidPoint(string id,float[] p)
        {
            var origin=Probe(id);
            return p?.Length==4 && Math.Abs(p[0]-origin[0])<35f && Math.Abs(p[1]-origin[1])<35f &&
                Math.Abs(p[2]-origin[2])<(id=="stilt" ? 12f : 7f) && p[3]>=0 && p[3]<=360;
        }
        internal static bool Valid(InteriorLayout l) => l!=null && l.IsPreviewLayout && ValidPoint(l.Id,l.Entry) &&
            (l.Exit==null || ValidPoint(l.Id,l.Exit)) && (l.Bed==null || ValidPoint(l.Id,l.Bed)) &&
            (l.Shower==null || ValidPoint(l.Id,l.Shower));

        internal static bool NearShower(InteriorLayout layout,float x,float y,float z)
        {
            var p=layout.Shower;
            if (p==null || Math.Abs(p[2]-z)>1f) return false;
            float dx=x-p[0],dy=y-p[1];
            return dx*dx+dy*dy<=1.65f*1.65f;
        }

        internal ResidencePreview(string root, InteriorLayout layout, Action<string> log)
        {
            if (!Valid(layout)) throw new ArgumentException("Invalid preview layout.");
            path=Path.Combine(root,"real-estate",layout.Id=="stilt" ? "wild-oats.json" : "high-apartment.json");
            this.log=log;
            Layout=defaults=layout;
            if (!File.Exists(path)) return;
            try
            {
                var saved=new JavaScriptSerializer().Deserialize<InteriorLayout>(File.ReadAllText(path));
                if (!Valid(saved) || saved.Id!=layout.Id) throw new InvalidDataException("Invalid apartment points.");
                // Ignore the pilot's incorrect arrival without discarding other measurements.
                if (layout.Id=="high" && Math.Abs(saved.Entry[0]+18.3686638f)<.01f && Math.Abs(saved.Entry[1]+591.1746f)<.01f &&
                    Math.Abs(saved.Entry[2]-90.11483f)<.01f && Math.Abs(saved.Entry[3]-157.48494f)<.01f)
                    saved.Entry=defaults.Entry;
                Layout=saved;
            }
            catch(Exception e) { log("Using default preview points for "+layout.Id+": "+e.Message); }
        }

        internal void Record(Point point,float[] position)
        {
            var next=new InteriorLayout {Id=Layout.Id,Entry=Layout.Entry,Exit=Layout.Exit,Bed=Layout.Bed,Shower=Layout.Shower};
            switch(point)
            {
                case Point.Entry: next.Entry=position; break;
                case Point.Exit: next.Exit=position; break;
                case Point.Bed: next.Bed=position; break;
                case Point.Shower: next.Shower=position; break;
                default: throw new ArgumentOutOfRangeException(nameof(point));
            }
            if (!ValidPoint(Layout.Id,position) || !Valid(next)) throw new InvalidDataException("Point outside the apartment.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+".tmp";
            File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(next));
            if (File.Exists(path)) File.Replace(tmp,path,null);
            else File.Move(tmp,path);
            SetLayout(next);
            log(Layout.Id+" preview "+point+" recorded: "+new JavaScriptSerializer().Serialize(position));
        }

        internal void Reset()
        {
            File.Delete(path);
            SetLayout(defaults);
        }

        void SetLayout(InteriorLayout layout)
        {
            Layout=layout;
            if (Visit!=null) Visit.Layout=layout;
        }

        internal bool Begin(string doctor, float[] street)
        {
            if (Visit!=null || string.IsNullOrWhiteSpace(doctor) || street?.Length!=4) return false;
            owner=doctor;
            Visit=new EstateOffer { Id="preview-"+Layout.Id, Layout=Layout,
                Home=new Residence {Name=Layout.Id=="stilt" ? "3655 Wild Oats Drive" : "4 Integrity Way, Apt 30",InteriorId=Layout.Id,Door=(float[])street.Clone()} };
            return true;
        }

        internal static bool Contains(string id,CharacterLocation position)
        {
            if (id=="stilt")
            {
                // CH2_05E is at street level. Transform to the house's local axes
                // and stop short of the porch so outdoor saves stay outdoors.
                float dx=position.X+166.432373f, dy=position.Y-481.537048f;
                float x=.981627f*dx+.190809f*dy, y=-.190809f*dx+.981627f*dy;
                return x>=-10.1f && x<=5.2f && y>=-3.5f && y<=20f &&
                    position.Z>=128.95f && position.Z<=139.99f;
            }
            var probe=Probe(id);
            return Math.Abs(position.X-probe[0])<=40f && Math.Abs(position.Y-probe[1])<=40f &&
                Math.Abs(position.Z-probe[2])<=9f;
        }

        internal CharacterLocation Exterior(string doctor, CharacterLocation position)
        {
            if (Visit==null || doctor!=owner || position==null || !Contains(Layout.Id,position)) return null;
            var d=Visit.Home.Door;
            return new CharacterLocation { X=d[0],Y=d[1],Z=d[2],Heading=d[3] };
        }

        internal void End() { Visit=null; owner=null; }
    }
}
