using Marilog.Domain.Entities.SystemEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.Infrastructure.DataAccess.Configurations
{
    public class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
    {
        public void Configure(EntityTypeBuilder<Reminder> builder)
        {
            builder.ToTable("Reminders");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).UseIdentityColumn();
            builder.Property(x => x.UserId).IsRequired();
            builder.Property(x => x.Title).IsRequired().HasMaxLength(Reminder.TitleMaxLength);
            builder.Property(x => x.Notes).HasMaxLength(Reminder.NotesMaxLength);
            builder.Property(x => x.Date).IsRequired();
            builder.Property(x => x.Repeat).IsRequired().HasConversion<int>().HasColumnType("int");
            builder.Property(x => x.RepeatEvery).IsRequired().HasDefaultValue(1);
            builder.Property(x => x.NotifyDaysBefore).IsRequired().HasDefaultValue(0);
            builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            builder.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            builder.HasIndex(x => x.UserId);
        }
    }
}