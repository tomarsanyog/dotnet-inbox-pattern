# dotnet-inbox-pattern

A small, runnable sample of the Inbox pattern in .NET 10 and EF Core 8. It makes an event handler safe to run more than once for the same message.

It is the companion code for my DZone article, *Making Event Handlers Safe to Retry: A Small Inbox Pattern in .NET* ([link to article]). It pairs with my [Outbox pattern sample](https://github.com/YOUR-USERNAME/EventDrivenModernization): the outbox gives you at-least-once delivery, and this is what the consumer does about the duplicates.

## The idea

When the handler processes a message, it writes the message ID to an inbox table in the same transaction as the business change. The message ID is the table's primary key, so a second delivery of the same message fails to insert. The whole transaction rolls back and the handler skips the work.

The core is in [WelcomeBonusHandler.cs](src/InboxPattern/WelcomeBonusHandler.cs). The example business change is granting a 100-point welcome bonus.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
dotnet test
```

The tests use a temporary SQLite file, so there is nothing to install or configure.

## What the tests cover

| Test | What it checks |
|---|---|
| `FirstDelivery_WritesBonusAndInboxRow` | The normal path writes both rows |
| `DuplicateDelivery_DoesNotGrantTheBonusTwice` | A redelivered message is skipped |
| `ConcurrentDuplicates_GrantTheBonusOnce` | Eight handlers on the same message ID, each with its own context, produce one bonus |
| `DifferentMessages_AreBothProcessed` | Different message IDs don't block each other |
| `UnrelatedDatabaseFailure_IsRethrown_AndNothingIsRecorded` | A real failure is not swallowed, and no inbox row is left behind, so the retry still runs |

## Limits

- It only protects work done in the same database. An email or an HTTP call made by the handler is not covered. Those need their own idempotency key.
- The message ID must come from the producer and stay the same on every redelivery.
- The inbox table grows. Purge old rows, but keep them longer than your broker's longest redelivery window.
- I have only run this on SQLite. If you use SQL Server or PostgreSQL, run the tests against that provider first. What the pattern needs is a database that enforces the primary key.
- This is a sample for learning, not a library. There is no broker, background worker or cleanup job here.

## License

MIT. See [LICENSE](LICENSE).


