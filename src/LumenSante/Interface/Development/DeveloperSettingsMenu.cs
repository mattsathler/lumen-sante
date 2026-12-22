using System;
using System.Collections.Generic;
using System.Globalization;

namespace LumenSante.Interface
{
    internal sealed class DeveloperSettingsMenu
    {
        private enum Page { Main, Time, Money }
        private const int MoneyStep = 1000;
        private const int LargeCredit = 10000;

        private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
        private readonly CharacterMenu menu;
        private readonly Action<string> log;
        private readonly Func<DateTime> currentTime;
        private readonly Func<int, bool> shiftDay;
        private readonly Func<int, int, bool> setTime;
        private readonly Action openCharacterManager;
        private readonly Func<int?> currentBalance;
        private readonly Func<int, bool> adjustBalance;
        private readonly Func<string> teleportToWaypoint;
        private readonly Func<string, bool> reportBankError;
        private string bankError;
        private string waypointStatus;
        private Page page;
        private int selectedHour, selectedMinute;

        internal bool IsOpen { get; private set; }
        internal Func<bool> OnDuty { get; set; }
        internal Action EndDuty { get; set; }

        internal DeveloperSettingsMenu(string directory, Action<string> log, Func<DateTime> currentTime,
            Func<int, bool> shiftDay, Func<int, int, bool> setTime, Action openCharacterManager,
            Func<int?> currentBalance, Func<int, bool> adjustBalance, Func<string> teleportToWaypoint,
            Func<string, bool> reportBankError)
        {
            menu = new CharacterMenu(directory, log);
            this.log = log;
            this.currentTime = currentTime;
            this.shiftDay = shiftDay;
            this.setTime = setTime;
            this.openCharacterManager = openCharacterManager;
            this.currentBalance = currentBalance;
            this.adjustBalance = adjustBalance;
            this.teleportToWaypoint = teleportToWaypoint;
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

        internal void Close() => IsOpen = false;

        internal void Update()
        {
            if (!IsOpen) return;
            try
            {
                const string controls = "Enter: confirmar · Esc: voltar";
                switch (page)
                {
                    case Page.Time: menu.Show("Gerenciar horário atual", TimeRows(), controls); break;
                    case Page.Money: menu.Show("Gerenciar dinheiro", MoneyRows(), controls); break;
                    default: menu.Show("Dev Settings", MainRows(currentTime()), controls); break;
                }
                if (CharacterMenu.Back) Back();
            }
            catch (Exception error)
            {
                log("Developer settings closed after an error: " + error);
                Close();
                GTA.UI.Notification.PostTicker("Lumen Santé: não foi possível abrir as Dev Settings.", false, false);
            }
        }

        private List<CharacterMenu.Row> MainRows(DateTime now)
        {
            var rows = new List<CharacterMenu.Row>
            {
                new CharacterMenu.Row
                {
                    Label = "Relógio do jogo: " + now.ToString("ddd, dd/MM/yyyy  HH:mm", Portuguese),
                    Icon = "watch"
                },
                new CharacterMenu.Row { Label = "Gerenciar horário atual", Icon = "watch_later", Select = OpenTimeEditor },
                new CharacterMenu.Row { Label = "Avançar um dia", Icon = "add", Select = () => shiftDay(1) },
                new CharacterMenu.Row { Label = "Retroceder um dia", Icon = "arrow_back", Select = () => shiftDay(-1) },
                new CharacterMenu.Row { Label = "Teleportar até o waypoint", Icon = "directions_walk", Select = TeleportToWaypoint },
                new CharacterMenu.Row
                {
                    Label = "Gerenciar dinheiro",
                    Icon = "account_balance_wallet",
                    Select = () => { bankError = null; page = Page.Money; menu.Reset(); }
                },
                new CharacterMenu.Row
                {
                    Label = "Gerenciar médicos",
                    Icon = "people",
                    Select = () => { Close(); openCharacterManager(); }
                },
                new CharacterMenu.Row { Label = "Fechar", Icon = "close", Select = Close }
            };
            if (!string.IsNullOrWhiteSpace(waypointStatus))
                rows.Insert(5, new CharacterMenu.Row { Label = waypointStatus, Icon = "directions_walk" });
            if (OnDuty?.Invoke() == true)
                rows.Insert(rows.Count - 1, new CharacterMenu.Row {
                    Label = "Encerrar plantão", Icon = "exit_to_app",
                    Select = () => { Close(); EndDuty(); }
                });
            return rows;
        }

        private void TeleportToWaypoint()
        {
            waypointStatus = teleportToWaypoint?.Invoke() ?? "Teleport indisponível.";
            menu.Reset();
        }

        private List<CharacterMenu.Row> MoneyRows()
        {
            int? balance = currentBalance();
            string amount = "$" + MoneyStep.ToString("N0", Portuguese);
            return new List<CharacterMenu.Row>
            {
                new CharacterMenu.Row
                {
                    Label = bankError ?? (balance.HasValue ? "Maze Bank: $" + balance.Value.ToString("N0", Portuguese) : "Maze Bank indisponível"),
                    Icon = "account_balance_wallet"
                },
                new CharacterMenu.Row { Label = "Adicionar " + amount, Icon = "add", Select = () => AdjustMoney(MoneyStep) },
                new CharacterMenu.Row { Label = "Adicionar $" + LargeCredit.ToString("N0", Portuguese), Icon = "add", Select = () => AdjustMoney(LargeCredit) },
                new CharacterMenu.Row { Label = "Reduzir " + amount, Icon = "account_balance_wallet", Destructive = true, Select = () => AdjustMoney(-MoneyStep) },
                new CharacterMenu.Row { Label = "Voltar", Icon = "arrow_back", Select = Back },
                new CharacterMenu.Row { Label = "Fechar", Icon = "close", Select = Close }
            };
        }

        private void AdjustMoney(int delta)
        {
            bankError = null;
            if (adjustBalance(delta)) return;
            string message = currentBalance() < -delta
                ? "Saldo insuficiente."
                : "Não foi possível alterar o saldo do médico ativo.";
            if (!reportBankError(message)) bankError = message;
        }

        private List<CharacterMenu.Row> TimeRows() => new List<CharacterMenu.Row>
        {
            new CharacterMenu.Row
            {
                Label = "Hora",
                Value = selectedHour.ToString("00", CultureInfo.InvariantCulture) + " h",
                Icon = "watch",
                Adjust = step => { selectedHour = (selectedHour + step + 24) % 24; }
            },
            new CharacterMenu.Row
            {
                Label = "Minutos",
                Value = selectedMinute.ToString("00", CultureInfo.InvariantCulture),
                Icon = "watch_later",
                Adjust = step => { selectedMinute = (selectedMinute + step + 60) % 60; }
            },
            new CharacterMenu.Row
            {
                Label = "Aplicar horário",
                Icon = "check",
                Select = () =>
                {
                    if (!setTime(selectedHour, selectedMinute)) return;
                    page = Page.Main;
                    menu.Reset();
                }
            },
            new CharacterMenu.Row { Label = "Voltar", Icon = "arrow_back", Select = () => Back() },
            new CharacterMenu.Row { Label = "Fechar", Icon = "close", Select = Close }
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
