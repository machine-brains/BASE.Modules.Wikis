using App.Modules.Sys.Application.Domains.Users.Context.Services;
using App.Modules.Sys.Infrastructure.Domains.Configuration.Configuration;
using App.Modules.Sys.Infrastructure.Domains.Configuration.Configuration.Services;
using App.Modules.Sys.Shared.Domains.AccessControl.Models.Enums;
using App.Modules.Sys.Shared.Domains.Configuration.Constants;
using App.Modules.Sys.Shared.Domains.Configuration.Serialisation;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.AccessControl.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
    /// <summary>
    /// Decides whether the current caller holds a wiki permission on a wiki, a namespace or a page.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: namespaces are logical folders (DokuWiki-style) and permissions attach to them (ADR-018 section
    /// 2.4, ADR-044 decision 8). A request is resolved against the most specific scope that has any grant for the
    /// permission: the page itself, else the longest matching namespace (path prefix), else the wiki. The caller
    /// must match a grant at that scope, so a grant to one group on a namespace restricts that namespace to the
    /// group. No grant at any applicable scope means no access (closed by default).
    /// </para>
    /// <para>
    /// Constellation: <see cref="IWikiAccessAuthorizationService"/> is called by the page, media, ACL and wiki
    /// services; grants are <see cref="WikiAcl"/> rows read through <see cref="IWikiAclRepository"/>; the caller's
    /// principals (user, groups, workspace) come from <see cref="IPrincipalContextFactory"/>. A platform
    /// administrator is never locked out: closed by default needs a bootstrap path so someone can grant access.
    /// </para>
    /// <para>
    /// Invariant: a denial and a missing target look the same to the caller (no existence oracle). Rejected
    /// alternative: allow-only union of every applicable grant, which could never restrict a namespace.
    /// </para>
    /// </remarks>
    internal class WikiAccessAuthorizationService : IWikiAccessAuthorizationService
    {
        private readonly IWikiAclRepository _aclRepository;
        private readonly IWikiPageRepository _pageRepository;
        private readonly IUserContextService _userContextService;
        private readonly IPrincipalContextFactory _principalContextFactory;
        private readonly IAppLogger _logger;

        public WikiAccessAuthorizationService(
            IWikiAclRepository aclRepository,
            IWikiPageRepository pageRepository,
            IUserContextService userContextService,
            IPrincipalContextFactory principalContextFactory,
            IAppLogger logger)
        {
            this._aclRepository = aclRepository;
            this._pageRepository = pageRepository;
            this._userContextService = userContextService;
            this._principalContextFactory = principalContextFactory;
            this._logger = logger;
        }

        /// <summary>One thing to decide access for: a wiki (no path), a path in a wiki, or a stored page.</summary>
        private readonly record struct Target(Guid WikiId, Guid? PageId, string? Path);

        /// <inheritdoc />
        public async Task<bool> IsPagePermittedAsync(
            Guid wikiPageId,
            string permissionKey,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<Guid, bool> permissions = await this.IsPagesPermittedAsync(
                    new[] { wikiPageId },
                    permissionKey,
                    cancellationToken)
                .ConfigureAwait(false);

            return permissions.TryGetValue(wikiPageId, out bool isPermitted) && isPermitted;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyDictionary<Guid, bool>> IsPagesPermittedAsync(
            IReadOnlyCollection<Guid> wikiPageIds,
            string permissionKey,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(wikiPageIds);

            Guid[] requested = wikiPageIds.Distinct().ToArray();
            Dictionary<Guid, bool> permissions = requested.ToDictionary(id => id, _ => false);
            Guid[] queryIds = requested.Where(id => id != Guid.Empty).ToArray();

            if (queryIds.Length == 0 || string.IsNullOrWhiteSpace(permissionKey))
            {
                return permissions;
            }

            var pages = await this._pageRepository
                .Query()
                .Where(page => queryIds.Contains(page.Id))
                .Select(page => new { page.Id, page.WikiFK, page.Path })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            Dictionary<Guid, Target> targets = pages.ToDictionary(
                page => page.Id,
                page => new Target(page.WikiFK, page.Id, page.Path));

            Dictionary<Guid, bool> decided = await this
                .DecideAsync(targets, permissionKey, cancellationToken)
                .ConfigureAwait(false);

            foreach (KeyValuePair<Guid, bool> pair in decided)
            {
                permissions[pair.Key] = pair.Value;
            }

            return permissions;
        }

        /// <inheritdoc />
        public async Task<bool> IsPathPermittedAsync(
            Guid wikiId,
            string path,
            string permissionKey,
            CancellationToken cancellationToken = default)
        {
            if (wikiId == Guid.Empty
                || string.IsNullOrWhiteSpace(permissionKey)
                || !WikiPathRules.TryNormalisePath(path, out string normalised))
            {
                return false;
            }

            Guid key = Guid.NewGuid();
            Dictionary<Guid, bool> decided = await this
                .DecideAsync(
                    new Dictionary<Guid, Target> { [key] = new Target(wikiId, null, normalised) },
                    permissionKey,
                    cancellationToken)
                .ConfigureAwait(false);

            return decided.TryGetValue(key, out bool isPermitted) && isPermitted;
        }

        /// <inheritdoc />
        public async Task<bool> IsWikiPermittedAsync(
            Guid wikiId,
            string permissionKey,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<Guid, bool> permissions = await this.IsWikisPermittedAsync(
                    new[] { wikiId },
                    permissionKey,
                    cancellationToken)
                .ConfigureAwait(false);

            return permissions.TryGetValue(wikiId, out bool isPermitted) && isPermitted;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyDictionary<Guid, bool>> IsWikisPermittedAsync(
            IReadOnlyCollection<Guid> wikiIds,
            string permissionKey,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(wikiIds);

            Guid[] requested = wikiIds.Distinct().ToArray();
            Dictionary<Guid, bool> permissions = requested.ToDictionary(id => id, _ => false);
            Dictionary<Guid, Target> targets = requested
                .Where(id => id != Guid.Empty)
                .ToDictionary(id => id, id => new Target(id, null, null));

            if (targets.Count == 0 || string.IsNullOrWhiteSpace(permissionKey))
            {
                return permissions;
            }

            Dictionary<Guid, bool> decided = await this
                .DecideAsync(targets, permissionKey, cancellationToken)
                .ConfigureAwait(false);

            foreach (KeyValuePair<Guid, bool> pair in decided)
            {
                permissions[pair.Key] = pair.Value;
            }

            return permissions;
        }

        /// <summary>
        /// Decides every target: a platform administrator passes everything; otherwise the most specific scope
        /// with any grant decides.
        /// </summary>
        private async Task<Dictionary<Guid, bool>> DecideAsync(
            Dictionary<Guid, Target> targets,
            string permissionKey,
            CancellationToken cancellationToken)
        {
            Dictionary<Guid, bool> decided = targets.Keys.ToDictionary(key => key, _ => false);

            if (targets.Count == 0)
            {
                return decided;
            }

            if (this.IsPlatformAdministrator())
            {
                foreach (Guid key in targets.Keys)
                {
                    decided[key] = true;
                }

                return decided;
            }

            List<Guid> wikiIds = targets.Values.Select(t => t.WikiId).Distinct().ToList();
            List<Guid> pageIds = targets.Values.Where(t => t.PageId.HasValue).Select(t => t.PageId!.Value).Distinct().ToList();

            List<WikiAcl> grants = await this._aclRepository
                .Query()
                .Where(grant => grant.PermissionKey == permissionKey
                    && ((grant.WikiFK.HasValue && wikiIds.Contains(grant.WikiFK.Value))
                        || (grant.WikiPageFK.HasValue && pageIds.Contains(grant.WikiPageFK.Value))))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (grants.Count == 0)
            {
                return decided;
            }

            HashSet<(int PrincipalType, Guid PrincipalId)> heldPrincipals = await this
                .BuildHeldPrincipalsAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (KeyValuePair<Guid, Target> pair in targets)
            {
                List<WikiAcl> decisive = SelectDecisiveGrants(grants, pair.Value);
                decided[pair.Key] = decisive.Any(grant => this.GrantMatches(grant, heldPrincipals));
            }

            return decided;
        }

        /// <summary>
        /// Picks the grants of the most specific scope that has any: the page, else the longest matching
        /// namespace, else the whole wiki.
        /// </summary>
        private static List<WikiAcl> SelectDecisiveGrants(List<WikiAcl> grants, Target target)
        {
            if (target.PageId.HasValue)
            {
                List<WikiAcl> pageGrants = grants.Where(g => g.WikiPageFK == target.PageId).ToList();
                if (pageGrants.Count > 0)
                {
                    return pageGrants;
                }
            }

            if (target.Path is not null)
            {
                List<WikiAcl> namespaceGrants = grants
                    .Where(g => g.WikiFK == target.WikiId
                        && g.PathPrefix is not null
                        && IsWithinNamespace(target.Path, g.PathPrefix))
                    .ToList();

                if (namespaceGrants.Count > 0)
                {
                    int longest = namespaceGrants.Max(g => g.PathPrefix!.Length);
                    return namespaceGrants.Where(g => g.PathPrefix!.Length == longest).ToList();
                }
            }

            return grants
                .Where(g => g.WikiFK == target.WikiId && g.PathPrefix is null && !g.WikiPageFK.HasValue)
                .ToList();
        }

        /// <summary>Whether a path is the namespace itself or lies beneath it.</summary>
        private static bool IsWithinNamespace(string path, string prefix)
        {
            return string.Equals(path, prefix, StringComparison.Ordinal)
                || path.StartsWith(prefix + "/", StringComparison.Ordinal);
        }

        /// <summary>
        /// A platform administrator is never locked out of a wiki: closed-by-default needs a bootstrap path so
        /// someone can grant access, and the same override already applies to every permission-checked endpoint.
        /// </summary>
        private bool IsPlatformAdministrator()
        {
            return this._userContextService.IsAuthenticated
                && this._userContextService.IsInRole(AuthorizationPolicyNames.SystemAdmin);
        }

        private async Task<HashSet<(int PrincipalType, Guid PrincipalId)>> BuildHeldPrincipalsAsync(
            CancellationToken cancellationToken)
        {
            HashSet<(int, Guid)> held = new HashSet<(int, Guid)>();

            SettingsPrincipalContext context = await this._principalContextFactory
                .BuildAsync(cancellationToken)
                .ConfigureAwait(false);

            if (context.UserId.HasValue)
            {
                held.Add(((int)PrincipalType.Persona, context.UserId.Value));
            }

            foreach (Guid groupId in context.GroupIds)
            {
                held.Add(((int)PrincipalType.Group, groupId));
            }

            if (context.WorkspaceId.HasValue)
            {
                held.Add(((int)PrincipalType.Workspace, context.WorkspaceId.Value));
            }

            return held;
        }

        private bool GrantMatches(
            WikiAcl grant,
            HashSet<(int PrincipalType, Guid PrincipalId)> heldPrincipals)
        {
            if (grant.PrincipalType == (int)PrincipalType.Anonymous)
            {
                return true;
            }

            if (grant.PrincipalType == (int)PrincipalType.Everyone)
            {
                return this._userContextService.IsAuthenticated;
            }

            return heldPrincipals.Contains((grant.PrincipalType, grant.PrincipalId));
        }
    }
}
