using System;
using System.IO;
using LumenSante;
using LumenSante.Persistence;
using LumenSante.Startup;

internal static partial class Program
{
    private sealed class FakeProvider : ICharacterProvider
    {
        internal string Current = "A";
        internal int Opened, Closed;
        internal int CloseFailures;
        internal CharacterCreationStatus Result = CharacterCreationStatus.Pending;
        public bool Contains(string id) => id == "A" || id == "B";
        public bool Restore(string id) { Current = id; return true; }
        public bool IsCurrent(string id) => Current == id;
        public CharacterLocation GetSafeLocation(string id) => Location(1);
        public void BeginCreation() { Opened++; }
        public CharacterCreationStatus PollCreation(out string id) { id = "A"; return Result; }
        public void CloseCreation() { Closed++; if (CloseFailures-- > 0) throw new Exception("editor close failed"); }
    }
    private sealed class FakeWorld : IStartupWorld, IEditorReturnWorld
    {
        public bool Ready { get; set; } = true;
        public bool ReadyExceptCollision { get; set; }
        public bool CanSaveClock => !Interrupted && !Switching;
        private DateTime gameTime = new DateTime(2013, 12, 20, 8, 0, 0);
        internal bool IgnoreClockWrites;
        public DateTime GameTime { get => gameTime; set { if (!IgnoreClockWrites) gameTime = value; } }
        public bool Paused { get; set; }
        public bool PlayerAlive => true;
        public bool Interrupted { get; set; }
        public int PlayerHandle { get; set; } = 1;
        public bool AtAltitude { get; set; } = true;
        public bool Switching { get; set; }
        public bool Dark { get; set; }
        public bool Visible => !Dark;
        public bool CollisionReady { get; set; } = true;
        internal bool ThrowOnMove, FinishDescent = true;
        internal int CleanupFailures;
        internal int Ascents, Descents, Cleanups, Notices, MovementReleases;
        internal int FadeOuts, FadeIns;
        internal int SkyReturns;
        internal Action OnDescend;
        public void BeginReturnFromSky() { SkyReturns++; }
        public void FrameReturnFromSky() { }
        internal string LastNotice;
        internal CharacterLocation Position = Location(0);
        public CharacterLocation Capture() => Position.Copy();
        public void Ascend() { Ascents++; Switching = true; }
        public void FadeOut() { FadeOuts++; Dark = true; }
        public void FadeIn() { FadeIns++; Dark = false; }
        public void Move(CharacterLocation position) { if (ThrowOnMove) throw new Exception("move failed"); Position = position.Copy(); }
        public void RequestCollision(CharacterLocation position) { }
        public void Descend() { OnDescend?.Invoke(); Descents++; Switching = !FinishDescent; }
        public void Cleanup(bool reveal)
        {
            Cleanups++;
            if (CleanupFailures-- > 0) throw new Exception("cleanup failed");
            Switching = false; if (reveal) Dark = false;
        }
        public void Notify(string message) { Notices++; LastNotice = message; }
        public void ReleasePlayerMovement() { MovementReleases++; }
    }
}
