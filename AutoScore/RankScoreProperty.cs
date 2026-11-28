// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;

using SinePlayer.SDK.Plugins.Media;
using SinePlayer.SDK.Plugins.Property;

namespace AutoScore;

internal class RankScoreProperty : IVirtualProperty<IMediaModel>
{
    public string Name => "RankScore";

    public string DisplayName => "Rank score";

    public IVirtualPropertySorter<IMediaModel> CreateSorter<T>(IEnumerable<T> items) where T : IMediaModel
    {
        return new RankScorePropertySorter<T>(items);
    }
}
