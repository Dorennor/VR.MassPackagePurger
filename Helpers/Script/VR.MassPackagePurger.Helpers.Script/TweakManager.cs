/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's ScriptHelper uninstall
    command over ITweakRegistry with output to a TextWriter.
*/

namespace VR.MassPackagePurger.Helpers.Script
{
    /// <summary>
    /// Turns a tweak off.
    /// </summary>
    public sealed class TweakManager
    {
        private readonly ITweakRegistry registry;

        private readonly TextWriter output;

        private readonly IReadOnlyList<Tweak> tweaks;

        /// <summary>
        /// A manager for <paramref name="tweaks"/> over <paramref name="registry"/>, reporting to <paramref name="output"/>.
        /// </summary>
        public TweakManager(ITweakRegistry registry, TextWriter output, IReadOnlyList<Tweak> tweaks)
        {
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(tweaks);

            this.registry = registry;
            this.output = output;
            this.tweaks = tweaks;
        }

        /// <summary>
        /// Turns off the tweak with this id (case-sensitive, as in BCU).
        /// </summary>
        /// <exception cref="ArgumentException">No tweak has this id.</exception>
        public void Uninstall(string id)
        {
            ArgumentNullException.ThrowIfNull(id);

            this.output.WriteLine("Uninstalling " + id);

            var tweak = this.tweaks.FirstOrDefault(candidate => candidate.Id == id)
                ?? throw new ArgumentException("Could not find a tweak with this name to uninstall");

            tweak.Remove(this.registry, this.output);
        }
    }
}
