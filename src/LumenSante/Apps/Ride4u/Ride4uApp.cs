using System;
using System.Linq;
using LumenSante.Apps;

namespace LumenSante.Apps.Ride4u
{
    internal enum Ride4uTab { Store, Fleet, Workshop }
    internal enum Ride4uStoreCategory { UsedCars, NewCars, Motorcycles }
    internal enum Ride4uAction { Buy, Sell, Repair }

    internal sealed class Ride4uView : IPhoneAppView
    {
        internal Ride4uTab Tab { get; }
        internal Ride4uOffer[] Offers { get; }
        internal Ride4uVehicle[] Fleet { get; }
        internal Ride4uStoreCategory StoreCategory { get; }
        internal const int NavTop = 605, NavBottom = 675, TabWidth = 120;
        internal const int StoreCategoryTop = 121, StoreCategoryBottom = 159;
        internal const int StoreCategoryLeft = 18, StoreCategoryWidth = 108;
        internal const int ListTop = 163, RowPitch = 80, RowHeight = 72, Rows = 4;
        internal const int Inset = 18, Width = 324, Half = 153, Right = 189;
        internal const int ActionTop = 541, ActionHeight = 46;
        internal int FirstRow { get; }
        internal int Selection { get; }
        internal string SelectedVehicleId { get; }
        internal bool WalletAvailable { get; }
        internal int Balance { get; }
        internal string RenderKey { get; }

        internal Ride4uView(Ride4uTab tab, Ride4uOffer[] offers, Ride4uVehicle[] fleet,
            int selection, string selectedVehicleId,
            PhoneWalletSnapshot wallet, int firstRow = 0,
            Ride4uStoreCategory storeCategory = Ride4uStoreCategory.UsedCars)
        {
            FirstRow = firstRow; Tab = tab; Offers = offers ?? Array.Empty<Ride4uOffer>(); Fleet = fleet ?? Array.Empty<Ride4uVehicle>();
            StoreCategory = storeCategory;
            Selection = Math.Max(0, selection);
            SelectedVehicleId = selectedVehicleId;
            WalletAvailable = wallet?.Available == true; Balance = wallet?.Balance ?? 0;
            RenderKey = BuildKey();
        }

        internal Ride4uOffer SelectedOffer => Selection < Offers.Length ? Offers[Selection] : null;
        internal Ride4uVehicle SelectedVehicle => Fleet.FirstOrDefault(x => x.Id == SelectedVehicleId) ?? Fleet.FirstOrDefault(x => x.Active);

        private string BuildKey()
        {
            // Scrolling moves existing layers. Only the surrounding screen belongs in this key.
            string key = Tab + "|" + StoreCategory + "|" + WalletAvailable + "|" + Balance;
            if (Tab == Ride4uTab.Store) return key + "|" + Math.Min(Rows, Offers.Length);
            if (Tab == Ride4uTab.Fleet) return key + "|" + Math.Min(Rows, Fleet.Length);
            var car = SelectedVehicle;
            return key + "|" + car?.Id + "|" + car?.Active + "|" + car?.Engine + "|" + car?.Body + "|" + car?.ServiceDueTicks;
        }
    }

    internal sealed class Ride4uApp : IPhoneApp, IPhoneAppDestination
    {
        internal const string AppId = "ride4u";
        internal const string AppName = "Ride4U";
        private PhoneAppContext context;
        private Ride4uTab tab;
        private Ride4uStoreCategory storeCategory = Ride4uStoreCategory.UsedCars;
        private int selection;
        private int firstRow;
        private string selectedVehicleId;
        public PhoneDialogs Dialogs { get; } = new PhoneDialogs();
        private bool opened;
        private bool disposed;

        public string Id => AppId;
        public string Name => AppName;
        public IPhoneAppView View { get; private set; }

        public void Open(PhoneAppContext context)
        {
            if (disposed) throw new ObjectDisposedException(nameof(Ride4uApp));
            if (opened) throw new InvalidOperationException("Ride4U is already open.");
            opened = true; tab = Ride4uTab.Store; selection = 0; firstRow = 0;
            Update(context);
            if (context.Ride4u == null) Dialogs.Show("Loja indisponível", "Não foi possível abrir o catálogo e a frota. Tente novamente mais tarde.");
        }

