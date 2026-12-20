using System;
using System.IO;
using System.Drawing;
using LumenSante.Interface;
using LumenSante.Apps;

internal static partial class Program
{
    private static void PhoneNotificationChecks()
    {
        var service = new PhoneNotificationService();
        service.BeginSession("doctor-a");
        var now = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Local);
        PhoneNotification normal = Notice("ulsa:course:today", "ulsa", "Aula", "Em 15 minutos", now,
            PhoneNotificationPriority.Normal);
        PhoneNotification high = Notice("hospital:shift:today", "hospital", "Plantão", "Novo comunicado", now.AddMinutes(-1),
            PhoneNotificationPriority.High);
        Assert(service.Publish(normal) && service.Publish(high), "phone notification service accepts valid app publications");
        var layout = new PhoneFrameLayout(1, PhoneFrameLayout.PreviewOffset(1));
        Assert(layout.Top > .74f && layout.Top + (48 + NotificationArtwork.Height) * layout.UnitY < 1 &&
            layout.Top + layout.Height > 1, "notification preview keeps the card visible and the lower device offscreen");
        var sample = Notice("preview", "ulsa", "Teste de notificação",
            "Use este aviso para validar a prévia, o centro e o destino do app ULSA.", now, PhoneNotificationPriority.Normal);
        foreach (float scale in new[] { .75f, 1f, 1.35f })
        {
            var phone = new PhoneFrameLayout(scale);
            float X(float local) => phone.Left + local * phone.UnitX;
            float Y(float local) => phone.Top + local * phone.UnitY;
            Assert(phone.OpensCenter(X(180), Y(24), X(185), Y(160)) &&
                !phone.OpensCenter(X(180), Y(24), X(185), Y(60)) &&
                !phone.OpensCenter(X(180), Y(24), X(345), Y(130)) &&
                !phone.OpensCenter(X(180), Y(200), X(180), Y(390)) &&
                !phone.OpensCenter(X(-10), Y(24), X(50), Y(160)),
                "only a downward pull from the Home top opens the center at scale " + scale);
            for (int row = 0; row < NotificationArtwork.VisibleRows; row++)
            {
                float y = Y(NotificationArtwork.Top(row) + NotificationArtwork.Height / 2);
                Assert(phone.IsNotificationHovered(row, X(295), y) && phone.IsDeleteHovered(row, X(295), y) &&
                    phone.IsNotificationHovered(row, X(100), y) && !phone.IsDeleteHovered(row, X(100), y) &&
                    !phone.IsDeleteHovered(row, X(345), y) && !phone.IsDeleteHovered((row + 1) % NotificationArtwork.VisibleRows, X(295), y),
                    $"only the selected card's delete button matches row {row} at scale {scale}");
            }
        }
        string wallpaper = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LumenSante", "assets", "phone", "wallpaper.png");
        using (var image = Image.FromFile(wallpaper))
        using (var frame = PhoneFrameArtwork.Render(image, false, null))
        using (var output = new Bitmap(784, 732))
        using (var g = Graphics.FromImage(output))
        {
            g.DrawImage(frame, 0, 0, 392, 732);
            g.DrawImage(frame, 392, 0, 392, 732);
            void DrawCard(PhoneNotification item, int x, int y, bool canDelete)
            {
                using (var card = NotificationArtwork.Render(item, canDelete))
                {
                    HudTextureFiles.SaveGenerated(card, root);
                    Assert(card.GetPixel(0, 0).A == 0 && card.GetPixel(50, 50).A > 200, "notification layer has rounded opaque content");
                    g.DrawImage(card, x + 34, y + 16, NotificationArtwork.Width, NotificationArtwork.Height);
                }
            }
            DrawCard(sample, 0, 48, false);
            using (var shade = NotificationArtwork.Backdrop(false))
            {
                HudTextureFiles.SaveGenerated(shade, root);
                Assert(shade.GetPixel(0, 0).A == 0 && shade.GetPixel(256, 512).A == 166 &&
                    shade.GetPixel(256, 512).R == 0, "notification shade darkens only the rounded screen");
                g.DrawImage(shade, 392 + PhoneFrameArtwork.Margin, PhoneFrameArtwork.Margin, 360, 700);
            }
            Assert(NotificationArtwork.Top(0) == 43 && NotificationArtwork.Top(NotificationArtwork.VisibleRows - 1) + NotificationArtwork.Height < 676,
                "cards start immediately below status and clear the home indicator");
            for (int i = 0; i < NotificationArtwork.VisibleRows; i++)
                DrawCard(i == 0 ? sample : normal, 392, NotificationArtwork.Top(i), true);
            output.Save(Path.Combine(root, "notifications.png"), System.Drawing.Imaging.ImageFormat.Png);
        }
        Assert(service.ActiveCount == 2 && service.Ordered[0].Id == high.Id,
            "phone notifications order by priority before timestamp");
        Assert(service.Latest.Id == normal.Id,
            "opening the phone focuses the newest notification regardless of queue priority");
        Assert(!service.Publish(Notice(normal.Id, "ulsa", "Changed", "Duplicate", now,
                PhoneNotificationPriority.Urgent)) && service.ActiveCount == 2,
            "phone notification service deduplicates stable IDs without replacing the active item");
        Assert(service.MarkPresented(normal.Id) && service.TryGet(normal.Id, out var presented) &&
            presented.State == PhoneNotificationState.Presented,
            "phone notification state records a preview as presented");
        Assert(service.Dismiss(normal.Id) && service.ActiveCount == 1 &&
            service.TryGet(normal.Id, out var dismissed) && dismissed.State == PhoneNotificationState.Dismissed &&
            !service.Publish(normal), "dismissed notification IDs stay suppressed for the session");

