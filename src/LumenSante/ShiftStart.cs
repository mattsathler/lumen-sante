using System;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.UI;

namespace LumenSante
{
    internal sealed class ShiftStart
    {
        private static readonly Vector3 ShiftPoint = new Vector3(354.0f, -1397.0f, 32.0f);
        private const float InteractionRadiusSquared = 1.25f * 1.25f;

        private bool onDuty;
        private bool promptVisible;
        private DateTime lastToggle = DateTime.MinValue;

        public void Update()
        {
            bool nearPoint = IsNearShiftPoint();
            if (nearPoint && !promptVisible)
            {
                Notification.Show(onDuty
                    ? "Lumen Santé: pressione E para encerrar o plantão."
                    : "Lumen Santé: pressione E para iniciar o plantão.");
            }

            promptVisible = nearPoint;
        }

        public void HandleKey(Keys key)
        {
            if (key != Keys.E || !IsNearShiftPoint() ||
                (DateTime.UtcNow - lastToggle).TotalMilliseconds < 500) return;

            lastToggle = DateTime.UtcNow;
            onDuty = !onDuty;
            Notification.Show(onDuty
                ? "Lumen Santé: plantão iniciado."
                : "Lumen Santé: plantão encerrado.");
        }

        private static bool IsNearShiftPoint()
        {
            Ped player = Game.Player.Character;
            if (player == null || !player.Exists() || player.IsDead || !player.IsOnFoot) return false;

            Vector3 delta = player.Position - ShiftPoint;
            return delta.X * delta.X + delta.Y * delta.Y + delta.Z * delta.Z <= InteractionRadiusSquared;
        }
    }
}
