namespace InboxPattern;

// EventId must be the same on every redelivery. Take it from the producer
// (for example, the outbox row's ID); never generate it in the consumer.
public record AccountCreated(Guid EventId, Guid AccountId);
