using App.Modules.Sys.Shared.Domains.Application;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// The port through which a system wiki's files are written to, read from and listed in <c>BASE.Contents</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: keep the wiki's mirror logic independent of how files reach disk, so the writer, the sweep and
    /// the restore are testable with an in-memory fake and the one real adapter sits on the shared Sys structured
    /// content mirror (atomic temp-then-move, path containment) instead of a fourth bespoke file writer (ADR-044
    /// decision 6).
    /// </para>
    /// <para>
    /// Constellation: <c>WikiMirrorWriter</c> writes through it, <c>WikiMirrorRecoveryService</c> reads and lists
    /// through it. Paths are always relative to the configured contents root, use forward slashes and never
    /// contain <c>..</c>. Invariants: a write is atomic (a crash never leaves a half file); the root must already
    /// exist (the port never creates it); a missing file is not an error on delete.
    /// </para>
    /// </remarks>
    public interface IWikiContentFiles : IHasApplicationScopeService
    {
        /// <summary>Whether the contents root is configured and exists, so a mirror write can succeed.</summary>
        bool IsAvailable { get; }

        /// <summary>Writes a UTF-8 text file atomically, creating its folders.</summary>
        /// <param name="relativePath">The path relative to the contents root, including the file name.</param>
        /// <param name="content">The text.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiFileWriteResult> WriteTextAsync(string relativePath, string content, CancellationToken cancellationToken = default);

        /// <summary>Writes a binary file atomically, creating its folders.</summary>
        /// <param name="relativePath">The path relative to the contents root, including the file name.</param>
        /// <param name="content">The bytes.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiFileWriteResult> WriteBytesAsync(string relativePath, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default);

        /// <summary>Deletes a file; true when it existed. A missing file is not an error.</summary>
        /// <param name="relativePath">The path relative to the contents root.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<bool> DeleteAsync(string relativePath, CancellationToken cancellationToken = default);

        /// <summary>Reads a UTF-8 text file.</summary>
        /// <param name="relativePath">The path relative to the contents root.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiFileReadResult> ReadTextAsync(string relativePath, CancellationToken cancellationToken = default);

        /// <summary>Lists the relative paths of every file beneath a folder, recursively; empty when it is missing.</summary>
        /// <param name="relativeRoot">The folder relative to the contents root.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<string>> ListAsync(string relativeRoot, CancellationToken cancellationToken = default);
    }
}
