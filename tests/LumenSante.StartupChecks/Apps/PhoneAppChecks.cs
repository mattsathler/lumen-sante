using System;
using System.Collections.Generic;
using LumenSante.Apps;
using LumenSante.Apps.MazeBank;
using LumenSante.Interface;

internal static partial class Program
{
    private static void PhoneAppChecks()
    {
        var registry = new PhoneAppRegistry();
        Assert(registry.Apps.Count == 6 && registry.Apps[0].Id == MazeBankApp.AppId &&
            registry.Apps[1].Id == "ulsa" && registry.Apps[2].Id == "ride4u" && registry.Apps[3].Id == "lshp" &&
            registry.Apps[4].Id == "phone-agenda" && registry.Apps[5].Id == "ls-real-estate",
            "production phone catalog contains Maze Bank, ULSA, Ride4U, LSHP, Agenda and LS Real Estate");

        var fixture = new PhoneAppFixtureState();
        int factoryCalls = 0;
        registry.Register(new PhoneAppRegistration("fixture-app", "Fixture App", () =>
        {
            factoryCalls++;
            return new PhoneAppFixture("fixture-app", "Fixture App", fixture);
        }));
        IPhoneApp first = registry.Create("fixture-app");
        IPhoneApp second = registry.Create("FIXTURE-APP");
        Assert(factoryCalls == 2 && !ReferenceEquals(first, second),
            "phone registry creates isolated instances from an app module");

        var context = new PhoneAppContext(Guid.NewGuid().ToString("N"), "Dra. Teste",
            PhoneWalletSnapshot.Unavailable("fixture"));
        first.Open(context);
        first.Update(context);
        Assert(first.HandleInput(new PhoneAppInput(10, 20, -1)), "phone app module receives typed input");
        first.Back();
        first.Close();
        first.Dispose();
        Assert(fixture.OpenCount == 1 && fixture.UpdateCount == 1 && fixture.InputCount == 1 &&
            fixture.BackCount == 1 && fixture.CloseCount == 1 && fixture.DisposeCount == 1,
            "phone app lifecycle contract runs without shell or Maze Bank changes");

        bool duplicateRejected = false;
        try
        {
            registry.Register(new PhoneAppRegistration("MAZE-BANK", "Duplicate", () =>
                new PhoneAppFixture("MAZE-BANK", "Duplicate", new PhoneAppFixtureState())));
        }
        catch (InvalidOperationException) { duplicateRejected = true; }
        Assert(duplicateRejected, "phone registry rejects duplicate app IDs case-insensitively");

        var mismatchState = new PhoneAppFixtureState();
        registry.Register(new PhoneAppRegistration("expected-app", "Expected App", () =>
            new PhoneAppFixture("wrong-app", "Expected App", mismatchState)));
        bool mismatchRejected = false;
        try { registry.Create("expected-app"); }
        catch (InvalidOperationException) { mismatchRejected = true; }
        Assert(mismatchRejected && mismatchState.DisposeCount == 1,
            "phone registry rejects mismatched modules and disposes their instance");

        var entries = new List<PhoneWalletEntry>();
        for (int sequence = 8; sequence >= 1; sequence--)
        {
            entries.Add(new PhoneWalletEntry
            {
                Id = "entry-" + sequence,
                Sequence = sequence,
                TimestampUtc = DateTime.UtcNow.AddMinutes(-sequence),
                Amount = sequence % 2 == 0 ? 100 : -25,
                Description = "Movimento " + sequence
            });
        }
        var bank = new MazeBankApp();
        var bankContext = new PhoneAppContext(Guid.NewGuid().ToString("N"), "Dra. Teste",
            PhoneWalletSnapshot.Create(1200, entries), DateTime.UtcNow);
        bank.Open(bankContext);
        var view = (MazeBankView)bank.View;
        Assert(view.WalletAvailable && view.Balance == 1200 && view.RowCount == 3 &&
            view.Transactions[0].Sequence == 8 && view.CreatedUtc.HasValue,
            "Maze Bank begins with the active wallet and newest confirmed entries");

        var visualClicks = new[]
        {
            new PhoneAppInput(40, 260, 0),   // Transfer action
            new PhoneAppInput(125, 260, 0),  // Pay action
            new PhoneAppInput(210, 260, 0),  // Cards action
            new PhoneAppInput(300, 260, 0),  // Phone top-up action
            new PhoneAppInput(150, 550, 0)   // Decorative card
        };
        bool decorativeClicksIgnored = true;
        foreach (PhoneAppInput input in visualClicks)
            decorativeClicksIgnored &= !bank.HandleInput(input);
        Assert(decorativeClicksIgnored && ((MazeBankView)bank.View).Page == BankPage.Home,
            "Maze Bank action shortcuts and decorative card do not trigger transactions or navigation");

        var navClicks = new[]
        {
            new PhoneAppInput(135, 650, 0), // Statement
            new PhoneAppInput(225, 650, 0), // Cards
            new PhoneAppInput(315, 650, 0), // Profile
            new PhoneAppInput(45, 650, 0)   // Home
        };
        bool navigationWorks = true;
        for (int index = 0; index < navClicks.Length; index++)
            navigationWorks &= bank.HandleInput(navClicks[index]) &&
                ((MazeBankView)bank.View).Page == (BankPage)((index + 1) % 4);
        Assert(navigationWorks, "Maze Bank bottom navigation opens each tab and returns to Home");

        Assert(bank.HandleInput(new PhoneAppInput(100, 370, 1)) &&
            ((MazeBankView)bank.View).FirstTransaction == 1 &&
            bank.HandleInput(new PhoneAppInput(100, 370, -1)) &&
            ((MazeBankView)bank.View).FirstTransaction == 0,
            "Maze Bank scroll changes only the visible confirmed transaction slice");

        var unavailable = new PhoneAppContext(bankContext.DoctorId, bankContext.DoctorName,
            PhoneWalletSnapshot.Unavailable("Falha de leitura"), bankContext.CreatedUtc);
        bank.Update(unavailable);
        view = (MazeBankView)bank.View;
        Assert(!view.WalletAvailable && view.Error == "Falha de leitura" && view.Balance == 0,
            "Maze Bank keeps wallet read errors distinct from a real zero balance");
        Assert(bank.Dialogs.Current?.Title == "Conta indisponível" &&
            !bank.HandleInput(new PhoneAppInput(125, 644, 0)) && bank.Dialogs.Dismiss(),
            "bank error modal blocks tab changes");
        bank.Update(unavailable);
        Assert(bank.Dialogs.Current == null, "bank alert does not reopen every frame");
        bank.Close();
        bank.Dispose();

        foreach (float scale in new[] { .75f, 1f, 1.35f })
        {
            var layout = new PhoneFrameLayout(scale);
            float shortcutX = layout.Left + 56f * layout.UnitX;
            float shortcutY = layout.Top + 220f * layout.UnitY;
            float centerX = layout.Left + 180f * layout.UnitX;
            Assert(layout.IsShortcutHovered(0, shortcutX, shortcutY) &&
                !layout.IsShortcutHovered(0, centerX, shortcutY) && layout.IsShortcutHovered(1, centerX, shortcutY),
                "left Maze Bank hit target matches the home layout at scale " + scale);
        }
    }
}

internal sealed class PhoneAppFixtureState
{
    internal int OpenCount;
    internal int UpdateCount;
    internal int InputCount;
    internal int BackCount;
    internal int CloseCount;
    internal int DisposeCount;
}

internal sealed class PhoneAppFixture : IPhoneApp
{
    public PhoneDialogs Dialogs { get; } = new PhoneDialogs();
    private readonly PhoneAppFixtureState state;
    private readonly string id;
    private readonly string name;

    internal PhoneAppFixture(string id, string name, PhoneAppFixtureState state)
    {
        this.id = id;
        this.name = name;
        this.state = state;
    }

    public string Id => id;
    public string Name => name;
    public IPhoneAppView View => null;
    public void Open(PhoneAppContext context) => state.OpenCount++;
    public void Update(PhoneAppContext context) => state.UpdateCount++;
    public bool HandleInput(PhoneAppInput input) { state.InputCount++; return true; }
    public void Back() => state.BackCount++;
    public void Close() => state.CloseCount++;
    public void Dispose() => state.DisposeCount++;
}
