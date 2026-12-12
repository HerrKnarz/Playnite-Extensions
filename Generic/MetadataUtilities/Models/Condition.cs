using KNARZhelper;
using KNARZhelper.MetadataCommon.DatabaseObjectTypes;
using KNARZhelper.MetadataCommon.Enum;
using MetadataUtilities.Enums;
using Playnite.SDK;
using Playnite.SDK.Data;
using Playnite.SDK.Models;
using System;
using System.Drawing;
using System.Linq;

namespace MetadataUtilities.Models
{
    public class Condition : MetadataObject
    {
        private ComparatorType _comparator = ComparatorType.Contains;

        private ConditionPropertyType _conditionPropertyType = ConditionPropertyType.Value;

        private DateTime? _dateValue;
        private int? _intValue;
        private string _stringValue;
        private ulong? _ulongValue;

        public Condition(FieldType type, string name = default) : base(type, name)
        {
        }

        public ComparatorType Comparator
        {
            get => _comparator;
            set => SetValue(ref _comparator, value);
        }

        public ConditionPropertyType ConditionPropertyType
        {
            get => _conditionPropertyType;
            set => SetValue(ref _conditionPropertyType, value);
        }

        public DateTime? DateValue
        {
            get => _dateValue;
            set => SetValue(ref _dateValue, value);
        }

        public int? IntValue
        {
            get => _intValue;
            set => SetValue(ref _intValue, value);
        }

        public string StringValue
        {
            get => _stringValue;
            set => SetValue(ref _stringValue, value);
        }

        [DontSerialize]
        public new string ToString
        {
            get
            {
                if (Comparator == ComparatorType.GameIsNew)
                {
                    return ResourceProvider.GetString("LOCMetadataUtilitiesGameIsNew");
                }

                if (Comparator == ComparatorType.IsEmpty || Comparator == ComparatorType.IsNotEmpty)
                {
                    return GetDisplayString();
                }

                switch (TypeManager.ValueType)
                {
                    case ItemValueType.Boolean:
                        return GetDisplayString();

                    case ItemValueType.Integer:
                        return $"{GetDisplayString()} {IntValue}";

                    case ItemValueType.Date:
                        return $"{GetDisplayString()} {DateValue?.ToString("yyyy-MM-dd")}";

                    case ItemValueType.String:
                        return $"{GetDisplayString()} {StringValue}";

                    case ItemValueType.Ulong:
                        return $"{GetDisplayString()} {UlongValue}";

                    case ItemValueType.Media:
                        if (ConditionPropertyType.IsOneOf(ConditionPropertyType.Extension, ConditionPropertyType.AspectRatio))
                        {
                            return $"{GetDisplayString()} {StringValue}";
                        }

                        return Comparator.IsOneOf(ComparatorType.IsBiggerThan, ComparatorType.IsSmallerThan, ComparatorType.Equals)
                            ? $"{GetDisplayString()} {IntValue} {(ConditionPropertyType == ConditionPropertyType.FileSize ? "KB" : "px")}"
                            : $"{GetDisplayString()} {Name}";

                    case ItemValueType.ItemList:
                    case ItemValueType.None:
                    default:
                        return $"{GetDisplayString()} {Name}";
                }
            }
        }

        public ulong? UlongValue
        {
            get => _ulongValue;
            set => SetValue(ref _ulongValue, value);
        }

        public bool IsTrue(Game game, ImageInfoCache imageInfoCache)
        {
            var result = false;

            var logMessagePrefix = $"Condition {ToString.PadRight(50, '=').Substring(0, 50)} for game {game.Name.PadRight(50, '=').Substring(0, 50)}==> ";

            Log.Debug(ControlCenter.Instance.Settings.WriteDebugLog, logMessagePrefix + "checking...");
            try
            {
                if (Comparator == ComparatorType.GameIsNew)
                {
                    return ControlCenter.Instance.NewGames.Contains(game.Id);
                }

                switch (TypeManager.ValueType)
                {
                    case ItemValueType.Boolean:
                        result = IsTrueBool(game);
                        break;

                    case ItemValueType.Integer:
                        result = IsTrueInt(game);
                        break;

                    case ItemValueType.Date:
                        result = IsTrueDate(game);
                        break;

                    case ItemValueType.String:
                        result = IsTrueString(game);
                        break;

                    case ItemValueType.Ulong:
                        result = IsTrueUlong(game);
                        break;

                    case ItemValueType.Media:
                        result = IsTrueMedia(game, imageInfoCache);
                        break;

                    case ItemValueType.ItemList:
                        result = IsTrueItemList(game);
                        break;

                    case ItemValueType.LinkList:
                        result = IsTrueLinkList(game);
                        break;

                    case ItemValueType.None:
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, logMessagePrefix + "error!");
                return false;
            }
            finally
            {
                Log.Debug(ControlCenter.Instance.Settings.WriteDebugLog, logMessagePrefix + $"result => {result.ToString().ToUpper()}");
            }

            return result;
        }