        public void Update(PhoneAppContext context)
        {
            if (!opened || disposed) throw new InvalidOperationException("Ride4U is not open.");
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            var service = context.Ride4u;
            var offers = service?.Offers() ?? Array.Empty<Ride4uOffer>();
            if (tab == Ride4uTab.Store)
                offers = FilterOffers(offers, storeCategory);
            var fleet = service?.Fleet(context.DoctorId) ?? Array.Empty<Ride4uVehicle>();
            if (!fleet.Any(x => x.Id == selectedVehicleId))
                selectedVehicleId = fleet.FirstOrDefault(x => x.Active)?.Id ?? fleet.FirstOrDefault()?.Id;
            if (tab == Ride4uTab.Fleet)
                selection = Math.Max(0, Array.FindIndex(fleet, x => x.Id == selectedVehicleId));
            int count = tab == Ride4uTab.Store ? offers.Length : fleet.Length;
            selection = Math.Max(0, Math.Min(selection, count - 1));
            firstRow = Math.Min(firstRow, Math.Max(0, count - Ride4uView.Rows));
            firstRow = Math.Max(selection - Ride4uView.Rows + 1, Math.Min(firstRow, selection));
            View = new Ride4uView(tab, offers, fleet, selection, selectedVehicleId, context.Wallet, firstRow, storeCategory);
        }

        public bool HandleInput(PhoneAppInput input)
        {
            if (Dialogs.Current != null) return Dialogs.Handle(input);
            float x = input.X, y = input.Y;
            if (!opened || disposed || context?.Ride4u == null || x < 0 || x >= 360 || y < 105 || y >= Ride4uView.NavBottom)
                return false;
            var view = (Ride4uView)View;
            if (tab == Ride4uTab.Store && y >= Ride4uView.StoreCategoryTop && y < Ride4uView.StoreCategoryBottom &&
                x >= Ride4uView.StoreCategoryLeft && x < Ride4uView.StoreCategoryLeft + Ride4uView.Width)
            {
                if (input.ScrollDirection != 0) return false;
                storeCategory = (Ride4uStoreCategory)Math.Min(2,
                    (int)((x - Ride4uView.StoreCategoryLeft) / Ride4uView.StoreCategoryWidth));
                selection = firstRow = 0;
                Update(context);
                return true;
            }
            if (y >= Ride4uView.NavTop)
            {
                if (input.ScrollDirection != 0) return false;
                tab = (Ride4uTab)(int)(x / Ride4uView.TabWidth);
                selection = firstRow = 0;
            }
            else if (input.ScrollDirection != 0)
            {
                if (tab == Ride4uTab.Workshop) return false;
                if (!Select(view, selection + input.ScrollDirection)) return false;
            }
            else if (x < Ride4uView.Inset || x >= Ride4uView.Inset + Ride4uView.Width) return false;
            else if (y >= Ride4uView.ActionTop && y < Ride4uView.ActionTop + Ride4uView.ActionHeight)
            {
                bool left = x < Ride4uView.Inset + Ride4uView.Half;
                if (tab == Ride4uTab.Fleet && !left && x < Ride4uView.Right) return false;
                RequestAction(view, left);
            }
            else
            {
                float offset = y - Ride4uView.ListTop;
                if (tab == Ride4uTab.Workshop || offset < 0 ||
                    offset >= Ride4uView.Rows * Ride4uView.RowPitch || offset % Ride4uView.RowPitch >= Ride4uView.RowHeight)
                    return false;
                if (!Select(view, firstRow + (int)(offset / Ride4uView.RowPitch))) return false;
            }
            Update(context);
            return true;
        }

        private bool Select(Ride4uView view, int index)
        {
            if (index < 0 || index >= (tab == Ride4uTab.Store ? view.Offers.Length : view.Fleet.Length)) return false;
            selection = index;
            if (tab == Ride4uTab.Fleet) selectedVehicleId = view.Fleet[index].Id;
            return true;
        }

