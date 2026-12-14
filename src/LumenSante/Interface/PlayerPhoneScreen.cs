using System;
using GTA;
using GTA.Native;
using LumenSante.Runtime;

namespace LumenSante.Interface
{
    /// <summary>Owns the phone session, navigation, and gameplay input.</summary>
    internal sealed class PlayerPhoneScreen : IDisposable
    {
        private const int DeviceAnimationMilliseconds = 240;
        private const int PageAnimationMilliseconds = 280;
        private readonly PlayerPhoneRenderer renderer;
        private readonly NativePlayerPhonePresentation pedPresentation;
        private bool open;
        private bool deviceClosing;
        private bool deviceAnimating;
        private bool pageAnimating;
        private PhonePage page;
        private PhonePage previousPage;
        private string doctorName;
        private DateTime deviceAnimationStarted;
        private DateTime pageAnimationStarted;

        internal PlayerPhoneScreen(string assetDirectory, string textureCache, Action<string> log)
        {
            renderer = new PlayerPhoneRenderer(assetDirectory, textureCache, log);
            pedPresentation = new NativePlayerPhonePresentation(log);
        }

        internal bool IsOpen => open;

        internal void Update(bool available, string activeDoctor)
        {
            bool phonePressed = Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, (int)Control.Phone) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.Phone);

            if (!available)
            {
                Close();
                return;
            }

            if (!open && phonePressed)
            {
                open = true;
                page = PhonePage.Home;
                previousPage = PhonePage.Home;
                deviceClosing = false;
                deviceAnimating = true;
                deviceAnimationStarted = DateTime.UtcNow;
            }
            pedPresentation.Update(open && !deviceClosing);
            if (!open) return;

            doctorName = activeDoctor ?? string.Empty;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);

            float mouseX = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, (int)Control.CursorX);
            float mouseY = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, (int)Control.CursorY);
            bool click = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.CursorAccept) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.CursorAccept);
            bool back = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.FrontendCancel) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.FrontendCancel);

            if (deviceClosing)
            {
                if (Elapsed(deviceAnimationStarted) >= DeviceAnimationMilliseconds) { Close(); return; }
                Draw(mouseX, mouseY, false);
                return;
            }

            if (back)
            {
                if (page != PhonePage.Home) Navigate(PhonePage.Home);
                else BeginClose();
            }

            Draw(mouseX, mouseY, click);
        }

        private void Draw(float mouseX, float mouseY, bool click)
        {
            float pageProgress = PageProgress();
            PhoneFrameLayout? renderedLayout = renderer.Draw(page, previousPage, doctorName,
                DeviceScale(), DeviceOpacity(), pageProgress, pageAnimating, mouseX, mouseY);
            if (!click || !renderedLayout.HasValue) return;

            PhoneFrameLayout layout = renderedLayout.Value;
            if (layout.IsCloseHovered(mouseX, mouseY))
            {
                if (page == PhonePage.Home) BeginClose();
                else Navigate(PhonePage.Home);
            }
            else if (!HandleDockClick(mouseX, mouseY, layout))
            {
                if (page == PhonePage.Home) HandleHomeClick(mouseX, mouseY, layout);
                else HandlePageClick(mouseX, mouseY, layout);
            }
        }

        private void HandleHomeClick(float mouseX, float mouseY, PhoneFrameLayout layout)
        {
            float localX = layout.LocalX(mouseX);
            float localY = layout.LocalY(mouseY);
            if (localX < 0f || localX > 360f || localY < 160f || localY > 253f) return;
            if (localX < 120f) Navigate(PhonePage.Profile);
            else if (localX < 240f) Navigate(PhonePage.Clock);
            else Navigate(PhonePage.Help);
        }

        private bool HandleDockClick(float mouseX, float mouseY, PhoneFrameLayout layout)
        {
            if (page != PhonePage.Home) return false;
            float x = layout.LocalX(mouseX);
            float y = layout.LocalY(mouseY);
            if (y < 607f || y > 678f || x < 30f || x > 330f) return false;
            int slot = Math.Max(0, Math.Min(3, (int)((x - 25f) / 80f)));
            Navigate(slot == 0 ? PhonePage.Home : slot == 1 ? PhonePage.Profile :
                slot == 2 ? PhonePage.Clock : PhonePage.Help);
            return true;
        }

        private void HandlePageClick(float mouseX, float mouseY, PhoneFrameLayout layout)
        {
            if (layout.ContainsLocal(mouseX, mouseY, 8f, 38f, 118f, 52f))
                Navigate(PhonePage.Home);
        }

        private void Navigate(PhonePage target)
        {
            if (page == target) return;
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
            if (t >= 1f) { pageAnimating = false; return 1f; }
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
            open = false;
            page = PhonePage.Home;
            previousPage = PhonePage.Home;
            doctorName = null;
            deviceClosing = false;
            deviceAnimating = false;
            pageAnimating = false;
        }

        public void Dispose()
        {
            Close();
            pedPresentation.Dispose();
        }
    }
}
