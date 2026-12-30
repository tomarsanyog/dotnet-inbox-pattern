using Microsoft.EntityFrameworkCore;

namespace InboxPattern.Tests;

public class WelcomeBonusHandlerTests
{
    private static AccountCreated NewEvent() => new(Guid.NewGuid(), Guid.NewGuid());

    private static async Task DeliverAsync(TestDatabase database, AccountCreated evt)
    {
        using var db = database.NewContext();
        await new WelcomeBonusHandler(db).HandleAsync(evt);
    }

    [Fact]
    public async Task FirstDelivery_WritesBonusAndInboxRow()
    {
        using var database = new TestDatabase();
        var evt = NewEvent();

        await DeliverAsync(database, evt);

        using var check = database.NewContext();
        Assert.Equal(1, await check.Bonuses.CountAsync(b => b.AccountId == evt.AccountId));
        Assert.Equal(1, await check.ProcessedMessages.CountAsync(m => m.MessageId == evt.EventId));
    }

    [Fact]
    public async Task DuplicateDelivery_DoesNotGrantTheBonusTwice()
    {
        using var database = new TestDatabase();
        var evt = NewEvent();

        await DeliverAsync(database, evt);
        await DeliverAsync(database, evt);

        using var check = database.NewContext();
        Assert.Equal(1, await check.Bonuses.CountAsync(b => b.AccountId == evt.AccountId));
        Assert.Equal(1, await check.ProcessedMessages.CountAsync());
    }

    [Fact]
    public async Task ConcurrentDuplicates_GrantTheBonusOnce()
    {
        using var database = new TestDatabase();
        var evt = NewEvent();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => DeliverAsync(database, evt)));

        using var check = database.NewContext();
        Assert.Equal(1, await check.Bonuses.CountAsync(b => b.AccountId == evt.AccountId));
        Assert.Equal(1, await check.ProcessedMessages.CountAsync());
    }

    [Fact]
    public async Task DifferentMessages_AreBothProcessed()
    {
        using var database = new TestDatabase();
        var first = NewEvent();
        var second = NewEvent();

        await DeliverAsync(database, first);
        await DeliverAsync(database, second);

        using var check = database.NewContext();
        Assert.Equal(2, await check.Bonuses.CountAsync());
        Assert.Equal(2, await check.ProcessedMessages.CountAsync());
    }

    [Fact]
    public async Task UnrelatedDatabaseFailure_IsRethrown_AndNothingIsRecorded()
    {
        using var database = new TestDatabase();
        var evt = NewEvent();

        using (var sabotage = database.NewContext())
        {
            await sabotage.Database.ExecuteSqlRawAsync("DROP TABLE Bonuses");
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => DeliverAsync(database, evt));

        // The failed attempt must not leave an inbox row behind, or the retry would be skipped.
        using var check = database.NewContext();
        Assert.Equal(0, await check.ProcessedMessages.CountAsync());
    }
}
