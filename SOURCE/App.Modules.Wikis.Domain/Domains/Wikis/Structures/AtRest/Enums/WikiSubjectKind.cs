namespace App.Modules.Wikis.Domain.Domains.Wikis.Enums
{
    /// <summary>
    /// The kind of subject that owns a <see cref="Entities.Implementations.Wiki"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: a wiki belongs to a person, a project, the App itself or an installed module, and a subject may
    /// own many wikis (ADR-044 decision 1). The kind plus <c>SubjectId</c> identify the owner without a foreign
    /// key, because the owning aggregates live in other modules and the Wikis module must not reference them.
    /// </para>
    /// <para>
    /// Constellation: <c>IWikiSubjectAuthority</c> has one implementation per kind and answers who may create and
    /// administer a subject's wikis. <see cref="App"/> and <see cref="Module"/> also select the mirror root of a
    /// system wiki. Invariant: values are append-only; they are persisted as integers. Subject kinds are plain
    /// registry words, not registered-name families (<c>source</c>, <c>event</c>, <c>state</c>, <c>element</c>).
    /// </para>
    /// </remarks>
    public enum WikiSubjectKind
    {
        /// <summary>A person's (principal's) own wiki.</summary>
        Principal = 1,

        /// <summary>A project's wiki.</summary>
        Project = 2,

        /// <summary>The platform's own wiki, such as the help wiki.</summary>
        App = 3,

        /// <summary>The wiki of an installed module.</summary>
        Module = 4,
    }
}
