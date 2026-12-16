using System;
using GTA;
using GTA.Native;
using LumenSante.Apps;
using LumenSante.Apps.MazeBank;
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
        private static readonly Control[] WalkingControls =
        {
            Control.MoveLeftRight, Control.MoveUpDown,
            Control.MoveUpOnly, Control.MoveDownOnly, Control.MoveLeftOnly, Control.MoveRightOnly
        };
        private readonly PlayerPhoneRenderer renderer;
        private readonly NativePlayerPhonePresentation pedPresentation;
        private readonly PhoneAppRegistry appRegistry = new PhoneAppRegistry();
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
        private Academics.IAcademicService academics;
        private PhoneAcademics appAcademics;
        private string doctorId;
        private string doctorName;
        private DateTime? createdUtc;
        private DateTime deviceAnimationStarted;
        private DateTime pageAnimationStarted;

        internal PlayerPhoneScreen(string assetDirectory, string textureCache, Action<string> log)
        {
            this.log = log;
            renderer = new PlayerPhoneRenderer(assetDirectory, textureCache, log, appRegistry.Apps);
            pedPresentation = new NativePlayerPhonePresentation(log);
        }

        internal bool IsOpen => open;

        internal void Update(bool available, string activeDoctorId, string activeDoctor, DateTime? activeCreatedUtc,
            Func<PhoneWalletSnapshot> activeWalletReader, Academics.IAcademicService academicService)
        {
            // Called from the first plugin tick, including startup before a doctor is active.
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

            if (!open && (phonePressed || pendingOpen))
            {
                pendingOpen = !renderer.DeviceReady;
                if (pendingOpen) return;
                open = true;
                doctorId = activeDoctorId;
                page = PhonePage.Home;
                previousPage = PhonePage.Home;
                deviceClosing = false;
                deviceAnimating = true;
                deviceAnimationStarted = DateTime.UtcNow;
            }
            pedPresentation.Update(open && !deviceClosing);
            if (!open) return;

            academics = academicService;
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
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.FrontendCancel);
            bool scrollUp = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, CursorScrollUp) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, CursorScrollUp);
            bool scrollDown = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, CursorScrollDown) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, CursorScrollDown);

            if (deviceClosing)
            {
                if (Elapsed(deviceAnimationStarted) >= DeviceAnimationMilliseconds) { Close(); return; }
                Draw(mouseX, mouseY, false, activeWalletReader);
                return;
            }

            if (back)
            {
                if (page != PhonePage.Home)
                {
                    if (!SafeBack()) Navigate(PhonePage.Home);
                }
                else BeginClose();
            }

            if (page == PhonePage.App && activeApp != null && (scrollUp || scrollDown))
                SafeInput(new PhoneFrameLayout(DeviceScale()), mouseX, mouseY, scrollUp ? -1 : 1);

            Draw(mouseX, mouseY, click, activeWalletReader);
        }

        private void Draw(float mouseX, float mouseY, bool click, Func<PhoneWalletSnapshot> activeWalletReader)
        {
            float pageProgress = PageProgress();
            IPhoneAppView appView = activeApp?.View;
            if (appView == null && page == PhonePage.App && !string.IsNullOrWhiteSpace(appError))
                appView = new MazeBankView(doctorName, PhoneWalletSnapshot.Unavailable(appError), 0, 3);
            PhoneFrameLayout? renderedLayout = renderer.Draw(page, previousPage, doctorName, appView, appError,
                DeviceScale(), DeviceOpacity(), pageProgress, pageAnimating, mouseX, mouseY);
            if (!click || pageAnimating || !renderedLayout.HasValue) return;

            PhoneFrameLayout layout = renderedLayout.Value;
            if (layout.IsCloseHovered(mouseX, mouseY))
            {
                if (page == PhonePage.Home) BeginClose();
                else { SafeBack(true); Navigate(PhonePage.Home); }
            }
            else if (page == PhonePage.Home)
                HandleHomeClick(mouseX, mouseY, layout, activeWalletReader);
            else if (activeApp != null)
                SafeInput(layout, mouseX, mouseY, 0);
        }

        private void HandleHomeClick(float mouseX, float mouseY, PhoneFrameLayout layout,
            Func<PhoneWalletSnapshot> activeWalletReader)
        {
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
            try
            {
                activeApp = appRegistry.Create(id);
                activeApp.Open(CreateAppContext(id, walletReader));
                appError = null;
            }
            catch (Exception error)
            {
                appError = "Este aplicativo não pôde ser aberto.";
                SafeLog("Phone app " + id + " failed to open: " + error);
                DisposeActiveApp();
            }
            Navigate(PhonePage.App);
        }

        private PhoneAppContext CreateAppContext(string appId,
            Func<PhoneWalletSnapshot> walletReader)
        {
            if (appId != MazeBankApp.AppId)
            {
                if (appAcademics == null && academics != null) appAcademics = new PhoneAcademics(academics);
                return new PhoneAppContext(doctorId, doctorName, null, createdUtc, appAcademics);
            }
            PhoneWalletSnapshot wallet = null;
            try { wallet = walletReader == null ? null : walletReader(); }
            catch (Exception error)
            {
                appError = "Carteira indisponível.";
                SafeLog("Phone wallet snapshot failed: " + error);
                wallet = PhoneWalletSnapshot.Unavailable(appError);
            }
            return new PhoneAppContext(doctorId, doctorName, wallet, createdUtc);
        }

        private void UpdateActiveApp(PhoneAppContext context)
        {
            if (activeApp == null) return;
            try { activeApp.Update(context); }
            catch (Exception error)
            {
                appError = "Este aplicativo encontrou um erro.";
                SafeLog("Phone app " + activeApp.Id + " failed to update: " + error);
                DisposeActiveApp();
            }
        }

        private void SafeInput(PhoneFrameLayout layout, float mouseX, float mouseY, int direction)
        {
            try
            {
                var input = !(activeApp is MazeBankApp)
                    ? new PhoneAppInput(layout.LocalX(mouseX), layout.LocalY(mouseY), direction)
                    : renderer.MapAppInput(layout.LocalX(mouseX), layout.LocalY(mouseY), direction);
                bool handled = activeApp.HandleInput(input);
                if (direction == 0 && activeApp.View is MazeBankView bank)
                    SafeLog($"Maze Bank click ({input.X:F0}, {input.Y:F0}) handled={handled}, page={bank.Page}");
            }
            catch (Exception error)
            {
                appError = "Este aplicativo encontrou um erro.";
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
                appError = "Este aplicativo encontrou um erro.";
                SafeLog("Phone app " + activeApp.Id + " failed to handle back navigation: " + error);
                DisposeActiveApp();
            }
            return false;
        }

        private void DisposeActiveApp()
        {
            appAcademics?.Revoke();
            appAcademics = null;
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
            if (target == PhonePage.Home) appAcademics?.Revoke();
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
            float progress = DeviceProgress();
            return deviceClosing ? 1f - .09f * progress : .91f + .09f * progress;
        }

        private float DeviceOpacity()
        {
            if (!deviceAnimating) return 1f;
            float progress = DeviceProgress();
            return deviceClosing ? 1f - progress : .25f + .75f * progress;
        }

        private static double Elapsed(DateTime started) => (DateTime.UtcNow - started).TotalMilliseconds;

        private void BeginClose()
        {
            if (!open || deviceClosing) return;
            deviceClosing = true;
            deviceAnimating = true;
            deviceAnimationStarted = DateTime.UtcNow;
        }

        private void Close()
        {
            pedPresentation.Update(false);
            DisposeActiveApp();
            open = false;
            pendingOpen = false;
            academics = null;
            doctorId = null;
            page = PhonePage.Home;
            previousPage = PhonePage.Home;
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
