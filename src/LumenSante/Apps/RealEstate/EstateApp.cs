using System;
using System.Linq;
using System.Drawing;
using System.Globalization;
using LumenSante.Persistence;

namespace LumenSante.Apps
{
    internal sealed class PhoneEstates
    {
        EstateService source;
        readonly string owner;
        internal PhoneEstates(EstateService source, string owner) { this.source = source; this.owner = owner; }
        internal void Revoke() => source = null;
        internal bool Active(string id) => id == owner && source?.Active(id) == true;
        internal EstateCatalog Catalog => source?.Catalog;
        internal EstateOffer Visit => source?.Visit;
        internal WalletHistoryEntry Owned(string id, EstateOffer offer) => id == owner ? source?.Owned(id,offer) : null;
        internal bool Main(string id, EstateOffer offer) => id == owner && source?.Main(id,offer) == true;
        internal bool Mark(string id, EstateOffer offer) => id == owner && source?.Mark(id,offer) == true;
        internal bool Trade(string id, EstateOffer offer, WalletHistoryEntry title, string token) =>
            id == owner && source?.Trade(id,offer,title,token) == true;
    }

    internal sealed class EstateView : IPhoneAppView
    {
        internal const int NavTop = 605, NavBottom = 675;
        internal static readonly Rectangle Previous = new Rectangle(12,169,42,44);
        internal static readonly Rectangle Next = new Rectangle(306,169,42,44);
        internal static readonly Rectangle Primary = new Rectangle(18,480,324,44);
        internal static readonly Rectangle Trade = new Rectangle(18,538,324,48);
        internal static string Money(int amount) => "$" + amount.ToString("N0", CultureInfo.GetCultureInfo("en-US"));
        internal EstateOffer Offer;
        internal int Index, Count, Amount, Balance;
        internal bool Portfolio, Principal;
    }

    internal sealed class EstateApp : IPhoneApp, IPhoneAppNavigation
    {
        public string Id => "ls-real-estate";
        public string Name => "LS Real Estate";
        public PhoneDialogs Dialogs { get; } = new PhoneDialogs();
        public IPhoneAppView View { get; private set; } = new EstateView();
        PhoneEstates service;
        string doctor;
        int index, balance;
        bool portfolio;
        long generation;

        public void Open(PhoneAppContext context)
        {
            doctor = context.DoctorId;
            service = context.Estates;
            if (service?.Active(doctor) != true) Dialogs.Show(Name,"Housing data unavailable. Check the installation and wallet.");
            balance = context.Wallet.Balance;
            Refresh();
        }
        public void Update(PhoneAppContext context)
        {
            if (context.DoctorId != doctor || context.Estates != service) { Close(); return; }
            if (context.Wallet.Balance != balance) { balance = context.Wallet.Balance; Refresh(); }
        }
        void Refresh()
        {
            var v = new EstateView { Portfolio = portfolio, Balance = balance };
            View = v;
            if (service?.Active(doctor) != true) return;
            var offers = service.Catalog.Offers.Where(o => portfolio ? service.Owned(doctor,o) != null :
                o.Published && service.Owned(doctor,o) == null).ToArray();
            v.Count = offers.Length;
            if (v.Count == 0) return;
            v.Index = index = (index + v.Count) % v.Count;
            var offer = v.Offer = offers[index];
            v.Amount = portfolio ? EstateService.Value(service.Owned(doctor,offer)) : offer.Price;
            v.Principal = service.Main(doctor,offer);
        }
        public bool HandleInput(PhoneAppInput input)
        {
            if (Dialogs.Current != null) return Dialogs.Handle(input);
            if (service?.Active(doctor) != true) return false;
            var v = (EstateView)View;
            var x = input.X;
            var y = input.Y;
            if (x < 0 || x >= 360 || y < 0 || y >= EstateView.NavBottom) return false;
            var point = new Point((int)x, (int)y);
            if (input.ScrollDirection == 0 && y >= EstateView.NavTop)
            {
                if (portfolio == (x >= 180)) return false;
                portfolio = x >= 180;
                index = 0;
            }
            else if (v.Offer == null) return false;
            else if (input.ScrollDirection != 0 && v.Count > 1) index += input.ScrollDirection;
            else if (input.ScrollDirection != 0) return false;
            else if (v.Count > 1 && EstateView.Previous.Contains(point)) index--;
            else if (v.Count > 1 && EstateView.Next.Contains(point)) index++;
            else if (portfolio && EstateView.Primary.Contains(point))
            {
                if (!service.Mark(doctor,v.Offer)) Dialogs.Show(Name,"Could not save your primary home.");
            }
            else if (EstateView.Trade.Contains(point))
            {
                var offer = v.Offer;
                var purchase = service.Owned(doctor,offer);
                if ((purchase != null) != portfolio) { Refresh(); return true; }
                string token = Guid.NewGuid().ToString("N");
                long session = ++generation;
                string action = portfolio ? "Sell" : "Buy";
                Dialogs.Show(portfolio ? "Confirm sale" : "Confirm purchase",
                    $"{offer.Home.Name}\n{offer.Region}\n\n{(portfolio ? "Receive" : "Pay")} {EstateView.Money(v.Amount)} via Maze Bank?", action, () =>
                {
                    if (session != generation || service == null) return;
                    generation++;
                    bool ok = service.Trade(doctor, offer, purchase, token);
                    Refresh();
                    Dialogs.Show(ok ? (purchase == null ? "Purchase complete" : "Sale complete") : Name,
                        ok ? $"{offer.Home.Name}\n{EstateView.Money(v.Amount)} {(purchase == null ? "debited from" : "credited to")} Maze Bank." : service.Visit == offer ? "Leave this home before selling." :
                        purchase == null && balance < v.Amount ? "Insufficient funds." : "Transaction declined.");
                }, () => generation++, portfolio);
                return true;
            }
            else return false;
            Refresh();
            return true;
        }
        public bool TryGoBack()
        {
            if (!portfolio) return false;
            portfolio = false;
            index = 0;
            Refresh();
            return true;
        }
        public void Back() => TryGoBack();
        public void Close() { generation++; service?.Revoke(); service = null; doctor = null; Dialogs.Clear(); View = new EstateView(); }
        public void Dispose() => Close();
    }
}
