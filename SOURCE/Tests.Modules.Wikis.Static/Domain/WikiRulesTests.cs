using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Tests.Modules.Wikis.Static.Helpers;

namespace Tests.Modules.Wikis.Static.Domain
{
    /// <summary>
    /// Gate tests for the pure wiki rules of ADR-044: hashing, paths, keys, publishing state and language.
    /// </summary>
    /// <remarks>
    /// Objective: prove the rules that the application service and the mirror both depend on, with no database.
    /// Invariant: these are the definitions of "the same text", "a legal path" and "where publishing stops and
    /// history starts"; changing one is a contract change.
    /// </remarks>
    [Trait(TestTraits.Mode, TestTraits.Modes.Static)]
    [Trait(TestTraits.Capability, TestTraits.Capabilities.Pages)]
    [Trait(TestTraits.Quality, TestTraits.Iso25010.FunctionalSuitability.Correctness)]
    public class WikiRulesTests
    {
        [Fact]
        public void WhenLineEndingsDiffer_ThenTheContentHashIsTheSame()
        {
            Assert.Equal(WikiContentHasher.ComputeHash("a\r\nb\rc\n"), WikiContentHasher.ComputeHash("a\nb\nc\n"));
        }

        [Fact]
        public void WhenTextDiffers_ThenTheContentHashDiffers()
        {
            Assert.NotEqual(WikiContentHasher.ComputeHash("one"), WikiContentHasher.ComputeHash("two"));
        }

        [Fact]
        public void WhenBodyIsNullOrEmpty_ThenTheHashIsTheHashOfEmptyText()
        {
            Assert.Equal(WikiContentHasher.ComputeHash(string.Empty), WikiContentHasher.ComputeHash(null));
            Assert.Equal(64, WikiContentHasher.ComputeHash("x").Length);
        }

        [Theory]
        [InlineData("a/b/c", "a/b/c")]
        [InlineData("/a//b/", "a/b")]
        [InlineData("  home  ", "home")]
        public void WhenPathIsLegal_ThenItIsNormalised(string raw, string expected)
        {
            Assert.True(WikiPathRules.TryNormalisePath(raw, out string normalised));
            Assert.Equal(expected, normalised);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("a/../b")]
        [InlineData("./a")]
        [InlineData("a\\b")]
        [InlineData("a/\u0001b")]
        public void WhenPathIsIllegal_ThenItIsRefused(string raw)
        {
            Assert.False(WikiPathRules.TryNormalisePath(raw, out _));
        }

        [Fact]
        public void WhenPathIsTooLong_ThenItIsRefused()
        {
            Assert.False(WikiPathRules.TryNormalisePath(new string('a', WikiPathRules.MaxPathLength + 1), out _));
        }

        [Fact]
        public void WhenPathIsNested_ThenSlugAndParentAreDerivedFromIt()
        {
            Assert.Equal("setup", WikiPathRules.DeriveSlug("engineering/onboarding/setup"));
            Assert.Equal("engineering/onboarding", WikiPathRules.ParentPath("engineering/onboarding/setup"));
            Assert.Null(WikiPathRules.ParentPath("home"));
        }

        [Theory]
        [InlineData("help", true)]
        [InlineData("team-handbook", true)]
        [InlineData("Help", false)]
        [InlineData("-help", false)]
        [InlineData("help-", false)]
        [InlineData("he lp", false)]
        [InlineData("", false)]
        public void WhenKeyIsChecked_ThenOnlyLowerCaseWordsJoinedByHyphensPass(string key, bool expected)
        {
            Assert.Equal(expected, WikiPathRules.IsValidKey(key));
        }

        [Fact]
        public void WhenKeyIsLongerThanThePathBudgetAllows_ThenItIsRefused()
        {
            Assert.True(WikiPathRules.IsValidKey(new string('a', WikiPathRules.MaxKeyLength)));
            Assert.False(WikiPathRules.IsValidKey(new string('a', WikiPathRules.MaxKeyLength + 1)));
        }

        [Theory]
        [InlineData("und", true)]
        [InlineData("mi", true)]
        [InlineData("mi-NZ", true)]
        [InlineData("zh-Hant-CN", true)]
        [InlineData("m", false)]
        [InlineData("not a code", false)]
        public void WhenLanguageIsChecked_ThenOnlyBcp47StyleTagsPass(string code, bool expected)
        {
            Assert.Equal(expected, WikiPathRules.IsValidCulture(code));
        }

        [Fact]
        public void WhenOnlyReleasedPagesAreVisibleToReaders_ThenDraftIsNot()
        {
            Assert.True(WikiLifecycleRules.IsVisibleToReaders(RecordLifecycleState.Released));
            Assert.False(WikiLifecycleRules.IsVisibleToReaders(RecordLifecycleState.Draft));
            Assert.False(WikiLifecycleRules.IsVisibleToReaders(RecordLifecycleState.ForReview));
        }

