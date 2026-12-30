using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LumenSante.Interface
{
    internal sealed class DeveloperSettingsMenu
    {
        private enum Page { Main, Time, Money }
        private const int MoneyStep = 1000;
        private const int LargeCredit = 10000;

        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private readonly CharacterMenu menu;
        private readonly Action<string> log;
        private readonly Func<DateTime> currentTime;
        private readonly Func<int, bool> shiftDay;
        private readonly Func<int, int, bool> setTime;
        private readonly Action openCharacterManager;
        private readonly Func<int?> currentBalance;
        private readonly Func<int, bool> adjustBalance;
        private readonly Runtime.WaypointTeleporter waypoint;
        private readonly Func<string, bool> reportBankError;
        private string bankError;
        private string waypointStatus;
        private Page page;
        private int selectedHour, selectedMinute;

        internal bool IsOpen { get; private set; }

        internal DeveloperSettingsMenu(MenuHost host, Action<string> log, Func<DateTime> currentTime,
            Func<int, bool> shiftDay, Func<int, int, bool> setTime, Action openCharacterManager,
            Func<int?> currentBalance, Func<int, bool> adjustBalance,
            Func<string, bool> reportBankError)
        {
            menu = new CharacterMenu(host, "Developer");
            this.log = log;
            this.currentTime = currentTime;
            this.shiftDay = shiftDay;
            this.setTime = setTime;
            this.openCharacterManager = openCharacterManager;
            this.currentBalance = currentBalance;
            this.adjustBalance = adjustBalance;
            waypoint = new Runtime.WaypointTeleporter(log);
            this.reportBankError = reportBankError;
        }

        internal void Open()
        {
            if (IsOpen) return;
            menu.Reset();
            page = Page.Main;
            waypointStatus = null;
            IsOpen = true;
        }

        internal void Close()
        {
            if (!IsOpen) return;
            waypoint.Cancel();
            IsOpen = false;
            menu.Release();
        }

        internal void Update()
        {
            if (!IsOpen) return;
            try
            {
                menu.HandleInput(Back);
                if (!IsOpen) return;
                if (waypoint.Busy)
                {
                    var result = waypoint.Update();
                    if (result == null)
                    {
                        menu.Show("Loading waypoint...", new List<CharacterMenu.Row> {
                            new CharacterMenu.Row { Icon = "close", Label = "Cancel teleport", Select = CancelTeleport }
                        });
                        return;
                    }
                    waypointStatus = result;
                    menu.Reset(4);
                }
                switch (page)
                {
                    case Page.Time: menu.Show("Set time", TimeRows()); break;
                    case Page.Money: menu.Show("Manage money", MoneyRows()); break;
                    default: menu.Show("Dev Settings", MainRows(currentTime())); break;
                }
            }
            catch (Exception error)
            {
                log("Developer settings closed after an error: " + error);
                Close();
                GTA.UI.Notification.PostTicker("Lumen Santé: could not open developer settings.", false, false);
            }
        }

        private List<CharacterMenu.Row> MainRows(DateTime now)
        {
            var rows = new List<CharacterMenu.Row>
            {
                new CharacterMenu.Row
                {
                    Icon = "watch", Label = "Game time: " + now.ToString("ddd, dd/MM/yyyy  HH:mm", English),
                },
                new CharacterMenu.Row { Icon = "watch_later", Label = "Set time", Select = OpenTimeEditor },
                new CharacterMenu.Row { Icon = "add", Label = "Advance one day", Select = () => shiftDay(1) },
                new CharacterMenu.Row { Icon = "history", Label = "Go back one day", Select = () => shiftDay(-1) },
                new CharacterMenu.Row { Icon = "directions_walk", Label = "Teleport to waypoint", Select = TeleportToWaypoint },
                new CharacterMenu.Row
                {
                    Icon = "account_balance_wallet", Label = "Manage money",
                    Select = () => { bankError = null; page = Page.Money; menu.Reset(); }
                },
                new CharacterMenu.Row
                {
                    Icon = "people", Label = "Manage doctors",
                    Select = () => { Close(); openCharacterManager(); }
                },
                new CharacterMenu.Row { Icon = "close", Label = "Close", Select = Close }
            };
            if (!string.IsNullOrWhiteSpace(waypointStatus))
                rows.Insert(5, new CharacterMenu.Row { Icon = "directions_walk", Label = waypointStatus });
            return rows;
        }

        private void TeleportToWaypoint()
        {
            waypointStatus = waypoint.Teleport();
            menu.Reset(waypoint.Busy ? 0 : 4);
        }

        private void CancelTeleport()
        {
            waypoint.Cancel();
            waypointStatus = "Teleport cancelled.";
            menu.Reset(4);
        }

        private List<CharacterMenu.Row> MoneyRows()
        {
            int? balance = currentBalance();
            string amount = "$" + MoneyStep.ToString("N0", English);
            return new List<CharacterMenu.Row>
            {
                new CharacterMenu.Row
                {
                    Icon = "account_balance_wallet", Label = bankError ?? (balance.HasValue ? "Maze Bank: $" + balance.Value.ToString("N0", English) : "Maze Bank unavailable"),
                },
                new CharacterMenu.Row { Icon = "add", Tone = MenuTone.Positive, Label = "Add " + amount, Select = () => AdjustMoney(MoneyStep) },
                new CharacterMenu.Row { Icon = "add", Tone = MenuTone.Positive, Label = "Add $" + LargeCredit.ToString("N0", English), Select = () => AdjustMoney(LargeCredit) },
                new CharacterMenu.Row { Icon = "account_balance_wallet", Tone = MenuTone.Destructive, Label = "Remove " + amount, Select = () => AdjustMoney(-MoneyStep) },
                new CharacterMenu.Row { Icon = "arrow_back", Label = "Back", Select = Back },
                new CharacterMenu.Row { Icon = "close", Label = "Close", Select = Close }
            };
        }

        private void AdjustMoney(int delta)
        {
            bankError = null;
            if (adjustBalance(delta)) return;
            string message = currentBalance() < -delta
                ? "Insufficient funds."
                : "Could not change the active doctor's balance.";
            if (!reportBankError(message)) bankError = message;
        }

        private List<CharacterMenu.Row> TimeRows() => new List<CharacterMenu.Row>
        {
            new CharacterMenu.Row
            {
                Icon = "watch", Label = "Hour", Choices = Enumerable.Range(0, 24).Select(n => n.ToString("00") + " h").ToArray(),
                Value = selectedHour.ToString("00", CultureInfo.InvariantCulture) + " h",
                Adjust = step => { selectedHour = (selectedHour + step + 24) % 24; }
            },
            new CharacterMenu.Row
            {
                Icon = "watch_later", Label = "Minutes", Choices = Enumerable.Range(0, 60).Select(n => n.ToString("00")).ToArray(),
                Value = selectedMinute.ToString("00", CultureInfo.InvariantCulture),
                Adjust = step => { selectedMinute = (selectedMinute + step + 60) % 60; }
            },
            new CharacterMenu.Row
            {
                Icon = "check", Tone = MenuTone.Positive, Label = "Apply time",
                Select = () =>
                {
                    if (!setTime(selectedHour, selectedMinute)) return;
                    page = Page.Main;
                    menu.Reset();
                }
            },
            new CharacterMenu.Row { Icon = "arrow_back", Label = "Back", Select = () => Back() },
            new CharacterMenu.Row { Icon = "close", Label = "Close", Select = Close }
        };

        private void OpenTimeEditor()
        {
            var now = currentTime();
            selectedHour = now.Hour;
            selectedMinute = now.Minute;
            page = Page.Time;
            menu.Reset();
        }

        private void Back()
        {
            if (page != Page.Main)
            {
                page = Page.Main;
                menu.Reset();
            }
            else Close();
        }
    }
}
