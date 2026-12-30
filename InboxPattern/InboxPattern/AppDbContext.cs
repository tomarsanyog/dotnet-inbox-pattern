using Microsoft.EntityFrameworkCore;

namespace InboxPattern;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    public DbSet<WelcomeBonus> Bonuses => Set<WelcomeBonus>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The primary key is the inbox. The database, not our code,
        // decides which of two concurrent deliveries wins.
        modelBuilder.Entity<ProcessedMessage>().HasKey(m => m.MessageId);
    }
}