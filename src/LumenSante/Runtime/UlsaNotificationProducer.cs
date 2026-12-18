using System;
using LumenSante.Academics;
using LumenSante.Apps;

namespace LumenSante.Runtime
{
    /// <summary>Creates the two daily reminders for one logical ULSA class, independent of phone UI state.</summary>
    internal sealed class UlsaNotificationProducer
    {
        internal void Update(University student, bool enabled, PhoneNotificationService notifications)
        {
            Update(student, enabled, notifications, UniversityRuntime.Now(), false);
        }

        internal void Update(University student, bool enabled, PhoneNotificationService notifications, DateTime now,
            bool lessonBusy = false)
        {
            if (!enabled || student?.DoctorId == null || student.Active == null)
            {
                return;
            }
            if (!Shift.Weekday(now)) return;
            if (student.Missed(now))
                notifications.Publish(new PhoneNotification("ulsa:" + student.DoctorId + ":" + student.Active + ":" +
                    now.ToString("yyyyMMdd") + ":missed", "ulsa", "ULSA", "Aula perdida",
                    "Você perdeu a aula de hoje. Frequência mantida.", now, PhoneNotificationCategory.Academic,
                    PhoneNotificationPriority.High, "notices"));
            if (lessonBusy || student.Attended(now)) return;
            Shift first = Shift.Schedule[0];
            PublishIfDue(notifications, student.DoctorId, student.Active, now, now.Date.AddMinutes(first.Opens - 15), "before",
                "Aula da ULSA em 15 minutos", "A janela de entrada da sua aula abre às 7h30.");
            PublishIfDue(notifications, student.DoctorId, student.Active, now, now.Date.AddMinutes(first.Opens), "open",
                "Janela da aula da ULSA aberta", "Você já pode entrar na aula de hoje.");
        }

        private static void PublishIfDue(PhoneNotificationService service, string doctor, string course,
            DateTime now, DateTime due, string eventId, string title, string message)
        {
            if (now < due || now > due.AddMinutes(15)) return;
            string id = "ulsa:" + doctor + ":" + course + ":" + now.ToString("yyyyMMdd") + ":" + eventId;
            service.Publish(new PhoneNotification(id, "ulsa", "ULSA", title, message, now,
                PhoneNotificationCategory.Academic, PhoneNotificationPriority.Normal, "schedule"));
        }
    }
}
