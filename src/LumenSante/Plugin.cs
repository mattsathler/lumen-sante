using System;
using System.IO;
using GTA;
using GTA.Chrono;
using LumenSante.Startup;
using LumenSante.Diagnostics;
using System.Windows.Forms;
using LumenSante.Characters;
using LumenSante.Runtime;
using LumenSante.Interface;
using LumenSante.Persistence;
using LumenSante.Apps;

namespace LumenSante
{
    public sealed class Plugin : Script
    {
        private readonly PluginStart pluginStart;
        private readonly MapStartup mapStartup;
        private readonly NativeStartupWorld mapWorld = new NativeStartupWorld();
        private bool mapsReady;
        private readonly GameClockRate clockRate;
        private readonly HospitalPopulation hospital;
        private readonly DutyRuntime duty;
        private bool clockStarted;
        private bool startupWantedCleared;
        private readonly CharacterCapabilitiesProbe characterProbe;
        private readonly CharacterProvider characters;
        private readonly DeveloperSettingsMenu devSettings;
        private readonly MenuHost menus;
        private bool removedOldPreviews;
        private bool pauseHeaderUnavailable;
        private readonly StoryBlipVisibility storyBlips = new StoryBlipVisibility();
        private readonly DoctorVehicleCoordinator vehicles;
        private Ride4uService ride4u;
        private Ride4uWorkshopBlips workshopBlips;
        private readonly PlayerPhoneScreen phone;
        private readonly UniversityRuntime university;
        private readonly ResidenceRuntime residences;
        private readonly PhoneNotificationService notifications = new PhoneNotificationService(UniversityRuntime.Now);
        private readonly PhoneNotificationCatalog notificationCatalog;
        private readonly UlsaNotificationProducer ulsaNotifications = new UlsaNotificationProducer();
        private bool testClockHeld;
        private bool notificationTestHeld;
        private bool devSettingsHeld;
        private bool locationHeld;
        private bool pauseHeaderLogged;
        private bool pauseHeaderAttemptLogged;

