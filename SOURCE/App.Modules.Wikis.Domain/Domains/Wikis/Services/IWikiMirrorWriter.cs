using App.Modules.Sys.Shared.Domains.Application;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// Writes system-wiki records to their files in <c>BASE.Contents</c>, verifies them, and sweeps for drift.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the second place of the two-place save (ADR-044 decision 6). The database is saved first and stays
    /// authoritative; this service writes the file afterwards, reads it back to prove it, and records the outcome
    /// on the record (<c>InSync</c>, or <c>Pending</c> for a retry). A file failure never fails the save.
    /// </para>
    /// <para>
    /// Constellation: the post-commit handlers call the <c>Sync*</c> methods for the records a save touched; the
    /// startup reconciliation and the settings page call <see cref="SweepAsync"/>. Files go through
    /// <see cref="IWikiContentFiles"/>. Invariants: only wikis flagged as system content are ever written; every
    /// method returns quietly when mirroring is off or the root is missing; the sync methods never throw for an
    /// I/O failure.
    /// </para>
    /// </remarks>
    public interface IWikiMirrorWriter : IHasApplicationScopeService
    {
        /// <summary>Writes a wiki's <c>wiki.yaml</c>, with its access grants.</summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task SyncWikiAsync(Guid wikiId, CancellationToken cancellationToken = default);

        /// <summary>Writes a page's <c>current.yaml</c> and its open <c>draft.yaml</c>, or removes a closed draft's file.</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task SyncPageAsync(Guid pageId, CancellationToken cancellationToken = default);

        /// <summary>Writes a media item's bytes and sidecar.</summary>
        /// <param name="mediaId">The media id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task SyncMediaAsync(Guid mediaId, CancellationToken cancellationToken = default);

        /// <summary>Compares every system-wiki record with its file, repairs what is safe and reports the rest.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiMirrorSweepReport> SweepAsync(CancellationToken cancellationToken = default);
    }
}
