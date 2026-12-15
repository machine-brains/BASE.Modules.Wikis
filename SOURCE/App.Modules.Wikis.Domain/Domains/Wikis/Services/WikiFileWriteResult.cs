namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// The outcome of writing one file of a system wiki's mirror.
    /// </summary>
    /// <remarks>
    /// Objective: let the mirror writer record a verified outcome instead of assuming a write worked
    /// (ADR-044 decision 6). Constellation: returned by <see cref="IWikiContentFiles"/>. Invariant: when
    /// <see cref="Succeeded"/> is false nothing is claimed about the file's content.
    /// </remarks>
    /// <param name="Succeeded">Whether the file was written atomically.</param>
    /// <param name="Sha256">The SHA-256 (lower-case hex) of the bytes written, when known.</param>
    /// <param name="Error">A short reason when the write failed.</param>
    public sealed record WikiFileWriteResult(bool Succeeded, string? Sha256, string? Error);
}
