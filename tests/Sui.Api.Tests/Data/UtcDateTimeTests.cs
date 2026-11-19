using Microsoft.EntityFrameworkCore;
using Sui.Api.Data.Entities;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Auth;

namespace Sui.Api.Tests.Data;

public class UtcDateTimeTests
{
    [Fact]
    public async Task Dates_AreReadBackAsUtc_IncludingNullableOnes()
    {
        await using var database = await TestDatabase.CreateAsync();
        var createdAt = new DateTime(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc);
        var revokedAt = createdAt.AddMinutes(1);

        await using (var db = database.CreateContext())
        {
            var user = new User { Id = Guid.CreateVersion7(), Email = "fechas@sui.test", PasswordHash = "x", CreatedAt = createdAt };
            var session = new UserSession
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                ClientType = ClientType.Web,
                CreatedAt = createdAt,
                RevokedAt = revokedAt,
            };
            db.AddRange(user, session);
            await db.SaveChangesAsync();
        }

        await using (var db = database.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync();

            Assert.Equal(DateTimeKind.Utc, session.CreatedAt.Kind);
            Assert.Equal(DateTimeKind.Utc, session.RevokedAt!.Value.Kind);
            Assert.Equal(revokedAt, session.RevokedAt);
        }
    }
}
