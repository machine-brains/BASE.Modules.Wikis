using App.Modules.Wikis.Infrastructure.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Sys.Infrastructure.Domains.Persistence.Relational.EF.Schema;
using App;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Configurations
{
    /// <summary>
    /// EF Core configuration for the <see cref="WikiMedia"/> entity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: persist an immutable media handle that belongs either to one page or to the whole wiki
    /// (ADR-044, plan section 2.4); the bytes live in the object store under <c>BlobId</c>.
    /// </para>
    /// <para>
    /// Constellation: page-scoped media cascade with their page; wiki-wide media hang off the wiki. A draw.io
    /// render points at its editable source through <c>SourceMediaFK</c>. Invariant: exactly one of the page and
    /// wiki owners is set, enforced by a check constraint as well as by the application service.
    /// </para>
    /// </remarks>
    public sealed class WikiMediaEFSchemaTypeConfiguration : IEFSchemaTypeConfiguration<WikiMedia>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<WikiMedia> builder)
        {
            int order = 0;

            // Phase 1: Table identity.
            builder.DefineTable(DbSchemaTableNameConstants.WikiMedia, DbSchemaSchemaNameConstants.Wikis);

            // Phase 2: Base entity.
            builder.DefineDefaultEntityBase(ref order);

            // Phase 3: Contract-based columns.
            builder.DefineIHasTitleAndDescription(ref order);

            // Phase 4: Relationships.
            // Page owner: optional; the page cascade reaps page-scoped media with the page.
            builder.DefineOptionalReferenceWithConfiguredFK<WikiMedia, WikiPage>(
                m => m.Page,
                p => p.Media,
                m => m.WikiPageFK,
                ref order,
                onDelete: DeleteBehavior.Cascade);

            // Wiki owner: optional. ClientSetNull (database NO ACTION) avoids a second cascade path
            // Wiki -> WikiPage -> WikiMedia and Wiki -> WikiMedia, as WikiAcl does for its wiki scope.
            builder.DefineOptionalReferenceWithConfiguredFK<WikiMedia, Wiki>(
                m => m.Wiki,
                w => w.Media,
                m => m.WikiFK,
                ref order,
                onDelete: DeleteBehavior.ClientSetNull);

            // Optional self-reference: render -> source (draw.io pair). NoAction: SQL Server forbids SetNull here
            // because the page cascade and a self-referential set-null path would converge on WikiMedia. The
            // principal (source) side intentionally has no inverse collection.
            builder.DefineOptionalReferenceWithConfiguredFK<WikiMedia, WikiMedia>(
                m => m.Source,
                m => m.SourceMediaFK,
                ref order,
                onDelete: DeleteBehavior.NoAction,
                optionalIndexName: "IX_WikiMedia_SourceMediaFK");

            // Phase 5: Entity-specific primitives.
            builder.DefineGuid(x => x.BlobId, ref order, isRequired: true);
            builder.DefineString(x => x.MediaType, ref order, isRequired: true);
            builder.DefineString(x => x.ContentHash, ref order, isRequired: true, maxLength: 64);
            builder.DefineInt(x => x.MirrorState, ref order, isRequired: true);

            // Phase 6: Exactly one owner.
            builder.ToTable(t => t.HasCheckConstraint(
                "CK_WikiMedia_ExactlyOneOwner",
                "([WikiPageFK] IS NOT NULL AND [WikiFK] IS NULL) OR ([WikiPageFK] IS NULL AND [WikiFK] IS NOT NULL)"));
        }
    }
}
