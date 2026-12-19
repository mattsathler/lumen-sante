using System;
using System.Collections.Generic;
using System.Globalization;

namespace LumenSante.Interface
{
    internal sealed class DeveloperSettingsMenu
    {
        private enum Page { Main, Time }

        private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
        private readonly CharacterMenu menu;
        private readonly Action<string> log;
        private readonly Func<DateTime> currentTime;
        private readonly Func<int, bool> shiftDay;
        private readonly Func<int, int, bool> setTime;
        private readonly Action openCharacterManager;
        private Page page;
        private int selectedHour, selectedMinute;

        internal bool IsOpen { get; private set; }

        internal DeveloperSettingsMenu(string directory, Action<string> log, Func<DateTime> currentTime,
            Func<int, bool> shiftDay, Func<int, int, bool> setTime, Action openCharacterManager)
        {
            menu = new CharacterMenu(directory, log);
            this.log = log;
            this.currentTime = currentTime;
            this.shiftDay = shiftDay;
            this.setTime = setTime;
            this.openCharacterManager = openCharacterManager;
        }

        internal void Open()
        {
            if (IsOpen) return;
            menu.Reset();
            page = Page.Main;
            IsOpen = true;
        }

        internal void Close() => IsOpen = false;

        internal void Update()
        {
            if (!IsOpen) return;
            try
            {
                var now = currentTime();
                var rows = page == Page.Main ? MainRows(now) : TimeRows();

                menu.Show(page == Page.Main ? "Dev Settings" : "Gerenciar horário atual", rows,
                    "Enter: confirmar · Esc: voltar");
                if (CharacterMenu.Back) Back();
            }
            catch (Exception error)
            {
                log("Developer settings closed after an error: " + error);
                Close();
                GTA.UI.Notification.PostTicker("Lumen Santé: não foi possível abrir as Dev Settings.", false, false);
            }
        }

        private List<CharacterMenu.Row> MainRows(DateTime now) => new List<CharacterMenu.Row>
        {
            new CharacterMenu.Row
            {
                Label = "Relógio do jogo: " + now.ToString("ddd, dd/MM/yyyy  HH:mm", Portuguese),
                Icon = "watch"
            },
            new CharacterMenu.Row { Label = "Gerenciar horário atual", Icon = "watch_later", Select = OpenTimeEditor },
            new CharacterMenu.Row { Label = "Avançar um dia", Icon = "add", Select = () => shiftDay(1) },
            new CharacterMenu.Row { Label = "Retroceder um dia", Icon = "arrow_back", Select = () => shiftDay(-1) },
            new CharacterMenu.Row
            {
                Label = "Gerenciar médicos",
                Icon = "people",
                Select = () => { Close(); openCharacterManager(); }
            },
            new CharacterMenu.Row { Label = "Fechar", Icon = "close", Select = Close }
        };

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
            if (page == Page.Time)
            {
                page = Page.Main;
                menu.Reset();
            }
            else Close();
        }
    }
}
