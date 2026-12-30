using System;
using System.Drawing;
using System.IO;
using System.Linq;
using LumenSante.Apps;
using LumenSante.Interface;
using LumenSante.Persistence;
using LumenSante.Runtime;

internal static partial class Program
{
    static void EstateChecks()
    {
        Assert(ResidencePrivacy.CanRemove(47362,47362,47362,true,false,false),
            "residential privacy allows ambient guests in the loaded apartment");
        Assert(!ResidencePrivacy.CanRemove(0,0,0,true,false,false) &&
            !ResidencePrivacy.CanRemove(47362,0,47362,true,false,false) &&
            !ResidencePrivacy.CanRemove(47362,47362,0,true,false,false) &&
            !ResidencePrivacy.CanRemove(47362,47362,47363,true,false,false),
            "residential privacy excludes streets, transitions and adjacent interiors");
        Assert(!ResidencePrivacy.CanRemove(47362,47362,47362,true,true,false) &&
            !ResidencePrivacy.CanRemove(47362,47362,47362,true,false,true) &&
            !ResidencePrivacy.CanRemove(47362,47362,47362,false,false,false),
            "residential privacy protects players, scripted guests and nonambient populations");
        const float paletoIdle=-96.80117f-1.25f;
        Assert(Math.Abs(347.0002f+ShowerSequence.NozzleOffset("mid")-347.0802f)<.001f &&
            ShowerSequence.NozzleOffset("low")==.35f, "Paleto water moves off the rail without changing the starter shower");
        foreach (float depth in new[]{1.2f,1.35f,1.61f,2f})
        {
            double visibleHeight=2*depth*Math.Tan(ShowerSequence.WashFov(depth)*Math.PI/360);
            Assert(Math.Abs(visibleHeight-.68)<.001 && ShowerSequence.CameraHeight-visibleHeight/2>.25,
                "shower camera maintains head and shoulder framing at depth "+depth);
        }
        var pivot=ShowerSequence.RotateAroundTray("mid",346.5368f,-995.3657f,347.0002f,-994.8537f);
        foreach (var idle in new[]{(X:347.0002f,Y:-994.8537f),(X:346.73745f,Y:-994.88596f)})
        {
            var shift=ShowerSequence.ActorOffset("mid",idle.X,idle.Y);
            Assert(Math.Abs(idle.X+shift.X-346.81280f)<.001f && Math.Abs(idle.Y+shift.Y+995.57480f)<.001f,
                "both Marina Bay shower clips use the saved male center");
        }
        foreach (var idle in new[]{(X:254.8611f,Y:-1000.327f),(X:254.8289f,Y:-1000.0646f)})
        {
            var shift=ShowerSequence.ActorOffset("low",idle.X,idle.Y);
            Assert(Math.Abs(idle.X+shift.X-254.54950f)<.001f && Math.Abs(idle.Y+shift.Y+1000.74000f)<.001f,
                "both Grapeseed shower clips use the saved female center");
        }
        Assert(ShowerSequence.ActorHeading("mid",90f)==0f && Math.Abs(pivot.X-346.4882f)<.001f &&
            Math.Abs(pivot.Y+994.3903f)<.001f, "stationary shower preserves the original Paleto pivot before calibration");
        var low=ShowerSequence.RotateAroundTray("low",255f,-999f,256f,-1000f);
        Assert(low.X==255f && low.Y==-999f, "starter shower preserves its idle anchor");
        Assert(Math.Abs(paletoIdle+ShowerSequence.HeightCorrection("mid",paletoIdle)+99.08958f)<.001f,
            "Paleto shower idle aligns with the observed tray height");
        Assert(ShowerSequence.HeightCorrection("low",-99.01f)==0f &&
            ShowerSequence.HeightCorrection("mid",-99.08958f)==0f, "aligned showers do not drift on repeat visits");
        Assert(ShowerSequence.InReach(.9f,.9f,-1f) && !ShowerSequence.InReach(1.4f,1.4f,0f)
            && !ShowerSequence.InReach(0f,0f,3f), "shower reach excludes distant doors and other floors");
        Assert(ShowerSequence.Finished(100,true) && !ShowerSequence.Finished(11999,false) &&
            ShowerSequence.Finished(12000,false), "stationary shower ends directly on input or after twelve seconds");
        string Key() => Guid.NewGuid().ToString("N");
        var folder=Path.Combine(root,"estates");
        var calibration=new ShowerCalibration();
        Assert(!calibration.Active && calibration.Press(6,0) && !calibration.Press(6,20) &&
            calibration.Press(6,350) && calibration.Right==2 && calibration.Active,
            "shower calibration repeats held keys after a delay");
        calibration.Press(8,400);
        calibration.Press(7,500);
        Assert(calibration.Forward==1 && calibration.Up==-1 && calibration.Press(5,600) &&
            !calibration.Press(5,1100) && calibration.Right==2, "shower save is edge triggered and preserves movement");
        Assert(!ShowerSequence.Finished(60000,false,true) && ShowerSequence.Finished(60000,true,true),
            "shower calibration waits for explicit finish");
        Assert(calibration.Press(0,1200) && calibration.Right==0 && calibration.Forward==0 && calibration.Up==0,
            "shower calibration resets all axes");
        ShowerCalibration.Save(folder,"first");
        ShowerCalibration.Save(folder,"second");
        Assert(File.ReadAllLines(Path.Combine(folder,"real-estate","exports","shower-positions.txt"))
            .SequenceEqual(new[]{"first","second"}), "shower exports retain previous measurements");
        var assets=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LumenSante","assets","real-estate");
        var catalog=EstateCatalog.Load(assets);
        var a=catalog.Offers[0];
        var b=catalog.Offers[1];
        var invalid=Directory.CreateDirectory(Path.Combine(root,"bad-estate")).FullName;
        Directory.CreateDirectory(Path.Combine(invalid,"facades"));
        foreach (var offer in catalog.Offers)
            File.Copy(offer.ImagePath,Path.Combine(invalid,offer.Home.Photo));
        var source=File.ReadAllText(Path.Combine(assets,"catalog.json"));
        var mid = catalog.Offers.Single(o => o.Id == "bay").Layout;
        Assert(mid.NearBed(350.8f,-997f,-99.2f) && !mid.NearBed(350.1325f,-994.0435f,-99.19617f) &&
            !mid.NearBed(347.16f,-998.93f,-99.2f), "marina bedside accepts approach and excludes reported false prompts");
        Assert(a.Layout.NearBed(263.8f,-1004.15f,-99f) && !a.Layout.NearBed(265.13f,-1000.95f,-99f),
            "starter home bedside is distinct from the entrance");
        var original = new InteriorLayout { Id="mid", Bed=new[]{349.3f,-993.6f,-99.2f,90f} };
        original.UpgradeBed();
        Assert(original.Bed.SequenceEqual(mid.Bed), "installed catalog gets the corrected marina bed");
        original.Bed[0]+=1;
        original.UpgradeBed();
        Assert(original.Bed[0]!=mid.Bed[0], "custom bed calibration survives the upgrade");
        foreach(var bad in new[]{source.Replace("\"grape\"","\"sandy\""),source.Replace("\"Version\": 1","\"Version\": 2"),
            source.Replace("50000,","0,"),source.Replace("\"InteriorId\": \"low\"","\"InteriorId\": \"missing\"")})
        {
            File.WriteAllText(Path.Combine(invalid,"catalog.json"),bad);
            bool failed=false;
            try { EstateCatalog.Load(invalid); }
            catch(InvalidDataException) { failed=true; }
            catch(InvalidOperationException) { failed=true; }
            Assert(failed,"estate catalog rejects duplicate IDs, future schema, invalid prices or missing layouts");
        }
        Assert(catalog.Offers.Select(o=>o.Price).SequenceEqual(new[]{50000,80000,90000,100000,120000,160000,250000,350000,800000}) &&
            a.Layout==b.Layout && a.Home.Door!=b.Home.Door,"estate prices and shared layout");
        var bank=new DoctorWalletStore(folder,Console.WriteLine);
        string first=Key(),second=Key(),active=first;
        var service=new EstateService(catalog,bank,id=>id==active);
        Assert(bank.Ensure(first) && bank.Ensure(second) && !service.Trade(first,a,null,Key()),"insufficient estate funds");
        Assert(catalog.Offers.All(o=>service.Marker(first,o)==EstateMarker.ForSale) &&
            service.Marker(null,a)==EstateMarker.Hidden && !service.Enter(first,a),
            "all published homes are visible for sale without granting entry");
        ResidencePreviewChecks(folder,catalog,service,bank,first,second);
        WildOatsChecks(folder,catalog,service,first,second);
        bank.TryCredit(first,200000);
        bank.TryCredit(second,200000);
        var context=new PhoneAppContext(first,"Doctor",PhoneWalletSnapshot.Create(201000,null),estates:new PhoneEstates(service,first));
        var app=(EstateApp)new PhoneAppRegistry().Create("ls-real-estate");
        b.Published=false;
        app.Open(context);
        Assert(((EstateView)app.View).Count==8 && !service.Trade(first,b,null,Key()),"estate unpublished offer excluded");
        Assert(service.Marker(first,b)==EstateMarker.Hidden,"unpublished listing has no sale marker");
        var phoneAssets=Path.Combine(Path.GetDirectoryName(assets),"phone");
        using(var icon=Image.FromFile(Path.Combine(phoneAssets,"estate.png")))
        using(var header=Image.FromFile(Path.Combine(phoneAssets,"estate_header.png")))
        using(var page=EstateArtwork.Render((EstateView)app.View,header))
        {
            bool pink=false;
            for(int y=70;y<140 && !pink;y++)
                for(int x=135;x<375;x++)
                {
                    var pixel=page.GetPixel(x,y);
                    if (pixel.R>140 && pixel.B>140 && pixel.G<125) { pink=true; break; }
                }
            Assert(icon.Width==icon.Height && header.Width==3*header.Height && pink,
                "estate shortcut is square and the supplied wide logo renders in the header");
        }
        using(var page=EstateArtwork.Render((EstateView)app.View))
            Assert(page.Width==512 && page.GetPixel(0,0).A==0 && page.GetPixel(65,30).GetBrightness()<0.4f,
                "estate artwork respects the phone corners and status bar");
        b.Published=true;
        bool Click(int x,int y) => app.HandleInput(new PhoneAppInput(x,y,0));
        foreach(var offer in catalog.Offers)
        {
            var listing=(EstateView)app.View;
            Assert(listing.Offer==offer && listing.Amount==offer.Price,"estate listing "+offer.Home.Name);
            if (offer.Region=="Rancho" || offer.Region=="Hawick")
            {
                using(var preview=EstateArtwork.Render(listing))
                    Assert(offer.Layout==a.Layout && File.Exists(offer.ImagePath) && preview.Width==512,
                        "exported facade and starter interior for "+offer.Home.Name);
            }
            Click(325,190);
        }
        Click(80,560);
        var stale=app.Dialogs.Current.Confirm;
        Assert(Click(94,430) && app.Dialogs.Current==null,"estate dialog accepts cancel click");
        stale();
        Assert(service.Owned(first,a)==null,"estate cancellation revokes action");
        Click(80,560);
        stale=app.Dialogs.Current.Confirm;
        app.Close();
        stale();
        Assert(!context.Estates.Trade(first,a,null,Key()) && service.Owned(first,a)==null,"closed phone cannot buy");
        active=second;
        app.Open(new PhoneAppContext(second,"Doctor",PhoneWalletSnapshot.Create(201000,null),estates:new PhoneEstates(service,second)));
        Assert(Click(325,190) && ((EstateView)app.View).Offer==b && Click(180,560) &&
            !Click(180,430) && Click(249,430) && service.Owned(second,b)!=null && bank.ReadSnapshot(second).Balance==121000,
            "estate confirmation click buys selected house and posts the debit");
        Assert(Click(180,430) && app.Dialogs.Current==null && Click(269,632) && ((EstateView)app.View).Offer==b &&
            Click(299,501) && service.Main(second,b),"estate receipt closes and portfolio switch marks home");
        Assert(Click(180,560) && Click(249,430) && service.Owned(second,b)==null && bank.ReadSnapshot(second).Balance==185000,
            "estate sale confirmation posts one credit");
        app.Close();
        active=first;
        var blocked=Directory.CreateDirectory(Path.Combine(folder,"doctor-wallets.json.tmp"));
        Assert(!service.Trade(first,a,null,Key()) && service.Owned(first,a)==null,"failed estate commit leaves no title");
        blocked.Delete();
        var token=Key();
        Assert(service.Trade(first,a,null,token) && !service.Trade(first,a,null,token) && service.Mark(first,a),"single purchase and primary");
        Assert(service.Marker(first,a)==EstateMarker.Owned,"purchase replaces the sale marker");
        bank=new DoctorWalletStore(folder,Console.WriteLine);
        service=new EstateService(catalog,bank,id=>id==active);
        Assert(service.Main(first,a) && bank.ReadSnapshot(first).Balance==151000 && service.Owned(second,a)==null,"estate title and balance survive reload");
        active=second;
        Assert(service.Marker(first,a)==EstateMarker.Hidden && service.Marker(second,a)==EstateMarker.ForSale,
            "switching doctors recalculates the sale marker");
        Assert(!service.Trade(first,b,null,Key()) && service.Trade(second,a,null,Key()),"estate offers independent and stale session denied");
        active=first;
        var purchase=service.Owned(first,a);
        Assert(service.Enter(first,a) && !service.Trade(first,a,purchase,Key()),"occupied home cannot be sold");
        var activity=new ResidenceActivity();
        int restores=0;
        foreach(var fault in new[]{"timeout","death","missing","exception"})
        {
            activity.Begin(0,()=>restores++);
            try { activity.Tick(fault=="timeout"?10001:10,fault!="death" && fault!="missing",()=>throw new IOException()); }
            catch(IOException) {}
            activity.Cancel();
            Assert(service.Visit==a,"failed exit keeps original door "+fault);
        }
        Assert(restores==4,"activity rollback once per failure");
        service.Leave();
        Assert(service.Trade(first,b,null,Key()) && service.Enter(first,b) && service.Visit.Home.Door==b.Home.Door,"second layout visit uses its own door");
        var room=new LumenSante.CharacterLocation { X=a.Layout.Bed[0],Y=a.Layout.Bed[1],Z=a.Layout.Bed[2] };
        Assert(service.Exterior(first,room).X==b.Home.Door[0],"residence save prefers visited door over primary");
        service.Leave();
        Assert(service.Exterior(first,room).X==a.Home.Door[0],"legacy residence save resolves shared layout by primary home");
        room.Z=30;
        Assert(service.Exterior(first,room)==null,"residence recovery ignores the street above an interior");
        blocked=Directory.CreateDirectory(Path.Combine(folder,"doctor-wallets.json.tmp"));
        Assert(!service.Trade(first,a,purchase,Key()) && service.Main(first,a),"failed sale preserves title");
        blocked.Delete();
        var sale=Key();
        Assert(service.Trade(first,a,purchase,sale) && !service.Trade(first,a,purchase,sale) &&
            bank.ReadSnapshot(first).Balance==111000,"single sale at 80 percent");
        Assert(service.Marker(first,a)==EstateMarker.ForSale && !service.Enter(first,a),
            "resale restores the sale marker and revokes entry");
        Assert(service.Trade(first,a,null,Key()) && !service.Main(first,a) && !service.Trade(first,a,purchase,sale),"repurchase has fresh identity");
        var now=new DateTime(2026,12,31,22,0,0);
        Assert(ResidenceActivity.Wake(now,22,0)==now.AddDays(1) && ResidenceActivity.Wake(now,23,0)==now.AddHours(1)
            && ResidenceActivity.Wake(now,0,0)==now.AddHours(2),"wake on next occurrence across year boundary");
        activity.Begin(0,()=>restores++);
        activity.Cancel();
        Assert(!activity.Tick(1,true,()=>{now=now.AddDays(1);return true;}) && now.Year==2026 && service.Owned(first,a)!=null,"cancelled sleep cannot change time or title");
        var export=Path.Combine(folder,"exports");
        using(var photo=new Bitmap(64,64))
        {
            var home=new Residence { Name="Example",Door=a.Home.Door,InteriorId=a.Layout.Id };
            string dir=catalog.Export(export,home,photo);
            Assert(catalog.ReadPackage(dir).Home.Name=="Example","portable estate package reload");
            var pack=catalog.ReadPackage(dir);
            var release=Directory.CreateDirectory(Path.Combine(folder,"release")).FullName;
            Directory.CreateDirectory(Path.Combine(release,"facades"));
            File.Copy(Path.Combine(dir,pack.Home.Photo),Path.Combine(release,pack.Home.Photo));
            File.Copy(a.ImagePath,Path.Combine(release,a.Home.Photo));
            var imported=new EstateOffer {Id=pack.Id, Home=pack.Home, Type=a.Type, Region=a.Region,
                Description=a.Description, Price=a.Price, Published=true};
            var json=new System.Web.Script.Serialization.JavaScriptSerializer();
            File.WriteAllText(Path.Combine(release,"catalog.json"),json.Serialize(new EstateCatalog {
                Version=1,Layouts=catalog.Layouts,Offers=new[]{a,imported} }));
            var loaded=EstateCatalog.Load(release);
            Assert(loaded.Offers[0].Layout==loaded.Offers[1].Layout && File.Exists(loaded.Offers[1].ImagePath),
                "reviewed export can be shipped independently of the editor");
            File.WriteAllText(Path.Combine(release,pack.Home.Photo),"broken");
            bool corrupt=false;
            try { EstateCatalog.Load(release); } catch(OutOfMemoryException) { corrupt=true; } catch(ArgumentException) { corrupt=true; }
            Assert(corrupt,"corrupt facade rejected");
            File.WriteAllText(Path.Combine(dir,"home.json"),File.ReadAllText(Path.Combine(dir,"home.json")).Replace("facades/","../"));
            bool rejected=false;
            try { catalog.ReadPackage(dir); } catch(InvalidDataException) { rejected=true; }
            Assert(rejected,"estate image path traversal rejected");
            home.Door=new[]{float.NaN,0,0,0};
            try { catalog.Export(export,home,photo); } catch(InvalidDataException) {}
            Assert(Directory.GetDirectories(export).Length==1,"invalid door cannot publish partial package");
        }
    }