        Assert(!service.Publish(Notice("bad", "ulsa", " ", "title", now, PhoneNotificationPriority.Normal)) &&
            !service.Publish(Notice("bad2", "ulsa", "ULSA", new string('x', PhoneNotificationService.MaximumMessageLength + 1), now,
                PhoneNotificationPriority.Normal)), "phone notification service rejects invalid sender and overlong content");
        for (int i = 0; i < PhoneNotificationService.MaximumActive; i++)
            service.Publish(Notice("bulk:" + i, "ulsa", "ULSA", "Aviso", now.AddSeconds(i), PhoneNotificationPriority.Low));
        Assert(service.ActiveCount == PhoneNotificationService.MaximumActive &&
            !service.Publish(Notice("overflow", "ulsa", "ULSA", "Aviso", now, PhoneNotificationPriority.Low)),
            "phone notification service enforces its active queue limit");

        service.BeginSession("doctor-b");
        Assert(service.ActiveCount == 0 && service.Ordered.Count == 0 && service.DoctorId == "doctor-b" &&
            service.Publish(normal), "phone notification service isolates session data by doctor");
        service.Clear();
        Assert(service.DoctorId == null && service.ActiveCount == 0,
            "phone notification cleanup clears queue and session ownership");

        var preview = new PhoneNotificationPreviewTimer();
        var inbox = new PhoneNotificationService();
        inbox.BeginSession("banner-test");
        inbox.Publish(sample);
        var banner = preview.CurrentOrNext(inbox, now);
        inbox.Publish(high);
        Assert(banner.Id == sample.Id && banner.State == PhoneNotificationState.Presented &&
            preview.CurrentOrNext(inbox, now.AddSeconds(4)).Id == sample.Id &&
            preview.CurrentOrNext(inbox, now.AddSeconds(6)).Id == high.Id,
            "open phone queues the next banner until the first expires");
        preview.Clear();
        Assert(preview.CurrentOrNext(inbox, now.AddSeconds(7)) == null && inbox.ActiveCount == 2,
            "closing the phone keeps banner history without replaying presented alerts");
        var screen = new PhoneFrameLayout(1f);
        bool BannerAt(float x, float y) => screen.IsBannerHovered(screen.Left + x * screen.UnitX, screen.Top + y * screen.UnitY);
        Assert(BannerAt(180, 70) && !BannerAt(180, 25) && !BannerAt(180, 130) && !BannerAt(10, 70),
            "banner hit area excludes status bar, bezel and content below");
        preview.Begin("preview", now);
        Assert(preview.IsActive(now.AddSeconds(4.99)) && preview.IsActive(now.AddSeconds(5.1)) &&
            !preview.IsActive(now.AddSeconds(5.25)) && preview.Progress(now.AddMilliseconds(100)) >= .39f &&
            preview.Progress(now.AddMilliseconds(100)) <= .41f &&
            preview.Progress(now.AddMilliseconds(5125)) >= .49f && preview.Progress(now.AddMilliseconds(5125)) <= .51f,
            "phone notification preview animates in, holds five seconds and slides away");
        preview.Clear();
        bool soundFailureLogged = false;
        PhoneNotificationSound.TryPlay(() => { throw new InvalidOperationException("audio unavailable"); },
            message => soundFailureLogged = message.Contains("audio unavailable"));
        service.BeginSession("doctor-a");
        Assert(soundFailureLogged && service.Publish(Notice("after-audio-error", "ulsa", "ULSA", "Still accepted", now,
            PhoneNotificationPriority.Normal)), "phone sound failure is nonfatal to the notification service");

        string packagedCatalog = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LumenSante", "assets", "phone", "notifications.json");
        var emptyCatalogPublisher = new PhoneNotificationService();
        emptyCatalogPublisher.BeginSession("doctor-a");
        Assert(File.Exists(packagedCatalog) && PhoneNotificationCatalog.Load(packagedCatalog, _ => { })
            .Publish(emptyCatalogPublisher, now) == 0,
            "packaged phone notification catalog is versioned and ships without default messages");
        string configuredPath = Path.Combine(root, "phone-notifications.json");
        File.WriteAllText(configuredPath, "{\"Version\":1,\"Messages\":[{\"Id\":\"hospital:welcome\",\"SenderId\":\"hospital\",\"SenderName\":\"Hospital\",\"Title\":\"Comunicado\",\"Message\":\"Conteúdo editável\",\"Category\":\"Hospital\",\"Priority\":\"Normal\",\"Destination\":\"unknown\"}]}");
        var catalogPublisher = new PhoneNotificationService();
        catalogPublisher.BeginSession("doctor-a");
        Assert(PhoneNotificationCatalog.Load(configuredPath, _ => { }).Publish(catalogPublisher, now) == 1 &&
            catalogPublisher.Ordered[0].Destination == "unknown",
            "phone notification catalog publishes editable metadata and optional unknown destinations safely");
        File.WriteAllText(configuredPath, "{broken");
        Assert(PhoneNotificationCatalog.Load(configuredPath, _ => { }).Publish(catalogPublisher, now) == 0,
            "invalid phone notification catalog fails closed without interrupting the session");
    }

    private static PhoneNotification Notice(string id, string sender, string title, string message,
        DateTime timestamp, PhoneNotificationPriority priority) => new PhoneNotification(id, sender,
            sender.ToUpperInvariant(), title, message, timestamp, PhoneNotificationCategory.Academic, priority);
}
