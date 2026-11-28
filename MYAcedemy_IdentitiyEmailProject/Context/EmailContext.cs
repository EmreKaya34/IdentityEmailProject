using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Entites;

namespace MYAcedemy_IdentitiyEmailProject.Context
{
    // Bağlantı dizesi appsettings.json → ConnectionStrings:DefaultConnection (Program.cs'te verilir)
    public class EmailContext:IdentityDbContext<AppUser>
    {
        public EmailContext(DbContextOptions<EmailContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarının (AspNetUsers vb.) ayarları için şart
            base.OnModelCreating(builder);

            builder.Entity<Category>(e =>
            {
                e.Property(c => c.CategoryName).HasMaxLength(100);
            });

            builder.Entity<Message>(e =>
            {
                e.Property(m => m.Subject).HasMaxLength(200);
                e.Property(m => m.SenderEmail).HasMaxLength(256);
                e.Property(m => m.ReceiverEmail).HasMaxLength(256);

                // Gelen Kutusu / Gönderilenler sorguları e-posta adresine göre filtrelenir
                e.HasIndex(m => m.ReceiverEmail);
                e.HasIndex(m => m.SenderEmail);

                e.Property(m => m.ToList).HasMaxLength(2000);
                e.Property(m => m.CcList).HasMaxLength(2000);
                e.Property(m => m.BccList).HasMaxLength(2000);

                // Kategori silinirse mesajlar silinmez, kategorisiz kalır
                e.HasOne(m => m.Category)
                 .WithMany(c => c.Messages)
                 .HasForeignKey(m => m.CategoryId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<MessageAttachment>(e =>
            {
                e.Property(a => a.FileName).HasMaxLength(255);
                e.Property(a => a.StoredName).HasMaxLength(100);
                e.Property(a => a.ContentType).HasMaxLength(150);

                // Mesaj kopyası silinince ek kaydı da silinir (dosya, başka kopya kullanmıyorsa ayrıca silinir)
                e.HasOne(a => a.Message)
                 .WithMany(m => m.Attachments)
                 .HasForeignKey(a => a.MessageId)
                 .OnDelete(DeleteBehavior.Cascade);
            });
        }

        public DbSet<Category>Categories { get; set; }
        public DbSet<Message>Messages { get; set; }
        public DbSet<MessageAttachment> MessageAttachments { get; set; }
    }
}
