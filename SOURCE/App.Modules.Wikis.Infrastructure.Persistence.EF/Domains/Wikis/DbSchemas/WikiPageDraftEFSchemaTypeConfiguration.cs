using App.Modules.Wikis.Infrastructure.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Sys.Infrastructure.Domains.Persistence.Relational.EF.Schema;
using App;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Configurations
{
    /// <summary>
    /// EF Core configuration for the <see cref="WikiPageDraft"/> entity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: persist the single working copy of a page without hiding the released page, and without a
    /// history row per autosave: the entity opts out of temporal history (<c>ITemporalHistoryOptOut</c>), so
    /// <c>DefineTable</c> leaves the table non-temporal.
    /// </para>
    /// <para>
    /// Constellation: 1 page : 0..1 draft, cascade on page delete. Release copies the draft text to the page and
    /// deletes the draft row. Invariant: at most one draft per page, enforced by the unique index on the page FK.
    /// </para>
    /// </remarks>
    public sealed class WikiPageDraftEFSchemaTypeConfiguration : IEFSchemaTypeConfiguration<WikiPageDraft>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<WikiPageDraft> builder)
        {
            int order = 0;

            // Phase 1: Table identity (non-temporal by the entity's opt-out marker).
            builder.DefineTable(DbSchemaTableNameConstants.WikiPageDrafts, DbSchemaSchemaNameConstants.Wikis);

            // Phase 2: Base entity.
            builder.DefineDefaultEntityBase(ref order);

            // Phase 3: Contract-based columns.
            builder.DefineIHasTitleAndDescription(ref order);

            // Phase 3b: Relationship: the draft is the dependent of a 1:0..1 with its page.
            builder.DefineOneToOneWithConfiguredFK<WikiPageDraft, WikiPage>(
                d => d.Page!,
                p => p.Draft,
                d => d.WikiPageFK,
                ref order,
                onDelete: DeleteBehavior.Cascade);

            // Phase 4: Entity-specific primitives.
            builder.DefineBool(x => x.IsOpen, ref order);
            builder.DefineString(x => x.Body, ref order, isRequired: true, maxLength: null, optionalColumnType: "nvarchar(max)");
            builder.DefineString(x => x.ContentFormatKey, ref order, isRequired: true);
            builder.DefineString(x => x.ContentHash, ref order, isRequired: true, maxLength: 64);
            builder.DefineString(x => x.BasedOnContentHash, ref order, isRequired: true, maxLength: 64);
            builder.DefineInt(x => x.LifecycleState, ref order, isRequired: true);
            builder.DefineInt(x => x.MirrorState, ref order, isRequired: true);
            builder.DefineDateTime(x => x.MirrorVerifiedOnUtc, ref order, isRequired: false);

            // Phase 5: Indexes. One draft per page.
            builder.DefineIndex(e => e.WikiPageFK, isUnique: true);
        }
    }
}
