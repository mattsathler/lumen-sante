using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace LumenSante.Persistence
{
    internal sealed class Residence
    {
        public string Name { get; set; }
        public float[] Door { get; set; }
        public string InteriorId { get; set; }
        public string Photo { get; set; }
    }

    internal sealed class InteriorLayout
    {
        public string Id { get; set; }
        public float[] Entry { get; set; }
        // Version 1 catalogs already installed in the game have only the door position.
        internal bool IsPreviewLayout => Id=="high" || Id=="stilt";
        internal float[] Probe => IsPreviewLayout ? ResidencePreview.Probe(Id) :
            Id == "mid" ? new[] { 347.2686f, -999.2955f, -99.19622f } :
            Id == "low" ? new[] { 261.4586f, -998.8196f, -99.00863f } : Entry;
        public float[] Bed { get; set; }
        public float[] Exit { get; set; }
        public float[] Shower { get; set; }
        internal float[] ExitPoint => Exit ?? Entry;

        // Keep custom layouts intact when loading the original release with a new DLL.
        internal void UpgradeBed()
        {
            if (Id == "low" && Bed.SequenceEqual(new[] {262.9f, -1002.7f, -99f, 90f}))
                Bed = new[] {262.55f, -1004.15f, -99.01f, 90f};
            if (Id == "mid" && Bed.SequenceEqual(new[] {349.3f, -993.6f, -99.2f, 90f}))
                Bed = new[] {349.65f, -996.95f, -99.196f, 90f};
        }

        internal bool NearBed(float x, float y, float z) => NearBed(Bed,x,y,z);
        internal static bool NearBed(float[] bed,float x, float y, float z)
        {
            if (bed==null) return false;
            float dx = x - bed[0], dy = y - bed[1];
            return Math.Abs(z - bed[2]) < 1.1f && dx * dx + dy * dy <= 1.85f * 1.85f;
        }

        internal bool Contains(CharacterLocation point)
        {
            if (IsPreviewLayout) return ResidencePreview.Contains(Id,point);
            float dx=point.X-Entry[0], dy=point.Y-Entry[1];
            return Math.Abs(point.Z-Entry[2])<4f && dx*dx+dy*dy<20f*20f;
        }
    }

    internal sealed class EstateOffer
    {
        public string Id { get; set; }
        public string Region { get; set; }
        public string Description { get; set; }
        public string Type { get; set; }
        public int Price { get; set; }
        public bool Published { get; set; }
        public Residence Home { get; set; }
        internal InteriorLayout Layout;
        internal string ImagePath;
    }

    internal sealed class EstateCatalog
    {
        public int Version { get; set; }
        public InteriorLayout[] Layouts { get; set; }
        public EstateOffer[] Offers { get; set; }

        static bool Point(float[] p) => p?.Length == 4 && p.All(n => Math.Abs(n) < 15000) && p[3] >= 0 && p[3] <= 360;
        static bool Text(string s) => !string.IsNullOrWhiteSpace(s) && s.Length <= 80 && !s.Contains("~") && !s.Any(char.IsControl);
        static bool Key(string s) => Text(s) && s.Length <= 48 && s.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_');
        static void Require(bool ok)
        {
            if (!ok) throw new InvalidDataException("Invalid residence, layout or offer.");
        }

        internal static EstateCatalog Load(string root)
        {
            var catalog = new JavaScriptSerializer().Deserialize<EstateCatalog>(File.ReadAllText(Path.Combine(root, "catalog.json")));
            Require(catalog?.Version == 1 && catalog.Layouts?.Length > 0 && catalog.Offers != null);
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in catalog.Layouts)
            {
                Require(l != null && Key(l.Id) && ids.Add(l.Id) && Point(l.Entry));
                if (l.IsPreviewLayout) Require(ResidencePreview.Valid(l));
                else Require(Point(l.Bed) && l.Exit==null && l.Shower==null);
                l.UpgradeBed();
            }
            foreach (var id in new[]{"high","stilt"})
                if (!ids.Contains(id)) catalog.Layouts=catalog.Layouts.Concat(new[]{ResidencePreview.Default(id)}).ToArray();
            ids.Clear();
            foreach (var o in catalog.Offers)
            {
                Require(o != null && Key(o.Id) && ids.Add(o.Id) && o.Price >= 2 && Text(o.Region) && Text(o.Description) && Text(o.Type));
                o.Layout = catalog.Resolve(o.Home);
                if (o.Published && o.Layout.IsPreviewLayout)
                    Require(o.Layout.Exit!=null && o.Layout.Bed!=null && o.Layout.Shower!=null && o.Home.Photo!=null);
                if (o.Home.Photo != null) o.ImagePath = Photo(root, o.Id, o.Home.Photo);
            }
            return catalog;
        }

        InteriorLayout Resolve(Residence h)
        {
            Require(h != null && Text(h.Name) && Point(h.Door));
            return Layouts.Single(l => l.Id == h.InteriorId);
        }

        static string Photo(string root, string id, string relative)
        {
            Require(Key(id) && relative == "facades/" + id + ".png");
            string path = Path.Combine(root, relative);
            using (var image = Image.FromFile(path))
                Require(image.RawFormat.Guid == ImageFormat.Png.Guid && image.Width >= 32 && image.Height >= 32);
            return path;
        }

        internal sealed class Package
        {
            public int Version { get; set; }
            public string Id { get; set; }
            public Residence Home { get; set; }
        }

        internal Package ReadPackage(string folder)
        {
            var p = new JavaScriptSerializer().Deserialize<Package>(File.ReadAllText(Path.Combine(folder, "home.json")));
            Require(p?.Version == 1);
            Resolve(p.Home);
            Photo(folder, p.Id, p.Home.Photo);
            return p;
        }

        internal string Export(string root, Residence home, Bitmap image)
        {
            Resolve(home);
            string id = Guid.NewGuid().ToString("N");
            string stage = Path.Combine(root, "." + id);
            string target = Path.Combine(root, id);
            home.Photo = "facades/" + id + ".png";
            try
            {
                Directory.CreateDirectory(Path.Combine(stage, "facades"));
                image.Save(Path.Combine(stage, home.Photo), ImageFormat.Png);
                File.WriteAllText(Path.Combine(stage, "home.json"), new JavaScriptSerializer().Serialize(
                    new Package { Version = 1, Id = id, Home = home }));
                ReadPackage(stage);
                Directory.Move(stage, target);
                return target;
            }
            finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
        }
    }

    // The newest purchase or sale in the same atomic wallet document determines title.
    internal enum EstateMarker { Hidden, ForSale, Owned }

    internal sealed class EstateService
    {
        readonly DoctorWalletStore bank;
        readonly Func<string, bool> current;
        internal readonly EstateCatalog Catalog;
        WalletReadSnapshot snapshot;
        readonly Dictionary<string, WalletHistoryEntry> titles = new Dictionary<string, WalletHistoryEntry>();
        internal EstateOffer Visit { get; private set; }
        // Legacy sessions contain only coordinates. Several homes share the same room.
        internal CharacterLocation Exterior(string doctor, CharacterLocation point)
        {
            if (point==null || !point.IsValid) return null;
            var home=Visit;
            if (home==null || !home.Layout.Contains(point))
            {
                var matches=Catalog.Offers.Where(o=>o.Layout.Contains(point)).ToArray();
                if (matches.Length==0) return null;
                if (!string.IsNullOrEmpty(doctor))
                    home=matches.Where(o=>Owned(doctor,o)!=null)
                        .OrderByDescending(o=>Main(doctor,o)).ThenByDescending(o=>Owned(doctor,o).Sequence).FirstOrDefault();
                else home=null;
                // Even without a title, a public street is safer than an unloaded room.
                home=home ?? matches[0];
            }
            var door=home.Home.Door;
            return new CharacterLocation { X=door[0], Y=door[1], Z=door[2], Heading=door[3] };
        }
        internal void Leave() => Visit = null;
        internal bool Enter(string doctor, EstateOffer offer)
        {
            if (Visit != null || !Active(doctor) || !Catalog.Offers.Contains(offer) || Owned(doctor, offer) == null) return false;
            Visit = offer;
            return true;
        }
        internal EstateService(EstateCatalog catalog, DoctorWalletStore wallet, Func<string, bool> active)
        { Catalog = catalog; bank = wallet; current = active; }

        internal bool Active(string id) => id != null && current(id) && bank.ReadSnapshot(id).Available;
        internal EstateMarker Marker(string id, EstateOffer offer)
        {
            if (!Active(id)) return EstateMarker.Hidden;
            if (Owned(id,offer)!=null) return EstateMarker.Owned;
            return offer.Published ? EstateMarker.ForSale : EstateMarker.Hidden;
        }
        internal WalletHistoryEntry Owned(string id, EstateOffer o)
        {
            var next = bank.ReadSnapshot(id);
            if (!ReferenceEquals(snapshot, next))
            {
                titles.Clear();
                foreach (var e in next.Entries)
                {
                    if (!e.Origin.StartsWith("estate/", StringComparison.Ordinal)) continue;
                    string key = e.Origin.Substring(7);
                    if (!titles.ContainsKey(key)) titles.Add(key,e);
                }
                snapshot = next;
            }
            return titles.TryGetValue(o.Id, out var last) && last.Amount < 0 ? last : null;
        }
        internal bool Main(string id, EstateOffer o) => bank.Primary(id) is string key && Owned(id, o)?.Id == key;
        internal static int Value(WalletHistoryEntry purchase) => (int)(-(long)purchase.Amount * 4 / 5);
        internal bool Mark(string id, EstateOffer o)
        {
            if (!Active(id) || Owned(id, o) == null) return false;
            return bank.MarkHome(id, Main(id, o) ? null : Owned(id, o).Id);
        }

        internal bool Trade(string id, EstateOffer o, WalletHistoryEntry purchase, string token)
        {
            if (!Active(id) || !Catalog.Offers.Contains(o) || Visit == o || !Guid.TryParseExact(token, "N", out _)) return false;
            var owned = Owned(id, o);
            if (owned?.Id != purchase?.Id) return false;
            string origin = "estate/" + o.Id;
            string command = "estate/" + id + "/" + token;
            return owned == null
                ? o.Published && bank.TryDebit(id, o.Price, "Buy " + o.Home.Name, origin, command)
                : bank.TryCredit(id, Value(owned), "Sell " + o.Home.Name, origin, command);
        }
    }
}
