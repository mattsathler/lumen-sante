using System;
using LumenSante.Academics;
using LumenSante.Apps;

namespace LumenSante.Runtime
{
    /// <summary>Creates ULSA class or assessment reminders, independent of phone UI state.</summary>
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
            PublishEventReminders(student, notifications, now);
            if (!Shift.Weekday(now) && !student.IsRecoverySession(now.Date)) return;
            if (student.Missed(now))
                notifications.Publish(new PhoneNotification("ulsa:" + student.DoctorId + ":" + student.Active + ":" +
                    now.ToString("yyyyMMdd") + ":missed", "ulsa", "ULSA", "Aula perdida",
                    "Você perdeu a aula de hoje. Frequência mantida.", now, PhoneNotificationCategory.Academic,
                    PhoneNotificationPriority.High, "notices"));
            if (lessonBusy || student.Attended(now)) return;
            bool assessment = student.IsAssessment(now.Date);
            int leadMinutes = assessment ? 30 : 10;
            foreach (Shift shift in Shift.Schedule)
            {
                DateTime start = now.Date.AddHours(shift.Start);
                DateTime due = start.AddMinutes(-leadMinutes);
                string hour = shift.Start.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + "h";
                string eventId = (assessment ? "assessment:" : "lesson:") +
                    shift.Start.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
                string title = assessment ? "Prova da ULSA em 30 minutos" : "Aula da ULSA em 10 minutos";
                string message = assessment ? "A prova presencial começa às " + hour + ". A janela de entrada está aberta." :
                    "A aula começa às " + hour + ". A janela de entrada da ULSA está aberta.";
                PublishIfDue(notifications, student.DoctorId, student.Active, now, due, start, eventId, title, message);
            }
        }

        private static void PublishEventReminders(University student, PhoneNotificationService notifications, DateTime now)
        {
            UlsaEventOffer offer = student.EventOffer(now);
            if (offer == null) return;

            string title = "Evento ULSA em 30 minutos";
            string message = "“" + offer.Title + "” começa às " +
                offer.StartsAt.ToString("HH'h'", System.Globalization.CultureInfo.InvariantCulture) + " em " +
                offer.Venue + ". Consulte a aba Eventos no app ULSA.";
            PublishEventIfDue(notifications, student.DoctorId, offer, now, offer.WindowOpens,
                "reminder-30", title, message);

            title = "Seu evento ULSA começa agora";
            message = "“" + offer.Title + "” começa agora em " + offer.Venue +
                ". A oferta fica disponível até " +
                offer.WindowCloses.ToString("HH'h'mm", System.Globalization.CultureInfo.InvariantCulture) +
                ". Consulte a aba Eventos no app ULSA.";
            PublishEventIfDue(notifications, student.DoctorId, offer, now, offer.StartsAt,
                "start", title, message);
        }

        private static void PublishEventIfDue(PhoneNotificationService service, string doctor,
            UlsaEventOffer offer, DateTime now, DateTime due, string reminderId, string title, string message)
        {
            if (now < due || now > due.AddMinutes(1)) return;
            string id = "ulsa:" + doctor + ":" + offer.OccurrenceId + ":" + reminderId;
            service.Publish(new PhoneNotification(id, "ulsa", "ULSA", title, message, now,
                PhoneNotificationCategory.Academic, PhoneNotificationPriority.Normal, "events"));
        }

        private static void PublishIfDue(PhoneNotificationService service, string doctor, string course,
            DateTime now, DateTime due, DateTime start, string eventId, string title, string message)
        {
            if (now < due || now > due.AddMinutes(1) || now >= start) return;
            string id = "ulsa:" + doctor + ":" + course + ":" + now.ToString("yyyyMMdd") + ":" + eventId;
            service.Publish(new PhoneNotification(id, "ulsa", "ULSA", title, message, now,
                PhoneNotificationCategory.Academic, PhoneNotificationPriority.Normal, "schedule"));
        }
    }
}
