/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Reflection;

using VR.MassPackagePurger.Common.Properties;

namespace VR.MassPackagePurger.Common.Localising
{
    public static class LocalisedNames
    {
        public static string GetLocalisedName(this MemberInfo member)
        {
            return member.GetCustomAttribute<LocalisedNameAttribute>()?.GetName() ?? member.Name;
        }

        /// <summary>
        /// Several flags are listed one after another.
        /// </summary>
        public static string GetLocalisedName(this Enum value)
        {
            var type = value.GetType();

            if (type.GetField(value.ToString()) is { } field)
                return field.GetLocalisedName();

            if (!type.IsDefined(typeof(FlagsAttribute)))
                return value.ToString();

            var names = value.ToString().Split(", ").Select(name => type.GetField(name)?.GetLocalisedName() ?? name);

            return string.Join(", ", names.Order());
        }

        public static string ToYesNo(this bool value)
        {
            if (value)
                return Localisation.Yes;

            return Localisation.No;
        }
    }
}
