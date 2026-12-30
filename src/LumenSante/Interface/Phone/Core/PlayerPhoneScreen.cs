using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using LumenSante.Apps;
using LumenSante.Apps.MazeBank;
using LumenSante.Apps.Ride4u;
using LumenSante.Runtime;

namespace LumenSante.Interface
{
    /// <summary>Owns the phone session, navigation, and gameplay input.</summary>
    internal sealed class PlayerPhoneScreen : IDisposable
    {
        private const int DeviceAnimationMilliseconds = 240;
        private const int PageAnimationMilliseconds = 280;
        private const int CursorScrollUp = 241;
        private const int CursorScrollDown = 242;
        private const int CursorCancel = 238;
        private static readonly Control[] WalkingControls =
        {
            Control.MoveLeftRight, Control.MoveUpDown,
            Control.MoveUpOnly, Control.MoveDownOnly, Control.MoveLeftOnly, Control.MoveRightOnly
        };
        private readonly PlayerPhoneRenderer renderer;
        private readonly NativePlayerPhonePresentation pedPresentation;
        private readonly PhoneAppRegistry appRegistry;
        private readonly PhoneNotificationService notifications;
        private readonly HashSet<string> audioPlayed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Action<string> log;
        private bool open;
        private bool pendingOpen;
        private bool deviceClosing;
        private bool deviceAnimating;
        private bool pageAnimating;
        private PhonePage page;
        private PhonePage previousPage;
        private IPhoneApp activeApp;
        private string appError;
        private PhoneModal errorModal;
        private PhoneModal CurrentModal => page == PhonePage.App ? activeApp?.Dialogs.Current ?? errorModal : null;
        private Academics.IAcademicService academics;
        private PhoneAcademics appAcademics;
        private IPhoneUlsaEvents ulsaEventSource;
        private PhoneUlsaEvents appUlsaEvents;
        private IRide4uService ride4uSource;
        private PhoneRide4u appRide4u;
        private AgendaFeed agenda;
        internal Persistence.EstateService Estates { get; set; }
        private PhoneEstates appEstates;
        internal DutySchedule Duty;
        internal Func<string, LshpShift> CurrentShift;
        private string doctorId;
        private string observedDoctorId;
        private string doctorName;
        private DateTime? createdUtc;
        private DateTime deviceAnimationStarted;
        private DateTime pageAnimationStarted;
        private readonly PhoneNotificationPreviewTimer previewTimer = new PhoneNotificationPreviewTimer();
        private (float X, float Y)? centerPull;
        private float openingOffset;
        private int notificationScroll;

        internal PlayerPhoneScreen(string assetDirectory, string textureCache, Action<string> log,
            PhoneNotificationService notifications, Persistence.HealthSettings health, Action<Persistence.StaffUniform> edit)
        {
            appRegistry = new PhoneAppRegistry(health, edit);
            this.log = log;
            this.notifications = notifications;
            renderer = new PlayerPhoneRenderer(assetDirectory, textureCache, log, appRegistry.Apps);
            pedPresentation = new NativePlayerPhonePresentation(log);
        }

        internal bool IsOpen => open;

        internal void Interrupt() => Close();

        internal void Update(bool available, string activeDoctorId, string activeDoctor, DateTime? activeCreatedUtc,
            Func<PhoneWalletSnapshot> activeWalletReader, Academics.IAcademicService academicService,
            IPhoneUlsaEvents eventService, IRide4uService ride4uService)
        {
            // Called from the first plugin tick, including startup before a doctor is active.
            renderer.PreloadRide4u(ride4uService, activeApp?.View as Ride4uView);
            if (activeApp == null && page == PhonePage.Home)
                renderer.Preload(activeDoctorId, activeDoctor, activeCreatedUtc, activeWalletReader);

            bool phonePressed = Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, (int)Control.Phone) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.Phone);

            if (!available)
            {
                Close();
                return;
            }

            if (open && !string.Equals(doctorId, activeDoctorId, StringComparison.Ordinal))
            {
                Close();
                return;
            }
            notifications.BeginSession(activeDoctorId);
            if (!string.Equals(observedDoctorId, activeDoctorId, StringComparison.Ordinal))
            {
                audioPlayed.Clear();
                previewTimer.Clear();
                observedDoctorId = activeDoctorId;
            }
            PlayNewNotificationSounds();
            if (open && page == PhonePage.Notifications && notifications.Latest != null &&
                notifications.Latest.State == PhoneNotificationState.Unread)
                FocusLatestNotification();
            MarkVisibleNotificationsPresented();

