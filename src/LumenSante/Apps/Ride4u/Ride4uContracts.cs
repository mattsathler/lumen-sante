using System;

namespace LumenSante.Apps.Ride4u
{
    internal sealed class Ride4uOffer
    {
        internal string Id { get; set; }
        internal string Model { get; set; }
        internal string Name { get; set; }
        internal int Price { get; set; }
        internal bool Used { get; set; }
        internal bool Motorcycle { get; set; }
        internal float Engine { get; set; }
        internal float Body { get; set; }

        internal string PaymentIssue(PhoneWalletSnapshot wallet)
        {
            if (wallet?.Available != true) return "Maze Bank indisponível.";
            return wallet.Balance < Price
                ? $"Saldo insuficiente. Faltam ${Price - wallet.Balance:N0} no Maze Bank."
                : null;
        }
    }

    internal sealed class Ride4uVehicle
    {
        internal const int RepairPrice = 250;
        internal bool InService => ServiceDueTicks > 0;
        internal string Id { get; set; }
        internal string Model { get; set; }
        internal string Name { get; set; }
        internal string State { get; set; }
        internal bool Active { get; set; }
        internal float Engine { get; set; }
        internal float Body { get; set; }
        internal string ServiceCommandId { get; set; }
        internal long ServiceDueTicks { get; set; }
        internal int SaleValue { get; set; }
    }

    internal sealed class Ride4uModOption
    {
        internal int Type { get; set; }
        internal int Current { get; set; }
        internal int Count { get; set; }
        internal string Label { get; set; }
        internal bool Toggle { get; set; }
        internal int[] Values { get; set; }
        internal string CurrentName { get; set; }
    }

    internal interface IRide4uService
    {
        Ride4uOffer[] Offers();
        Ride4uVehicle[] Fleet(string doctorId);
        string ActiveVehicleId(string doctorId);
        bool Buy(string doctorId, string offerId, string commandId, out string message);
        bool Sell(string doctorId, string vehicleId, string commandId, out string message);
        bool Activate(string doctorId, string vehicleId, out string message);
        bool Repair(string doctorId, string vehicleId, string commandId, out string message);
        Ride4uModOption[] Modifications(string doctorId, string vehicleId, out string message);
        bool PreviewModification(string doctorId, string vehicleId, int type, bool toggle, int value, out string message);
        bool CommitModifications(string doctorId, string vehicleId, bool remote, string commandId, out string message);
        void CancelPreview(string doctorId);
    }

    // The phone keeps this facade only for the current app session. Close revokes it.
    internal sealed class PhoneRide4u : IRide4uService
    {
        private IRide4uService source;
        internal PhoneRide4u(IRide4uService source) => this.source = source;
        public Ride4uOffer[] Offers() => source?.Offers() ?? Array.Empty<Ride4uOffer>();
        public Ride4uVehicle[] Fleet(string doctorId) => source?.Fleet(doctorId) ?? Array.Empty<Ride4uVehicle>();
        public string ActiveVehicleId(string doctorId) => source?.ActiveVehicleId(doctorId);
        public bool Buy(string doctorId, string offerId, string commandId, out string message) =>
            source == null ? Fail(out message) : source.Buy(doctorId, offerId, commandId, out message);
        public bool Sell(string doctorId, string vehicleId, string commandId, out string message) =>
            source == null ? Fail(out message) : source.Sell(doctorId, vehicleId, commandId, out message);
        public bool Activate(string doctorId, string vehicleId, out string message) =>
            source == null ? Fail(out message) : source.Activate(doctorId, vehicleId, out message);
        public bool Repair(string doctorId, string vehicleId, string commandId, out string message) =>
            source == null ? Fail(out message) : source.Repair(doctorId, vehicleId, commandId, out message);
        public Ride4uModOption[] Modifications(string doctorId, string vehicleId, out string message)
        {
            if (source == null) { message = "Ride4U indisponível."; return Array.Empty<Ride4uModOption>(); }
            return source.Modifications(doctorId, vehicleId, out message);
        }
        public bool PreviewModification(string doctorId, string vehicleId, int type, bool toggle, int value, out string message) =>
            source == null ? Fail(out message) : source.PreviewModification(doctorId, vehicleId, type, toggle, value, out message);
        public bool CommitModifications(string doctorId, string vehicleId, bool remote, string commandId, out string message) =>
            source == null ? Fail(out message) : source.CommitModifications(doctorId, vehicleId, remote, commandId, out message);
        public void CancelPreview(string doctorId) { try { source?.CancelPreview(doctorId); } catch { } }
        internal void Revoke(string doctorId)
        {
            CancelPreview(doctorId);
            source = null;
        }
        private static bool Fail(out string message) { message = "Ride4U indisponível."; return false; }
    }
}
