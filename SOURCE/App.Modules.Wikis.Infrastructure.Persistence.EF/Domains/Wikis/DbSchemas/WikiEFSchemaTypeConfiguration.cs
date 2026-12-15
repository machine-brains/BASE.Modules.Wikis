using App.Modules.Wikis.Infrastructure.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Sys.Infrastructure.Domains.Persistence.Relational.EF.Schema;
using App;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Configurations
{
    /// <summary>
    /// EF Core configuration for the <see cref="Wiki"/> entity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: persist a wiki as (subject kind, subject id, key, language) so a subject can own many wikis
    /// and a wiki can exist in several languages (ADR-044). The key is no longer globally unique.
    /// </para>
    /// <para>
    /// Constellation: pages, access grants and wiki-wide media hang off the wiki; the owning subject is a plain
    /// id with no foreign key because it lives in another module. Invariant: the unique index on
    /// (SubjectKind, SubjectId, Key, CultureCode) is what makes a wiki addressable; the application service
    /// treats those four values as immutable after creation so mirror folders never move.
    /// </para>
    /// </remarks>
    public sealed class WikiEFSchemaTypeConfiguration : IEFSchemaTypeConfiguration<Wiki>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Wiki> builder)
        {
            int order = 0;

            // Phase 1: Table identity.
            builder.DefineTable(DbSchemaTableNameConstants.Wikis, DbSchemaSchemaNameConstants.Wikis);

            // Phase 2: Base entity (Id + audit + timestamp + record state).
            builder.DefineDefaultEntityBase(ref order);

            // Phase 3: Contract-based columns.
            builder.DefineIHasKey(ref order);
            builder.DefineIHasTitleAndDescription(ref order);
            builder.DefineIHasEnabled(ref order);

            // Phase 4: Relationships. 1-* Wiki -> WikiPages; deleting a wiki cascades to its pages.
            builder.DefineOneToZeroOrManyRequired<Wiki, WikiPage>(
                w => w.Pages,
                p => p.Wiki!,
                p => p.WikiFK,
                onDelete: DeleteBehavior.Cascade);

            // Phase 5: Entity-specific primitives. The owning subject is a plain aggregate id: it lives in another module.
            builder.DefineInt(x => x.SubjectKind, ref order, isRequired: true);
            builder.DefineGuid(x => x.SubjectId, ref order, isRequired: true);
            builder.DefineString(x => x.CultureCode, ref order, isRequired: true, maxLength: App.Modules.Wikis.Domain.Domains.Wikis.Services.WikiPathRules.MaxCultureLength);
            builder.DefineInt(x => x.ReleaseMode, ref order, isRequired: true);
            builder.DefineBool(x => x.RequiresReview, ref order);
            builder.DefineBool(x => x.IsSystemContent, ref order);

            // Phase 6: Indexes. A wiki is addressed by subject, key and language.
            builder.DefineIndex(e => new { e.SubjectKind, e.SubjectId, e.Key, e.CultureCode }, isUnique: true);
        }
    }
}
