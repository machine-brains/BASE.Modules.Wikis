namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>
    /// Marks the current logical flow as one that is writing mirror state, so the mirror's own save is not mirrored again.
    /// </summary>
    /// <remarks>
    /// Objective: stop a loop. After a file is written and verified, the writer saves the page's mirror state, which is
    /// an ordinary update that the post-commit handler would otherwise schedule another write for.
    /// Constellation: <c>WikiMirrorWriter</c> opens a scope around its own saves; the handlers check
    /// <see cref="IsWriting"/> and stay quiet. Invariant: the flag is per logical flow (async-local), never global,
    /// so an unrelated request on another thread is still mirrored.
    /// </remarks>
    public static class WikiMirrorScope
    {
        private static readonly AsyncLocal<bool> Writing = new();

        /// <summary>Whether the current flow is inside a mirror write.</summary>
        public static bool IsWriting => Writing.Value;

        /// <summary>Opens a scope in which saves are not mirrored; dispose it to leave.</summary>
        public static IDisposable Enter()
        {
            bool previous = Writing.Value;
            Writing.Value = true;
            return new Restore(previous);
        }

        private sealed class Restore : IDisposable
        {
            private readonly bool _previous;

            public Restore(bool previous)
            {
                this._previous = previous;
            }

            public void Dispose()
            {
                Writing.Value = this._previous;
            }
        }
    }
}