        private static Ride4uOffer[] FilterOffers(Ride4uOffer[] offers, Ride4uStoreCategory category) =>
            offers.Where(offer => category == Ride4uStoreCategory.Motorcycles
                ? offer.Motorcycle
                : !offer.Motorcycle && offer.Used == (category == Ride4uStoreCategory.UsedCars)).ToArray();

        private void RequestAction(Ride4uView view, bool left)
        {
            var offer = view.SelectedOffer;
            var car = view.SelectedVehicle;
            if (tab == Ride4uTab.Store && offer != null)
            {
                string issue = offer.PaymentIssue(context.Wallet);
                if (issue != null) Dialogs.Show("Pagamento indisponível", issue);
                else Dialogs.Show("Confirmar compra", $"Comprar {offer.Name} por ${offer.Price:N0}? O valor será debitado do Maze Bank.",
                    "Comprar", () => Execute(Ride4uAction.Buy, offer.Id));
            }
            else if (tab == Ride4uTab.Fleet && car != null)
            {
                if (left)
                {
                    bool started = context.Ride4u.Activate(context.DoctorId, car.Id, out string result);
                    bool nearby = result?.IndexOf("já está próximo", StringComparison.OrdinalIgnoreCase) >= 0;
                    Dialogs.Show(started ? (nearby ? "Veículo próximo" : "Entrega solicitada") : "Entrega indisponível", result);
                }
                else Dialogs.Show("Confirmar venda", $"Vender {car.Name} por ${car.SaleValue:N0}? O veículo sairá da sua frota.",
                    "Vender", () => Execute(Ride4uAction.Sell, car.Id), destructive: true);
            }
            else if (tab == Ride4uTab.Workshop && car != null && !car.InService)
                Dialogs.Show("Confirmar reparo", $"Reparar {car.Name} por ${Ride4uVehicle.RepairPrice}? O veículo ficará indisponível durante o serviço.",
                    "Reparar", () => Execute(Ride4uAction.Repair, car.Id));
        }

        private void Execute(Ride4uAction action, string id)
        {
            var view = (Ride4uView)View;
            if ((action == Ride4uAction.Buy ? view.SelectedOffer?.Id : view.SelectedVehicle?.Id) != id)
            {
                Dialogs.Show("Seleção alterada", "Escolha o veículo novamente.");
                return;
            }
            string command = "ride4u:" + context.DoctorId + ":" + Guid.NewGuid().ToString("N");
            string result;
            switch (action)
            {
                case Ride4uAction.Buy:
                    string issue = view.SelectedOffer.PaymentIssue(context.Wallet);
                    if (issue != null) { Dialogs.Show("Pagamento indisponível", issue); break; }
                    bool bought = context.Ride4u.Buy(context.DoctorId, id, command, out result);
                    Dialogs.Show(bought ? "Compra concluída" : "Compra não confirmada", result);
                    break;
                case Ride4uAction.Sell:
                    bool sold = context.Ride4u.Sell(context.DoctorId, id, command, out result);
                    Dialogs.Show(sold ? "Venda concluída" : "Venda não confirmada", result);
                    break;
                case Ride4uAction.Repair:
                    bool booked = context.Ride4u.Repair(context.DoctorId, id, command, out result);
                    Dialogs.Show(booked ? "Reparo agendado" : "Reparo não confirmado", result);
                    break;
            }
            Update(context);
        }

        public bool TryOpenDestination(string destination)
        {
            if (!opened || Dialogs.Current != null) return false;
            switch (destination)
            {
                case "fleet": tab = Ride4uTab.Fleet; break;
                case "workshop": tab = Ride4uTab.Workshop; break;
                case "store": tab = Ride4uTab.Store; break;
                default: return false;
            }
            selection = firstRow = 0;
            Update(context);
            return true;
        }

        public void Back() { }
        public void Close()
        {
            if (context?.Ride4u != null) context.Ride4u.CancelPreview(context.DoctorId);
            context = null; opened = false; View = null; Dialogs.Clear();
        }
        public void Dispose() { Close(); disposed = true; }
    }
}