            if (!open && (phonePressed || pendingOpen))
            {
                pendingOpen = !renderer.DeviceReady;
                if (pendingOpen) return;
                open = true;
                doctorId = activeDoctorId;
                page = notifications.ActiveCount > 0 ? PhonePage.Notifications : PhonePage.Home;
                previousPage = page;
                FocusLatestNotification();
                openingOffset = PhoneFrameLayout.PreviewOffset(previewTimer.Progress(DateTime.UtcNow));
                previewTimer.Clear();
                deviceClosing = false;
                deviceAnimating = true;
                deviceAnimationStarted = DateTime.UtcNow;
            }
            pedPresentation.Update(open && !deviceClosing);
            if (!open)
            {
                if (renderer.DeviceReady)
                {
                    var now = DateTime.UtcNow;
                    var preview = previewTimer.CurrentOrNext(notifications, now);
                    if (preview != null) renderer.DrawNotificationPreview(preview, previewTimer.Progress(now));
                }
                return;
            }

            academics = academicService;
            ulsaEventSource = eventService;
            ride4uSource = ride4uService;
            doctorName = activeDoctor ?? string.Empty;
            createdUtc = activeCreatedUtc;
            if (page == PhonePage.App && activeApp != null)
                UpdateActiveApp(CreateAppContext(activeApp.Id, activeWalletReader));
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);
            foreach (Control direction in WalkingControls)
                Function.Call(Hash.ENABLE_CONTROL_ACTION, 0, (int)direction, true);

            float mouseX = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, (int)Control.CursorX);
            float mouseY = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, (int)Control.CursorY);
            bool click = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.CursorAccept) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.CursorAccept);
            bool back = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.FrontendCancel) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.FrontendCancel) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, CursorCancel) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, CursorCancel);
            bool scrollUp = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, CursorScrollUp) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, CursorScrollUp);
            bool scrollDown = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, CursorScrollDown) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, CursorScrollDown);
            var bannerTime = DateTime.UtcNow;
            PhoneNotification banner = null;
            if (page == PhonePage.Notifications || deviceClosing) previewTimer.Clear();
            else if (CurrentModal == null && !deviceAnimating && !pageAnimating && !back &&
                (!centerPull.HasValue || previewTimer.IsActive(bannerTime)))
                banner = previewTimer.CurrentOrNext(notifications, bannerTime);
            bool overBanner = banner != null && new PhoneFrameLayout(1f).IsBannerHovered(mouseX, mouseY);
            if (back) centerPull = null;
            if (centerPull.HasValue &&
                !Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)Control.CursorAccept) &&
                !Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, (int)Control.CursorAccept))
            {
                var start = centerPull.Value;
                centerPull = null;
                click = false;
                if (new PhoneFrameLayout(1f).OpensCenter(start.X, start.Y, mouseX, mouseY))
                {
                    banner = null;
                    previewTimer.Clear();
                    FocusLatestNotification();
                    Navigate(PhonePage.Notifications);
                }
            }
            if (deviceClosing)
            {
                if (Elapsed(deviceAnimationStarted) >= DeviceAnimationMilliseconds) { Close(); return; }
                Draw(mouseX, mouseY, false, activeWalletReader, null, 0);
                return;
            }

            if (back)
            {
                previewTimer.Clear();
                banner = null;
                click = false;
                if (page != PhonePage.Home)
                {
                    if (activeApp?.Dialogs.Dismiss() != true && !SafeBack()) Navigate(PhonePage.Home);
                }
                else BeginClose();
            }

            if (!overBanner && CurrentModal == null && page == PhonePage.App && activeApp != null && (scrollUp || scrollDown))
                SafeInput(new PhoneFrameLayout(DeviceScale()), mouseX, mouseY, scrollUp ? -1 : 1);
            else if (page == PhonePage.Notifications && (scrollUp || scrollDown))
                ScrollNotifications(scrollUp ? -1 : 1);

            Draw(mouseX, mouseY, click, activeWalletReader, banner, previewTimer.Progress(bannerTime));
        }

        private void Draw(float mouseX, float mouseY, bool click, Func<PhoneWalletSnapshot> activeWalletReader,
            PhoneNotification banner, float bannerAlpha)
        {
            float pageProgress = PageProgress();
            IPhoneAppView appView = activeApp?.View;
            if (appView == null && page == PhonePage.App && !string.IsNullOrWhiteSpace(appError))
            {
                if (errorModal == null || errorModal.Message != appError)
                    errorModal = new PhoneModal("App unavailable", appError, "Back", null, null, false);
                appView = new MazeBankView(doctorName, PhoneWalletSnapshot.Unavailable(appError), 0, 3);
            }
            var items = notifications.Ordered;
            PhoneFrameLayout? renderedLayout = renderer.Draw(page, previousPage, doctorName, appView, appError,
                items, notificationScroll, DeviceScale(), DeviceOpacity(),
                DeviceSlideOffset(), pageProgress, pageAnimating, mouseX, mouseY, banner, bannerAlpha,
                CurrentModal, activeApp?.Name ?? "Lumen Santé");
            if (!click || deviceAnimating || pageAnimating || !renderedLayout.HasValue) return;

            PhoneFrameLayout layout = renderedLayout.Value;
            if (CurrentModal != null)
            {
                if (activeApp != null) SafeInput(layout, mouseX, mouseY, 0);
                else if (layout.LocalX(mouseX) >= PhoneModal.Left && layout.LocalX(mouseX) < PhoneModal.Right &&
                    layout.LocalY(mouseY) >= PhoneModal.ButtonTop && layout.LocalY(mouseY) < PhoneModal.ButtonTop + PhoneModal.ButtonHeight)
                    Navigate(PhonePage.Home);
                return;
            }
            if (banner != null && layout.IsBannerHovered(mouseX, mouseY))
            {
                previewTimer.Clear();
                OpenNotification(banner, activeWalletReader);
            }
            else if (layout.IsCloseHovered(mouseX, mouseY))
            {
                if (page == PhonePage.Home) BeginClose();
                else { SafeBack(true); Navigate(PhonePage.Home); }
            }
            else if (page == PhonePage.Home)
                HandleHomeClick(mouseX, mouseY, layout, activeWalletReader);
            else if (page == PhonePage.Notifications)
            {
                for (int row = 0; row < NotificationArtwork.VisibleRows && notificationScroll + row < items.Count; row++)
                {
                    if (!layout.IsNotificationHovered(row, mouseX, mouseY)) continue;
                    var item = items[notificationScroll + row];
                    if (layout.IsDeleteHovered(row, mouseX, mouseY))
                    {
                        notifications.Dismiss(item.Id);
                        ScrollNotifications(0);
                    }
                    else OpenNotification(item, activeWalletReader);
                    return;
                }
            }
            else if (activeApp != null)
            {
                SafeInput(layout, mouseX, mouseY, 0);
                if (activeApp is AgendaApp calendar && calendar.Requested != AgendaTarget.None)
                {
                    var route = AgendaApp.Route(calendar.Requested);
                    if (route.app == null || !appRegistry.Apps.Any(a => a.Id == route.app))
                    {
                        calendar.Unavailable();
                        return;
                    }
                    OpenApp(route.app, activeWalletReader);
                    if (route.page == null && activeApp?.Id == route.app) return;
                    try
                    {
                        if (activeApp is IPhoneAppDestination destination && destination.TryOpenDestination(route.page)) return;
                    }
                    catch (Exception error) { SafeLog("Agenda: " + error.Message); }
                    activeApp?.Dialogs.Show("Agenda", "Destino indisponível.");
                }
            }
        }

        private void PlayNewNotificationSounds()
        {
            foreach (PhoneNotification item in notifications.Ordered)
            {
                if (item.State != PhoneNotificationState.Unread || !audioPlayed.Add(item.Id)) continue;
                PhoneNotificationSound.TryPlay(
                    () => Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Notification", "Phone_SoundSet_Michael", true),
                    SafeLog);
            }
        }

        private void MarkVisibleNotificationsPresented()
        {
            if (!open || page != PhonePage.Notifications) return;
            foreach (PhoneNotification item in notifications.Ordered.Skip(notificationScroll).Take(NotificationArtwork.VisibleRows))
                if (item.State == PhoneNotificationState.Unread) notifications.MarkPresented(item.Id);
        }

        private void ScrollNotifications(int direction)
        {
            int maximum = Math.Max(0, notifications.ActiveCount - NotificationArtwork.VisibleRows);
            notificationScroll = Math.Max(0, Math.Min(maximum, notificationScroll + direction));
        }

        private void FocusLatestNotification()
        {
            PhoneNotification latest = notifications.Latest;
            int index = latest == null ? -1 : notifications.Ordered.ToList().FindIndex(item => item.Id == latest.Id);
            notificationScroll = index;
            ScrollNotifications(0);
        }

        private void OpenNotification(PhoneNotification item, Func<PhoneWalletSnapshot> walletReader)
        {
            if (item == null || !appRegistry.Apps.Any(app => string.Equals(app.Id, item.SenderId, StringComparison.OrdinalIgnoreCase)))
            {
                SafeLog("Phone notification has no registered sender: " + (item?.SenderId ?? "(empty)"));
                return;
            }
            OpenApp(item.SenderId, walletReader);
            if (!string.IsNullOrWhiteSpace(item.Destination) && activeApp is IPhoneAppDestination destination)
            {
                try { destination.TryOpenDestination(item.Destination); }
                catch (Exception error) { SafeLog("Phone notification destination failed: " + error.Message); }
            }
        }

        private void HandleHomeClick(float mouseX, float mouseY, PhoneFrameLayout layout,
            Func<PhoneWalletSnapshot> activeWalletReader)
        {
            if (layout.StartsCenterPull(mouseX, mouseY))
            {
                centerPull = (mouseX, mouseY);
                return;
            }
            for (int i = 0; i < appRegistry.Apps.Count; i++)
            {
                if (!layout.IsShortcutHovered(i, mouseX, mouseY)) continue;
                string id = appRegistry.Apps[i].Id;
                OpenApp(id, activeWalletReader);
                break;
            }
        }

        private void OpenApp(string id, Func<PhoneWalletSnapshot> walletReader)
        {
            DisposeActiveApp();
            errorModal = null;
            try
            {
                activeApp = appRegistry.Create(id);
                activeApp.Open(CreateAppContext(id, walletReader));
                appError = null;
            }
            catch (Exception error)
            {
                appError = "Could not open this app.";
                SafeLog("Phone app " + id + " failed to open: " + error);
                DisposeActiveApp();
            }
            Navigate(PhonePage.App);
        }

        private PhoneAppContext CreateAppContext(string appId,
            Func<PhoneWalletSnapshot> walletReader)
        {
            if (appId == "lshp")
                return new PhoneAppContext(doctorId, doctorName, null, shift: CurrentShift?.Invoke(doctorId));
            if (appId == "phone-agenda")
            {
                if (agenda == null)
                {
                    agenda = new AgendaFeed(SafeLog);
                    if (academics is Academics.University student)
                    {
                        agenda.Register("ulsa", student.Schedule);
                        agenda.Register("events", student.OfficialEvents);
                    }
                    if (ride4uSource != null)
                        agenda.Register("ride4u", (id, now) => AgendaFeed.Repairs(id, ride4uSource.Fleet(id)));
                    if (Duty != null) agenda.Register("career", Duty.Events);
                }
                return new PhoneAppContext(doctorId, doctorName, null, agenda: agenda, gameNow: UniversityRuntime.Now());
            }
            if (appAcademics == null && academics != null) appAcademics = new PhoneAcademics(academics);
            if (appUlsaEvents == null && ulsaEventSource != null) appUlsaEvents = new PhoneUlsaEvents(ulsaEventSource);
            if (appId == "ride4u" && appRide4u == null && ride4uSource != null) appRide4u = new PhoneRide4u(ride4uSource);
            PhoneWalletSnapshot wallet = null;
            if (appId == MazeBankApp.AppId || appId == "ride4u" || appId == "ls-real-estate")
            {
                try { wallet = walletReader == null ? null : walletReader(); }
                catch (Exception error)
                {
                    appError = "Carteira indisponível.";
                    SafeLog("Phone wallet snapshot failed: " + error);
                    wallet = PhoneWalletSnapshot.Unavailable(appError);
                }
            }
            if (appId == "ls-real-estate")
                return new PhoneAppContext(doctorId, doctorName, wallet, estates: appEstates ??= new PhoneEstates(Estates, doctorId));
            if (appId != MazeBankApp.AppId)
            {
                return new PhoneAppContext(doctorId, doctorName, wallet, createdUtc, appAcademics, notifications,
                    appUlsaEvents, appId == "ride4u" ? appRide4u : null);
            }
            return new PhoneAppContext(doctorId, doctorName, wallet, createdUtc, null, notifications);
        }

        private void UpdateActiveApp(PhoneAppContext context)
        {
            if (activeApp == null) return;
            try { activeApp.Update(context); }
            catch (Exception error)
            {
                appError = "This app encountered an error.";
                SafeLog("Phone app " + activeApp.Id + " failed to update: " + error);
                DisposeActiveApp();
            }
        }

        private void SafeInput(PhoneFrameLayout layout, float mouseX, float mouseY, int direction)
        {
            try
            {
                var input = activeApp.Dialogs.Current != null || !(activeApp is MazeBankApp)
                    ? new PhoneAppInput(layout.LocalX(mouseX), layout.LocalY(mouseY), direction)
                    : renderer.MapAppInput(layout.LocalX(mouseX), layout.LocalY(mouseY), direction);
                bool handled = activeApp.HandleInput(input);
                if (direction == 0 && activeApp.View is MazeBankView bank)
                    SafeLog($"Maze Bank click ({input.X:F0}, {input.Y:F0}) handled={handled}, page={bank.Page}");
            }
            catch (Exception error)
            {
                appError = "This app encountered an error.";
                SafeLog("Phone app " + activeApp.Id + " failed to handle input: " + error);
                DisposeActiveApp();
            }
        }

        private bool SafeBack(bool exit = false)
        {
            if (activeApp == null) return false;
            try
            {
                if (!exit && activeApp is IPhoneAppNavigation navigation && navigation.TryGoBack()) return true;
                activeApp.Back();
            }
            catch (Exception error)
            {
                appError = "This app encountered an error.";
                SafeLog("Phone app " + activeApp.Id + " failed to handle back navigation: " + error);
                DisposeActiveApp();
            }
            return false;
        }

        private void DisposeActiveApp()
        {
            appEstates?.Revoke();
            appEstates = null;
            agenda?.Revoke();
            agenda = null;
            appAcademics?.Revoke();
            appAcademics = null;
            appUlsaEvents?.Revoke();
            appUlsaEvents = null;
            appRide4u?.Revoke(doctorId);
            appRide4u = null;
            renderer.ResetAppTransition();
            if (activeApp == null) return;
            try { activeApp.Close(); }
            catch (Exception error) { SafeLog("Phone app close failed: " + error); }
            try { activeApp.Dispose(); }
            catch (Exception error) { SafeLog("Phone app cleanup failed: " + error); }
            activeApp = null;
        }

        private void SafeLog(string message)
        {
            try { log?.Invoke(message); }
            catch { }
        }

        private void Navigate(PhonePage target)
        {
            if (page == target) return;
            if (target == PhonePage.Home)
            {
                agenda?.Revoke();
                agenda = null;
                appAcademics?.Revoke();
                appUlsaEvents?.Revoke();
            }
            previousPage = page;
            page = target;
            pageAnimating = true;
            pageAnimationStarted = DateTime.UtcNow;
        }

        private float PageProgress()
        {
            if (!pageAnimating) return 1f;
            float t = Math.Max(0f, Math.Min(1f,
                (float)(Elapsed(pageAnimationStarted) / PageAnimationMilliseconds)));
            if (t >= 1f)
            {
                pageAnimating = false;
                if (previousPage == PhonePage.App && page != PhonePage.App)
                {
                    DisposeActiveApp();
                    appError = null;
                }
                return 1f;
            }
            return t * t * (3f - 2f * t);
        }

        private float DeviceProgress()
        {
            if (!deviceAnimating) return 1f;
            float t = Math.Max(0f, Math.Min(1f,
                (float)(Elapsed(deviceAnimationStarted) / DeviceAnimationMilliseconds)));
            if (t >= 1f) { deviceAnimating = false; return 1f; }
            return t * t * (3f - 2f * t);
        }

        private float DeviceScale()
        {
            return 1f;
        }

        private float DeviceOpacity() => 1f;

        private float DeviceSlideOffset()
        {
            float progress = deviceClosing ? 1f - DeviceProgress() : DeviceProgress();
            return (1f - progress) * (deviceClosing ? PhoneFrameLayout.HiddenOffset : openingOffset);
        }

        private static double Elapsed(DateTime started) => (DateTime.UtcNow - started).TotalMilliseconds;

        private void BeginClose()
        {
            centerPull = null;
            if (!open || deviceClosing) return;
            deviceClosing = true;
            deviceAnimating = true;
            deviceAnimationStarted = DateTime.UtcNow;
        }

        private void Close()
        {
            centerPull = null;
            pedPresentation.Update(false);
            DisposeActiveApp();
            open = false;
            pendingOpen = false;
            previewTimer.Clear();
            academics = null;
            ride4uSource = null;
            doctorId = null;
            page = PhonePage.Home;
            previousPage = PhonePage.Home;
            notificationScroll = 0;
            doctorName = null;
            appError = null;
            deviceClosing = false;
            deviceAnimating = false;
            pageAnimating = false;
        }

        public void Dispose()
        {
            Close();
            pedPresentation.Dispose();
            renderer.Dispose();
        }
    }
}
