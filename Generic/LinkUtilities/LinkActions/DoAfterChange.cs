using KNARZhelper;
using LinkUtilities.BaseClasses;
using LinkUtilities.Interfaces;
using LinkUtilities.Settings;
using Playnite.SDK.Models;
using System;
using System.Linq;

namespace LinkUtilities.LinkActions
{
    /// <summary>
    /// Sorts the Links of a game.
    /// </summary>
    internal class DoAfterChange : LinkAction
    {
        private static DoAfterChange _instance;

        private DoAfterChange()
        { }

        public override string ProgressMessage => "LOCLinkUtilitiesProgressSortLinks";
        public override string ResultMessage => "LOCLinkUtilitiesDialogSortedMessage";

        public static DoAfterChange Instance() => _instance ?? (_instance = new DoAfterChange());

        public override bool Execute(Game game, ActionModifierTypes actionModifier = ActionModifierTypes.None, bool isBulkAction = true)
        {
            if (!base.Execute(game, actionModifier, isBulkAction))
            {
                return false;
            }

            Log.Debug(GlobalSettings.Instance().DebugMode, $"{game.Name}: Executing actions after metadata update.");

            var result = false;

            try
            {
                Log.Debug(GlobalSettings.Instance().DebugMode, $"{game.Name}: RenameLinksAfterChange set to {RenameLinks.Instance().RenameLinksAfterChange} and actionModifier set to {actionModifier}");
                if (actionModifier != ActionModifierTypes.DontRename && RenameLinks.Instance().RenameLinksAfterChange &&
                    (RenameLinks.Instance().RenamePatterns?.Any() ?? false))
                {
                    result = RenameLinks.Instance().Execute(game, actionModifier);
                }

                Log.Debug(GlobalSettings.Instance().DebugMode, $"{game.Name}: RemoveLinksAfterChange set to {RemoveLinks.Instance().RemoveLinksAfterChange} with {RemoveLinks.Instance().RemovePatterns?.Count ?? 0} patterns");
                if (RemoveLinks.Instance().RemoveLinksAfterChange && (RemoveLinks.Instance().RemovePatterns?.Any() ?? false))
                {
                    result |= RemoveLinks.Instance().Execute(game, actionModifier);
                }

                Log.Debug(GlobalSettings.Instance().DebugMode, $"{game.Name}: ChangeSteamLinksAfterChange set to {ChangeSteamLinks.Instance().ChangeSteamLinksAfterChange}");
                if (ChangeSteamLinks.Instance().ChangeSteamLinksAfterChange)
                {
                    result |= ChangeSteamLinks.Instance().Execute(game, ActionModifierTypes.AppLink);
                }

                Log.Debug(GlobalSettings.Instance().DebugMode, $"{game.Name}: RemoveDuplicatesAfterChange set to {RemoveDuplicates.Instance().RemoveDuplicatesAfterChange}");
                if (RemoveDuplicates.Instance().RemoveDuplicatesAfterChange)
                {
                    result |= RemoveDuplicates.Instance().Execute(game, actionModifier);
                }

                Log.Debug(GlobalSettings.Instance().DebugMode, $"{game.Name}: SortAfterChange set to {SortLinks.Instance().SortAfterChange}");
                if (SortLinks.Instance().SortAfterChange)
                {
                    result |= SortLinks.Instance().Execute(game, actionModifier);
                }

                Log.Debug(GlobalSettings.Instance().DebugMode, $"{game.Name}: TagMissingLinksAfterChange set to {TagMissingLinks.Instance().TagMissingLinksAfterChange}");
                if (TagMissingLinks.Instance().TagMissingLinksAfterChange)
                {
                    result |= TagMissingLinks.Instance().Execute(game, actionModifier);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error executing actions for game {game.Name} after metadata update.");
                return false;
            }

            return result;
        }
    }
}