        private string GetDisplayString() => (ConditionPropertyType != ConditionPropertyType.Value
            ? $"{TypeLabel} {ConditionPropertyType.GetEnumDisplayNameWithType()}"
            : TypeLabelInGame) + " " + Comparator.GetEnumDisplayName();

        private bool IsTrueBool(Game game)
        {
            if (!(TypeManager is IValueType boolType))
            {
                return false;
            }

            switch (Comparator)
            {
                case ComparatorType.Contains:
                case ComparatorType.Equals:
                case ComparatorType.IsNotEmpty:
                    return boolType.GameContainsValue(game, true);

                case ComparatorType.DoesNotContain:
                case ComparatorType.DoesntEqual:
                case ComparatorType.IsEmpty:
                    return !boolType.GameContainsValue(game, true);

                default:
                    return false;
            }
        }

        private bool IsTrueDate(Game game)
        {
            if (!(TypeManager is INumberType intType))
            {
                return false;
            }

            switch (Comparator)
            {
                case ComparatorType.IsBiggerThan:
                    return intType.IsBiggerThan(game, DateValue);

                case ComparatorType.IsSmallerThan:
                    return intType.IsSmallerThan(game, DateValue);

                case ComparatorType.Contains:
                case ComparatorType.Equals:
                    return TypeManager is IValueType equalType && equalType.GameContainsValue(game, DateValue);

                case ComparatorType.DoesNotContain:
                case ComparatorType.DoesntEqual:
                    return !(TypeManager is IValueType notEqualType && notEqualType.GameContainsValue(game, DateValue));

                case ComparatorType.IsEmpty:
                    return TypeManager is IClearAbleType emptyType && emptyType.FieldInGameIsEmpty(game);

                case ComparatorType.IsNotEmpty:
                    return TypeManager is IClearAbleType notEmptyType && !notEmptyType.FieldInGameIsEmpty(game);

                default:
                    return false;
            }
        }

        private bool IsTrueInt(Game game)
        {
            if (!(TypeManager is INumberType intType))
            {
                return false;
            }

            switch (Comparator)
            {
                case ComparatorType.IsBiggerThan:
                    return intType.IsBiggerThan(game, IntValue);

                case ComparatorType.IsSmallerThan:
                    return intType.IsSmallerThan(game, IntValue);

                case ComparatorType.Contains:
                case ComparatorType.Equals:
                    return TypeManager is IValueType equalType && equalType.GameContainsValue(game, IntValue);

                case ComparatorType.DoesNotContain:
                case ComparatorType.DoesntEqual:
                    return !(TypeManager is IValueType notEqualType && notEqualType.GameContainsValue(game, IntValue));

                case ComparatorType.IsEmpty:
                    return TypeManager is IClearAbleType emptyType && emptyType.FieldInGameIsEmpty(game);

                case ComparatorType.IsNotEmpty:
                    return TypeManager is IClearAbleType notEmptyType && !notEmptyType.FieldInGameIsEmpty(game);

                default:
                    return false;
            }
        }

        private bool IsTrueItemList(Game game)
        {
            if (!(TypeManager is IValueType))
            {
                return false;
            }

            switch (Comparator)
            {
                case ComparatorType.Contains:
                case ComparatorType.Equals:
                    return ExistsInGame(game);

                case ComparatorType.DoesNotContain:
                case ComparatorType.DoesntEqual:
                    return !ExistsInGame(game);

                case ComparatorType.IsEmpty:
                    return TypeManager is IClearAbleType emptyType && emptyType.FieldInGameIsEmpty(game);

                case ComparatorType.IsNotEmpty:
                    return TypeManager is IClearAbleType notEmptyType && !notEmptyType.FieldInGameIsEmpty(game);

                default:
                    return false;
            }
        }

