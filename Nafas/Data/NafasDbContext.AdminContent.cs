using Microsoft.EntityFrameworkCore;
using Nafas.Models;
namespace Nafas.Data;
public partial class NafasDbContext
{
    public DbSet<ManagedContent> ManagedContents => Set<ManagedContent>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<ModerationReport> ModerationReports => Set<ModerationReport>();
    static void ConfigureAdminContent(ModelBuilder m)
    {
        var c=m.Entity<ManagedContent>();
        c.ToTable("ManagedContent"); c.HasKey(x=>x.ContentId);
        c.Property(x=>x.ContentId).HasColumnName("ContentID");
        c.Property(x=>x.ContentKey).HasMaxLength(80);
        c.Property(x=>x.ContentType).HasMaxLength(40);
        c.Property(x=>x.LanguageCode).HasColumnType("char(2)");
        c.Property(x=>x.Title).HasMaxLength(200);
        c.Property(x=>x.Body).HasColumnType("nvarchar(max)");
        c.Property(x=>x.Status).HasMaxLength(20);
        c.Property(x=>x.CreatedByAdminUserId).HasColumnName("CreatedByAdminUserID");
        c.Property(x=>x.UpdatedByAdminUserId).HasColumnName("UpdatedByAdminUserID");
        c.HasIndex(x=>new{x.ContentKey,x.LanguageCode,x.Version}).IsUnique().HasDatabaseName("UQ_ManagedContent_Version");
        c.HasIndex(x=>new{x.Status,x.LanguageCode,x.ContentType}).HasDatabaseName("IX_MC_Status");
        c.HasOne<User>().WithMany().HasForeignKey(x=>x.CreatedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        c.HasOne<User>().WithMany().HasForeignKey(x=>x.UpdatedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        var t=m.Entity<SupportTicket>(); t.ToTable("SupportTickets"); t.HasKey(x=>x.TicketId);
        t.Property(x=>x.TicketId).HasColumnName("TicketID"); t.Property(x=>x.UserId).HasColumnName("UserID");
        t.Property(x=>x.ContactEmail).HasMaxLength(254); t.Property(x=>x.Subject).HasMaxLength(200);
        t.Property(x=>x.Description).HasMaxLength(3000); t.Property(x=>x.Category).HasMaxLength(40);
        t.Property(x=>x.Status).HasMaxLength(20); t.Property(x=>x.Resolution).HasMaxLength(2000);
        t.Property(x=>x.AssignedAdminUserId).HasColumnName("AssignedAdminUserID");
        t.HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        t.HasOne<User>().WithMany().HasForeignKey(x=>x.AssignedAdminUserId).OnDelete(DeleteBehavior.NoAction);
        t.HasIndex(x=>new{x.UserId,x.CreatedAt}).HasDatabaseName("IX_ST_User");
        t.HasIndex(x=>new{x.Status,x.CreatedAt}).HasDatabaseName("IX_ST_Status");
        var r=m.Entity<ModerationReport>(); r.ToTable("ModerationReports"); r.HasKey(x=>x.ModerationReportId);
        r.Property(x=>x.ModerationReportId).HasColumnName("ModerationReportID");
        r.Property(x=>x.ReporterUserId).HasColumnName("ReporterUserID");
        r.Property(x=>x.ReportedEntityType).HasMaxLength(40); r.Property(x=>x.ReportedEntityId).HasColumnName("ReportedEntityID").HasMaxLength(100);
        r.Property(x=>x.Reason).HasMaxLength(1000); r.Property(x=>x.Status).HasMaxLength(20);
        r.Property(x=>x.ReviewedByAdminUserId).HasColumnName("ReviewedByAdminUserID"); r.Property(x=>x.ReviewReason).HasMaxLength(1000);
        r.Property(x=>x.ReportedTherapistMessageId).HasColumnName("ReportedTherapistMessageID");
        r.Property(x=>x.DisclosureConfirmedAt).HasColumnType("datetime2(7)");
        r.HasOne<TherapistMessage>().WithMany().HasForeignKey(x=>x.ReportedTherapistMessageId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ModerationReports_TherapistMessage");
        r.HasIndex(x=>new{x.ReporterUserId,x.ReportedTherapistMessageId}).IsUnique().HasFilter("[ReportedTherapistMessageID] IS NOT NULL").HasDatabaseName("UX_MR_Reporter_TherapistMessage");
        r.ToTable("ModerationReports",t=>t.HasCheckConstraint("CK_MR_TherapistDisclosure","([ReportedEntityType]=N'TherapistMessage' AND [ReportedTherapistMessageID] IS NOT NULL AND [DisclosureConfirmedAt] IS NOT NULL AND [ReportedEntityID]=CONVERT(nvarchar(100),[ReportedTherapistMessageID])) OR ([ReportedEntityType]<>N'TherapistMessage' AND [ReportedTherapistMessageID] IS NULL AND [DisclosureConfirmedAt] IS NULL)"));
        r.HasOne<User>().WithMany().HasForeignKey(x=>x.ReporterUserId).OnDelete(DeleteBehavior.NoAction);
        r.HasOne<User>().WithMany().HasForeignKey(x=>x.ReviewedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        r.HasIndex(x=>new{x.Status,x.CreatedAt}).HasDatabaseName("IX_MR_Status");
        r.HasIndex(x=>new{x.ReporterUserId,x.ReportedEntityType,x.ReportedEntityId}).HasDatabaseName("IX_MR_Reporter");
    }
}