    static void WildOatsChecks(string folder,EstateCatalog catalog,EstateService service,string doctor,string other)
    {
        var root=Directory.CreateDirectory(Path.Combine(folder,"wild-oats")).FullName;
        var layout=catalog.Layouts.Single(l=>l.Id=="stilt");
        var house=new ResidencePreview(root,layout,Console.WriteLine);
        var flat=new ResidencePreview(root,catalog.Layouts.Single(l=>l.Id=="high"),Console.WriteLine);
        var street=catalog.Offers[0].Home.Door;
        var pos=new LumenSante.CharacterLocation {X=-169,Y=486,Z=137};
        var home=catalog.Offers.Single(o=>o.Layout==layout);
        Assert(home.Id=="wildoats" && home.Published && home.Price==800000 && home.Region=="Vinewood Hills" &&
            File.Exists(home.ImagePath) && layout.Entry[0]==-174.40593f && layout.ExitPoint[0]==-173.982f &&
            layout.NearBed(-164.204086f,484.860535f,133.869553f) &&
            ResidencePreview.NearShower(layout,-168.109344f,489.940552f,133.872208f),
            "Wild Oats publishes the measured home with its facade");
        var wallet=new DoctorWalletStore(root,Console.WriteLine);
        var sales=new EstateService(catalog,wallet,id=>id==doctor);
        string Token()=>Guid.NewGuid().ToString("N");
        Assert(wallet.Ensure(doctor) && !sales.Enter(doctor,home) && !sales.Trade(doctor,home,null,Token()),
            "Wild Oats requires funds and ownership");
        wallet.TryCredit(doctor,800000);
        int before=wallet.ReadSnapshot(doctor).Balance;
        Assert(sales.Trade(doctor,home,null,Token()) && wallet.ReadSnapshot(doctor).Balance==before-800000 &&
            sales.Enter(doctor,home) && !sales.Trade(doctor,home,sales.Owned(doctor,home),Token()),
            "Wild Oats entrance requires purchase and blocks resale during a visit");
        sales.Leave();
        sales=new EstateService(catalog,new DoctorWalletStore(root,Console.WriteLine),id=>id==doctor);
        foreach(var p in new[]{layout.Entry,layout.ExitPoint,layout.Bed,layout.Shower})
            Assert(sales.Exterior(doctor,new LumenSante.CharacterLocation {X=p[0],Y=p[1],Z=p[2]})?.X==home.Home.Door[0],
                "Wild Oats indoor saves recover at the front door");
        var door=home.Home.Door;
        Assert(sales.Exterior(doctor,new LumenSante.CharacterLocation {X=door[0],Y=door[1],Z=door[2]})==null &&
            sales.Exterior(doctor,new LumenSante.CharacterLocation {X=-178,Y=505,Z=137})==null,
            "Wild Oats front step and sidewalk stay outside");
        var title=sales.Owned(doctor,home);
        Assert(title!=null && EstateService.Value(title)==640000 && sales.Trade(doctor,home,title,Token()) &&
            !sales.Enter(doctor,home),"Wild Oats title persists and resale removes access");
        Assert(house.Begin(doctor,street) &&
            house.Visit.Home.InteriorId=="stilt" && house.Visit.Home.Name=="3655 Wild Oats Drive" &&
            !service.Trade(doctor,house.Visit,null,Guid.NewGuid().ToString("N")) &&
            house.Exterior(doctor,pos).X==street[0] && house.Exterior(other,pos)==null &&
            !house.Begin(other,street),"Wild Oats preview is free, temporary and isolated by doctor");
        flat.Record(ResidencePreview.Point.Entry,new[]{-35f,-581f,88f,90f});
        house.Record(ResidencePreview.Point.Entry,new[]{-168f,486f,137f,35f});
        house.Record(ResidencePreview.Point.Exit,new[]{-167f,486f,137f,215f});
        house.Record(ResidencePreview.Point.Bed,new[]{-170f,490f,131f,45f});
        house.Record(ResidencePreview.Point.Shower,new[]{-174f,492f,131f,70f});
        bool rejected=false;
        try { house.Record(ResidencePreview.Point.Bed,flat.Layout.Bed); }
        catch (InvalidDataException) { rejected=true; }
        Assert(rejected && house.Visit.Layout.Bed[0]==-170f && layout.Bed[0]==-164.204086f &&
            house.Visit.Layout.Probe[0]==-169.286f,"Wild Oats measurements do not change the probe or accept another house");
        house.End();
        Assert(house.Exterior(doctor,pos)==null,"Wild Oats releases the origin after departure");
        house=new ResidencePreview(root,layout,Console.WriteLine);
        Assert(house.Visit==null && house.Layout.Entry[3]==35f && house.Layout.ExitPoint[3]==215f &&
            house.Layout.NearBed(-170,490,131) && ResidencePreview.NearShower(house.Layout,-174,492,131) &&
            !ResidencePreview.NearShower(house.Layout,-174,492,134) && house.Layout.Shower[3]==70f &&
            ShowerSequence.NozzleOffset("stilt")==0f,"Wild Oats restores four points, floor and facing without a visitor");
        house.Reset();
        Assert(house.Layout==layout && new ResidencePreview(root,flat.Layout,Console.WriteLine).Layout.Entry[0]==-35f &&
            File.Exists(Path.Combine(root,"real-estate","high-apartment.json")),"Wild Oats reset preserves Integrity Way");
        File.WriteAllText(Path.Combine(root,"real-estate","wild-oats.json"),"{bad");
        Assert(new ResidencePreview(root,layout,_=>{}).Layout==layout,"damaged Wild Oats file falls back safely");
    }

