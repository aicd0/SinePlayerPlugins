// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

using SinePlayer.SDK.Plugins.Media;
using SinePlayer.SDK.Plugins.Property;

namespace AutoScore;

internal class RankScorePropertySorter<A> : IVirtualPropertySorter<IMediaModel> where A : IMediaModel
{
    private readonly Dictionary<IMediaModel, MediaInfo> _mediaInfoMap = [];

    public RankScorePropertySorter(IEnumerable<A> items)
    {
        List<A> sorted = [.. items.Where(x => x.Rating >= 0).OrderByDescending(x => x.Rating)];
        int rank = 0;
        int lastRating = 0;
        for (int i = 0; i < sorted.Count; i++)
        {
            A item = sorted[i];
            if (i == 0 || item.Rating != lastRating)
            {
                rank = i + 1;
            }

            lastRating = item.Rating;
            double rankRatio = (double)(rank - 1) / sorted.Count;
            double score = 1000.0 * Math.Pow(2.0, -10.0 * rankRatio);
            _mediaInfoMap[item] = new()
            {
                Score = score,
                Rank = rank,
            };
        }
    }

    public double? AsNumber(IMediaModel item)
    {
        if (!_mediaInfoMap.TryGetValue(item, out MediaInfo? info))
        {
            return null;
        }

        return info.Score;
    }

    public IEnumerable<string> GetGroupNames(IMediaModel item)
    {
        if (!_mediaInfoMap.TryGetValue(item, out MediaInfo? info))
        {
            return (string[])["Ungrouped"];
        }

        int rankGroup = (info.Rank - 1) / 20;
        int minRank = rankGroup * 20 + 1;
        int maxRank = rankGroup * 20 + 20;
        return (string[])[$"{minRank} ~ {maxRank}"];
    }

    public IEnumerable<T> SortGroups<T>(IEnumerable<T> items) where T : IItemGroup<IMediaModel>
    {
        return items.OrderBy(x =>
        {
            if (!_mediaInfoMap.TryGetValue(x.Items[0], out MediaInfo? info))
            {
                return int.MinValue;
            }

            return info.Score;
        });
    }

    public IEnumerable<T> SortItems<T>(IEnumerable<T> items) where T : IMediaModel
    {
        return items.OrderBy(x =>
        {
            if (!_mediaInfoMap.TryGetValue(x, out MediaInfo? info))
            {
                return int.MinValue;
            }

            return info.Score;
        });
    }

    private class MediaInfo
    {
        public double Score { get; init; }
        public int Rank { get; init; }
    }
}
