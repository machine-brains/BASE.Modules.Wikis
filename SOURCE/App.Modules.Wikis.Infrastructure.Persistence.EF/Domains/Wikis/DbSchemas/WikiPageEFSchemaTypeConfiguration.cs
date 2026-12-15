using App.Modules.Wikis.Infrastructure.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Sys.Infrastructure.Domains.Persistence.Relational.EF.Schema;
using App;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Configurations
{
    /// <summary>
    /// EF Core configuration for the <see cref="WikiPage"/> entity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: persist the live page (address, text, publishing state) as one temporal row, so the database's
    /// history is the page's history and the wiki keeps no version rows of its own (ADR-044 decision 2).
    /// </para>
    /// <para>
    /// Constellation: the page's working copy is <see cref="WikiPageDraft"/> (configured from its own side).
    /// Path is the single source of truth for addressing and unique within a wiki; there is no parent column, so
    /// the tree cannot drift from the paths. Invariant: <c>Body</c> is unbounded text kept in the page row
    /// (<c>nvarchar(max)</c>) so it is indexable in place.
    /// </para>
    /// </remarks>
    public sealed class WikiPageEFSchemaTypeConfiguration : IEFSchemaTypeConfiguration<WikiPage>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<WikiPage> builder)
        {
            int order = 0;

            // Phase 1: Table identity.
            builder.DefineTable(DbSchemaTableNameConstants.WikiPages, DbSchemaSchemaNameConstants.Wikis);

            // Phase 2: Base entity.
            builder.DefineDefaultEntityBase(ref order);

            // Phase 3: Contract-based columns.
            builder.DefineIHasTitleAndDescription(ref order);
            builder.DefineIHasEnabled(ref order);

            // Phase 4: Relationships. The owning wiki is configured from the Wiki side (WikiFK); the page's
            // draft and media are configured from their own sides.
            builder.DefineGuid(x => x.WikiFK, ref order, isRequired: true);

            // Phase 5: Entity-specific primitives.
            builder.DefineString(x => x.Path, ref order, isRequired: true);
            builder.DefineString(x => x.Slug, ref order, isRequired: true);
            builder.DefineString(x => x.Body, ref order, isRequired: true, maxLength: null, optionalColumnType: "nvarchar(max)");
            builder.DefineString(x => x.ContentFormatKey, ref order, isRequired: true);
            builder.DefineString(x => x.ContentHash, ref order, isRequired: true, maxLength: 64);
            builder.DefineInt(x => x.LifecycleState, ref order, isRequired: true);
            builder.DefineDateTime(x => x.ReleasedOnUtc, ref order, isRequired: false);
            builder.DefineString(x => x.SeedHash, ref order, isRequired: false, maxLength: 64);
            builder.DefineInt(x => x.MirrorState, ref order, isRequired: true);
            builder.DefineDateTime(x => x.MirrorVerifiedOnUtc, ref order, isRequired: false);

            // Phase 6: Indexes. Path is the canonical address: unique within a wiki; its prefix serves child lookups.
            builder.DefineIndex(e => new { e.WikiFK, e.Path }, isUnique: true);
            builder.DefineIndex(e => e.Path);
            builder.DefineIndex(e => new { e.WikiFK, e.Slug });
        }
    }
}
