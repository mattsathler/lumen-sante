using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Web.Script.Serialization;

namespace LumenSante.Apps
{
    internal enum PhoneNotificationCategory { Academic, Hospital, System, App }
    internal enum PhoneNotificationPriority { Low, Normal, High, Urgent }
    internal enum PhoneNotificationState { Unread, Presented, Dismissed }

    internal sealed class PhoneNotificationPreviewTimer
    {
        internal const int DurationSeconds = 5;
        internal const double AnimationSeconds = .25d;
        internal string Id { get; private set; }
        private DateTime startedUtc;
        internal void Begin(string id, DateTime nowUtc) { Id = id; startedUtc = nowUtc; }
        internal bool IsActive(DateTime nowUtc) => !string.IsNullOrEmpty(Id) &&
            (nowUtc - startedUtc).TotalSeconds < DurationSeconds + AnimationSeconds;
        internal float Progress(DateTime nowUtc)
        {
            if (string.IsNullOrEmpty(Id)) return 0f;
            double elapsed = (nowUtc - startedUtc).TotalSeconds;
            if (elapsed <= AnimationSeconds) return (float)Math.Max(0d, elapsed / AnimationSeconds);
            if (elapsed <= DurationSeconds) return 1f;
            return (float)Math.Max(0d, 1d - (elapsed - DurationSeconds) / AnimationSeconds);
        }
        internal void Clear() { Id = null; startedUtc = default(DateTime); }

        internal PhoneNotification CurrentOrNext(PhoneNotificationService service, DateTime nowUtc)
        {
            if (IsActive(nowUtc) && service.TryGet(Id, out var current) &&
                current.State != PhoneNotificationState.Dismissed) return current;
            Clear();
            var next = service.Ordered.FirstOrDefault(n => n.State == PhoneNotificationState.Unread);
            if (next == null) return null;
            Begin(next.Id, nowUtc);
            service.MarkPresented(Id);
            service.TryGet(Id, out current);
            return current;
        }
    }

    internal static class PhoneNotificationSound
    {
        internal static void TryPlay(Action play, Action<string> log)
        {
            try { play?.Invoke(); }
            catch (Exception error)
            {
                try { log?.Invoke("Phone notification sound failed: " + error.Message); } catch { }
            }
        }
    }

    /// <summary>Validated, immutable message accepted by the phone notification service.</summary>
    internal sealed class PhoneNotification
    {
        internal string Id { get; }
        internal string SenderId { get; }
        internal string SenderName { get; }
        internal string Title { get; }
        internal string Message { get; }
        internal DateTime Timestamp { get; }
        internal PhoneNotificationCategory Category { get; }
        internal PhoneNotificationPriority Priority { get; }
        internal string Destination { get; }
        internal PhoneNotificationState State { get; }

        internal PhoneNotification(string id, string senderId, string senderName, string title, string message,
            DateTime timestamp, PhoneNotificationCategory category, PhoneNotificationPriority priority,
            string destination = null, PhoneNotificationState state = PhoneNotificationState.Unread)
        {
            Id = id; SenderId = senderId; SenderName = senderName; Title = title; Message = message;
            Timestamp = timestamp; Category = category; Priority = priority; Destination = destination; State = state;
        }

        internal PhoneNotification WithState(PhoneNotificationState state) => new PhoneNotification(
            Id, SenderId, SenderName, Title, Message, Timestamp, Category, Priority, Destination, state);
    }

    internal sealed class PhoneNotificationService : IPhoneNotificationPublisher
    {
        internal const int MaximumActive = 50;
        internal const int MaximumSeenPerSession = 1000;
        internal const int MaximumIdLength = 128;
        internal const int MaximumSenderLength = 64;
        internal const int MaximumTitleLength = 96;
        internal const int MaximumMessageLength = 512;
        internal const int MaximumDestinationLength = 128;
        private readonly Dictionary<string, PhoneNotification> active =
            new Dictionary<string, PhoneNotification>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string doctorId;
        private int acceptedCount;
        private readonly Func<DateTime> clock;

        internal PhoneNotificationService(Func<DateTime> clock = null)
        {
            this.clock = clock ?? (() => DateTime.UtcNow);
        }

        public bool Push(string owner, string sender, string title, string message, string destination)
        {
            if (owner == null || owner != doctorId) return false;
            string name;
            switch (sender)
            {
                case Ride4u.Ride4uApp.AppId: name = Ride4u.Ride4uApp.AppName; break;
                case MazeBank.MazeBankApp.AppId: name = MazeBank.MazeBankApp.AppName; break;
                case "ulsa": name = "ULSA"; break;
                default: return false;
            }
            var category = sender == "ulsa" ? PhoneNotificationCategory.Academic : PhoneNotificationCategory.App;
            string id = sender + ":" + Guid.NewGuid().ToString("N");
            DateTime timestamp;
            // A failed game clock read must not interrupt a committed transaction.
            try { timestamp = clock(); }
            catch (Exception) { return false; }
            return Publish(new PhoneNotification(id, sender, name, title, message, timestamp, category,
                PhoneNotificationPriority.Normal, destination));
        }

