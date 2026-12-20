using System;
using System.Collections.Generic;

namespace LumenSante.Apps.MazeBank
{
    internal enum BankPage { Home, Statement, Cards, Profile }

    internal sealed class MazeBankView : IPhoneAppView
    {
        internal BankPage Page { get; }
        internal DateTime? CreatedUtc { get; }
        internal int RowCount => Math.Min(VisibleTransactionCount, Transactions.Count - FirstTransaction);
        internal int TransactionPanelHeight => 98 + Math.Max(0, RowCount - 1) * 50;
        internal int CardSectionTop => 314 + TransactionPanelHeight + 12;
        internal string DoctorName { get; }
        internal bool WalletAvailable { get; }
        internal int Balance { get; }
        internal string Error { get; }
        internal IList<PhoneWalletEntry> Transactions { get; }
        internal int FirstTransaction { get; }
        internal int VisibleTransactionCount { get; }
        private readonly Dictionary<BankPage, MazeBankView> tabs;

        internal MazeBankView ForPage(BankPage target) => tabs[target];

        internal static int RowsFor(BankPage target) =>
            target == BankPage.Statement ? 9 : target == BankPage.Home ? 3 : 0;

        internal MazeBankView(string doctorName, PhoneWalletSnapshot wallet, int firstTransaction, int visibleTransactionCount,
            BankPage page = BankPage.Home, DateTime? createdUtc = null, Dictionary<BankPage, MazeBankView> prepared = null)
        {
            Page = page;
            CreatedUtc = createdUtc;
            DoctorName = doctorName ?? string.Empty;
            WalletAvailable = wallet != null && wallet.Available;
            Balance = wallet?.Balance ?? 0;
            Error = wallet?.Error;
            Transactions = wallet?.Transactions ?? new List<PhoneWalletEntry>();
            int maxFirst = Math.Max(0, Transactions.Count - visibleTransactionCount);
            FirstTransaction = Math.Max(0, Math.Min(maxFirst, firstTransaction));
            VisibleTransactionCount = visibleTransactionCount;
            tabs = prepared ?? new Dictionary<BankPage, MazeBankView>();
            if (prepared == null)
            {
                foreach (BankPage tab in Enum.GetValues(typeof(BankPage)))
                    tabs[tab] = tab == page && FirstTransaction == 0 ? this :
                        new MazeBankView(DoctorName, wallet, 0, RowsFor(tab), tab, createdUtc, tabs);
            }
        }

        internal MazeBankView Scrolled(PhoneWalletSnapshot wallet, int first) =>
            new MazeBankView(DoctorName, wallet, first, VisibleTransactionCount, Page, CreatedUtc, tabs);
    }

    internal sealed class MazeBankApp : IPhoneApp, IPhoneAppDestination
    {
        internal const string AppId = "maze-bank";
        internal const string AppName = "Maze Bank";
        private const int VisibleTransactions = 3;
        private MazeBankView view = new MazeBankView("", PhoneWalletSnapshot.Unavailable("Carteira indisponível."), 0, VisibleTransactions);
        private int firstTransaction;
        private BankPage page;
        private PhoneAppContext current;
        private bool opened;
        private bool disposed;

        public string Id => AppId;
        public string Name => AppName;
        public IPhoneAppView View => view;
        public PhoneDialogs Dialogs { get; } = new PhoneDialogs();

        public void Open(PhoneAppContext context)
        {
            if (disposed) throw new ObjectDisposedException(nameof(MazeBankApp));
            if (opened) throw new InvalidOperationException("Maze Bank is already open.");
            opened = true;
            firstTransaction = 0;
            Update(context);
        }

        public void Update(PhoneAppContext context)
        {
            if (disposed) throw new ObjectDisposedException(nameof(MazeBankApp));
            if (!opened) throw new InvalidOperationException("Maze Bank has not been opened.");
            if (context == null) throw new ArgumentNullException(nameof(context));
            var wallet = context.Wallet ?? PhoneWalletSnapshot.Unavailable("Carteira indisponível.");
            if (!wallet.Available && (current == null || current.Wallet.Available || current.DoctorId != context.DoctorId))
                Dialogs.Show("Conta indisponível", "Não foi possível consultar o saldo e o extrato. Tente novamente mais tarde.");
            else if (wallet.Available) Dialogs.Clear();
            bool changed = current == null || !ReferenceEquals(current.Wallet, wallet) ||
                current.DoctorId != context.DoctorId || current.DoctorName != context.DoctorName ||
                current.CreatedUtc != context.CreatedUtc;
            if (!changed && view.Page == page && view.FirstTransaction == firstTransaction) return;
            current = context;
            if (changed) view = new MazeBankView(context.DoctorName, wallet, 0, VisibleTransactions, BankPage.Home, context.CreatedUtc);
            view = view.ForPage(page);
            if (firstTransaction > 0) view = view.Scrolled(wallet, firstTransaction);
            firstTransaction = view.FirstTransaction;
        }

        public bool HandleInput(PhoneAppInput input)
        {
            if (disposed) throw new ObjectDisposedException(nameof(MazeBankApp));
            if (!opened) throw new InvalidOperationException("Maze Bank is not open.");
            if (Dialogs.Current != null) return Dialogs.Handle(input);
            float x = input.X, y = input.Y;
            if (x < 0 || x >= 360 || y < 96 || y >= 676) return false;
            if (input.ScrollDirection != 0)
            {
                if (page == BankPage.Home &&
                    (x < 12 || x >= 348 || y < 356 || y >= view.CardSectionTop - 24)) return false;
                if (view.VisibleTransactionCount == 0 || y >= 628) return false;
                int previous = firstTransaction;
                firstTransaction += input.ScrollDirection;
                Update(current);
                return previous != firstTransaction;
            }

            BankPage target;
            if (y >= 628) target = (BankPage)(int)(x / 90);
            else if (page != BankPage.Home || x < 12 || x >= 348) return false;
            else if ((y >= 108 && y < 212) || (y >= 314 && y < view.CardSectionTop - 12))
                target = BankPage.Statement;
            else return false;
            page = target;
            firstTransaction = 0;
            Update(current);
            return true;
        }

        public bool TryOpenDestination(string destination)
        {
            if (!opened || destination != "statement") return false;
            page = BankPage.Statement;
            firstTransaction = 0;
            Update(current);
            return true;
        }

        public void Back()
        {
            if (disposed) throw new ObjectDisposedException(nameof(MazeBankApp));
            // The phone back gesture exits the app. Tabs handle internal navigation.
        }

        public void Close()
        {
            if (!opened) return;
            opened = false;
            Dialogs.Clear();
            current = null;
            page = BankPage.Home;
            firstTransaction = 0;
            view = new MazeBankView("", PhoneWalletSnapshot.Unavailable("Carteira indisponível."), 0, VisibleTransactions);
        }

        public void Dispose()
        {
            Close();
            disposed = true;
        }
    }
}
