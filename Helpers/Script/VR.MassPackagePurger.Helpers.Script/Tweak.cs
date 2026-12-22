/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's ScriptHelper Tweaks.TweakEntry, with a fixed
    id instead of one computed from the name (same values, pinned by a test) and the registry passed in. The unused
    SystemIcon (the core always shows a shield) is gone.
*/

namespace VR.MassPackagePurger.Helpers.Script
{
    /// <summary>
    /// A Windows setting that shows up as a removable entry; "uninstalling" it changes the setting back.
    /// </summary>
    public sealed class Tweak
    {
        /// <summary>
        /// A tweak.
        /// </summary>
        public Tweak(string id, string displayName, string publisher, Func<ITweakRegistry, bool> isPresent, Action<ITweakRegistry, TextWriter> remove)
        {
            this.Id = id;
            this.DisplayName = displayName;
            this.Publisher = publisher;
            this.IsPresent = isPresent;
            this.Remove = remove;
        }

        /// <summary>
        /// The id the core rates it by and uninstalls it with (Tweak-NameInPascalCase).
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Name in the app list.
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// Publisher in the app list.
        /// </summary>
        public string Publisher { get; }

        /// <summary>
        /// Whether the setting is on (so the entry is listed).
        /// </summary>
        public Func<ITweakRegistry, bool> IsPresent { get; }

        /// <summary>
        /// Turns the setting off.
        /// </summary>
        public Action<ITweakRegistry, TextWriter> Remove { get; }
    }
}