// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using AutoScore.UI;

using SinePlayer.SDK.Plugins.Media;

namespace AutoScore;

internal class AutoScoreCore
{
    //
    // Public Methods
    //

    public async Task EditMediaScore(IMediaModel media)
    {
        if (!IsTargetMedia(media))
        {
            return;
        }

        var dialog = new EditScoreDialog(media);
        await PluginService.PluginContext.EnqueueDialog(dialog);
        if (dialog.IsSaveClicked)
        {
            await UpdateRating(media);
        }
    }

    public async Task UpdateAllRatings()
    {
        IEnumerable<long> mediaIds = await PluginService.PluginContext.SearchMedia("%tag.\"Type\" = Manga");

        List<IMediaModel> updatingMedias = [];
        foreach (long mediaId in mediaIds)
        {
            IMediaModel? media = await PluginService.PluginContext.GetMedia(mediaId);
            if (media is null)
            {
                continue;
            }

            await UpdateRating(media);
        }
    }

    public async Task UpdateRating(IMediaModel media)
    {
        if (!IsTargetMedia(media))
        {
            return;
        }

        var scoreModel = ScoreModel.Load(media, ScoreModel.ScoreSourceEnum.Main);
        if (scoreModel is null || !scoreModel.IsRated)
        {
            await media.SetRating(-1);
            await media.SetCompletionStatus(CompletionStatusEnum.NotStarted);
            return;
        }

        int score = scoreModel.GetAbsoluteScore();
        if (score == 0)
        {
            await media.SetRating(-1);
            await media.SetCompletionStatus(CompletionStatusEnum.Completed);
            return;
        }

        score = CalculateRelativeScore(score);
        await media.SetRating(score);
        await media.SetCompletionStatus(CompletionStatusEnum.Completed);
    }

    //
    // Helpers
    //

    private static bool IsTargetMedia(IMediaModel media)
    {
        if (!media.Tags.TryGetValue("Type", out IMediaTagCategory? category))
        {
            return false;
        }

        return category.Tags.Contains("Manga");
    }

    private static int CalculateRelativeScore(int absoluteScore)
    {
        float scoreFloat = absoluteScore * 100F / ScoreModel.MAX_SCORE;
        int score = (int)Math.Round(scoreFloat, MidpointRounding.AwayFromZero);
        score = Math.Clamp(score, 0, 100);
        return score;
    }
}
