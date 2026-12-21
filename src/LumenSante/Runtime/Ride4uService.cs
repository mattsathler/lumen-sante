using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using LumenSante.Apps;
using LumenSante.Apps.Ride4u;
using LumenSante.Characters;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    /// <summary>Owns Ride4U transactions and translates the phone contract to persistence/runtime operations.</summary>
    internal sealed class Ride4uService : IRide4uService
    {
        private sealed class OfferSpec
        {
            internal string Model;
            internal int Price;
            internal float Engine = 1000;
            internal float Body = 1000;

            internal bool Used;
        }

        internal sealed class Workshop
        {
            internal string Name;
            internal CharacterLocation Location;
        }

        private readonly DoctorVehicleStore store;
        private readonly IDoctorVehicleRuntime runtime;
        private readonly Func<string, int, string, string, bool> debit;
        private readonly Func<string, int, string, string, bool> credit;
        private readonly Func<string, string, CharacterLocation, Action<string>, bool> requestDelivery;
        private readonly Func<string, bool> profileExists;
        private readonly IPhoneNotificationPublisher notifications;
        private readonly Action<string> log;
        private CharacterLocation playerLocation;
        private string previewOwner;
        private DoctorVehicleRecord previewOriginal;
        private DoctorVehicleRecord previewCurrent;
        private string previewVehicleId;
        private bool disposed;
        private Ride4uOffer[] cachedOffers;
        private string cachedModsVehicleId;
        private Ride4uModOption[] cachedMods;

        private static readonly OfferSpec[] Catalog = BuildCatalog();
        private static readonly HashSet<string> MotorcycleModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "bati", "akuma", "sanchez", "double", "vader", "faggio" };
        private const int CatalogVersion = 1;
        internal static readonly Workshop[] Workshops =
        {
            new Workshop { Name = "Los Santos · La Mesa", Location = new CharacterLocation { X = 721.2f, Y = -1088.8f, Z = 22.4f, Heading = 0 } },
            new Workshop { Name = "Sandy Shores · East Joshua Road", Location = new CharacterLocation { X = 2515.9f, Y = 4096.9f, Z = 38.0f, Heading = 0 } }
        };

        internal Ride4uService(DoctorVehicleStore store, IDoctorVehicleRuntime runtime,
            Func<string, int, string, string, bool> debit, Func<string, int, string, string, bool> credit,
            Func<string, string, CharacterLocation, Action<string>, bool> requestDelivery, Func<string, bool> profileExists,
            IPhoneNotificationPublisher notifications, Action<string> log)
        {
            this.store = store; this.runtime = runtime; this.debit = debit; this.credit = credit;
            this.requestDelivery = requestDelivery; this.profileExists = profileExists;
            this.notifications = notifications; this.log = log ?? (_ => { });
        }

        internal void Update(string ownerId, CharacterLocation player, DateTime gameNow)
        {
            if (disposed) return;
            playerLocation = player?.Copy();
            foreach (var record in store.All())
            {
                if (record.State == DoctorVehicleStates.PendingPurchase)
                {
                    ReconcilePurchase(record);
                    var result = store.FindById(record.Id);
                    if (result == null) Push(record, "Compra cancelada", "O Maze Bank recusou o pagamento.", "store");
                    else if (result.State == DoctorVehicleStates.Reserved)
                        Push(record, "Compra concluída", PurchaseReceipt(record), "fleet");
                }
                else if (record.State == DoctorVehicleStates.PendingSale)
                {
                    if (ReconcileSale(record)) Push(record, "Venda concluída", SaleReceipt(record), "fleet");
                }
                else if (record.State == DoctorVehicleStates.InService) UpdateService(record, gameNow);
                else if (record.State == DoctorVehicleStates.Sold)
                {
                    bool exists = runtime.TryFindOwned(record, out _, out bool occupied, out bool complete);
                    if (!complete || occupied) continue;
                    if (exists && !runtime.TryDeleteOwned(record, out occupied, out _)) continue;
                    if (store.RemoveSold(record.Id)) log("Removed sold Ride4U vehicle " + record.Id + ".");
                }
            }
        }

        public Ride4uOffer[] Offers()
        {
            if (cachedOffers != null) return cachedOffers.Select(CopyOffer).ToArray();
            cachedOffers = Catalog.Where(item => runtime.IsAvailableModel(item.Model)).Select(item => new Ride4uOffer
            {
                Id = OfferId(item), Model = item.Model, Name = runtime.VehicleDisplayName(item.Model),
                Price = item.Price, Used = item.Used, Motorcycle = MotorcycleModels.Contains(item.Model),
                Engine = item.Engine, Body = item.Body
            }).ToArray();
            return cachedOffers.Select(CopyOffer).ToArray();
        }

        public Ride4uVehicle[] Fleet(string doctorId)
        {
            if (!ValidDoctor(doctorId)) return Array.Empty<Ride4uVehicle>();
            string active = store.ActiveVehicleId(doctorId);
            return store.FindAllByOwner(doctorId)
                .Where(x => x.State != DoctorVehicleStates.Retired && x.State != DoctorVehicleStates.Sold &&
                    x.State != DoctorVehicleStates.PendingSale && x.State != DoctorVehicleStates.PendingPurchase)
                .Select(x => new Ride4uVehicle
                {
                    Id = x.Id, Model = x.Model, Name = runtime.VehicleDisplayName(x.Model), State = DisplayState(x),
                    Active = x.Id == active, Engine = x.EngineHealth, Body = x.BodyHealth,
                    ServiceCommandId = x.ServiceCommandId, ServiceDueTicks = x.ServiceDueTicks, SaleValue = ResaleValue(x)
                }).ToArray();
        }

        public string ActiveVehicleId(string doctorId) => ValidDoctor(doctorId) ? store.ActiveVehicleId(doctorId) : null;

        public bool Buy(string doctorId, string offerId, string commandId, out string message)
        {
            message = null;
            if (!ValidDoctor(doctorId) || !ValidCommand(commandId)) return Fail("Sessão do médico indisponível.", out message);
            DoctorVehicleRecord existing = store.FindByPurchaseCommand(commandId);
            if (existing != null)
            {
                if (existing.OwnerId != doctorId || !Offers().Any(x => x.Id == offerId && x.Model == existing.Model))
                    return Fail("Esse comando de compra já foi utilizado.", out message);
                return FinishPurchase(existing, out message);
            }
            var offer = Offers().FirstOrDefault(x => x.Id == offerId);
            if (offer == null) return Fail("Essa oferta não está mais disponível.", out message);
            int token = NewOwnershipToken();
            var record = DoctorVehicleRecord.ReservedBlista(doctorId, token);
            record.Id = Guid.NewGuid().ToString("N");
            record.Model = offer.Model;
            record.State = DoctorVehicleStates.PendingPurchase;
            record.PurchaseCommandId = commandId;
            record.PurchasePrice = offer.Price;
            record.EngineHealth = offer.Engine; record.BodyHealth = offer.Body;
            if (!store.AddVehicle(record, false)) return Fail("Não foi possível registrar a compra: " + store.Error, out message);
            return FinishPurchase(record, out message);
        }

        private bool FinishPurchase(DoctorVehicleRecord record, out string message)
        {
            ReconcilePurchase(record);
            var committed = store.FindByPurchaseCommand(record.PurchaseCommandId);
            if (committed != null && committed.State != DoctorVehicleStates.PendingPurchase)
            { message = PurchaseReceipt(record); return true; }
            return Fail(committed == null
                ? "Pagamento recusado pelo Maze Bank. Compra cancelada."
                : "Compra pendente. Aguarde a confirmação antes de tentar novamente.", out message);
        }

        public bool Sell(string doctorId, string vehicleId, string commandId, out string message)
        {
            message = null;
            if (!ValidDoctor(doctorId) || !ValidCommand(commandId)) return Fail("Sessão do médico indisponível.", out message);
            var previous = store.FindBySaleCommand(commandId);
            if (previous != null)
            {
                if (previous.OwnerId != doctorId || previous.Id != vehicleId) return Fail("Esse comando de venda já foi utilizado.", out message);
                return FinishSale(previous, out message);
            }
            var record = store.FindById(vehicleId);
            if (record == null || record.OwnerId != doctorId || record.State == DoctorVehicleStates.Retired ||
                record.State == DoctorVehicleStates.Sold || record.State == DoctorVehicleStates.InService ||
                record.State == DoctorVehicleStates.PendingPurchase || record.State == DoctorVehicleStates.PendingSale)
                return Fail("Esse veículo não pode ser vendido.", out message);
            if (!HasEligibleReplacement(doctorId, record.Id)) return Fail("Mantenha pelo menos um veículo próprio elegível na frota.", out message);
            bool exists = runtime.TryFindOwned(record, out bool destroyed, out bool occupied, out bool scanComplete);
            if (!scanComplete) return Fail("Aguarde a verificação segura do veículo e tente novamente.", out message);
            if (occupied) return Fail("Saia do veículo antes de vendê-lo.", out message);
            if (exists && runtime.TryCapture(record, out var current)) record = current;
            int value = ResaleValue(record);
            string replacement = store.ActiveVehicleId(doctorId) == record.Id
                ? store.FindAllByOwner(doctorId).FirstOrDefault(x => x.Id != record.Id && Eligible(x))?.Id
                : null;
            if (replacement == null && store.ActiveVehicleId(doctorId) == record.Id)
                return Fail("Não há outro veículo elegível para assumir como ativo.", out message);
            if (exists && !runtime.TryDeleteOwned(record, out occupied, out string deleteError))
                return Fail(occupied ? "Saia do veículo antes de vendê-lo." : "Não foi possível liberar o veículo: " + deleteError, out message);
            if (!store.BeginSale(doctorId, record.Id, replacement, commandId, value))
                return Fail("A venda não foi registrada. O veículo poderá voltar à frota automaticamente.", out message);
            var pending = store.FindBySaleCommand(commandId);
            return FinishSale(pending, out message);
        }

        private void Push(DoctorVehicleRecord record, string title, string message, string destination) =>
            notifications?.Push(record.OwnerId, Ride4uApp.AppId, title, message, destination);

        private string PurchaseReceipt(DoctorVehicleRecord record) =>
            $"{runtime.VehicleDisplayName(record.Model)} entrou na sua frota. Débito de ${record.PurchasePrice:N0} no Maze Bank.";

        private string SaleReceipt(DoctorVehicleRecord record) =>
            $"{runtime.VehicleDisplayName(record.Model)} vendido. Crédito de ${record.SaleValue:N0} no Maze Bank.";

        private bool FinishSale(DoctorVehicleRecord record, out string message)
        {
            if (!ReconcileSale(record))
                return Fail("Venda pendente. Aguarde a confirmação do crédito.", out message);
            message = SaleReceipt(record);
            return true;
        }

        public bool Activate(string doctorId, string vehicleId, out string message)
        {
            message = null;
            if (!ValidDoctor(doctorId)) return Fail("Sessão do médico indisponível.", out message);
            string result = null;
            bool started = requestDelivery(doctorId, vehicleId, playerLocation, text => result = text);
            message = result ?? (started ? "Motorista a caminho." : "Não foi possível iniciar a entrega.");
            if (!started) return false;
            ClearModsCache();
            return true;
        }

        public bool Repair(string doctorId, string vehicleId, string commandId, out string message)
        {
            var record = FindServiceable(doctorId, vehicleId, out message);
            if (record == null) return false;
            return StartService(record, "repair", store.ActiveVehicleId(doctorId) != vehicleId, Ride4uVehicle.RepairPrice, commandId, out message);
        }

        public Ride4uModOption[] Modifications(string doctorId, string vehicleId, out string message)
        {
            message = null;
            var record = FindServiceable(doctorId, vehicleId, out message);
            if (record == null) return Array.Empty<Ride4uModOption>();
            if (cachedModsVehicleId == vehicleId && cachedMods != null) return CopyMods(cachedMods);
            if (!runtime.TryGetModificationOptions(record, out var options, out string error))
            { message = error; return Array.Empty<Ride4uModOption>(); }
            cachedModsVehicleId = vehicleId;
            cachedMods = options;
            return CopyMods(options);
        }

        public bool PreviewModification(string doctorId, string vehicleId, int type, bool toggle, int value, out string message)
        {
            message = null;
            if (!ValidDoctor(doctorId)) return Fail("Sessão do médico indisponível.", out message);
            if (previewOriginal != null && (previewOwner != doctorId || previewVehicleId != vehicleId)) CancelPreview(previewOwner);
            var record = store.FindById(vehicleId);
            if (record == null || record.OwnerId != doctorId || record.Id != store.ActiveVehicleId(doctorId) ||
                record.State != DoctorVehicleStates.Available) return Fail("Ative e materialize um veículo disponível para pré-visualizar modificações.", out message);
            bool exists = runtime.TryFindOwned(record, out _, out bool occupied, out bool complete);
            if (!complete) return Fail("Aguarde a verificação segura do veículo e tente novamente.", out message);
            if (!exists) return Fail("O veículo precisa estar materializado para pré-visualizar modificações.", out message);
            if (occupied) return Fail("Saia do veículo antes de pré-visualizar modificações.", out message);
            if (previewOriginal == null)
            {
                if (!runtime.TryCapture(record, out previewOriginal)) return Fail("Não foi possível salvar o estado original da prévia.", out message);
                previewCurrent = previewOriginal.Copy(); previewOwner = doctorId; previewVehicleId = vehicleId;
            }
            if (!runtime.TrySetModification(record, type, toggle, value, out string error)) return Fail(error, out message);
            if (!runtime.TryCapture(record, out previewCurrent)) return Fail("Não foi possível capturar a prévia. Reverta para o estado original.", out message);
            cachedMods = null;
            message = "Prévia aplicada. Confirme para enviar à oficina ou feche a tela para desfazer.";
            return true;
        }

        public bool CommitModifications(string doctorId, string vehicleId, bool remote, string commandId, out string message)
        {
            message = null;
            if (previewOriginal == null || previewOwner != doctorId || previewVehicleId != vehicleId)
                return Fail("Escolha uma modificação para criar uma prévia.", out message);
            var record = store.FindById(vehicleId);
            if (record == null || record.State != DoctorVehicleStates.Available) return Fail("O veículo não está disponível.", out message);
            var original = previewOriginal.Copy();
            var desired = previewCurrent.Copy();
            desired.ServiceOriginalModIndices = (int[])original.ModIndices.Clone();
            desired.ServiceOriginalModVariations = (bool[])original.ModVariations.Clone();
            desired.ServiceOriginalToggleMods = (bool[])original.ToggleMods.Clone();
            desired.ServiceOriginalPrimaryColor = original.PrimaryColor;
            desired.ServiceOriginalSecondaryColor = original.SecondaryColor;
            desired.ServiceOriginalPearlescentColor = original.PearlescentColor;
            desired.ServiceOriginalRimColor = original.RimColor;
            desired.ServiceOriginalWheelType = original.WheelType;
            desired.ServiceOriginalWindowTint = original.WindowTint;
            desired.ServiceOriginalLivery = original.Livery;
            desired.ServiceOriginalHasCustomPrimary = original.HasCustomPrimary;
            desired.ServiceOriginalCustomPrimaryRed = original.CustomPrimaryRed;
            desired.ServiceOriginalCustomPrimaryGreen = original.CustomPrimaryGreen;
            desired.ServiceOriginalCustomPrimaryBlue = original.CustomPrimaryBlue;
            desired.ServiceOriginalHasCustomSecondary = original.HasCustomSecondary;
            desired.ServiceOriginalCustomSecondaryRed = original.CustomSecondaryRed;
            desired.ServiceOriginalCustomSecondaryGreen = original.CustomSecondaryGreen;
            desired.ServiceOriginalCustomSecondaryBlue = original.CustomSecondaryBlue;
            bool success = StartService(desired, "modification", remote, 125, commandId, out message);
            if (success) { ClearPreview(); ClearModsCache(); }
            else runtime.TryRestoreSnapshot(record, original, out _);
            return success;
        }

        public void CancelPreview(string doctorId)
        {
            if (previewOriginal == null || (doctorId != null && previewOwner != doctorId)) return;
            var current = store.FindById(previewVehicleId);
            if (current != null) runtime.TryRestoreSnapshot(current, previewOriginal, out _);
            ClearPreview();
            ClearModsCache();
        }

        internal void Dispose()
        {
            CancelPreview(null);
            disposed = true;
        }

        private bool StartService(DoctorVehicleRecord source, string kind, bool remote, int fee, string commandId, out string message)
        {
            message = null;
            if (!ValidCommand(commandId)) return Fail("Identificador de serviço inválido.", out message);
            if (store.FindById(source.Id)?.State == DoctorVehicleStates.InService)
                return Fail("Esse veículo já está na oficina.", out message);
            var record = source.Copy();
            bool exists = runtime.TryFindOwned(record, out _, out bool occupied, out bool complete);
            if (!complete) return Fail("Aguarde a verificação segura do veículo e tente novamente.", out message);
            if (occupied) return Fail("Saia do veículo antes de iniciar o serviço.", out message);
            bool stored = remote && kind == "repair" && record.State == DoctorVehicleStates.Reserved;
            bool remoteRecord = stored || remote && (record.State == DoctorVehicleStates.Available ||
                record.State == DoctorVehicleStates.Lost || record.State == DoctorVehicleStates.Destroyed);
            if (!exists && !remoteRecord)
                return Fail("Leve o veículo à oficina e desembarque.", out message);
            if (kind == "repair" && exists)
            {
                if (!runtime.TryCapture(record, out var current)) return Fail("Não foi possível confirmar a condição atual do veículo.", out message);
                record = current;
            }
            if (!record.Valid() || (!stored && record.Location == null)) return Fail("O veículo não tem um local salvo para iniciar o serviço.", out message);
            if (!remote && !AtWorkshop(record, out _))
                return Fail("O veículo e o médico precisam estar em um ponto físico Ride4U.", out message);
            int hours = DurationHours(kind, commandId);
            record.PreviousState = record.State;
            record.State = DoctorVehicleStates.InService;
            record.ServiceCommandId = commandId;
            record.ServiceKind = kind;
            record.ServiceFee = fee;
            record.ServiceDueTicks = UniversityRuntime.Now().AddHours(hours).Ticks;
            record.ServicePaid = false;
            record.ServiceRefundPending = false;
            if (!store.Save(record)) return Fail("Não foi possível reservar o serviço: " + store.Error, out message);
            if (!debit(source.OwnerId, fee, "Ride4U: " + (kind == "repair" ? "reparo" : "modificações"), commandId + ":debit"))
            {
                RestoreFromService(record);
                return Fail("Saldo insuficiente ou carteira indisponível.", out message);
            }
            record.ServicePaid = true;
            if (!store.Save(record)) log("Ride4U service payment committed; service record will reconcile on next tick: " + commandId);
            if (!runtime.TryDeleteOwned(record, out occupied, out string deleteError))
            {
                record.ServiceRefundPending = true;
                if (store.Save(record) && credit(source.OwnerId, fee,
                    "Ride4U: reembolso de serviço interrompido", commandId + ":refund"))
                    RestoreFromService(record);
                else log("Ride4U service interruption refund is pending durable retry: " + commandId);
                return Fail(occupied ? "Serviço interrompido porque o veículo foi ocupado." : "Serviço interrompido: " + deleteError, out message);
            }
            message = $"{runtime.VehicleDisplayName(record.Model)} na oficina por {hours} h. Valor de ${fee:N0}.";
            ClearModsCache();
            return true;
        }

        private void ReconcilePurchase(DoctorVehicleRecord record)
        {
            if (record == null || record.State != DoctorVehicleStates.PendingPurchase || !ValidDoctor(record.OwnerId)) return;
            if (debit(record.OwnerId, record.PurchasePrice, "Ride4U: compra " + runtime.VehicleDisplayName(record.Model),
                record.PurchaseCommandId + ":debit"))
            {
                if (!store.CompletePurchase(record.PurchaseCommandId))
                    log("Ride4U purchase paid and awaiting durable completion: " + record.PurchaseCommandId);
            }
            else store.CancelPendingPurchase(record.PurchaseCommandId);
        }

        private bool ReconcileSale(DoctorVehicleRecord record)
        {
            if (record == null) return false;
            if (record.State == DoctorVehicleStates.Sold) return true;
            if (record.State != DoctorVehicleStates.PendingSale) return false;
            bool exists = runtime.TryFindOwned(record, out _, out bool occupied, out bool complete);
            if (!complete || occupied) return false;
            if (exists && !runtime.TryDeleteOwned(record, out occupied, out _)) return false;
            if (credit(record.OwnerId, record.SaleValue, "Ride4U: venda " + runtime.VehicleDisplayName(record.Model),
                record.SaleCommandId + ":credit"))
            {
                if (!store.CompleteSale(record.SaleCommandId)) return false;
                store.RemoveSold(record.Id);
                return true;
            }
            return false;
        }

        private void UpdateService(DoctorVehicleRecord record, DateTime gameNow)
        {
            if (record.ServiceRefundPending)
            {
                if (credit(record.OwnerId, record.ServiceFee, "Ride4U: reembolso de serviço interrompido",
                    record.ServiceCommandId + ":refund")) RestoreFromService(record);
                return;
            }
            if (!record.ServicePaid)
            {
                if (!debit(record.OwnerId, record.ServiceFee, "Ride4U: " + record.ServiceKind,
                    record.ServiceCommandId + ":debit"))
                { RestoreFromService(record); return; }
                record.ServicePaid = true;
                if (!store.Save(record)) return;
            }
            bool exists = runtime.TryFindOwned(record, out _, out bool occupied, out bool complete);
            if (!complete || occupied) return;
            if (exists && !runtime.TryDeleteOwned(record, out occupied, out _)) return;
            if (record.ServiceDueTicks > gameNow.Ticks) return;
            if (record.ServiceKind == "repair")
            {
                record.EngineHealth = 1000; record.BodyHealth = 1000;
            }
            record.State = record.PreviousState == DoctorVehicleStates.Reserved ? DoctorVehicleStates.Reserved : DoctorVehicleStates.Available;
            record.PreviousState = null;
            record.ServiceCommandId = null; record.ServiceKind = null; record.ServiceFee = 0;
            record.ServiceDueTicks = 0; record.ServicePaid = false; record.ServiceRefundPending = false;
            ClearServiceRollback(record);
            if (store.Save(record))
            {
                Push(record, "Serviço concluído", runtime.VehicleDisplayName(record.Model) + " voltou da oficina.", "fleet");
                log("Ride4U service completed for " + record.Id + ".");
            }
        }

        private void RestoreFromService(DoctorVehicleRecord service)
        {
            var record = store.FindById(service.Id);
            if (record == null || record.State != DoctorVehicleStates.InService) return;
            record.State = record.PreviousState ?? DoctorVehicleStates.Available;
            RestoreOriginalModificationData(record);
            record.PreviousState = null; record.ServiceCommandId = null; record.ServiceKind = null;
            record.ServiceFee = 0; record.ServiceDueTicks = 0; record.ServicePaid = false; record.ServiceRefundPending = false;
            ClearServiceRollback(record);
            if (!store.Save(record)) log("Ride4U service rollback could not be persisted for " + record.Id + ": " + store.Error);
            else if (service.ServiceRefundPending)
                Push(record, "Reembolso confirmado", $"O Maze Bank devolveu ${service.ServiceFee:N0} pelo serviço interrompido.", "workshop");
        }

        private DoctorVehicleRecord FindServiceable(string doctorId, string vehicleId, out string message)
        {
            message = null;
            if (!ValidDoctor(doctorId)) { message = "Sessão do médico indisponível."; return null; }
            var record = store.FindById(vehicleId);
            if (record == null || record.OwnerId != doctorId ||
                (record.State != DoctorVehicleStates.Reserved && record.State != DoctorVehicleStates.Available && record.State != DoctorVehicleStates.Lost && record.State != DoctorVehicleStates.Destroyed))
            { message = "O veículo não está disponível para serviço."; return null; }
            return record;
        }

        private bool AtWorkshop(DoctorVehicleRecord record, out string workshop)
        {
            workshop = null;
            if (playerLocation == null || record?.Location == null ||
                Game.Player.Character == null || !Game.Player.Character.Exists() || Game.Player.Character.IsInVehicle()) return false;
            foreach (var point in Workshops)
            {
                if (runtime.IsNear(point.Location, playerLocation, 30f) && runtime.IsNear(point.Location, record.Location, 32f))
                { workshop = point.Name; return true; }
            }
            return false;
        }

        private bool HasEligibleReplacement(string doctorId, string excludeId) => store.FindAllByOwner(doctorId)
            .Any(x => x.Id != excludeId && Eligible(x));

        private static bool Eligible(DoctorVehicleRecord record) => record != null &&
            (record.State == DoctorVehicleStates.Reserved || record.State == DoctorVehicleStates.Available) &&
            record.EngineHealth > 0 && record.BodyHealth > 0;

        private int ResaleValue(DoctorVehicleRecord record)
        {
            int basePrice = Catalog.Where(x => x.Model == record.Model && !x.Used)
                .Select(x => x.Price).DefaultIfEmpty(Math.Max(5000, record.PurchasePrice)).First();
            double engine = Math.Max(0, Math.Min(1000, record.EngineHealth)) / 1000d;
            double body = Math.Max(0, Math.Min(1000, record.BodyHealth)) / 1000d;

            double condition = (engine + body) / 2d;
            return Math.Max(100, (int)Math.Round(basePrice * .4 * (.4 + .6 * condition)));
        }

        private bool ValidDoctor(string id) => !disposed && !string.IsNullOrWhiteSpace(id) && profileExists(id);
        private static bool ValidCommand(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 128 &&
            value.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == ':');
        private static bool Fail(string text, out string message) { message = text; return false; }
        private static string DisplayState(DoctorVehicleRecord record) => record.State == DoctorVehicleStates.InService
            ? "Na oficina" : record.State == DoctorVehicleStates.Destroyed ? "Danificado" :
            record.State == DoctorVehicleStates.Lost ? "Não localizado" : record.State == DoctorVehicleStates.Reserved
                ? "Na frota" : "";

        private int NewOwnershipToken()
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                byte[] bytes = Guid.NewGuid().ToByteArray();
                int token = BitConverter.ToInt32(bytes, 0) & int.MaxValue;
                if (token > 0 && store.FindByToken(token) == null) return token;
            }
            throw new InvalidOperationException("Could not allocate a unique vehicle ownership token.");
        }

        private static int DurationHours(string kind, string commandId)
        {
            unchecked
            {
                int hash = 17;
                foreach (char value in commandId) hash = hash * 31 + value;
                return kind == "repair" ? 1 + (int)((uint)hash % 6) : 1 + (int)((uint)hash % 3);
            }
        }

        private static string OfferId(OfferSpec offer) =>
            "ride4u-v" + CatalogVersion + "-" + offer.Model + (offer.Used ? "-used" : "-new");

        private static OfferSpec[] BuildCatalog()
        {
            var items = new List<OfferSpec>
            {
                New("blista", 18000), New("asea", 16500), New("dilettante", 22500), New("primo", 21500),
                New("prairie", 28000), New("stanier", 32000), New("tailgater", 52000), New("fugitive", 48000),
                New("oracle", 61000), New("felon", 65000), New("sentinel", 57000), New("zion", 49000),
                New("buffalo", 68000), New("sultan", 92000), New("kuruma", 108000), New("comet2", 145000),
                New("ninef", 168000), New("carbonizzare", 185000), New("bati", 28000), New("akuma", 24000),
                New("sanchez", 16500), New("double", 22000), New("vader", 19500), New("faggio", 11000)
            };
            items.Add(Used("blista", 11200));
            items.Add(Used("primo", 12800));
            items.Add(Used("tailgater", 36000));
            items.Add(Used("sentinel", 39000));
            items.Add(Used("sultan", 62000));
            items.Add(Used("bati", 17900));
            items.Add(Used("sanchez", 10400));
            return items.ToArray();
        }

        private static OfferSpec New(string model, int price) => new OfferSpec { Model = model, Price = price };
        private static OfferSpec Used(string model, int price) => new OfferSpec
        { Model = model, Price = price, Used = true, Engine = 610, Body = 740 };
        private static Ride4uOffer CopyOffer(Ride4uOffer source) => new Ride4uOffer
        {
            Id = source.Id, Model = source.Model, Name = source.Name, Price = source.Price,
            Used = source.Used, Motorcycle = source.Motorcycle, Engine = source.Engine, Body = source.Body
        };

        private static Ride4uModOption[] CopyMods(IEnumerable<Ride4uModOption> source) => source.Select(x => new Ride4uModOption
        {
            Type = x.Type, Current = x.Current, Count = x.Count, Label = x.Label,
            Toggle = x.Toggle, CurrentName = x.CurrentName,
            Values = x.Values == null ? null : (int[])x.Values.Clone()
        }).ToArray();

        private static void RestoreOriginalModificationData(DoctorVehicleRecord record)
        {
            if (record.ServiceOriginalModIndices == null) return;
            record.ModIndices = (int[])record.ServiceOriginalModIndices.Clone();
            record.ModVariations = record.ServiceOriginalModVariations == null ? new bool[50] : (bool[])record.ServiceOriginalModVariations.Clone();
            record.ToggleMods = record.ServiceOriginalToggleMods == null ? new bool[6] : (bool[])record.ServiceOriginalToggleMods.Clone();
            record.PrimaryColor = record.ServiceOriginalPrimaryColor;
            record.SecondaryColor = record.ServiceOriginalSecondaryColor;
            record.PearlescentColor = record.ServiceOriginalPearlescentColor;
            record.RimColor = record.ServiceOriginalRimColor;
            record.WheelType = record.ServiceOriginalWheelType;
            record.WindowTint = record.ServiceOriginalWindowTint;
            record.Livery = record.ServiceOriginalLivery;
            record.HasCustomPrimary = record.ServiceOriginalHasCustomPrimary;
            record.CustomPrimaryRed = record.ServiceOriginalCustomPrimaryRed;
            record.CustomPrimaryGreen = record.ServiceOriginalCustomPrimaryGreen;
            record.CustomPrimaryBlue = record.ServiceOriginalCustomPrimaryBlue;
            record.HasCustomSecondary = record.ServiceOriginalHasCustomSecondary;
            record.CustomSecondaryRed = record.ServiceOriginalCustomSecondaryRed;
            record.CustomSecondaryGreen = record.ServiceOriginalCustomSecondaryGreen;
            record.CustomSecondaryBlue = record.ServiceOriginalCustomSecondaryBlue;
        }

        private static void ClearServiceRollback(DoctorVehicleRecord record)
        {
            record.ServiceOriginalModIndices = null;
            record.ServiceOriginalModVariations = null;
            record.ServiceOriginalToggleMods = null;
        }

        private void ClearModsCache() { cachedModsVehicleId = null; cachedMods = null; }
        private void ClearPreview() { previewOwner = null; previewVehicleId = null; previewOriginal = null; previewCurrent = null; }
    }
}