        [Fact]
        public void WhenReleaseModeIsDirect_ThenASaveWritesTheLivePage()
        {
            Assert.True(WikiLifecycleRules.SaveWritesLivePage(WikiReleaseMode.Direct));
            Assert.False(WikiLifecycleRules.SaveWritesLivePage(WikiReleaseMode.Draft));
            Assert.Equal(RecordLifecycleState.Released, WikiLifecycleRules.PageStateAfterDirectSave());
        }

        [Fact]
        public void WhenReviewIsRequired_ThenOnlyAReviewedDraftMayBeReleased()
        {
            Assert.False(WikiLifecycleRules.CanRelease(RecordLifecycleState.Draft, requiresReview: true));
            Assert.True(WikiLifecycleRules.CanRelease(RecordLifecycleState.ForReview, requiresReview: true));
            Assert.True(WikiLifecycleRules.CanRelease(RecordLifecycleState.Draft, requiresReview: false));
        }

        [Fact]
        public void WhenReviewIsNotRequired_ThenADraftCannotBeSubmittedForReview()
        {
            Assert.False(WikiLifecycleRules.CanSubmitForReview(RecordLifecycleState.Draft, requiresReview: false));
            Assert.True(WikiLifecycleRules.CanSubmitForReview(RecordLifecycleState.Draft, requiresReview: true));
            Assert.False(WikiLifecycleRules.CanSubmitForReview(RecordLifecycleState.ForReview, requiresReview: true));
        }

        [Fact]
        public void WhenTheLivePageChangedAfterTheDraftBegan_ThenTheDraftIsStale()
        {
            Assert.True(WikiLifecycleRules.IsDraftStale("aaa", "bbb"));
            Assert.False(WikiLifecycleRules.IsDraftStale("aaa", "aaa"));
            Assert.False(WikiLifecycleRules.IsDraftStale(string.Empty, "bbb"));
        }

        [Fact]
        public void WhenTheRequestedLanguageExists_ThenItIsChosenWithoutFallback()
        {
            WikiCultureResolver.Resolution result = WikiCultureResolver.Resolve(new[] { "und", "mi" }, "mi", null, null, "und");
            Assert.Equal("mi", result.CultureCode);
            Assert.False(result.IsFallback);
        }

        [Fact]
        public void WhenOnlyTheLanguageSubtagExists_ThenARegionalRequestMatchesIt()
        {
            WikiCultureResolver.Resolution result = WikiCultureResolver.Resolve(new[] { "und", "mi" }, "mi-NZ", null, null, "und");
            Assert.Equal("mi", result.CultureCode);
            Assert.False(result.IsFallback);
        }

        [Fact]
        public void WhenTheRequestedLanguageIsMissing_ThenTheNeutralWikiIsChosenAsAFallback()
        {
            WikiCultureResolver.Resolution result = WikiCultureResolver.Resolve(new[] { "und" }, "mi", null, null, "und");
            Assert.Equal("und", result.CultureCode);
            Assert.True(result.IsFallback);
        }

        [Fact]
        public void WhenNothingIsAsked_ThenTheSystemDefaultIsUsedBeforeNeutral()
        {
            WikiCultureResolver.Resolution result = WikiCultureResolver.Resolve(new[] { "und", "hi" }, null, null, null, "hi");
            Assert.Equal("hi", result.CultureCode);
            Assert.False(result.IsFallback);
        }

        [Fact]
        public void WhenTheFamilyIsEmpty_ThenNoLanguageIsChosen()
        {
            Assert.Null(WikiCultureResolver.Resolve(Array.Empty<string>(), "mi", null, null, "und").CultureCode);
        }

        [Fact]
        public void WhenModuleSubjectsAreDerived_ThenTheSameKeyAlwaysGivesTheSameId()
        {
            Assert.Equal(WikiSubjects.ForModule("Continuum"), WikiSubjects.ForModule("continuum"));
            Assert.NotEqual(WikiSubjects.ForModule("continuum"), WikiSubjects.ForModule("other"));
            Assert.NotEqual(WikiSubjects.AppSubjectId, WikiSubjects.ForModule("continuum"));
        }

        [Fact]
        public void WhenSeededRootsAreListed_ThenTheHelpWikiIsOneOfThem()
        {
            Assert.Contains(WikiDomainConstants.HelpWikiKey, WikiRootKeys.All);
            Assert.NotEqual(
                WikiSubjects.AppWikiId("help", WikiDomainConstants.NeutralCultureCode),
                WikiSubjects.AppWikiId("help", "mi"));
        }
    }
}
