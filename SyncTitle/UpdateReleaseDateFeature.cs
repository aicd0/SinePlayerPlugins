// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using SinePlayer.SDK.Models;
using SinePlayer.SDK.Plugins.Media;

namespace SyncTitle;

internal class UpdateReleaseDateFeature
{
    private const string TAG = nameof(UpdateReleaseDateFeature);

    private static readonly Regex sDatePrefixRegex = new(@"^(\d{8}) - (.+)$", RegexOptions.Compiled);
    private static readonly Regex sYearPrefixRegex = new(@"^\(([0-9]{4})\) \S", RegexOptions.Compiled);

    private readonly record struct MediaUpdate(IMediaModel Media, DateTime ReleaseDate, string? NewTitle);

    public async Task UpdateReleaseDates()
    {
        IEnumerable<long> ids = await PluginService.PluginContext.SearchMedia(string.Empty);
        List<MediaUpdate> mediaToUpdate = [];
        foreach (long id in ids)
        {
            IMediaModel? media = await PluginService.PluginContext.GetMedia(id);
            if (media is null || media.IsHidden)
            {
                continue;
            }

            string title = media.Title1 ?? string.Empty;

            Match match = sDatePrefixRegex.Match(title);
            if (match.Success)
            {
                DateTime releaseDate = ClampToValidDate(match.Groups[1].Value);

                string newTitle = match.Groups[2].Value.Trim();
                if (string.IsNullOrEmpty(newTitle))
                {
                    continue;
                }

                if (!NeedsUpdate(media, releaseDate, newTitle))
                {
                    continue;
                }

                mediaToUpdate.Add(new(media, releaseDate, newTitle));
                continue;
            }

            match = sYearPrefixRegex.Match(title);
            if (match.Success)
            {
                // Only the release date is derived from the "(yyyy)" prefix, the title is left untouched.
                int year = Math.Clamp(int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), DateTime.MinValue.Year, DateTime.MaxValue.Year);
                DateTime releaseDate = new(year, 1, 1);
                if (!NeedsUpdate(media, releaseDate, null))
                {
                    continue;
                }

                mediaToUpdate.Add(new(media, releaseDate, null));
            }
        }

        if (mediaToUpdate.Count == 0)
        {
            return;
        }

        StringBuilder stringBuilder = new();
        stringBuilder.AppendLine("The following medias will be updated:");
        foreach (MediaUpdate update in mediaToUpdate)
        {
            IMediaModel media = update.Media;
            DateTime releaseDate = update.ReleaseDate;
            DateTime? currentReleaseDate = media.ReleaseDate;
            stringBuilder.AppendLine($"  {media.Location}");
            if (update.NewTitle is not null)
            {
                stringBuilder.AppendLine($"    Title: {media.Title1}  =>  {update.NewTitle}");
            }

            stringBuilder.AppendLine($"    Release date: {(currentReleaseDate.HasValue ? currentReleaseDate.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) : "none")}  =>  {releaseDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture)}");
        }

        DialogOptions options = new DialogOptions.Builder()
            .SetTitle("Warning")
            .SetContent(stringBuilder.ToString())
            .SetPrimaryButtonText("OK")
            .SetSecondaryButtonText("Cancel")
            .Build();
        if ((await PluginService.PluginContext.EnqueueDialog(options)) != DialogResult.Primary)
        {
            return;
        }

        List<IMediaModel> failedMedias = [];
        foreach (MediaUpdate update in mediaToUpdate)
        {
            IMediaModel media = update.Media;
            try
            {
                await media.SetReleaseDate(update.ReleaseDate);
                if (update.NewTitle is not null)
                {
                    await media.SetTitle1(update.NewTitle);
                }
            }
            catch (Exception e)
            {
                PluginService.PluginContext.Logger.F(TAG, $"Failed to update media {media.Id}: {e.Message}", e);
                failedMedias.Add(media);
            }
        }

        if (failedMedias.Count > 0)
        {
            StringBuilder failedStringBuilder = new();
            failedStringBuilder.AppendLine("Failed to process the following medias:");
            foreach (IMediaModel media in failedMedias)
            {
                failedStringBuilder.AppendLine($"  {media.Location}");
            }

            DialogOptions failedOptions = new DialogOptions.Builder()
                .SetTitle("Warning")
                .SetContent(failedStringBuilder.ToString())
                .SetPrimaryButtonText("OK")
                .Build();
            await PluginService.PluginContext.EnqueueDialog(failedOptions);
        }
    }

    private static bool NeedsUpdate(IMediaModel media, DateTime releaseDate, string? newTitle)
    {
        // Skip items that would end up with both the title and the release date unchanged.
        DateTime? currentReleaseDate = media.ReleaseDate;
        bool dateChanged = !currentReleaseDate.HasValue || currentReleaseDate.Value.Date != releaseDate.Date;
        bool titleChanged = newTitle is not null && !string.Equals(media.Title1, newTitle, StringComparison.Ordinal);
        return dateChanged || titleChanged;
    }

    private static DateTime ClampToValidDate(string value)
    {
        // Out-of-range components are clamped to the nearest valid date, e.g. 20160099 => 2016/01/31.
        int year = int.Parse(value[..4], CultureInfo.InvariantCulture);
        int month = int.Parse(value[4..6], CultureInfo.InvariantCulture);
        int day = int.Parse(value[6..8], CultureInfo.InvariantCulture);

        year = Math.Clamp(year, DateTime.MinValue.Year, DateTime.MaxValue.Year);
        month = Math.Clamp(month, 1, 12);
        day = Math.Clamp(day, 1, DateTime.DaysInMonth(year, month));

        return new DateTime(year, month, day);
    }
}
