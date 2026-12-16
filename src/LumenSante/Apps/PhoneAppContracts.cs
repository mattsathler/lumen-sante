using System;
using System.Collections.Generic;

namespace LumenSante.Apps
{
    internal sealed class PhoneWalletEntry
    {
        internal string Id { get; set; }
        internal long Sequence { get; set; }
        internal DateTime TimestampUtc { get; set; }
        internal int Amount { get; set; }
        internal string Description { get; set; }
    }

    internal sealed class PhoneWalletSnapshot
    {
        internal bool Available { get; private set; }
        internal int Balance { get; private set; }
        internal string Error { get; private set; }
        internal IList<PhoneWalletEntry> Transactions { get; private set; }

        internal static PhoneWalletSnapshot Unavailable(string error) => new PhoneWalletSnapshot
        {
            Available = false,
            Error = string.IsNullOrWhiteSpace(error) ? "Carteira indisponível." : error,
            Transactions = new List<PhoneWalletEntry>()
        };

        internal static PhoneWalletSnapshot Create(int balance, IList<PhoneWalletEntry> transactions) => new PhoneWalletSnapshot
        {
            Available = true,
            Balance = balance,
            Transactions = transactions ?? new List<PhoneWalletEntry>()
        };
    }

    internal sealed class PhoneAppContext
    {
        internal string DoctorId { get; }
        internal string DoctorName { get; }
        internal DateTime? CreatedUtc { get; }
        internal PhoneWalletSnapshot Wallet { get; }

        internal PhoneAppContext(string doctorId, string doctorName, PhoneWalletSnapshot wallet, DateTime? createdUtc = null)
        {
            CreatedUtc = createdUtc;
            DoctorId = doctorId ?? string.Empty;
            DoctorName = doctorName ?? string.Empty;
            Wallet = wallet ?? PhoneWalletSnapshot.Unavailable("Carteira indisponível.");
        }
    }

    internal interface IPhoneAppView { }

    internal struct PhoneAppInput
    {
        internal int ScrollDirection { get; }

        internal float X { get; }
        internal float Y { get; }
        internal PhoneAppInput(float x, float y, int scrollDirection)
        {
            X = x;
            Y = y;
            ScrollDirection = Math.Sign(scrollDirection);
        }
    }

    internal interface IPhoneApp : IDisposable
    {
        string Id { get; }
        string Name { get; }
        IPhoneAppView View { get; }
        void Open(PhoneAppContext context);
        void Update(PhoneAppContext context);
        bool HandleInput(PhoneAppInput input);
        void Back();
        void Close();
    }
}
