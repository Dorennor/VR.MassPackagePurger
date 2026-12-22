/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's button rules apart from UI Automation, so tests
    can check them.
*/

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// Which button of an uninstaller window goes on with the uninstall.
    /// </summary>
    internal static class ButtonChoice
    {
        private const string NsisForwardId = "1";
        private const string NsisCancelId = "2";
        private const string NsisYesId = "6";
        private const string NsisNoId = "7";

        private static readonly string[] GoodIds = [NsisForwardId, NsisYesId];
        private static readonly string[] CancelIds = [NsisCancelId];
        private static readonly string[] BadIds = [NsisNoId];
        private static readonly string[] TitleBarIds = ["Minimize", "Maximize", "Close"];

        /// <summary>
        /// Null: nothing safe to press now (the window is still working, or the choice is unclear).
        /// </summary>
        public static T? Pick<T>(IReadOnlyList<T> all)
            where T : class, IButtonInfo
        {
            var buttons = all.Where(button => button.IsEnabled && !TitleBarIds.Contains(button.Id)).ToList();
            var named = ByName(buttons, ButtonWords.Good).Concat(ByName(buttons, ButtonWords.Bad)).ToList();
            var cancel = ByName(buttons, ButtonWords.Cancel).Concat(ById(buttons, CancelIds).Except(named)).ToList();
            buttons.RemoveAll(cancel.Contains);

            var usable = buttons;

            if (buttons.Count > 1)
                usable = [.. buttons.Except(ById(buttons, BadIds)).Except(ByName(buttons, ButtonWords.Bad))];

            var next = ByName(usable, ButtonWords.Good).Concat(ById(usable, GoodIds)).FirstOrDefault();

            if (next is not null)
                return next;

            // A single button besides cancel ones must be the way on, unless something is still disabled (busy page).
            if (usable.Count == 1 && cancel.Count > 0 && all.All(button => button.IsEnabled))
                return usable[0];

            return null;
        }

        private static IEnumerable<T> ByName<T>(IReadOnlyList<T> buttons, string[] names)
            where T : class, IButtonInfo
        {
            return names
                .Select(name => buttons.FirstOrDefault(button => button.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase)))
                .OfType<T>();
        }

        private static IEnumerable<T> ById<T>(IReadOnlyList<T> buttons, string[] ids)
            where T : class, IButtonInfo
        {
            return ids.Select(id => buttons.FirstOrDefault(button => button.Id == id)).OfType<T>();
        }
    }
}
