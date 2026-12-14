using Entities;
using Entities.Enums;
using Repositories;
using Services;

namespace Backend.Tests
{
    public class NotificationServiceTests
    {
        private static NotificationService BuildService(Repositories.Data.AppDbContext context)
        {
            return new NotificationService(new GenericRepository<Notification>(context));
        }

        private static Notification MakeNotification(string userId, string title = "T", bool read = false)
        {
            return new Notification
            {
                UserId = userId,
                Type = NotificationType.System,
                Title = title,
                Message = "msg",
                IsRead = read,
                CreatedAt = DateTime.UtcNow
            };
        }

        [Fact]
        public async Task GetForUserAsync_ReturnsOnlyOwnedNotifications_OrderedNewestFirst()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetForUserAsync_ReturnsOnlyOwnedNotifications_OrderedNewestFirst));
            context.Notifications.AddRange(
                new Notification { UserId = "u1", Type = NotificationType.System, Title = "old", Message = "m", CreatedAt = DateTime.UtcNow.AddDays(-2) },
                new Notification { UserId = "u1", Type = NotificationType.System, Title = "new", Message = "m", CreatedAt = DateTime.UtcNow },
                new Notification { UserId = "u2", Type = NotificationType.System, Title = "other", Message = "m", CreatedAt = DateTime.UtcNow }
            );
            await context.SaveChangesAsync();
            var service = BuildService(context);

            var result = (await service.GetForUserAsync("u1")).ToList();

            Assert.Equal(2, result.Count);
            Assert.Equal("new", result[0].Title);
            Assert.Equal("old", result[1].Title);
        }

        [Fact]
        public async Task GetUnreadForUserAsync_ExcludesAlreadyReadNotifications()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetUnreadForUserAsync_ExcludesAlreadyReadNotifications));
            context.Notifications.AddRange(
                MakeNotification("u1", "unread", read: false),
                MakeNotification("u1", "read", read: true)
            );
            await context.SaveChangesAsync();
            var service = BuildService(context);

            var result = (await service.GetUnreadForUserAsync("u1")).ToList();

            Assert.Single(result);
            Assert.Equal("unread", result[0].Title);
        }

        [Fact]
        public async Task MarkReadAsync_UpdatesIsRead_WhenOwner()
        {
            await using var context = TestContextFactory.CreateContext(nameof(MarkReadAsync_UpdatesIsRead_WhenOwner));
            var n = MakeNotification("u1");
            context.Notifications.Add(n);
            await context.SaveChangesAsync();
            var service = BuildService(context);

            await service.MarkReadAsync(n.Id, "u1");

            var refreshed = await context.Notifications.FindAsync(n.Id);
            Assert.True(refreshed!.IsRead);
        }

        [Fact]
        public async Task MarkReadAsync_ThrowsUnauthorized_WhenNotOwner()
        {
            await using var context = TestContextFactory.CreateContext(nameof(MarkReadAsync_ThrowsUnauthorized_WhenNotOwner));
            var n = MakeNotification("u1");
            context.Notifications.Add(n);
            await context.SaveChangesAsync();
            var service = BuildService(context);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.MarkReadAsync(n.Id, "intruder"));
        }

        [Fact]
        public async Task MarkReadAsync_ThrowsKeyNotFound_WhenIdMissing()
        {
            await using var context = TestContextFactory.CreateContext(nameof(MarkReadAsync_ThrowsKeyNotFound_WhenIdMissing));
            var service = BuildService(context);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.MarkReadAsync(99999, "u1"));
        }

        [Fact]
        public async Task MarkAllReadAsync_FlipsAllUnreadForUser_AndLeavesOtherUserAlone()
        {
            await using var context = TestContextFactory.CreateContext(nameof(MarkAllReadAsync_FlipsAllUnreadForUser_AndLeavesOtherUserAlone));
            context.Notifications.AddRange(
                MakeNotification("u1", "a"),
                MakeNotification("u1", "b"),
                MakeNotification("u2", "c")
            );
            await context.SaveChangesAsync();
            var service = BuildService(context);

            await service.MarkAllReadAsync("u1");

            var u1 = context.Notifications.Where(n => n.UserId == "u1").ToList();
            var u2 = context.Notifications.Where(n => n.UserId == "u2").ToList();
            Assert.All(u1, n => Assert.True(n.IsRead));
            Assert.All(u2, n => Assert.False(n.IsRead));
        }

        [Fact]
        public async Task DeleteAsync_ThrowsUnauthorized_WhenNotOwner()
        {
            await using var context = TestContextFactory.CreateContext(nameof(DeleteAsync_ThrowsUnauthorized_WhenNotOwner));
            var n = MakeNotification("u1");
            context.Notifications.Add(n);
            await context.SaveChangesAsync();
            var service = BuildService(context);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteAsync(n.Id, "intruder"));
        }
    }
}
