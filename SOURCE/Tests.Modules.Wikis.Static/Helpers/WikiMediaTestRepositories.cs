using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using NSubstitute;

namespace Tests.Modules.Wikis.Static.Helpers
{
    /// <summary>
    /// Builds the two repository substitutes the media service reads to learn which wiki owns a media item.
    /// </summary>
    /// <remarks>
    /// Objective: a permitted media write looks up the owning wiki so a mirrored wiki's media is marked pending;
    /// these substitutes answer that lookup for any page or wiki id with one non-system wiki. Invariant: used only
    /// by tests that already granted the permission; denied paths never reach the repositories.
    /// </remarks>
    internal static class WikiMediaTestRepositories
    {
        /// <summary>Gets a wiki repository that returns one enabled, non-system wiki for any id.</summary>
        public static IWikiRepository Wiki()
        {
            IWikiRepository repository = Substitute.For<IWikiRepository>();
            Wiki wiki = new Wiki { Id = Guid.NewGuid(), Key = "test", Enabled = true, IsSystemContent = false };
            repository.QueryById(Arg.Any<Guid>()).Returns(call => new[] { wiki }.AsAsyncQueryable());
            return repository;
        }

        /// <summary>Gets a page repository that returns one page of the test wiki for any id.</summary>
        public static IWikiPageRepository Pages()
        {
            IWikiPageRepository repository = Substitute.For<IWikiPageRepository>();
            repository.QueryById(Arg.Any<Guid>()).Returns(call =>
                new[] { new WikiPage { Id = call.Arg<Guid>(), WikiFK = Guid.NewGuid(), Path = "p" } }.AsAsyncQueryable());
            return repository;
        }
    }
}
