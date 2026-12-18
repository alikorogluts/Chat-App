using chatApi.Entity;
using Microsoft.EntityFrameworkCore;

namespace chatApi.Data
{
    public class ChatDbContext :DbContext
    {
        public ChatDbContext(DbContextOptions<ChatDbContext> options)
        : base(options) { }
        public DbSet<Entity.User> Users { get; set; }
        public DbSet<Entity.Message> Messages { get; set; }
        public DbSet<Background> Backgrounds { get; set; }
        public DbSet<Complaint> Complaints { get; set; }
        public DbSet<VerificationCode> VerificationCodes { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Mesaj ilişkileri
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany(u => u.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany(u => u.ReceivedMessages)
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>()
    .Property(x => x.UserId)
    .UseIdentityColumn(seed: 100000, increment: 12);

        }
    }
}
