using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using LumenSante.Apps.Ride4u;

namespace LumenSante.Interface
{
    // Only immutable snapshots, image processing and file I/O cross the worker boundary.
    internal sealed class Ride4uCardCache<TSprite> where TSprite : class
    {
        private sealed class Card
        {
            internal string Stamp;
            internal TSprite Sprite;
        }

        private readonly string assets, cache;
        private readonly Action<string> log;
        private readonly Func<string, TSprite> load;
        internal bool CatalogReady { get; private set; }
        private readonly Dictionary<string, TSprite> photos = new Dictionary<string, TSprite>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Card> cards = new Dictionary<string, Card>();
        private readonly Dictionary<(int, int), TSprite> counters = new Dictionary<(int, int), TSprite>();
        private Ride4uOffer[] offers;
        private Ride4uVehicle[] preparedFleet;
        private int nextOffer;
        private Task<Action> pending;

        internal Ride4uCardCache(string assets, string cache, Action<string> log, Func<string, TSprite> load)
        {
            this.assets = assets;
            this.cache = Path.Combine(cache, "ride4u");
            this.log = log;
            this.load = load;
        }

        internal TSprite Photo(string model) => model != null && photos.TryGetValue(model, out var sprite) ? sprite : null;
        internal TSprite Row(string id) => cards.TryGetValue(id, out var card) ? card.Sprite : null;
        internal TSprite Counter(int index, int count) => counters.TryGetValue((index, count), out var sprite) ? sprite : null;

        internal void Tick(IRide4uService service, Ride4uView view)
        {
            if (CatalogReady && pending == null && view == null) return;
            if (CatalogReady && pending == null && view != null && view.Tab != Ride4uTab.Store && SameFleet(view.Fleet)) return;
            if (pending != null)
            {
                if (!pending.IsCompleted) return;
                var finished = pending;
                pending = null;
                try { finished.GetAwaiter().GetResult().Invoke(); }
                catch (Exception error) { log?.Invoke("Ride4U preload failed: " + error.Message); }
            }
            if (offers == null) offers = service?.Offers() ?? view?.Offers;
            if (offers == null) return;

            // Prioritize whichever rows are on screen if the phone opens during preload.
            if (view != null)
            {
                bool store = view.Tab == Ride4uTab.Store;
                int count = store ? view.Offers.Length : view.Fleet.Length;
                for (int i = view.FirstRow; i < Math.Min(count, view.FirstRow + Ride4uView.Rows); i++)
                    if (Schedule(store ? view.Offers[i] : null, store ? null : view.Fleet[i], i, count)) return;
            }
            while (nextOffer < offers.Length)
            {
                int index = nextOffer++;
                if (Schedule(offers[index], null, index, offers.Length)) return;
            }
            if (!CatalogReady)
            {
                CatalogReady = true;
                int ready = Array.FindAll(offers, offer => Row(offer.Id) != null && Photo(offer.Model) != null).Length;
                log?.Invoke($"Ride4U preload complete: {ready}/{offers.Length} offers with photos.");
            }
            if (view == null) return;
            for (int i = 0; i < view.Fleet.Length; i++)
                if (Schedule(null, view.Fleet[i], i, view.Fleet.Length)) return;
            if (preparedFleet != null)
            {
                foreach (var car in preparedFleet)
                    if (!Array.Exists(view.Fleet, current => current.Id == car.Id)) cards.Remove(car.Id);
                if (preparedFleet.Length != offers.Length && preparedFleet.Length != view.Fleet.Length)
                    for (int i = 0; i < preparedFleet.Length; i++) counters.Remove((i, preparedFleet.Length));
            }
            preparedFleet = view.Fleet;
        }

        private bool SameFleet(Ride4uVehicle[] current)
        {
            if (preparedFleet == null || current.Length != preparedFleet.Length) return false;
            for (int i = 0; i < current.Length; i++)
            {
                var a = current[i];
                var b = preparedFleet[i];
                if (a.Id != b.Id || a.State != b.State || a.Active != b.Active || a.InService != b.InService ||
                    a.Engine != b.Engine || a.Body != b.Body || a.SaleValue != b.SaleValue) return false;
            }
            return true;
        }

        private bool Schedule(Ride4uOffer offer, Ride4uVehicle car, int index, int count)
        {
            string id = offer?.Id ?? car.Id;
            string model = offer?.Model ?? car.Model;
            string stamp = offer != null ? offer.Id :
                $"{car.State}|{car.Active}|{car.InService}|{car.Engine:0}|{car.Body:0}|{car.SaleValue}";
            bool needCard = !cards.TryGetValue(id, out var previous) || previous.Stamp != stamp;
            bool needCounter = !counters.ContainsKey((index, count));
            bool needPhoto = !photos.ContainsKey(model);
            if (!needCard && !needCounter && !needPhoto) return false;
            pending = Task.Run<Action>(() =>
            {
                string row = null, counter = null, photo = null, error = null;
                try
                {
                    if (needCard)
                        using (var image = Ride4uArtwork.Card(offer, car)) row = HudTextureFiles.SaveGenerated(image, cache);
                    if (needCounter)
                        using (var image = Ride4uArtwork.Counter(index, count)) counter = HudTextureFiles.SaveGenerated(image, cache);
                    if (needPhoto)
                        using (var source = Image.FromFile(Path.Combine(assets, "phone", "ride4u-vehicles", model + ".jpg")))
                        using (var image = Ride4uArtwork.Thumbnail(source)) photo = HudTextureFiles.SaveGenerated(image, cache);
                }
                catch (Exception failure) { error = failure.Message; }

                // Executed on ScriptHook's tick. Keep the previous row until its replacement is ready.
                return () =>
                {
                    if (error != null) log?.Invoke("Ride4U artwork " + model + ": " + error);
                    if (needCard) cards[id] = new Card { Stamp = stamp, Sprite = Load(row) ?? previous?.Sprite };
                    if (needCounter) counters[(index, count)] = Load(counter);
                    if (needPhoto) photos[model] = Load(photo);
                };
            });
            return true;
        }

        private TSprite Load(string path)
        {
            if (path == null) return null;
            try { return load(path); }
            catch (Exception error) { log?.Invoke("Ride4U texture failed: " + error.Message); return null; }
        }
    }
}