    static void ResidencePreviewChecks(string folder,EstateCatalog catalog,EstateService service,
        DoctorWalletStore bank,string doctor,string other)
    {
        var root=Directory.CreateDirectory(Path.Combine(folder,"high")).FullName;
        var layout=catalog.Layouts.Single(l=>l.Id=="high");
        var pilot=new ResidencePreview(root,layout,Console.WriteLine);
        var funds=bank.ReadSnapshot(doctor).Balance;
        var pos=new LumenSante.CharacterLocation {X=-35.31f,Y=-580.42f,Z=88.71f};
        var home=catalog.Offers.Single(o=>o.Id=="integrity30");
        Assert(catalog.Offers.Length==9 && home.Layout==layout && home.Published && File.Exists(home.ImagePath) &&
            layout.Entry[0]==-17.702f && layout.Exit[0]==-18.3062019f &&
            layout.NearBed(-37.04754f,-577.8873f,83.90754f) &&
            ResidencePreview.NearShower(layout,-32.07029f,-587.6255f,83.99154f),"Integrity Way uses the corrected entrance and recorded fixtures");
        var wallet=new DoctorWalletStore(root,Console.WriteLine);
        var sales=new EstateService(catalog,wallet,id=>id==doctor);
        string Token()=>Guid.NewGuid().ToString("N");
        Assert(wallet.Ensure(doctor) && !sales.Enter(doctor,home),"Integrity Way requires a title");
        wallet.TryCredit(doctor,350000);
        Assert(sales.Trade(doctor,home,null,Token()) && sales.Enter(doctor,home),"Integrity Way purchase and entry");
        sales.Leave();
        foreach(var p in new[]{layout.Entry,layout.Exit,layout.Bed,layout.Shower})
            Assert(sales.Exterior(doctor,new LumenSante.CharacterLocation {X=p[0],Y=p[1],Z=p[2]})?.X==home.Home.Door[0],
                "both floors recover to the Integrity Way door");
        Assert(sales.Exterior(doctor,new LumenSante.CharacterLocation {X=-47,Y=-585,Z=38})==null &&
            sales.Trade(doctor,home,sales.Owned(doctor,home),Token()),"street stays outside and resale works");
        pilot.Record(ResidencePreview.Point.Entry,new[]{-18.3686638f,-591.1746f,90.11483f,157.48494f});
        pilot=new ResidencePreview(root,layout,Console.WriteLine);
        Assert(pilot.Layout.Entry.SequenceEqual(layout.Entry) && pilot.Layout.Exit.SequenceEqual(layout.Exit),
            "obsolete local arrival does not override the new entry");
        foreach (var street in new[]{catalog.Offers[0].Home.Door,catalog.Offers[1].Home.Door})
        {
            Assert(pilot.Begin(doctor,street) && !pilot.Begin(other,street) &&
                pilot.Exterior(doctor,pos).X==street[0] && pilot.Exterior(other,pos)==null,
                "high preview captures each street and isolates the visitor");
            Assert(!service.Trade(doctor,pilot.Visit,null,Guid.NewGuid().ToString("N")) &&
                service.Visit==null && service.Owned(doctor,pilot.Visit)==null && funds==bank.ReadSnapshot(doctor).Balance,
                "high preview cannot be purchased or affect ownership");
            var streetBelow=pos.Copy();
            streetBelow.Z=30;
            Assert(pilot.Exterior(doctor,streetBelow)==null,"high preview excludes street below apartment");
            pilot.End();
            Assert(pilot.Exterior(doctor,pos)==null,"ending high preview releases session redirect");
        }
        pilot.Record(ResidencePreview.Point.Entry,new[]{-35f,-581f,88.7f,75f});
        pilot.Record(ResidencePreview.Point.Exit,new[]{-36f,-582f,88.7f,130f});
        pilot.Record(ResidencePreview.Point.Bed,new[]{-32f,-583f,85.7f,0f});
        pilot.Record(ResidencePreview.Point.Shower,new[]{-31f,-585f,85.7f,270f});
        bool rejected=false;
        try { pilot.Record(ResidencePreview.Point.Bed,new[]{1f,2f,3f,4f}); }
        catch (InvalidDataException) { rejected=true; }
        pilot=new ResidencePreview(root,layout,Console.WriteLine);
        var points=pilot.Layout;
        Assert(rejected && points.Entry[0]==-35f && points.ExitPoint[0]==-36f && points.Probe[0]==-35.31277f &&
            points.NearBed(-32,-583,85.7f) && !points.NearBed(-32,-583,88.7f),
            "high preview persists distinct entry, exit and bedside while rejecting invalid writes");
        Assert(ResidencePreview.NearShower(points,-31,-585,85.7f) && !ResidencePreview.NearShower(points,-31,-585,88.7f) &&
            points.Shower[3]==270f && ShowerSequence.NozzleOffset("high")==0f,
            "high shower uses its own floor, heading and water placement");
        pilot.Reset();
        Assert(pilot.Layout==layout && layout.Bed!=null && layout.Shower!=null,"high calibration reset preserves original catalog");
        File.WriteAllText(Path.Combine(root,"real-estate","high-apartment.json"),"{bad data");
        var recovery=new ResidencePreview(root,layout,_=>{});
        Assert(recovery.Layout==layout,"high preview ignores a damaged local calibration");
        recovery.Reset();
        var json=new System.Web.Script.Serialization.JavaScriptSerializer();
        File.WriteAllText(Path.Combine(root,"catalog.json"),json.Serialize(new EstateCatalog {
            Version=1,Layouts=catalog.Layouts.Where(l=>!l.IsPreviewLayout).ToArray(),Offers=new EstateOffer[0]}));
        var old=EstateCatalog.Load(root);
        using(var photo=new Bitmap(64,64))
        {
            var dir=old.Export(Path.Combine(root,"exports"),new Residence {
                Name="4 Integrity Way, Apt 30",Door=catalog.Offers[0].Home.Door,InteriorId="high"},photo);
            Assert(catalog.ReadPackage(dir).Home.InteriorId=="high" && old.Layouts.Count(l=>l.Id=="high")==1 && old.Layouts.Count(l=>l.Id=="stilt")==1,
                "legacy catalog gains a single high option and exports a portable high facade");
            var pack=old.ReadPackage(dir);
            Directory.CreateDirectory(Path.Combine(root,"facades"));
            File.Copy(Path.Combine(dir,pack.Home.Photo),Path.Combine(root,pack.Home.Photo));
            var offer=new EstateOffer {Id=pack.Id,Home=pack.Home,Type="Apartment",Region="Downtown",
                Price=100,Description="Preview",Published=true};
            File.WriteAllText(Path.Combine(root,"catalog.json"),json.Serialize(new EstateCatalog {
                Version=1,Layouts=old.Layouts,Offers=new[]{offer}}));
            bool published=false;
            try { EstateCatalog.Load(root); published=true; } catch (InvalidDataException) {}
            Assert(!published,"incomplete high layout cannot be published");
        }
    }
}
