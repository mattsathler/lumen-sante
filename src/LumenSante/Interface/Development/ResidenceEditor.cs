using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;
using LumenSante.Persistence;
using Row = LumenSante.Interface.CharacterMenu.Row;

namespace LumenSante.Interface
{
    internal sealed class ResidenceEditor
    {
        readonly CharacterMenu menu;
        readonly EstateCatalog catalog;
        readonly string root;
        readonly Action location;
        readonly Action<string> log;
        readonly Func<Ped,string,bool> preview;
        readonly Action<string> resetApartment;
        bool suspended;
        Residence draft = new Residence();
        int layout, started;
        bool keyboard, framing, confirm, counting;
        Bitmap image;
        internal bool Open { get; private set; }
        internal ResidenceEditor(MenuHost host, EstateCatalog catalog, string directory, Action location, Action<string> log,
            Func<Ped,string,bool> preview, Action<string> resetApartment)
        {
            this.preview=preview;
            this.resetApartment=resetApartment;
            menu = new CharacterMenu(host,"Developer");
            this.catalog = catalog;
            root = Path.Combine(directory,"real-estate","exports");
            this.location = location;
            this.log = log;
        }
        internal void Toggle()
        {
            if (Open) { Close(); return; }
            Open = true;
            if (!suspended) draft = new Residence();
            suspended=false;
            menu.Reset();
        }
        internal void Close()
        {
            Open = framing = confirm = counting = suspended = false;
            image?.Dispose();
            image = null;
            menu.Release();
            if (keyboard) Function.Call(Hash.CANCEL_ONSCREEN_KEYBOARD);
            keyboard = false;
        }

        internal void Update(Ped player)
        {
            if (!Open) return;
            if (keyboard)
            {
                int status = Function.Call<int>(Hash.UPDATE_ONSCREEN_KEYBOARD);
                if (status == 0) return;
                keyboard = false;
                if (status == 1) draft.Name = Function.Call<string>(Hash.GET_ONSCREEN_KEYBOARD_RESULT);
                menu.Reset();
                return;
            }
            if (framing)
            {
                if (!counting)
                {
                    GTA.UI.Screen.ShowHelpTextThisFrame("Frame the facade. Press ~INPUT_CONTEXT~ to capture or F7 to cancel.");
                    if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED,0,(int)Control.Context))
                    { counting = true; started = Game.GameTime; }
                    return;
                }
                Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
                if (unchecked(Game.GameTime-started) < 700) return;
                counting = framing = false;
                menu.Reset();
                try
                {
                    var photo = Capture();
                    image?.Dispose();
                    image = photo;
                }
                catch (Exception e) { log("Facade capture failed: "+e.Message); Notify("Capture failed. Try borderless mode."); }
                return;
            }
            menu.HandleInput(Close);
            if (!Open || keyboard || framing) return;
            if (confirm)
            {
                menu.Show("Export this residence?",new List<Row> {
                    new Row { Label="Confirm export", Select=Save },
                    new Row { Label="Back", Select=()=>{confirm=false; menu.Reset();} }
                });
                return;
            }
            void StartPreview(string id)
            {
                if (!preview(player,id)) return;
                layout=Array.FindIndex(catalog.Layouts,l=>l.Id==id);
                suspended=true;
                Open=false;
                menu.Release();
            }
            menu.Show("Real estate",new List<Row> {
                new Row { Label="Show coordinates", Select=location },
                new Row { Label="Name", Value=draft.Name ?? "Enter name", Select=()=>{
                    menu.Release();
                    Function.Call(Hash.DISPLAY_ONSCREEN_KEYBOARD,1,"FMMC_KEY_TIP8","",draft.Name ?? "","","","",40);
                    keyboard=true;
                }},
                new Row { Label="Record door and heading", Value=draft.Door == null ? "Set" : "Recorded", Select=()=>{
                    var p = player.Position;
                    draft.Door = new[]{p.X,p.Y,p.Z,player.Heading};
                }},
                new Row { Label="Interior", Value=catalog.Layouts[layout].Id, Choices=catalog.Layouts.Select(l=>l.Id).ToArray(),
                    Adjust=d=>layout=(layout+d+catalog.Layouts.Length)%catalog.Layouts.Length },
                new Row { Label="Preview high apartment", Description="Visit 4 Integrity Way, Apt 30 for free. Use F7 inside to return.", Select=()=>StartPreview("high") },
                new Row { Label="Preview Wild Oats", Description="Visit 3655 Wild Oats Drive for free. Use F7 inside to record points or return.", Select=()=>StartPreview("stilt") },
                new Row { Label="Reset high apartment points", Description="Clear local points for 4 Integrity Way only.", Select=()=>resetApartment("high") },
                new Row { Label="Reset Wild Oats points", Description="Clear local points for 3655 Wild Oats Drive only.", Select=()=>resetApartment("stilt") },
                new Row { Label="Photograph facade", Value=image == null ? "Capture" : "Retake", Select=()=>{menu.Release(); framing=true;} },
                new Row { Label="Export", Select=()=>{
                    if (string.IsNullOrWhiteSpace(draft.Name) || draft.Door == null || image == null)
                        Notify("Enter a name, record a door and capture a facade first.");
                    else { confirm=true; menu.Reset(); }
                }},
                new Row { Label="Cancel", Select=Close }
            });
        }
        static void Notify(string text) => GTA.UI.Notification.PostTicker(text,false,false);
        void Save()
        {
            draft.InteriorId = catalog.Layouts[layout].Id;
            try
            {
                log("Residence exported to "+catalog.Export(root,draft,image));
                Notify("Residence saved in real-estate/exports.");
                Close();
            }
            catch(Exception e) { confirm=false; menu.Reset(); log("Export failed: "+e.Message); Notify("Could not export residence."); }
        }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Rectangle bounds);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref Point point);
        static Bitmap Capture()
        {
            IntPtr window;
            using (var process = Process.GetCurrentProcess()) window = process.MainWindowHandle;
            var origin = Point.Empty;
            if (window == IntPtr.Zero || window != GetForegroundWindow() || !GetClientRect(window,out var bounds) ||
                !ClientToScreen(window,ref origin) || bounds.Width < 32 || bounds.Height < 32) throw new InvalidOperationException();
            using (var bitmap = new Bitmap(bounds.Width,bounds.Height))
            {
                using (var g = Graphics.FromImage(bitmap)) g.CopyFromScreen(origin,Point.Empty,bounds.Size);
                if (GetForegroundWindow() != window) throw new InvalidOperationException();
                var first = bitmap.GetPixel(0,0);
                for(int y=0;y<bitmap.Height;y+=16)
                    for(int x=0;x<bitmap.Width;x+=16)
                        if(bitmap.GetPixel(x,y)!=first) return new Bitmap(bitmap,960,Math.Max(32,960*bitmap.Height/bitmap.Width));
                throw new InvalidDataException("Empty frame.");
            }
        }
    }
}
