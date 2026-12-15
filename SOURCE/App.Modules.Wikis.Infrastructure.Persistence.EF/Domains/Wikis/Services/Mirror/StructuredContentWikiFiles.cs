using App.Modules.Sys.Infrastructure.Domains.StructuredContent.Models;
using App.Modules.Sys.Infrastructure.Domains.StructuredContent.Services;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>
    /// The wiki's file port over the shared Sys structured-content mirror.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: write a system wiki's files with the same atomic replacement and path containment as the SDL, MDL and
    /// EDL mirrors, instead of a bespoke file writer (ADR-044 decision 6). The wiki owns the layout and the file text;
    /// this adapter only moves bytes and translates results.
    /// </para>
    /// <para>
    /// Constellation: <see cref="WikiMirrorWriter"/> and <see cref="WikiMirrorRecoveryService"/> call
    /// <see cref="IWikiContentFiles"/>; this implementation calls <see cref="IStructuredContentFiles"/>, which shares
    /// its root (<c>App:Domains:StructuredContent:ContentsRootPath</c>) with the other definition mirrors. Invariants:
    /// <see cref="IsAvailable"/> is true only when that root exists, so a mis-resolved root can never make the wiki
    /// create a stray folder; a listing that fails throws instead of returning an empty list, because an unreadable
    /// folder must never be mistaken for "nothing to restore".
    /// </para>
    /// </remarks>
    internal sealed class StructuredContentWikiFiles : IWikiContentFiles
    {
        private readonly IStructuredContentFiles _files;

        /// <summary>Initialises a new instance of the <see cref="StructuredContentWikiFiles"/> class.</summary>
        /// <param name="files">The shared named-file contract.</param>
        public StructuredContentWikiFiles(IStructuredContentFiles files)
        {
            this._files = files ?? throw new ArgumentNullException(nameof(files));
        }

        /// <inheritdoc />
        public bool IsAvailable => this._files.RootExists;

        /// <inheritdoc />
        public async Task<WikiFileWriteResult> WriteTextAsync(string relativePath, string content, CancellationToken cancellationToken = default)
        {
            return Map(await this._files.WriteFileAsync(relativePath, content, cancellationToken).ConfigureAwait(false));
        }

        /// <inheritdoc />
        public async Task<WikiFileWriteResult> WriteBytesAsync(string relativePath, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
        {
            return Map(await this._files.WriteBytesAsync(relativePath, content, cancellationToken).ConfigureAwait(false));
        }

        /// <inheritdoc />
        public Task<bool> DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            return this._files.DeleteFileAsync(relativePath, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<WikiFileReadResult> ReadTextAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            StructuredContentFileReadResult read = await this._files.ReadFileAsync(relativePath, cancellationToken).ConfigureAwait(false);
            return new WikiFileReadResult(read.Found, read.Content, read.Sha256, read.Error?.ToString());
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> ListAsync(string relativeRoot, CancellationToken cancellationToken = default)
        {
            StructuredContentFileListResult list = await this._files.ListFilesAsync(relativeRoot, cancellationToken).ConfigureAwait(false);
            if (!list.Succeeded)
            {
                throw new InvalidOperationException("The wiki content folder " + relativeRoot + " could not be listed (" + list.Error + ").");
            }

            return list.Paths;
        }

        private static WikiFileWriteResult Map(StructuredContentFileWriteResult result)
        {
            return new WikiFileWriteResult(result.Succeeded, result.Sha256, result.Succeeded ? null : result.Error.ToString());
        }
    }
}
