/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's ScriptHelper Tweaks list over ITweakRegistry,
    same keys, values and checks; the "under This PC" folders share one definition. BCU's commented-out OneDrive tweak
    is not carried over (it is in BCU's history).
*/

using Microsoft.Win32;

namespace VR.MassPackagePurger.Helpers.Script
{
    /*  Some scripts are based on https://github.com/W4RH4WK/Debloat-Windows-10/
     *
     * ## Thanks To
     *
     * - [10se1ucgo](https://github.com/10se1ucgo)
     * - [Plumebit](https://github.com/Plumebit)
     * - [aramboi](https://github.com/aramboi)
     * - [maci0](https://github.com/maci0)
     * - [narutards](https://github.com/narutards)
     * - [tumpio](https://github.com/tumpio)
     *
     * ## License
     *
     * "THE BEER-WARE LICENSE" (Revision 42):
     *
     * As long as you retain this notice you can do whatever you want with this
     * stuff. If we meet some day, and you think this stuff is worth it, you can
     * buy us a beer in return.
     *
     * This project is distributed in the hope that it will be useful, but WITHOUT
     * ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or
     * FITNESS FOR A PARTICULAR PURPOSE.
     */

    /// <summary>
    /// The tweaks ScriptHelper.exe knows, in listing order.
    /// </summary>
    public static class BuiltInTweaks
    {
        private const string Microsoft = "Microsoft Corporation";

        private const string StickyKeys = @"Control Panel\Accessibility\StickyKeys";

        private const string KeyboardResponse = @"Control Panel\Accessibility\Keyboard Response";

        private const string ToggleKeys = @"Control Panel\Accessibility\ToggleKeys";

        private const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

        private const string Desktop = @"Control Panel\Desktop";

        private const string Mouse = @"Control Panel\Mouse";

        private const string ThisPcNameSpace = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\";

        private const string ThisPcNameSpace32 = @"SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\";

        private static readonly string[] ContentDeliveryValues =
        [
            "FeatureManagementEnabled",
            "OemPreInstalledAppsEnabled",
            "PreInstalledAppsEnabled",
            "SilentInstalledAppsEnabled",
            "ContentDeliveryAllowed",
            "PreInstalledAppsEverEnabled",
            "SubscribedContentEnabled",
            "SubscribedContent-338388Enabled",
            "SubscribedContent-338389Enabled",
            "SubscribedContent-314559Enabled",
            "SubscribedContent-338387Enabled",
            "SubscribedContent-338393Enabled",
            "SystemPaneSuggestionsEnabled",
        ];

        /// <summary>
        /// A new list of every tweak.
        /// </summary>
        public static IReadOnlyList<Tweak> Create()
        {
            return
            [
                new Tweak(
                    "Tweak-EasyAccessKeyboardShortcuts",
                    "Easy Access Keyboard Shortcuts",
                    Microsoft,
                    registry => Text(registry, StickyKeys, "Flags") != "506"
                        || Text(registry, KeyboardResponse, "Flags") != "122"
                        || Text(registry, ToggleKeys, "Flags") != "58",
                    (registry, _) =>
                    {
                        registry.SetValue(RegistryHive.CurrentUser, StickyKeys, "Flags", "506", RegistryValueKind.String);
                        registry.SetValue(RegistryHive.CurrentUser, KeyboardResponse, "Flags", "122", RegistryValueKind.String);
                        registry.SetValue(RegistryHive.CurrentUser, ToggleKeys, "Flags", "58", RegistryValueKind.String);
                    }),
                new Tweak(
                    "Tweak-SubscribedContentAutoInstallSuggestedApps",
                    "Subscribed content (Auto-install suggested apps)",
                    Microsoft,
                    registry =>
                    {
                        // Without ContentDeliveryManager the OS likely doesn't have it; a missing value means on, 0 is off.
                        return registry.KeyExists(RegistryHive.CurrentUser, ContentDelivery)
                            && registry.GetValue(RegistryHive.CurrentUser, ContentDelivery, "SubscribedContentEnabled", 1)?.ToString() != "0";
                    },
                    (registry, output) =>
                    {
                        output.WriteLine("Disabling automatic downloading and installing of subscribed content");

                        if (registry.KeyExists(RegistryHive.CurrentUser, ContentDelivery))
                        {
                            foreach (var name in ContentDeliveryValues)
                                registry.SetValue(RegistryHive.CurrentUser, ContentDelivery, name, 0, RegistryValueKind.DWord);
                        }

                        registry.SetValue(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 2, RegistryValueKind.DWord);
                        registry.SetValue(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1, RegistryValueKind.DWord);
                    }),
                new Tweak(
                    "Tweak-DecreasedWallpaperQualityHighCompression",
                    "Decreased Wallpaper quality (high compression)",
                    Microsoft,
                    registry => registry.KeyExists(RegistryHive.CurrentUser, Desktop)
                        && (int)registry.GetValue(RegistryHive.CurrentUser, Desktop, "JPEGImportQuality", 0)! < 100,
                    (registry, _) => registry.SetValue(RegistryHive.CurrentUser, Desktop, "JPEGImportQuality", 100, RegistryValueKind.DWord)),
                new Tweak(
                    "Tweak-MouseAcceleration",
                    "Mouse Acceleration",
                    Microsoft,
                    registry => registry.GetValue(RegistryHive.CurrentUser, Mouse, "MouseSpeed", "0")?.ToString() == "1",
                    (registry, output) =>
                    {
                        if (!registry.KeyExists(RegistryHive.CurrentUser, Mouse))
                            return;

                        // The SmoothMouse curves depend on display dpi and refresh rate and only matter with acceleration on.
                        output.WriteLine("Disabling mouse acceleration");
                        registry.SetValue(RegistryHive.CurrentUser, Mouse, "MouseSensitivity", "10", RegistryValueKind.String);
                        registry.SetValue(RegistryHive.CurrentUser, Mouse, "MouseSpeed", "0", RegistryValueKind.String);
                        registry.SetValue(RegistryHive.CurrentUser, Mouse, "MouseThreshold1", "0", RegistryValueKind.String);
                        registry.SetValue(RegistryHive.CurrentUser, Mouse, "MouseThreshold2", "0", RegistryValueKind.String);
                    }),
                ThisPcFolder("Desktop", "{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}"),
                ThisPcFolder("Documents", "{A8CDFF1C-4878-43be-B5FD-F8091C1C60D0}", "{d3162b92-9365-467a-956b-92703aca08af}"),
                ThisPcFolder("Downloads", "{374DE290-123F-4565-9164-39C4925E467B}", "{088e3905-0323-4b02-9826-5d99428e115f}"),
                ThisPcFolder("Music", "{1CF1260C-4DD0-4ebb-811F-33C572699FDE}", "{3dfdf296-dbec-4fb4-81d1-6a3438bcf4de}"),
                ThisPcFolder("Pictures", "{3ADD1653-EB32-4cb0-BBD7-DFA0ABB5ACCA}", "{24ad3ad4-a569-4530-98e1-ab02f9417aa8}"),
                ThisPcFolder("Videos", "{A0953C92-50DC-43bf-BE83-3742FED03C9C}", "{f86fa3ab-70d2-4fc7-9c99-fcbf05467f3a}"),
                ThisPcFolder("3D Objects", "{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}"),
            ];
        }

        private static string? Text(ITweakRegistry registry, string keyPath, string name)
        {
            return registry.GetValue(RegistryHive.CurrentUser, keyPath, name, null)?.ToString();
        }

        /// <summary>
        /// A folder shown under This PC: present while its first namespace key exists; removing deletes every key, 64-bit
        /// view first, then the 32-bit one.
        /// </summary>
        private static Tweak ThisPcFolder(string folder, params string[] keys)
        {
            return new Tweak(
                "Tweak-Showing" + folder.Replace(" ", string.Empty, StringComparison.Ordinal) + "UnderThisPC",
                $"Showing {folder} under This PC",
                Microsoft,
                registry => registry.KeyExists(RegistryHive.LocalMachine, ThisPcNameSpace + keys[0]),
                (registry, _) =>
                {
                    foreach (var key in keys)
                        registry.DeleteKey(RegistryHive.LocalMachine, ThisPcNameSpace + key);

                    foreach (var key in keys)
                        registry.DeleteKey(RegistryHive.LocalMachine, ThisPcNameSpace32 + key);
                });
        }
    }
}