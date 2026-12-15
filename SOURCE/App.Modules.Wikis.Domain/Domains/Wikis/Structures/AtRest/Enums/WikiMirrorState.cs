namespace App.Modules.Wikis.Domain.Domains.Wikis.Enums
{
    /// <summary>
    /// Whether the file copy of a system wiki record in <c>BASE.Contents</c> matches the database row.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: make a failed or unverified file write visible instead of silent (ADR-044 decision 6). The
    /// database is saved first and stays authoritative; a file failure never fails the save, it leaves the record
    /// <see cref="Pending"/> for a retry.
    /// </para>
    /// <para>
    /// Constellation: set by the post-commit mirror handlers after a verified read-back of the content hash and by
    /// the mirror sweep. Only records of wikis flagged <c>IsSystemContent</c> ever leave
    /// <see cref="NotMirrored"/>. Invariant: values are append-only; persisted as integers.
    /// </para>
    /// </remarks>
    public enum WikiMirrorState
    {
        /// <summary>The record is not mirrored (a person's, project's or third-party wiki).</summary>
        NotMirrored = 0,

        /// <summary>The file exists and its hash equals the row's hash.</summary>
        InSync = 1,

        /// <summary>The file has not been written or verified yet; a retry or sweep will repair it.</summary>
        Pending = 2,

        /// <summary>The file holds different content from the row that the sweep cannot safely overwrite.</summary>
        Conflict = 3,
    }
}
