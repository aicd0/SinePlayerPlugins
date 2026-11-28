// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;

using AutoScore.UI;
using AutoScore.UI.Utils;

using SinePlayer.SDK.Plugins;
using SinePlayer.SDK.Plugins.Media;
using SinePlayer.SDK.Plugins.UI;
using SinePlayer.SDK.Plugins.UI.Menu;

using Microsoft.UI.Xaml.Controls;

namespace AutoScore;

public partial class AutoScorePlugin : IPlugin
{
    string IPlugin.Name => "AutoScore";

    string IPlugin.Publisher => "aicd0";

    string IPlugin.Description => "";

    IconSource? IPlugin.Icon => null;

    string IPlugin.Version => "1.0.0";

    private readonly AutoScoreCore _core = new();

    void IPlugin.Initialize(IPluginContext context)
    {
        PluginService.Initialize(context);
        context.MainPageMoreMenuItemCreator = new MainPageMoreMenuItemCreator(this);
        context.MediaMenuItemCreator = new MediaMoreMenuItemCreator(this);
        context.RegisterMediaVirtualProperty(new RankScoreProperty());
    }

    //
    // Types
    //

    private class MainPageMoreMenuItemCreator(AutoScorePlugin plugin) : ICommonMenuItemCreator
    {
        public IEnumerable<IMenuItem> CreateMenuItems(IWindowContext windowContext)
        {
            return (IMenuItem[])[
                new SimpleMenuItem()
                {
                    Text = "Update scores",
                    Click = () => CoroutineUtils.Run(() => PluginService.PluginContext.WithBusyState(plugin._core.UpdateAllRatings)),
                },
            ];
        }
    }

    private class MediaMoreMenuItemCreator(AutoScorePlugin plugin) : IMediaMenuItemCreator
    {
        public IEnumerable<IMenuItem> CreateMenuItems(IWindowContext windowContext, IMediaModel primary, IEnumerable<IMediaModel> selection)
        {
            return (IMenuItem[])[
                new SimpleMenuItem()
                {
                    Text = "Edit score",
                    Click = () => CoroutineUtils.Run(() => plugin._core.EditMediaScore(primary)),
                }
            ];
        }
    }
}