        private bool IsTrueLinkList(Game game)
        {
            switch (Comparator)
            {
                case ComparatorType.IsEmpty:
                    return TypeManager is IClearAbleType emptyType && emptyType.FieldInGameIsEmpty(game);

                case ComparatorType.IsNotEmpty:
                    return TypeManager is IClearAbleType notEmptyType && !notEmptyType.FieldInGameIsEmpty(game);

                default:
                    return false;
            }
        }

        private bool IsTrueMedia(Game game, ImageInfoCache imageInfoCache)
        {
            if (!(TypeManager is IImageType imageType))
            {
                return false;
            }

            if (!imageInfoCache.ContainsKey(TypeManager.Type))
            {
                imageInfoCache.Add(TypeManager.Type, new ImageInfo(imageType.GetFile(game)));
            }

            var isIntValue = ConditionPropertyType.IsOneOf(ConditionPropertyType.FileSize, ConditionPropertyType.Width, ConditionPropertyType.Height);
            var isStringValue = ConditionPropertyType.IsOneOf(ConditionPropertyType.Extension, ConditionPropertyType.AspectRatio);

            var intValueToCompare = 0;
            var stringValueToCompare = string.Empty;
            var aspectRatioToCompare = 0.0;
            var aspectRatioCondition = 0.0;

            if (isIntValue && !(TypeManager is IClearAbleType emptyType && emptyType.FieldInGameIsEmpty(game)) && imageInfoCache[TypeManager.Type].Exists)
            {
                switch (ConditionPropertyType)
                {
                    case ConditionPropertyType.FileSize:
                        if (imageInfoCache[TypeManager.Type].FileSize == 0)
                        {
                            imageInfoCache[TypeManager.Type].FileSize = imageType.GetFileSizeInBytes(game) / 1024;
                        }

                        intValueToCompare = imageInfoCache[TypeManager.Type].FileSize;
                        break;

                    case ConditionPropertyType.Width:
                        if (imageInfoCache[TypeManager.Type].ImageSize == Size.Empty)
                        {
                            imageInfoCache[TypeManager.Type].ImageSize = imageType.GetImageSize(game);
                        }

                        intValueToCompare = imageInfoCache[TypeManager.Type].ImageSize.Width;
                        break;

                    case ConditionPropertyType.Height:
                        if (imageInfoCache[TypeManager.Type].ImageSize == Size.Empty)
                        {
                            imageInfoCache[TypeManager.Type].ImageSize = imageType.GetImageSize(game);
                        }

                        intValueToCompare = imageInfoCache[TypeManager.Type].ImageSize.Height;
                        break;

                    default:
                        return false;
                }
            }

            if (isStringValue && imageInfoCache[TypeManager.Type].Exists)
            {
                if (ConditionPropertyType == ConditionPropertyType.AspectRatio)
                {
                    if (imageInfoCache[TypeManager.Type].ImageSize == Size.Empty)
                    {
                        imageInfoCache[TypeManager.Type].ImageSize = imageType.GetImageSize(game);
                    }

                    aspectRatioCondition = StringValue.Split(':').Select(double.Parse).Aggregate((x, y) => x / y);

                    var imageSize = imageInfoCache[TypeManager.Type].ImageSize;

                    aspectRatioToCompare = imageSize.Width / (double)imageSize.Height;
                }
                else if (ConditionPropertyType == ConditionPropertyType.Extension)
                {
                    if (imageInfoCache[TypeManager.Type].Extension == string.Empty)
                    {
                        imageInfoCache[TypeManager.Type].Extension = imageType.GetExtension(game);
                    }

                    stringValueToCompare = imageInfoCache[TypeManager.Type].Extension;
                }
            }

            switch (Comparator)
            {
                case ComparatorType.IsBiggerThan:
                    if (ConditionPropertyType == ConditionPropertyType.AspectRatio)
                    {
                        return aspectRatioToCompare > aspectRatioCondition;
                    }

                    return isIntValue && intValueToCompare > IntValue;

                case ComparatorType.IsSmallerThan:
                    if (ConditionPropertyType == ConditionPropertyType.AspectRatio)
                    {
                        return aspectRatioToCompare < aspectRatioCondition;
                    }

                    return isIntValue && intValueToCompare < IntValue;

                case ComparatorType.Contains:
                case ComparatorType.Equals:
                    if (ConditionPropertyType == ConditionPropertyType.AspectRatio)
                    {
                        return aspectRatioToCompare > aspectRatioCondition * 0.99 && aspectRatioToCompare < aspectRatioCondition * 1.01;
                    }

                    if (isIntValue)
                    {
                        return intValueToCompare == IntValue;
                    }

                    if (isStringValue)
                    {
                        return stringValueToCompare.Equals(StringValue, StringComparison.OrdinalIgnoreCase);
                    }

                    return false;

                case ComparatorType.DoesNotContain:
                case ComparatorType.DoesntEqual:
                    if (ConditionPropertyType == ConditionPropertyType.AspectRatio)
                    {
                        return aspectRatioToCompare < aspectRatioCondition * 0.99 || aspectRatioToCompare > aspectRatioCondition * 1.01;
                    }

                    if (isIntValue)
                    {
                        return intValueToCompare != IntValue;
                    }

                    if (isStringValue)
                    {
                        return !stringValueToCompare.Equals(StringValue, StringComparison.OrdinalIgnoreCase);
                    }

                    return false;

                case ComparatorType.IsEmpty:
                    return TypeManager is IClearAbleType isEmptyType && isEmptyType.FieldInGameIsEmpty(game);

                case ComparatorType.IsNotEmpty:
                    return TypeManager is IClearAbleType isNotEmptyType && !isNotEmptyType.FieldInGameIsEmpty(game);

                default:
                    return false;
            }
        }

