using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolGether.Domain.Conversations;
using SchoolGether.Domain.Institutions;

namespace SchoolGether.Infrastructure.Conversations;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> b)
    {
        b.ToTable("conversation"); b.HasKey(x => x.Id); b.HasAlternateKey(x => new { x.InstitutionId, x.Id });
        b.HasIndex(x => new { x.InstitutionId, x.FirstUserId, x.SecondUserId }).IsUnique();
        b.HasIndex(x => new { x.InstitutionId, x.CreatedBy, x.ClientId }).IsUnique();
        b.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        Columns(b);
    }
    internal static void Columns<T>(EntityTypeBuilder<T> b) where T : class
    {
        foreach (var p in b.Metadata.GetProperties()) p.SetColumnName(string.Concat(p.Name.Select((ch, i) => char.IsUpper(ch) && i > 0 ? "_" + char.ToLowerInvariant(ch) : char.ToLowerInvariant(ch).ToString())));
    }
}
internal sealed class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> b)
    {
        b.Property(x => x.FileKey).HasMaxLength(32); b.Property(x => x.FileName).HasMaxLength(180); b.Property(x => x.FileContentType).HasMaxLength(120); b.Property(x => x.FileHash).HasMaxLength(64);
        b.ToTable("conversation_message"); b.HasKey(x => x.Id); b.Property(x => x.Text).HasMaxLength(8000).HasColumnType("text");
        b.HasIndex(x => new { x.InstitutionId, x.ConversationId, x.Id });
        b.HasIndex(x => new { x.InstitutionId, x.AuthorId, x.ClientId }).IsUnique();
        b.HasOne<Conversation>().WithMany().HasForeignKey(x => new { x.InstitutionId, x.ConversationId }).HasPrincipalKey(x => new { x.InstitutionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        ConversationConfiguration.Columns(b);
    }
}


internal sealed class ConversationOpenReceiptConfiguration : IEntityTypeConfiguration<ConversationOpenReceipt>
{
    public void Configure(EntityTypeBuilder<ConversationOpenReceipt> b)
    {
        b.ToTable("conversation_open_receipt"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.InstitutionId, x.ActorId, x.ClientId }).IsUnique();
        b.HasOne(x => x.Conversation).WithMany().HasForeignKey(x => new { x.InstitutionId, x.ConversationId }).HasPrincipalKey(x => new { x.InstitutionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        ConversationConfiguration.Columns(b);
    }
}
