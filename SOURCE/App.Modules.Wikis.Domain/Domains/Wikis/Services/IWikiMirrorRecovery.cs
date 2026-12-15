using App.Modules.Sys.Shared.Domains.Application;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// Rebuilds missing system-wiki records from the files in <c>BASE.Contents</c> after a database wipe.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the point of the two-place save. If the database is lost, the platform's own wikis come back from
    /// the files (ADR-044 decision 6). It runs after every seeder, so a seeder that already created a wiki row can
    /// never cause valid files to be rejected (the weakness found in the VDL restore).
    /// </para>
    /// <para>
    /// Constellation: called by the startup initialiser; reads through <see cref="IWikiContentFiles"/>. Invariants:
    /// only records missing from the database are imported (the database wins); every file is checked for identity
    /// (its folder name, header and wiki agree) and a file that fails is moved to <c>_quarantine</c>, never adopted;
    /// a restored wiki gets back the grants written in its <c>wiki.yaml</c>, and with none it stays closed.
    /// </para>
    /// </remarks>
    public interface IWikiMirrorRecovery : IHasApplicationScopeService
    {
        /// <summary>Imports the system-wiki records that exist as files and are missing from the database.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiMirrorRecoveryReport> ImportMissingAsync(CancellationToken cancellationToken = default);
    }
}
