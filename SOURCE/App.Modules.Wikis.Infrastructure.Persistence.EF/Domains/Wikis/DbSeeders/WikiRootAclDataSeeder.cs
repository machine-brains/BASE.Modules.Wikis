using App.Modules.Sys.Shared.Domains.AccessControl.Models.Enums;
using App.Modules.Sys.Shared.Domains.Initialisation.Services.Seeding;
using App.Modules.Sys.Substrate.Domains.Indexes;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.DbSeeders
{
	/// <summary>
	/// Seeds the explicit read grants of the platform's own wikis, as data.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Objective: make "who may read a seeded wiki" a visible, auditable row instead of a hidden default. Access
	/// is closed by default (ADR-044 decision 8), so a wiki with no grant is invisible to everyone except a
	/// platform administrator.
	/// </para>
	/// <para>
	/// Constellation: <see cref="WikiRootDataSeeder"/> seeds the wikis; this seeder seeds one <c>Read</c> grant per
	/// wiki, anonymous for the help wiki and any signed-in caller for the others. No author, release or
	/// administration grant is seeded: a platform administrator holds those through the administrator override,
	/// and further grants are made through the access-checked actions. Invariant: ids are deterministic from the
	/// wiki key, permission and principal, so a reseed never duplicates a grant.
	/// </para>
	/// </remarks>
	public sealed class WikiRootAclDataSeeder : IEntityDataSeeder<WikiAcl>
	{
		/// <inheritdoc />
		public Task<IEnumerable<WikiAcl>> GetSeedDeclarationsAsync(IServiceProvider serviceProvider)
		{
			ArgumentNullException.ThrowIfNull(serviceProvider);

			List<WikiAcl> grants = new List<WikiAcl>();
			foreach (string key in WikiRootKeys.All)
			{
				PrincipalType principalType = key == WikiRootKeys.Help ? PrincipalType.Anonymous : PrincipalType.Everyone;
				grants.Add(new WikiAcl
				{
					Id = DeterministicGuid.FromString("wiki-acl:" + key + ":" + WikiPermissionsGroup.Permissions.Read + ":" + principalType),
					WikiFK = WikiSubjects.AppWikiId(key, WikiDomainConstants.NeutralCultureCode),
					PrincipalId = Guid.Empty,
					PrincipalType = (int)principalType,
					PermissionKey = WikiPermissionsGroup.Permissions.Read,
				});
			}

			return Task.FromResult<IEnumerable<WikiAcl>>(grants);
		}
	}
}