        public Plugin()
        {
            Interval = 0;
            string dataDirectory = Path.Combine(BaseDirectory, "LumenSante");
            notificationCatalog = PhoneNotificationCatalog.Load(
                Path.Combine(dataDirectory, "assets", "phone", "notifications.json"), message => LogRuntime(dataDirectory, message));
            var health = new HealthSettings(dataDirectory);
            phone = new PlayerPhoneScreen(Path.Combine(dataDirectory, "assets"),
                Path.Combine(dataDirectory, "cache", "phone-icons"), message => LogRuntime(dataDirectory, message), notifications, health,
                uniform => characters.OpenUniform(health, uniform));
            var runtime = RuntimeEnvironmentInfo.CaptureCurrent(typeof(Script).Assembly.GetName().Version,
                typeof(Plugin).Assembly.GetName().Version);
            LogRuntime(dataDirectory, "Runtime " + runtime.Describe());
            if (!runtime.CanInitialize)
            {
                LogRuntime(dataDirectory, "Plugin disabled: requires SHVDNE 1.1.0.6 or newer (ASI file version 3.9.0.6+) and API v3.9+. No game natives were called.");
                return;
            }
            mapStartup=new MapStartup(message=>LogRuntime(dataDirectory,message));
            menus = new MenuHost(dataDirectory, message => LogRuntime(dataDirectory, message));
            workshopBlips = new Ride4uWorkshopBlips(storyBlips, LogVehicle);
            characters = new CharacterProvider(menus, dataDirectory);
            university = new UniversityRuntime(storyBlips, message => LogRuntime(dataDirectory, message), notifications,
                characters.TryDebitUlsaEvent, characters.TryRefundUlsaEvent);
            devSettings = new DeveloperSettingsMenu(menus,
                message => LogRuntime(dataDirectory, message), UniversityRuntime.Now, university.ShiftTestDay,
                university.SetTestTime, characters.OpenManager, () => characters.ActiveBalance,
                characters.TryAdjustTestBalance, message => notifications.Push(characters.ActiveId, "maze-bank",
                    "Adjustment declined", message, "statement"));
            CharacterServices.Provider = characters;
            try
            {
                var catalog = EstateCatalog.Load(Path.Combine(dataDirectory,"assets","real-estate"));
                phone.Estates = new EstateService(catalog, characters.EstateWallet, characters.IsCurrent);
                residences = new ResidenceRuntime(phone.Estates, storyBlips, menus, dataDirectory,
                    university.ShowLocation, message => LogRuntime(dataDirectory,message));
            }
            catch (Exception error) { LogRuntime(dataDirectory,"Real estate unavailable: "+error); }
            hospital = new HospitalPopulation(message => LogRuntime(dataDirectory, message), health, dataDirectory);
            duty = new DutyRuntime(menus, dataDirectory, health, hospital, uniform => characters.OpenUniform(health, uniform), phone, notifications, storyBlips, message => LogRuntime(dataDirectory,message));
            hospital.DoctorName = () => characters.ActiveName;
            duty.Pay = characters.PayDuty;
            characters.DoctorChanged = id =>
            {
                if (health.Owner != id) duty.Stop();
                health.Select(id);
            };
            characters.InResidence = () => residences?.Inside == true;
            pluginStart = new PluginStart(dataDirectory, hospital.PrepareArrival,
                (id,point) => residences?.Exterior(id,point) ?? phone.Estates?.Exterior(id,point));
            characters.ForgetSession = pluginStart.ForgetCharacter;
            try
            {
                var vehicleStore = new DoctorVehicleStore(dataDirectory, LogVehicle);
                var vehicleRuntime = new NativeDoctorVehicleRuntime(storyBlips, LogVehicle);
                vehicles = new DoctorVehicleCoordinator(vehicleStore, vehicleRuntime, LogVehicle,
                    message => notifications.Push(characters.ActiveId, "ride4u", "Entrega e frota", message, "fleet"));
                vehicles.ProfileExists = characters.ContainsProfile;
                ride4u = new Ride4uService(vehicleStore, vehicleRuntime, characters.TryDebitRide4u,
                    characters.TryCreditRide4u, (id, vehicleId, location, report) => GuardVehicle(() =>
                        vehicles.RequestFleetDelivery(id, vehicleId, location, report)), characters.ContainsProfile,
                    notifications, LogVehicle);
                characters.ForgetVehicle = id => GuardVehicle(() => vehicles.RetireOwner(id));
                characters.RestoreVehicle = id => GuardVehicle(() => vehicles.RestoreOwner(id));
                LogVehicle("Player-vehicle runtime enabled with corrected ground output pointer and managed exception guards.");
            }
            catch (Exception error) { LogVehicle("Vehicle initialization failed: " + error); }
            characterProbe = new CharacterCapabilitiesProbe(Path.Combine(BaseDirectory, "LumenSante"));
            clockRate = new GameClockRate(() => GameClock.MillisecondsPerGameMinute,
                value => GameClock.MillisecondsPerGameMinute = value, message => LogRuntime(dataDirectory, message));
            Tick += OnTick;
            Aborted += OnAborted;
            KeyDown += OnKeyDown;
            KeyUp += OnKeyUp;
        }

