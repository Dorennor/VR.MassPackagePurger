/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Reflection;

namespace VR.MassPackagePurger.Common.Localising
{
    /// <summary>
    /// The name of a property or enum value in the user's language: a text of a resource class.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public sealed class LocalisedNameAttribute : Attribute
    {
        public LocalisedNameAttribute(Type resourceType, string resourceName)
        {
            this.ResourceType = resourceType;
            this.ResourceName = resourceName;
        }

        public Type ResourceType { get; }

        public string ResourceName { get; }

        public string GetName()
        {
            var property = this.ResourceType.GetProperty(this.ResourceName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

            return property?.GetValue(null) as string ?? throw new InvalidOperationException($"{this.ResourceType} has no text {this.ResourceName}.");
        }
    }
}
