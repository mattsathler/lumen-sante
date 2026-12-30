namespace LumenSante.Startup
{
    internal interface IEditorReturnWorld
    {
        void BeginReturnFromSky();
        void FrameReturnFromSky();
    }
    internal interface IStartupWorld
    {
        bool Ready { get; }
        bool ReadyExceptCollision { get; }
        bool CanSaveClock { get; }
        System.DateTime GameTime { get; set; }
        bool Paused { get; }
        bool PlayerAlive { get; }
        bool Interrupted { get; }
        int PlayerHandle { get; }
        bool AtAltitude { get; }
        bool Switching { get; }
        bool Dark { get; }
        bool Visible { get; }
        bool CollisionReady { get; }
        CharacterLocation Capture();
        void Ascend();
        void FadeOut();
        void FadeIn();
        void Move(CharacterLocation position);
        void RequestCollision(CharacterLocation position);
        void Descend();
        void Cleanup(bool reveal);
        void ReleasePlayerMovement();
        void Notify(string message);
    }
}
