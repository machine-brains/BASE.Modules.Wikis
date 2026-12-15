namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// The outcome of reading one file of a system wiki's mirror.
    /// </summary>
    /// <remarks>
    /// Objective: distinguish "no such file" from "could not read" so the sweep and the restore never treat an
    /// unreadable folder as an empty one. Constellation: returned by <see cref="IWikiContentFiles"/>. Invariant:
    /// <see cref="Content"/> is non-null only when <see cref="Found"/> is true.
    /// </remarks>
    /// <param name="Found">Whether the file exists and was read.</param>
    /// <param name="Content">The file's text.</param>
    /// <param name="Sha256">The SHA-256 (lower-case hex) of the file's UTF-8 bytes.</param>
    /// <param name="Error">A short reason when the file could not be read (null when merely missing).</param>
    public sealed record WikiFileReadResult(bool Found, string? Content, string? Sha256, string? Error);
}
