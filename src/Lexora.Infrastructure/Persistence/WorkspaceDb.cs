using Lexora.Domain.Matters;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class WorkspaceDb : IdentityDbContext<AdminUser, IdentityRole<Guid>, Guid>
{
    public WorkspaceDb(DbContextOptions<WorkspaceDb> options) : base(options)
    {
    }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<SignatureRequest> SignatureRequests => Set<SignatureRequest>();
    public DbSet<UploadRequest> UploadRequests => Set<UploadRequest>();
    public DbSet<AdminNotification> AdminNotifications => Set<AdminNotification>();
    public DbSet<MatterActivity> MatterActivities => Set<MatterActivity>();
    public DbSet<SignedRecord> SignedRecords => Set<SignedRecord>();
    public DbSet<EmailOutbox> EmailOutbox => Set<EmailOutbox>();
    public DbSet<MatterDocument> Documents => Set<MatterDocument>();
    public DbSet<Matter> Matters => Set<Matter>();
    public DbSet<MatterTask> MatterTasks => Set<MatterTask>();
    public DbSet<MatterNote> MatterNotes => Set<MatterNote>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<MatterActivity>(a =>
        {
            a.HasOne<Matter>().WithMany().HasForeignKey(x => x.MatterId).OnDelete(DeleteBehavior.Restrict);
            a.Property(x => x.Kind).HasMaxLength(32);
            a.Property(x => x.Label).HasMaxLength(160);
            a.HasIndex(x => new { x.MatterId, x.CreatedAt, x.Id });
        });
        model.Entity<AdminNotification>(n =>
        {
            n.HasOne<Matter>().WithMany().HasForeignKey(x => x.MatterId).OnDelete(DeleteBehavior.Restrict);
            n.Property(x => x.Kind).HasMaxLength(32);
            n.HasIndex(x => new { x.Kind, x.SourceId }).IsUnique();
            n.HasIndex(x => new { x.CreatedAt, x.Id });
            n.HasIndex(x => x.ReadAt).HasFilter("\"ReadAt\" IS NULL");
            n.ToTable(t => t.HasCheckConstraint("CK_AdminNotification_Kind", "\"Kind\" IN ('client-uploaded', 'client-signed')"));
        });
        model.Entity<UploadRequest>(r =>
        {
            r.HasOne<UploadRequest>().WithOne().HasForeignKey<UploadRequest>(x => new { x.CorrectsRequestId, x.MatterId })
                .HasPrincipalKey<UploadRequest>(x => new { x.Id, x.MatterId }).OnDelete(DeleteBehavior.Restrict);
            r.Property(x => x.CorrectionInstructions).HasMaxLength(1000);
            r.Property(x => x.RecipientEmail).HasMaxLength(254);
            r.HasIndex(x => x.NextEmailAt).HasFilter("\"NextEmailAt\" IS NOT NULL");
            r.ToTable(t => t.HasCheckConstraint("CK_UploadRequest_EmailQueue",
                "(\"NextEmailAt\" IS NULL) = (\"EncryptedEmailToken\" IS NULL) AND (\"NextEmailAt\" IS NULL OR \"RecipientEmail\" IS NOT NULL)"));
            r.ToTable(t => t.HasCheckConstraint("CK_UploadRequest_Review",
                "(\"ReviewedAt\" IS NOT NULL OR NOT \"CorrectionRequested\") AND (\"ReviewedAt\" IS NULL OR \"DocumentId\" IS NOT NULL) AND (\"CorrectsRequestId\" IS NULL) = (\"CorrectionInstructions\" IS NULL)"));
            r.HasOne<Matter>().WithMany().HasForeignKey(x => x.MatterId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<MatterDocument>().WithOne().HasForeignKey<UploadRequest>(x => new { x.DocumentId, x.MatterId })
                .HasPrincipalKey<MatterDocument>(d => new { d.Id, d.MatterId }).OnDelete(DeleteBehavior.Restrict);
            r.Property(x => x.Label).HasMaxLength(160);
            r.Property(x => x.TokenHash).HasMaxLength(64);
            r.HasIndex(x => x.TokenHash).IsUnique();
            r.HasIndex(x => new { x.MatterId, x.CreatedAt });
            r.ToTable(t => t.HasCheckConstraint("CK_UploadRequest_Expiry", "\"ExpiresAt\" > \"CreatedAt\""));
        });
        model.Entity<SignatureRequest>(r =>
        {
            r.HasOne<MatterDocument>().WithMany().HasForeignKey(x => new { x.DocumentId, x.MatterId }).HasPrincipalKey(x => new { x.Id, x.MatterId }).OnDelete(DeleteBehavior.Restrict);
            r.Property(x => x.SignerName).HasMaxLength(120);
            r.Property(x => x.Email).HasMaxLength(254);
            r.Property(x => x.TokenHash).HasMaxLength(64);
            r.HasIndex(x => x.TokenHash).IsUnique();
            r.HasIndex(x => new { x.DocumentId, x.CreatedAt });
            r.ToTable(t => t.HasCheckConstraint("CK_SignatureRequest_Expiry", "\"ExpiresAt\" > \"CreatedAt\""));
        });
        model.Entity<SignedRecord>(r =>
        {
            r.HasOne<SignatureRequest>().WithOne().HasForeignKey<SignedRecord>(x => x.SignatureRequestId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<AdminUser>().WithMany().HasForeignKey(x => x.AdminUserId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<MatterDocument>().WithOne().HasForeignKey<SignedRecord>(x => new { x.DocumentId, x.MatterId })
                .HasPrincipalKey<MatterDocument>(x => new { x.Id, x.MatterId }).OnDelete(DeleteBehavior.Restrict);
            r.Property(x => x.SignerName).HasMaxLength(120);
            r.Property(x => x.TypedSignature).HasMaxLength(120);
            r.Property(x => x.OriginalSha256).HasMaxLength(64);
            r.Property(x => x.SignedSha256).HasMaxLength(64);
            r.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SignedRecord_Content", "octet_length(\"Content\") > 0");
                t.HasCheckConstraint("CK_SignedRecord_SignerSource", "(\"SignatureRequestId\" IS NULL) <> (\"AdminUserId\" IS NULL)");
            });
        });
        model.Entity<EmailOutbox>(e =>
        {
            e.HasOne<SignatureRequest>().WithMany().HasForeignKey(x => x.SignatureRequestId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.SignatureRequestId).IsUnique();
        });
        model.Entity<MatterDocument>(d =>
        {
            d.HasOne<Matter>().WithMany().HasForeignKey(x => x.MatterId).OnDelete(DeleteBehavior.Restrict);
            d.Property(x => x.Name).HasMaxLength(160);
            d.HasIndex(x => new { x.RootId, x.Version }).IsUnique();
            d.HasOne<MatterDocument>().WithMany().HasForeignKey(x => new { x.RootId, x.MatterId }).HasPrincipalKey(x => new { x.Id, x.MatterId }).OnDelete(DeleteBehavior.Restrict);
            d.ToTable(t => t.HasCheckConstraint("CK_Document_Version", "(\"Version\" = 1 AND \"RootId\" = \"Id\") OR (\"Version\" > 1 AND \"RootId\" <> \"Id\")"));
            d.Property(x => x.Sha256).HasMaxLength(64);
            d.HasIndex(x => new { x.MatterId, x.CreatedAt, x.Id });
            d.ToTable(t => t.HasCheckConstraint("CK_Document_Size", "octet_length(\"Content\") > 0 AND octet_length(\"Content\") <= 5242880"));
        });
        model.Entity<MatterNote>(n =>
        {
            n.HasOne<Matter>().WithMany().HasForeignKey(x => x.MatterId).OnDelete(DeleteBehavior.Restrict);
            n.HasOne<AdminUser>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
            n.Property(x => x.Body).HasMaxLength(4000);
            n.Property(x => x.AuthorName).HasMaxLength(120);
            n.HasIndex(x => new { x.MatterId, x.CreatedAt, x.Id });
            n.ToTable(t => t.HasCheckConstraint("CK_MatterNote_Text", "length(btrim(\"Body\")) > 0 AND length(btrim(\"AuthorName\")) > 0"));
        });
        model.Entity<MatterTask>(t =>
        {
            t.HasOne<Matter>().WithMany().HasForeignKey(x => x.MatterId).OnDelete(DeleteBehavior.Restrict);
            t.Property(x => x.Title).HasMaxLength(160);
            t.HasIndex(x => new { x.MatterId, x.CreatedAt, x.Id });
            t.ToTable(table => table.HasCheckConstraint("CK_MatterTask_Title", "length(btrim(\"Title\")) > 0"));
        });
        model.Entity<AdminUser>().Property(u => u.DisplayName).HasMaxLength(120);
        model.Entity<AdminUser>().HasIndex(u => u.NormalizedEmail).IsUnique();
        model.Entity<Client>(c =>
        {
            c.Property(x => x.Name).HasMaxLength(160);
            c.ToTable(t => t.HasCheckConstraint("CK_Client_Name", "length(btrim(\"Name\")) > 0"));
        });
        model.Entity<Matter>(m =>
        {
            m.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            m.HasIndex(x => x.Reference).IsUnique();
            m.Property(x => x.ArchivedAt).IsConcurrencyToken();
            m.HasIndex(x => new { x.OpenedAt, x.Reference });
            m.HasIndex(x => x.Deadline);
            m.Property(x => x.Reference).HasMaxLength(24);
            m.Property(x => x.Title).HasMaxLength(160);
            m.Property(x => x.Practice).HasMaxLength(64);
            m.Property(x => x.Summary).HasMaxLength(1000);
            m.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            m.Property(x => x.Priority).HasConversion<string>().HasMaxLength(16);
            m.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Matter_Status", "\"Status\" IN ('Open', 'InReview', 'Closed')");
                t.HasCheckConstraint("CK_Matter_Priority", "\"Priority\" IN ('Normal', 'High')");
                t.HasCheckConstraint("CK_Matter_Deadline", "\"Deadline\" >= (\"OpenedAt\" AT TIME ZONE 'UTC')::date");
                t.HasCheckConstraint("CK_Matter_Text", "length(btrim(\"Title\")) > 0 AND length(btrim(\"Reference\")) > 0 AND length(btrim(\"Practice\")) > 0 AND length(btrim(\"Summary\")) > 0");
            });
        });
    }
}
