namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>One finding of the mirror sweep or the recovery import, with a stable code.</summary>
    /// <remarks>
    /// Objective: report what was found without throwing, in the style of the SDL recovery diagnostics (stable,
    /// append-only codes). Invariant: a diagnostic never carries file content, only a path and a message.
    /// </remarks>
    /// <param name="Code">The stable code, for example <c>WIKI_MIRROR_CONFLICT</c>.</param>
    /// <param name="Path">The path relative to the contents root (or a record id) the finding is about.</param>
    /// <param name="Message">A plain-language description.</param>
    public sealed record WikiMirrorDiagnostic(string Code, string Path, string Message);
}