        private static void LogRuntime(string directory, string message)
        {
            try
            {
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, "startup.log"),
                    DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine);
            }
            catch { }
        }

        private void OnTick(object sender, EventArgs args)
        {
            if (!mapsReady)
            {
                if (!mapWorld.PlayerAlive || mapWorld.Interrupted || mapWorld.Switching ||
                    mapWorld.Paused || !mapWorld.Visible) return;
                if (!mapStartup.CanContinue(Environment.TickCount, request=>MapStartupScript.Pending=request)) return;
                mapsReady=true;
            }
            if (!startupWantedCleared)
                startupWantedCleared = NativeStartupWorld.TryClearWantedLevel();
            if (!clockStarted)
            {
                clockStarted = true;
                clockRate.Activate();
            }
            if (!removedOldPreviews && Game.Player.Character != null && Game.Player.Character.Exists())
            {
                removedOldPreviews = true;
                try
                {
                    int removed = CharacterEditorScene.RemoveOrphanedPreviews();
                    if (removed > 0) File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                        DateTime.UtcNow.ToString("O") + " Removed " + removed + " orphaned mugshot previews." + Environment.NewLine);
                }
                catch (Exception error)
                {
                    try { File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                        DateTime.UtcNow.ToString("O") + " Preview cleanup: " + error + Environment.NewLine); } catch { }
                }
            }
            characters.Update();
            string selection = characters.TakeSelectionRequest(out bool returnsFromEditor, out bool restoreCharacter);
            if (selection != null) pluginStart.Select(selection, returnsFromEditor, restoreCharacter);
            pluginStart.Update();
            if (!Game.IsPaused)
            {
                hospital.Update(pluginStart.CanOpenCharacterMenu);
            }
            if (devSettings.IsOpen)
            {
                var player = Game.Player.Character;
                if (!pluginStart.CanOpenCharacterMenu || characters.IsOpen || phone.IsOpen || Game.IsPaused ||
                    GTA.Native.Function.Call<bool>(GTA.Native.Hash.IS_PAUSE_MENU_ACTIVE) || Game.IsCutsceneActive ||
                    Game.IsMissionActive || player == null || !player.Exists() || player.IsDead)
                    devSettings.Close();
                else devSettings.Update();
            }
            string vehicleOwner = characters.ActiveId;
            bool doctorActive = vehicleOwner != null && characters.IsCurrent(vehicleOwner) && !characters.IsEditing &&
                pluginStart.SessionReady && !Game.IsCutsceneActive && !Game.IsMissionActive &&
                !Game.IsPaused && !GTA.Native.Function.Call<bool>(GTA.Native.Hash.IS_PAUSE_MENU_ACTIVE) &&
                Game.Player.Character != null && Game.Player.Character.Exists() && !Game.Player.Character.IsDead;
            if (notifications.BeginSession(doctorActive ? vehicleOwner : null) && doctorActive)
                notificationCatalog.Publish(notifications, UniversityRuntime.Now());
            university.PrepareDoctorChange(doctorActive ? vehicleOwner : null);
            residences?.Update(vehicleOwner, doctorActive, !characters.IsOpen && !phone.IsOpen &&
                !devSettings.IsOpen && !university.Busy && !duty.ComputerOpen, duty.Working);
            bool housingBusy = residences?.Busy == true;
            var academics = characters.Academics.Select(doctorActive ? vehicleOwner : null, UniversityRuntime.Now);
            if (!Game.IsPaused)
                duty.Update(doctorActive ? vehicleOwner : null, academics,
                    !housingBusy && !characters.IsOpen && !devSettings.IsOpen && !university.Busy, phone.IsOpen);
            if (doctorActive && !characters.IsOpen)
                ulsaNotifications.Update(academics, true, notifications, UniversityRuntime.Now(), university.Busy);
            university.Update(academics, doctorActive && !housingBusy && !duty.ComputerOpen && !characters.IsOpen && !phone.IsOpen && !devSettings.IsOpen);
            phone.Update(doctorActive && !housingBusy && !duty.ComputerOpen && !menus.HasFocus && !characters.IsOpen && !university.Busy && !devSettings.IsOpen, characters.ActiveId,
                characters.ActiveName, characters.ActiveCreatedUtc, () => characters.ActivePhoneWallet, academics, university, ride4u);
            if (characters.IsEditing && phone.IsOpen) phone.Interrupt();
            CharacterLocation vehiclePlayerPosition = null;
            if (doctorActive)
            {
                var position = Game.Player.Character.Position;
                vehiclePlayerPosition = new CharacterLocation { X = position.X, Y = position.Y, Z = position.Z, Heading = Game.Player.Character.Heading };
            }
            ride4u?.Update(doctorActive ? vehicleOwner : null, vehiclePlayerPosition, UniversityRuntime.Now());
            vehicles?.Update(doctorActive ? vehicleOwner : null, doctorActive ? characters.ActiveName : null, vehiclePlayerPosition);
            workshopBlips?.Update(doctorActive && ride4u != null);
            storyBlips.Update(doctorActive);
            if (doctorActive && !characters.IsOpen && !devSettings.IsOpen)
            {
                // Reserve the vanilla phone control for the custom phone only during a valid doctor session.
                GTA.Native.Function.Call(GTA.Native.Hash.DISABLE_CONTROL_ACTION, 0, (int)GTA.Control.Phone, true);
                GTA.Native.Function.Call(GTA.Native.Hash.DISABLE_CONTROL_ACTION, 2, (int)GTA.Control.Phone, true);
                DoctorWalletHud.SuppressStoryMoney();
            }
            if (!Game.IsPaused) { pauseHeaderLogged = false; pauseHeaderAttemptLogged = false; }
            menus.Process(Game.IsPaused || GTA.Native.Function.Call<bool>(GTA.Native.Hash.IS_PAUSE_MENU_ACTIVE));
            UpdatePauseHeader("tick");
        }

        private void OnAborted(object sender, EventArgs args)
        {
            if (MapStartupScript.Pending==mapStartup) MapStartupScript.Pending=null;
            hospital.SaveVisits();
            devSettings.Close();
            residences?.Dispose();
            menus.HideAll();
            duty.Stop(unloading:true);
            hospital.Clear();
            clockRate.Dispose();
            university.Dispose();
            try { vehicles?.Dispose(); }
            catch (Exception error) { LogVehicle("Vehicle unload failed: " + error); }
            try { ride4u?.Dispose(); }
            catch (Exception error) { LogVehicle("Ride4U cleanup failed: " + error); }
            phone.Dispose();
            notifications.Clear();
            try { workshopBlips?.Dispose(); }
            catch (Exception error) { LogVehicle("Ride4U workshop blip cleanup failed: " + error); }
            storyBlips.Dispose();
            try { pluginStart.Dispose(); }
            finally
            {
                try { characters.Dispose(); }
                finally { if (ReferenceEquals(CharacterServices.Provider, characters)) CharacterServices.Provider = null; }
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs args)
        {
            // SHVDN does not dispatch Tick while the vanilla pause freezes the game.
            // Keyboard events still arrive, so refresh the header while navigating it.
            if (duty.ComputerOpen) return;
            bool pauseMenu = Game.IsPaused || GTA.Native.Function.Call<bool>(GTA.Native.Hash.IS_PAUSE_MENU_ACTIVE);
            if (pauseMenu || args.KeyCode == Keys.Escape || args.KeyCode == Keys.P)
            {
                university.Cancel();
                residences?.Cancel();
            }
            if (residences?.Busy == true && args.KeyCode != Keys.F7) return;
            if (pauseMenu)
            {
                phone.Interrupt();
                menus.HideAll();
                devSettings.Close();
            }
            UpdatePauseHeader("key down");
            if (args.KeyCode == Keys.F6 && !args.Control && !args.Alt && !args.Shift)
            {
                if (devSettingsHeld) return;
                devSettingsHeld = true;
                if (devSettings.IsOpen) devSettings.Close();
                else if (pluginStart.CanOpenCharacterMenu && !characters.IsOpen && !phone.IsOpen && !university.Busy &&
                    !pauseMenu && !Game.IsCutsceneActive && !Game.IsMissionActive &&
                    Game.Player.Character != null && Game.Player.Character.Exists() && !Game.Player.Character.IsDead)
                    devSettings.Open();
                else if (university.Busy)
                    GTA.UI.Notification.PostTicker("Lumen Santé: close the ULSA activity before opening developer settings.", false, false);
                return;
            }
            if (devSettings.IsOpen) return;
            if (args.KeyCode == Keys.F7 && args.Modifiers == Keys.None)
            {
                if (locationHeld) return;
                locationHeld = true;
                if (!pauseMenu && !characters.IsOpen && !phone.IsOpen && !university.Busy && pluginStart.SessionReady)
                {
                    if (residences == null) university.ShowLocation();
                    else residences.Developer();
                }
                return;
            }
            if (args.KeyCode == Keys.F8 && args.Control && args.Shift && !args.Alt)
            {
                if (testClockHeld) return;
                testClockHeld = true;
                if (pluginStart.CanOpenCharacterMenu && !characters.IsOpen && !phone.IsOpen &&
                    !Game.IsPaused && !Game.IsCutsceneActive && !Game.IsMissionActive &&
                    characters.ActiveId != null && characters.IsCurrent(characters.ActiveId) && !Game.Player.Character.IsDead)
                    university.AdvanceTestClock(characters.ActiveId);
                return;
            }
            if (args.KeyCode == Keys.F10 && args.Control && args.Shift && !args.Alt)
            {
                if (characters.ActiveId != null && characters.IsCurrent(characters.ActiveId) && !characters.IsOpen &&
                    !Game.IsPaused && !Game.IsCutsceneActive && !Game.IsMissionActive)
                {
                    if (vehicles != null) GuardVehicle(() => vehicles.SimulateLoss(characters.ActiveId, characters.ActiveName));
                    else GTA.UI.Notification.PostTicker("Lumen Santé: o teste de veículo está temporariamente desativado.", false, false);
                }
                else GTA.UI.Notification.PostTicker("Lumen Santé: entre no mundo com um médico ativo e a interface fechada para simular a perda.", false, false);
                return;
            }
            if (args.KeyCode == Keys.F12 && (args.Modifiers == (Keys.Control | Keys.Shift) ||
                (phone.IsOpen && args.Modifiers == Keys.None)))
            {
                if (notificationTestHeld) return;
                notificationTestHeld = true;
                if (pluginStart.CanOpenCharacterMenu && characters.ActiveId != null &&
                    characters.IsCurrent(characters.ActiveId) && !characters.IsOpen && !university.Busy &&
                    !Game.IsPaused && !Game.IsCutsceneActive && !Game.IsMissionActive &&
                    Game.Player.Character != null && Game.Player.Character.Exists() && !Game.Player.Character.IsDead)
                {
                    var item = new PhoneNotification("test:ulsa:" + characters.ActiveId + ":" + Guid.NewGuid().ToString("N"),
                        "ulsa", "ULSA", "Teste de notificação", "Use este aviso para validar a prévia, o centro e o destino do app ULSA.",
                        UniversityRuntime.Now(), PhoneNotificationCategory.Academic, PhoneNotificationPriority.Normal, "schedule");
                    bool accepted = notifications.Publish(item);
                    LogRuntime(Path.Combine(BaseDirectory, "LumenSante"), "Test phone notification accepted=" + accepted + ".");
                }
                else GTA.UI.Notification.PostTicker("Lumen Santé: entre no mundo com um médico ativo para testar notificações.", false, false);
                return;
            }
            if (characters.IsOpen) return;
            if (args.KeyCode != Keys.F9 || !args.Control || !args.Shift || args.Alt) return;
            try
            {
                university.LogLocation();
                characterProbe.Capture(characters.ActiveId, characters.ActiveBalance,
                    vehicles?.CaptureDiagnostics(characters.ActiveId, characters.ActiveName));
                GTA.UI.Notification.PostTicker("Lumen Santé: diagnóstico salvo em LumenSante/diagnostics.", false, false);
            }
            catch (Exception error)
            {
                GTA.UI.Notification.PostTicker("Lumen Santé: falha ao salvar diagnóstico: " + error.Message, false, false);
            }
        }

        private void OnKeyUp(object sender, KeyEventArgs args)
        {
            if (args.KeyCode == Keys.F6) devSettingsHeld = false;
            if (args.KeyCode == Keys.F7) locationHeld = false;
            if (args.KeyCode == Keys.F8) testClockHeld = false;
            if (args.KeyCode == Keys.F12) notificationTestHeld = false;
            // Escape release happens after the frontend has opened on many setups.
            UpdatePauseHeader("key up");
        }

        private bool GuardVehicle(Func<bool> action)
        {
            try { return action(); }
            catch (Exception error)
            {
                LogVehicle("Vehicle action failed: " + error);
                return false;
            }
        }

        private void LogVehicle(string message)
        {
            try
            {
                string directory = Path.Combine(BaseDirectory, "LumenSante");
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, "characters.log"), DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine);
            }
            catch { }
        }

        private void UpdatePauseHeader(string source)
        {
            if (pauseHeaderUnavailable || string.IsNullOrWhiteSpace(characters.ActiveName)) return;
            try
            {
                if (!PauseIdentityHeader.Update(characters.ActiveName))
                {
                    if (!pauseHeaderAttemptLogged && Game.IsPaused)
                    {
                        pauseHeaderAttemptLogged = true;
                        File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                            DateTime.UtcNow.ToString("O") + " Pause header call rejected via " + source + "." + Environment.NewLine);
                    }
                    return;
                }
                if (pauseHeaderLogged) return;
                pauseHeaderLogged = true;
                File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                    DateTime.UtcNow.ToString("O") + " Pause header call accepted via " + source +
                    " for '" + characters.ActiveName + "'." + Environment.NewLine);
            }
            catch (Exception error)
            {
                pauseHeaderUnavailable = true;
                try { File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                    DateTime.UtcNow.ToString("O") + " Pause header unavailable: " + error + Environment.NewLine); } catch { }
            }
        }
    }
}
