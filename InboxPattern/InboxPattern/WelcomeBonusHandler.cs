using Microsoft.EntityFrameworkCore;

namespace InboxPattern;

// Create one handler (and one DbContext) per message.
public class WelcomeBonusHandler(AppDbContext db)
{
    public async Task HandleAsync(AccountCreated evt, CancellationToken ct = default)
    {
        db.ProcessedMessages.Add(new ProcessedMessage
        {
            MessageId = evt.EventId,
            ProcessedAt = DateTime.UtcNow
        });
        db.Bonuses.Add(new WelcomeBonus { AccountId = evt.AccountId, Points = 100 });

        try
        {
            // One SaveChanges = one transaction: the inbox row and the bonus
            // are written together or not at all.
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Drop the entities that failed to save so the query below works.
            db.ChangeTracker.Clear();

            // Only swallow the failure if it was a duplicate. Anything else
            // (timeout, deadlock, missing table) is rethrown so the message is retried.
            var alreadyHandled = await db.ProcessedMessages
                .AnyAsync(m => m.MessageId == evt.EventId, ct);

            if (!alreadyHandled) throw;
        }
    }
}
