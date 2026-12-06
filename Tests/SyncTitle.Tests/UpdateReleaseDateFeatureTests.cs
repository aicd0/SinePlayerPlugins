// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

namespace SyncTitle.Tests;

/// <summary>
/// The title rules that decide the new title and release date of a media, and when a media is left alone.
/// </summary>
[TestFixture]
public class UpdateReleaseDateFeatureTests
{
    [TestCase("20260125 - Foo", 2026, 1, 25, "Foo")]
    [TestCase("20160125 - Foo Bar", 2016, 1, 25, "Foo Bar")]
    [TestCase("20160125 - Foo   ", 2016, 1, 25, "Foo")]
    [TestCase("(2025) XXX", 2025, 1, 1, "XXX")]
    [TestCase("(1999) XXX YYY", 1999, 1, 1, "XXX YYY")]
    [TestCase("(1999) XXX   ", 1999, 1, 1, "XXX")]
    public void APrefixedTitleIsStrippedAndDefinesTheReleaseDate(string title, int year, int month, int day, string expectedTitle)
    {
        bool parsed = UpdateReleaseDateFeature.TryParseTitle(title, out DateTime releaseDate, out string newTitle);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed, Is.True);
            Assert.That(releaseDate, Is.EqualTo(new DateTime(year, month, day)));
            Assert.That(newTitle, Is.EqualTo(expectedTitle));
        }
    }

    [TestCase("20160099 - Foo", 2016, 1, 31)]
    [TestCase("20161301 - Foo", 2016, 12, 1)]
    [TestCase("20160200 - Foo", 2016, 2, 1)]
    [TestCase("(0000) Foo", 1, 1, 1)]
    public void AnOutOfRangeDateIsClampedToTheNearestValidDate(string title, int year, int month, int day)
    {
        bool parsed = UpdateReleaseDateFeature.TryParseTitle(title, out DateTime releaseDate, out _);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed, Is.True);
            Assert.That(releaseDate, Is.EqualTo(new DateTime(year, month, day)));
        }
    }

    [TestCase("")]
    [TestCase("Foo")]
    [TestCase("Foo (2025) Bar")]
    [TestCase("(2025)")]
    [TestCase("(2025) ")]
    [TestCase("(2025)XXX")]
    [TestCase("(2025)  XXX")]
    [TestCase("20260125")]
    [TestCase("20260125 -")]
    [TestCase("20260125 - ")]
    [TestCase("20260125 -Foo")]
    [TestCase("20260125 -  Foo")]
    [TestCase("2026012 - Foo")]
    [TestCase("202601255 - Foo")]
    public void ATitleThatDoesNotCarryTheStrictPrefixIsIgnored(string title)
    {
        Assert.That(UpdateReleaseDateFeature.TryParseTitle(title, out _, out _), Is.False);
    }

    [Test]
    public void AMediaIsSkippedWhenTheTitleAndTheReleaseDateAreAlreadyWhatThePrefixSays()
    {
        DateTime releaseDate = new(2016, 1, 25);
        DateTime currentReleaseDate = new(2016, 1, 25, 10, 30, 0);
        Assert.That(UpdateReleaseDateFeature.NeedsUpdate("Foo", currentReleaseDate, releaseDate, "Foo"), Is.False, "the time of day takes no part in the comparison");
    }

    [Test]
    public void AMediaIsUpdatedWhenItHasNoReleaseDate()
    {
        Assert.That(UpdateReleaseDateFeature.NeedsUpdate("Foo", null, new DateTime(2016, 1, 25), "Foo"), Is.True);
    }

    [Test]
    public void AMediaIsUpdatedWhenTheReleaseDateDiffers()
    {
        Assert.That(UpdateReleaseDateFeature.NeedsUpdate("Foo", new DateTime(2016, 1, 24), new DateTime(2016, 1, 25), "Foo"), Is.True);
    }

    [Test]
    public void AMediaIsUpdatedWhenTheTitleDiffers()
    {
        Assert.That(UpdateReleaseDateFeature.NeedsUpdate("Foo", new DateTime(2016, 1, 25), new DateTime(2016, 1, 25), "Bar"), Is.True);
        Assert.That(UpdateReleaseDateFeature.NeedsUpdate("foo", new DateTime(2016, 1, 25), new DateTime(2016, 1, 25), "Foo"), Is.True, "the comparison is case sensitive");
        Assert.That(UpdateReleaseDateFeature.NeedsUpdate(null, new DateTime(2016, 1, 25), new DateTime(2016, 1, 25), "Foo"), Is.True);
    }
}
