using System;
using System.IO;
using LumenSante;
using LumenSante.Persistence;
using LumenSante.Startup;

internal static partial class Program
{
    private static void Start(StartupFlow flow) { flow.Update(0); flow.Update(1500); }
    private static void Success()
    {
        ResidenceSessions();
        var store = Store("success"); store.SelectCharacter("A", Location(80));
        var world = new FakeWorld(); var provider = new FakeProvider();
        using (var flow = new StartupFlow(world, store, () => provider, _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(1700); flow.Update(1800);
            Assert(flow.State == StartupFlow.Phase.Finished && world.Position.X == 80, "successful arrival uses saved destination");
            Assert(world.Ascents == 1 && world.Descents == 1 && world.Cleanups == 1 && world.MovementReleases == 1, "one ascent and descent per load with movement released");
            flow.Update(2000); Assert(world.Ascents == 1, "ticks do not repeat startup");
            world.Position = Location(90); flow.Update(7000);
            Assert(Store("success").GetLastPosition("A").X == 90, "periodic save after validated arrival");
            provider.Current = "B"; world.Position = Location(999); flow.Update(13000);
            Assert(Store("success").GetLastPosition("A").X == 90, "different active character cannot overwrite position");
        }
    }
    private static void ResidenceSessions()
    {
        CharacterLocation Exterior(string id,CharacterLocation p) => p.X==350 ? Location(75) : null;
        var saved=Store("residence-legacy");
        saved.SelectCharacter("A",Location(350));
        var world=new FakeWorld();
        using (var flow=new StartupFlow(world,saved,()=>new FakeProvider(),_=>{},exterior:Exterior))
        {
            Start(flow);
            flow.Update(1600);
            Assert(world.Position.X==75,"legacy interior save resolves to the exterior before placement");
            flow.Update(1700);
            flow.Update(1800);
            world.Position=Location(350);
            flow.Update(7000);
            Assert(saved.GetLastPosition("A").X==75 && world.Position.X==350,
                "residence autosave records the door without moving the player");
        }
        Assert(saved.GetLastPosition("A").X==75,"residence unload keeps the exterior position");
        var previewStore=Store("high-preview-discard");
        previewStore.SelectCharacter("A",Location(75));
        var preview=new ResidencePreview(Path.Combine(root,"test-high"),ResidencePreview.Default("high"),_=>{});
        preview.Begin("A",new[]{75f,20f,30f,40f});
        var apartment=new LumenSante.CharacterLocation {X=-35.31f,Y=-580.42f,Z=88.71f};
        world=new FakeWorld {Position=apartment};
        using (var flow=new StartupFlow(world,previewStore,()=>new FakeProvider(),_=>{},"A",true,false,exterior:preview.Exterior))
        {
            for(int i=0;i<5;i++) flow.Update(i*100);
            Assert(flow.SessionReady && world.Position.X==75 && previewStore.GetLastPosition("A").X==75,
                "high preview discard restores the street without persisting the apartment");
        }
        world=new FakeWorld {Position=apartment};
        using (var flow=new StartupFlow(world,previewStore,()=>new FakeProvider(),_=>{},"B",true,exterior:preview.Exterior))
        {
            flow.Update(0);
            flow.Update(100);
            Assert(world.Position.X==75 && flow.State==StartupFlow.Phase.LeavingResidence,
                "high preview leaves the old doctor's apartment before a profile switch");
        }
        var interrupted=new FakeProvider {Current="B"};
        world=new FakeWorld {Position=Location(350),CollisionReady=false};
        using (var flow=new StartupFlow(world,saved,()=>interrupted,_=>{},"A",true,exterior:Exterior))
        {
            flow.Update(0);
            flow.Update(100);
            flow.Update(15100);
            Assert(!flow.SessionReady && world.Cleanups==1 && world.Visible && interrupted.Current=="B" &&
                saved.GetLastPosition("A").X==75,"residence timeout releases transition without replacing the model or save");
        }
        foreach (bool editing in new[]{true,false})
        {
            world=new FakeWorld { Position=Location(350), Ready=false, ReadyExceptCollision=true, CollisionReady=false };
            var provider=new FakeProvider {Current="B"};
            using (var flow=new StartupFlow(world,saved,()=>provider,_=>{},"A",editing,exterior:Exterior))
            {
                Start(flow);
                flow.Update(1600);
                flow.Update(1700);
                Assert(world.Position.X==75 && world.Ascents==0 && provider.Current=="B" &&
                    flow.State==StartupFlow.Phase.LeavingResidence,"residence waits outside before model replacement, editor="+editing);
                world.CollisionReady=true;
                flow.Update(1800);
                flow.Update(1900);
                flow.Update(2000);
                Assert(flow.SessionReady && provider.Current=="A" && world.MovementReleases==1,
                    "residence resumes after exterior collision, editor="+editing);
            }
        }
    }
    private static void FailureFlows()
    {
        var store = Store("failures"); store.SelectCharacter("A", Location(80));
        var world = new FakeWorld { Ready = false };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); Assert(world.Ascents == 0, "unsafe game defers startup");
            world.Ready = true; flow.Update(2000); flow.Update(3500);
            Assert(world.Ascents == 1, "requires stable ready interval");
            world.Interrupted = true; flow.Update(3600);
            Assert(flow.State == StartupFlow.Phase.Finished && world.Cleanups == 1, "external interruption releases transition");
        }
        world = new FakeWorld { AtAltitude = false };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(22000);
            Assert(flow.State == StartupFlow.Phase.Finished && world.Cleanups == 1, "ascent timeout recovers");
        }
        world = new FakeWorld { CollisionReady = false };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(18000);
            Assert(world.Position.X == 1, "collision failure tries provider safe destination");
            flow.Update(35000);
            Assert(world.Position.X == 0 && flow.State == StartupFlow.Phase.Finished, "failed safe destination rolls back to original position");
            world.Position = Location(999); flow.Update(50000);
            Assert(Store("failures").GetLastPosition("A").X == 80, "failed startup cannot autosave protagonist");
        }
        world = new FakeWorld { ThrowOnMove = true };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(1600);
            Assert(world.Cleanups == 1 && flow.State == StartupFlow.Phase.Finished, "native exception attempts cleanup despite failed rollback");
        }
        world = new FakeWorld { FinishDescent = false };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(1700); flow.Update(28000);
            Assert(world.Cleanups == 1 && world.Position.X == 0, "descent timeout releases camera and restores origin");
        }
        world = new FakeWorld(); var unloaded = new StartupFlow(world, store, () => new FakeProvider(), _ => { });
        Start(unloaded); unloaded.Dispose(); unloaded.Dispose();
        Assert(world.Cleanups == 1, "unload cleanup is idempotent");
    }
    private static void Creation()
    {
        var world = new FakeWorld();
        var messages = new System.Collections.Generic.List<string>();
        using (var flow = new StartupFlow(world, Store("missing-provider"), () => null, messages.Add))
        {
            Start(flow); flow.Update(1600); flow.Update(1700);
            Assert(world.Ascents == 1 && world.Notices > 0 && world.Visible, "missing provider recovers after ascent and dark handoff");
            Assert(Store("missing-provider").LastCharacterId == null, "no fake profile created by startup");
            Assert(!messages.Exists(message => message.Contains("Startup recovery")) &&
                world.LastNotice.Contains("abertura concluída"), "missing Character Selection completes normally without a false failure warning");
        }
        var provider = new FakeProvider { Result = CharacterCreationStatus.Cancelled };
        world = new FakeWorld();
        using (var flow = new StartupFlow(world, Store("cancel"), () => provider, _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(1700); flow.Update(1800); flow.Update(1900); flow.Update(2000);
            Assert(provider.Opened == 1 && provider.Closed == 1 && world.Visible, "creation cancellation closes UI and reveals world");
            Assert(world.SkyReturns == 1 && world.Descents == 1, "discarding initial creation descends from sky to unchanged protagonist");
            Assert(Store("cancel").LastCharacterId == null, "cancel does not commit selection");
        }
        provider = new FakeProvider(); world = new FakeWorld();
        using (var flow = new StartupFlow(world, Store("create"), () => provider, _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(1700);
            world.PlayerHandle = 2; flow.Update(1800);
            Assert(flow.State == StartupFlow.Phase.Creating, "creator can replace player model without false interruption");
            provider.Result = CharacterCreationStatus.Confirmed;
            flow.Update(1900); flow.Update(2000); flow.Update(2100);
            Assert(Store("create").LastCharacterId == "A" && provider.Closed == 1, "confirmed provider profile selected only after arrival");
            Assert(world.SkyReturns == 1 && world.Descents == 1 && world.FadeIns == 1 && world.FadeOuts == 1, "created doctor receives one animated sky arrival without second fade out");
        }
        world = new FakeWorld(); provider = new FakeProvider();
        var editedStore = Store("edited-return"); editedStore.SelectCharacter("A", Location(88));
        bool restoredBeforeDescent = false;
        provider.Current = "B";
        world.OnDescend = () => restoredBeforeDescent = provider.Current == "A";
        using (var flow = new StartupFlow(world, editedStore, () => provider, _ => { }, "A", true))
        {
            Start(flow); flow.Update(1600); flow.Update(1700);
            Assert(flow.State == StartupFlow.Phase.Finished && world.Ascents == 0 && world.Descents == 1 && world.SkyReturns == 1 && world.FadeOuts == 0 && world.FadeIns == 1,
                "saved or restored doctor descends from prepared sky view without another ascent or fade out");
            Assert(restoredBeforeDescent, "doctor appearance is restored before sky descent starts");
            Assert(world.Position.X == 88 && world.MovementReleases == 1 && editedStore.LastCharacterId == "A", "direct editor return preserves validated selection, position and movement");
        }
        world = new FakeWorld();
        var originalStore = Store("discard-original");
        using (var flow = new StartupFlow(world, originalStore, () => new FakeProvider(), _ => { }, string.Empty, true))
        {
            flow.Update(0); flow.Update(100); flow.Update(200);
            Assert(flow.State == StartupFlow.Phase.Finished && world.SkyReturns == 1 && world.Descents == 1 && originalStore.LastCharacterId == null,
                "discard without active doctor animates original character without creating a profile");
        }
    }
}
