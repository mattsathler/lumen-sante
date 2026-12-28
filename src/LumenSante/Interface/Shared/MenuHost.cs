using LemonUI;
using LemonUI.Menus;

namespace LumenSante.Interface
{
    internal sealed class MenuHost
    {
        private readonly ObjectPool pool = new ObjectPool();
        private NativeMenu presented, requested;
        internal MenuIcons Icons { get; }

        internal MenuHost(string directory, System.Action<string> log)
        {
            Icons = new MenuIcons(directory, log);
        }

        internal bool Processing { get; private set; }
        internal bool HasFocus => requested != null || pool.AreAnyVisible;

        internal void Open(NativeMenu menu)
        {
            pool.HideAll();
            menu.Visible = true;
        }

        internal NativeMenu Register(string title, string subtitle, string description = "")
        {
            var menu = new NativeMenu(title, subtitle, description)
            {
                DisableControls = true,
                SafeZoneAware = true,
                ResetCursorWhenOpened = false,
                MouseBehavior = MenuMouseBehavior.Movement
            };
            pool.Add(menu);
            return menu;
        }

        // Scene menus must renew focus each frame, including after keyboard input.
        internal void Present(NativeMenu menu) => requested = menu;

        internal void Process(bool paused)
        {
            var next = requested;
            requested = null;
            if (paused)
            {
                HideAll();
                return;
            }
            if (presented != next)
            {
                if (presented != null) presented.Visible = false;
                presented = next;
            }
            if (next != null && !next.Visible) Open(next);
            Processing = true;
            try { pool.Process(); }
            finally { Processing = false; }
        }

        internal void HideAll()
        {
            presented = requested = null;
            pool.HideAll();
        }
    }
}
