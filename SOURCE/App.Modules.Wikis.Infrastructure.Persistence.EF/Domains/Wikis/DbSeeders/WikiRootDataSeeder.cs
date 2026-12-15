using App.Modules.Sys.Shared.Domains.Initialisation.Services.Seeding;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.DbSeeders
{
	/// <summary>
	/// Provides deterministic default wikis of the App subject for post-migration reconciliation.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Objective: the platform's own wikis exist on every database with the same ids, so a database rebuilt from
	/// <c>BASE.Contents</c> reconnects every page to the same wiki (ADR-044). They are the only wikis the platform
	/// seeds; a person's or project's wiki is created on demand through <c>IWikiSubjectAuthority</c>.
	/// </para>
	/// <para>
	/// Constellation: <see cref="WikiRootAclDataSeeder"/> seeds their access grants as data. Every seeded wiki is
	/// system content (<see cref="Wiki.IsSystemContent"/>), so it is saved in two places. The help wiki uses
	/// <see cref="WikiReleaseMode.Draft"/> (an edit is released deliberately); the others release on save.
	/// Invariant: ids come from <see cref="WikiSubjects.AppWikiId"/>, never from the clock.
	/// </para>
	/// </remarks>
	public sealed class WikiRootDataSeeder : IEntityDataSeeder<Wiki>
	{
		/// <inheritdoc />
		public Task<IEnumerable<Wiki>> GetSeedDeclarationsAsync(IServiceProvider serviceProvider)
		{
			ArgumentNullException.ThrowIfNull(serviceProvider);

			List<Wiki> roots = new List<Wiki>();
			foreach (string key in WikiRootKeys.All)
			{
				WikiRootSeedMetadata metadata = ResolveMetadata(key);

				roots.Add(new Wiki
				{
					Id = WikiSubjects.AppWikiId(key, WikiDomainConstants.NeutralCultureCode),
					SubjectKind = WikiSubjectKind.App,
					SubjectId = WikiSubjects.AppSubjectId,
					CultureCode = WikiDomainConstants.NeutralCultureCode,
					Key = key,
					Title = metadata.Title,
					Description = metadata.Description,
					Enabled = true,
					ReleaseMode = key == WikiRootKeys.Help ? WikiReleaseMode.Draft : WikiReleaseMode.Direct,
					RequiresReview = false,
					IsSystemContent = true,
				});
			}

			return Task.FromResult<IEnumerable<Wiki>>(roots);
		}

		private static WikiRootSeedMetadata ResolveMetadata(string key)
		{
			return key switch
			{
				WikiRootKeys.Repo1 => new WikiRootSeedMetadata(
					"Repository 1",
					"The default wiki document store."),
				WikiRootKeys.Developers => new WikiRootSeedMetadata(
					"Developers",
					"Developer documentation, spikes, and engineering notes."),
				WikiRootKeys.Commons => new WikiRootSeedMetadata(
					"Commons",
					"Shared, cross-cutting knowledge common to everyone."),
				WikiRootKeys.Intranet => new WikiRootSeedMetadata(
					"Intranet",
					"Internal, organisation-facing wiki space."),
				WikiRootKeys.Resources => new WikiRootSeedMetadata(
					"Resources",
					"Reference material and resource documentation."),
				WikiRootKeys.Settings => new WikiRootSeedMetadata(
					"Settings",
					"Configuration and administration guidance."),
				WikiRootKeys.Help => new WikiRootSeedMetadata(
					"Help",
					"Help for people using the platform, and guides for those who run and extend it."),
				_ => new WikiRootSeedMetadata(key, key),
			};
		}

		private readonly record struct WikiRootSeedMetadata(string Title, string Description);
	}
}
