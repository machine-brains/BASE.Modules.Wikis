using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// Pure rules for the publishing workflow of a wiki page, kept apart from history.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: state in one testable place where publishing stops and history starts (ADR-044 decision 3).
    /// History needs no action and is the database's temporal history. Publishing is a person's choice:
    /// a page is either never released (<see cref="RecordLifecycleState.Draft"/>) or <see cref="RecordLifecycleState.Released"/>;
    /// its draft (the working copy) is <c>Draft</c> or, in a wiki that requires review, <c>ForReview</c>.
    /// </para>
    /// <para>
    /// Constellation: <c>WikiPageApplicationService</c> calls these rules; the access service decides who may do
    /// it. The states are the app-wide <see cref="RecordLifecycleState"/> so reports and reviewers use the words
    /// the rest of the app uses. Invariant: readers see only <c>Released</c> pages; editing a released page never
    /// changes its state (the edit lives in the draft).
    /// </para>
    /// </remarks>
    public static class WikiLifecycleRules
    {
        /// <summary>Whether a reader (a caller without author rights) may see a page in this state.</summary>
        /// <param name="pageState">The page state.</param>
        public static bool IsVisibleToReaders(RecordLifecycleState pageState)
        {
            return pageState == RecordLifecycleState.Released;
        }

        /// <summary>The page state after a save that goes straight to the page (<c>Direct</c> mode).</summary>
        public static RecordLifecycleState PageStateAfterDirectSave()
        {
            return RecordLifecycleState.Released;
        }

        /// <summary>Whether a save writes the live page (true) or the draft (false) for a release mode.</summary>
        /// <param name="mode">The wiki's release mode.</param>
        public static bool SaveWritesLivePage(WikiReleaseMode mode)
        {
            return mode == WikiReleaseMode.Direct;
        }

        /// <summary>Whether a draft may be submitted for review.</summary>
        /// <param name="draftState">The draft state.</param>
        /// <param name="requiresReview">Whether the wiki requires review.</param>
        public static bool CanSubmitForReview(RecordLifecycleState draftState, bool requiresReview)
        {
            return requiresReview && draftState == RecordLifecycleState.Draft;
        }

        /// <summary>Whether a draft may be released.</summary>
        /// <param name="draftState">The draft state.</param>
        /// <param name="requiresReview">Whether the wiki requires review.</param>
        public static bool CanRelease(RecordLifecycleState draftState, bool requiresReview)
        {
            return requiresReview
                ? draftState == RecordLifecycleState.ForReview
                : draftState is RecordLifecycleState.Draft or RecordLifecycleState.ForReview;
        }

        /// <summary>
        /// Whether a draft began from an older live text than the live page now holds, which Release warns about.
        /// </summary>
        /// <param name="draftBasedOnHash">The live hash recorded when the draft began.</param>
        /// <param name="liveHash">The live page's current hash.</param>
        public static bool IsDraftStale(string draftBasedOnHash, string liveHash)
        {
            return !string.IsNullOrEmpty(draftBasedOnHash)
                && !string.Equals(draftBasedOnHash, liveHash, StringComparison.Ordinal);
        }
    }
}
