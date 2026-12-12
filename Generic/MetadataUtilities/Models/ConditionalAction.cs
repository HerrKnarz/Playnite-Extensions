using MetadataUtilities.Enums;
using Playnite.SDK.Data;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace MetadataUtilities.Models
{
    public class ConditionalAction : ObservableObject
    {
        private ObservableCollection<Action> _actions = new ObservableCollection<Action>();
        private bool _canBeExecutedManually;
        private ObservableCollection<Condition> _conditions = new ObservableCollection<Condition>();
        private bool _enabled = true;
        private bool _executeOnNewBeforeMetadata;
        private ObservableCollection<Action> _falseActions = new ObservableCollection<Action>();
        private bool _ignoreConditionOnManual;
        private string _name = string.Empty;
        private int _sortNo;
        private LogicType _type = LogicType.And;

        [DontSerialize]
        public int ActionCount => Actions.Count;

        public ObservableCollection<Action> Actions
        {
            get => _actions;
            set => SetValue(ref _actions, value);
        }

        [DontSerialize]
        public string ActionString => string.Join("\n", Actions.Select(x => x.ToString).ToArray());

        public bool CanBeExecutedManually
        {
            get => _canBeExecutedManually;
            set => SetValue(ref _canBeExecutedManually, value);
        }

        [DontSerialize]
        public int ConditionCount => Conditions.Count;

        public ObservableCollection<Condition> Conditions
        {
            get => _conditions;
            set => SetValue(ref _conditions, value);
        }

        [DontSerialize]
        public string ConditionString => string.Join("\n", Conditions.Select(x => x.ToString).ToArray());

        public bool Enabled
        {
            get => _enabled;
            set => SetValue(ref _enabled, value);
        }

        public bool ExecuteOnNewBeforeMetadata
        {
            get => _executeOnNewBeforeMetadata;
            set => SetValue(ref _executeOnNewBeforeMetadata, value);
        }

        [DontSerialize]
        public int FalseActionCount => FalseActions.Count;

        public ObservableCollection<Action> FalseActions
        {
            get => _falseActions;
            set => SetValue(ref _falseActions, value);
        }

        [DontSerialize]
        public string FalseActionString => string.Join("\n", FalseActions.Select(x => x.ToString).ToArray());

        public bool IgnoreConditionOnManual
        {
            get => _ignoreConditionOnManual;
            set => SetValue(ref _ignoreConditionOnManual, value);
        }

        public string Name
        {
            get => _name;
            set => SetValue(ref _name, value);
        }

        public int SortNo
        {
            get => _sortNo;
            set => SetValue(ref _sortNo, value);
        }

        public LogicType Type
        {
            get => _type;
            set => SetValue(ref _type, value);
        }

        [DontSerialize]
        public string TypeString => Type.GetEnumDisplayName();

        public bool CheckAndExecute(Game game, bool isManual = false, ImageInfoCache imageInfoCache = null) => Execute(game, (isManual && IgnoreConditionOnManual) || CheckConditions(game, imageInfoCache));

        public bool CheckConditions(Game game, ImageInfoCache imageInfoCache)
        {
            if (Conditions.Count == 0)
            {
                return true;
            }

            switch (Type)
            {
                case LogicType.And:
                    return Conditions.All(x => x.IsTrue(game, imageInfoCache));

                case LogicType.Or:
                    return Conditions.Any(x => x.IsTrue(game, imageInfoCache));

                case LogicType.Nand:
                    return !Conditions.All(x => x.IsTrue(game, imageInfoCache));

                case LogicType.Nor:
                    return !Conditions.Any(x => x.IsTrue(game, imageInfoCache));

                case LogicType.Two:
                    return Conditions.Count(x => x.IsTrue(game, imageInfoCache)) > 1;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private bool Execute(Game game, bool conditionsMet = true)
        {
            return conditionsMet
                ? Actions.OrderBy(x => x.ActionType == ActionType.ClearField ? 1 : 2)
                    .Aggregate(false, (current, action) => current | action.Execute(game))
                : FalseActions.OrderBy(x => x.ActionType == ActionType.ClearField ? 1 : 2)
                    .Aggregate(false, (current, action) => current | action.Execute(game));
        }
    }
}