        internal string DoctorId => doctorId;
        internal int ActiveCount => active.Values.Count(n => n.State != PhoneNotificationState.Dismissed);
        internal IReadOnlyList<PhoneNotification> Ordered => active.Values.Where(n => n.State != PhoneNotificationState.Dismissed)
            .OrderByDescending(n => n.Priority).ThenByDescending(n => n.Timestamp).ThenBy(n => n.Id, StringComparer.Ordinal)
            .ToArray();
        internal PhoneNotification Latest => active.Values.Where(n => n.State != PhoneNotificationState.Dismissed)
            .OrderByDescending(n => n.Timestamp).ThenByDescending(n => n.Priority).FirstOrDefault();

        internal bool BeginSession(string owner)
        {
            if (string.Equals(doctorId, owner, StringComparison.Ordinal)) return false;
            Clear();
            doctorId = owner;
            return true;
        }

        public bool Publish(PhoneNotification notification)
        {
            if (!Valid(notification) || doctorId == null || seen.Contains(notification.Id) ||
                acceptedCount >= MaximumSeenPerSession) return false;
            if (ActiveCount >= MaximumActive) return false;
            seen.Add(notification.Id);
            acceptedCount++;
            active.Add(notification.Id, notification.WithState(PhoneNotificationState.Unread));
            return true;
        }

        internal bool TryGet(string id, out PhoneNotification notification) => active.TryGetValue(id ?? string.Empty, out notification);

        internal bool MarkPresented(string id) => SetState(id, PhoneNotificationState.Presented);

        internal bool Dismiss(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !active.TryGetValue(id, out PhoneNotification item) ||
                item.State == PhoneNotificationState.Dismissed) return false;
            active[id] = item.WithState(PhoneNotificationState.Dismissed);
            seen.Add(id);
            return true;
        }

        internal void Clear()
        {
            active.Clear();
            seen.Clear();
            acceptedCount = 0;
            doctorId = null;
        }

        private bool SetState(string id, PhoneNotificationState state)
        {
            if (!active.TryGetValue(id ?? string.Empty, out var item)) return false;
            active[id] = item.WithState(state);
            return true;
        }

        internal static bool Valid(PhoneNotification n) => n != null &&
            Length(n.Id, MaximumIdLength) && Length(n.SenderId, MaximumSenderLength) &&
            Length(n.SenderName, MaximumSenderLength) && Length(n.Title, MaximumTitleLength) &&
            Length(n.Message, MaximumMessageLength) &&
            (string.IsNullOrEmpty(n.Destination) || n.Destination.Length <= MaximumDestinationLength) &&
            Enum.IsDefined(typeof(PhoneNotificationCategory), n.Category) &&
            Enum.IsDefined(typeof(PhoneNotificationPriority), n.Priority) && n.Timestamp != default(DateTime);

        private static bool Length(string value, int max) => !string.IsNullOrWhiteSpace(value) && value.Length <= max;
    }

    internal interface IPhoneNotificationPublisher
    {
        bool Publish(PhoneNotification notification);
        bool Push(string owner, string sender, string title, string message, string destination);
    }

    internal sealed class PhoneNotificationCatalogDocument
    {
        public int Version { get; set; }
        public PhoneNotificationCatalogItem[] Messages { get; set; }
    }

    internal sealed class PhoneNotificationCatalogItem
    {
        public string Id { get; set; }
        public string SenderId { get; set; }
        public string SenderName { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public string Category { get; set; }
        public string Priority { get; set; }
        public string Destination { get; set; }
    }

    internal sealed class PhoneNotificationCatalog
    {
        private readonly PhoneNotificationCatalogItem[] messages;
        private PhoneNotificationCatalog(PhoneNotificationCatalogItem[] messages) { this.messages = messages; }

        internal static PhoneNotificationCatalog Load(string path, Action<string> log)
        {
            try
            {
                var serializer = new JavaScriptSerializer { MaxJsonLength = 65536 };
                var document = serializer.Deserialize<PhoneNotificationCatalogDocument>(File.ReadAllText(path));
                if (document == null || document.Version != 1 || document.Messages == null || document.Messages.Length > 100)
                    throw new InvalidDataException("Unsupported or incomplete phone notification catalog.");
                return new PhoneNotificationCatalog(document.Messages);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                error is InvalidDataException || error is ArgumentException || error is InvalidOperationException)
            {
                try { log?.Invoke("Phone notification catalog unavailable: " + error.Message); } catch { }
                return new PhoneNotificationCatalog(Array.Empty<PhoneNotificationCatalogItem>());
            }
        }

        internal int Publish(IPhoneNotificationPublisher publisher, DateTime now)
        {
            int accepted = 0;
            foreach (PhoneNotificationCatalogItem item in messages)
            {
                if (!Enum.TryParse(item.Category, true, out PhoneNotificationCategory category) ||
                    !Enum.TryParse(item.Priority, true, out PhoneNotificationPriority priority)) continue;
                var notice = new PhoneNotification(item.Id, item.SenderId, item.SenderName, item.Title,
                    item.Message, now, category, priority, item.Destination);
                if (PhoneNotificationService.Valid(notice) && publisher.Publish(notice)) accepted++;
            }
            return accepted;
        }
    }
}