        private bool IsTrueString(Game game)
        {
            if (!(TypeManager is IValueType stringType))
            {
                return false;
            }

            //TODO: maybe allow is Smaller and Bigger for string fields
            switch (Comparator)
            {
                case ComparatorType.Contains:
                    return stringType.GameContainsValue(game, StringValue);

                case ComparatorType.Equals:
                    return TypeManager is BaseStringType equalsType && equalsType.GetValue(game).Equals(StringValue, StringComparison.OrdinalIgnoreCase);

                case ComparatorType.DoesNotContain:
                    return !stringType.GameContainsValue(game, StringValue);

                case ComparatorType.DoesntEqual:
                    return TypeManager is BaseStringType doesntEqualType && !doesntEqualType.GetValue(game).Equals(StringValue, StringComparison.OrdinalIgnoreCase);

                case ComparatorType.IsEmpty:
                    return TypeManager is IClearAbleType emptyType && emptyType.FieldInGameIsEmpty(game);

                case ComparatorType.IsNotEmpty:
                    return TypeManager is IClearAbleType notEmptyType && !notEmptyType.FieldInGameIsEmpty(game);

                default:
                    return false;
            }
        }

        private bool IsTrueUlong(Game game)
        {
            if (!(TypeManager is INumberType ulongType))
            {
                return false;
            }

            switch (Comparator)
            {
                case ComparatorType.IsBiggerThan:
                    return ulongType.IsBiggerThan(game, UlongValue);

                case ComparatorType.IsSmallerThan:
                    return ulongType.IsSmallerThan(game, UlongValue);

                case ComparatorType.Contains:
                case ComparatorType.Equals:
                    return TypeManager is IValueType equalType && equalType.GameContainsValue(game, UlongValue);

                case ComparatorType.DoesNotContain:
                case ComparatorType.DoesntEqual:
                    return !(TypeManager is IValueType notEqualType && notEqualType.GameContainsValue(game, UlongValue));

                case ComparatorType.IsEmpty:
                    return TypeManager is IClearAbleType emptyType && emptyType.FieldInGameIsEmpty(game);

                case ComparatorType.IsNotEmpty:
                    return TypeManager is IClearAbleType notEmptyType && !notEmptyType.FieldInGameIsEmpty(game);

                default:
                    return false;
            }
        }
    }
}
