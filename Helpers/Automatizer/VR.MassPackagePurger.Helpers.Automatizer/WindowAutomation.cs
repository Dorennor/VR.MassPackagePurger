/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's AutomatedUninstallManager without its White
    adapter, WinForms and static state.
*/

using System.Diagnostics;

using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Processes;

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// Clicks through the windows of an uninstaller until it ends.
    /// </summary>
    internal sealed class WindowAutomation : IDisposable
    {
        private const string NsisRebootNowId = "1203";
        private const string NsisRebootLaterId = "1204";

        private readonly UIA3Automation automation = new();
        private readonly ITextProvider texts;
        private readonly Lock windowsLock = new();
        private readonly HashSet<Window> knownWindows = [];
        private bool hideWindows = true;

        public WindowAutomation(ITextProvider texts)
        {
            this.texts = texts;
        }

        public bool HideWindows
        {
            get
            {
                return this.hideWindows;
            }

            set
            {
                if (this.hideWindows == value)
                    return;

                this.hideWindows = value;
                List<Window> windows;

                lock (this.windowsLock)
                    windows = [.. this.knownWindows];

                this.Place(windows);
            }
        }

        public void Dispose()
        {
            this.automation.Dispose();
        }

        /// <summary>
        /// Starts an NSIS uninstaller and clicks through it.
        /// </summary>
        public void RunNsis(string command, Action<string> report)
        {
            Process? launcher = null;
            Application app;

            try
            {
                launcher = Process.Start(ProgramCommand.Parse(command).ToStartInfo());

                if (launcher is null)
                    throw new IOException(this.texts.Get("Automation_NotStarted"));

                // NSIS copies the uninstaller to the temp folder and runs it from there: this one ends, the copy goes on.
                report(this.texts.Get("Automation_Unpacking"));
                launcher.WaitForExit();
                app = this.AttachToCopy(launcher);
            }
            catch (Exception ex)
            {
                throw new AutomationException(ex, launcher);
            }

            using (app)
                this.Run(app, report);
        }

        /// <summary>
        /// Clicks through a running program until it ends.
        /// </summary>
        public void Run(Application app, Action<string> report)
        {
            var windows = new List<Window>();

            try
            {
                report(string.Format(this.texts.Get("Automation_Attached"), app.Name));
                WaitForApplication(app);
                var seenPopups = new HashSet<string>();

                while (!app.HasExited)
                {
                    report(this.texts.Get("Automation_Searching"));

                    // NSIS shows one window at a time.
                    this.Forget(windows);
                    windows.Clear();
                    windows.AddRange(app.GetAllTopLevelWindows(this.automation));
                    this.Remember(windows);
                    this.Place(windows);

                    if (windows.Count == 0)
                    {
                        Thread.Sleep(1000);

                        continue;
                    }

                    this.RunWindow(app, windows[0], seenPopups, report);
                    WaitForApplication(app);
                }
            }
            catch (Exception ex)
            {
                var process = TryGetProcess(app.ProcessId);

                // Its last window disappears while it is being read: that is the normal end, unless the user stopped it.
                if (ex is not OperationCanceledException && (app.HasExited || process is null || process.HasExited))
                    return;

                // The user has to finish it by hand, so it must be visible.
                foreach (var window in windows)
                    Try(() => UninstallerWindows.Center(window));

                throw new AutomationException(ex, process);
            }
            finally
            {
                this.Forget(windows);
            }
        }

        private static void WaitForApplication(Application app)
        {
            app.WaitWhileBusy();
            Thread.Sleep(100);
        }

        /// <summary>
        /// Up to a minute, a window that is working does not take clicks.
        /// </summary>
        private static void WaitForWindow(Window window)
        {
            for (var tries = 0; tries < 60 && IsOpen(window); tries++)
            {
                if (window.TryGetClickablePoint(out _))
                    break;

                Thread.Sleep(1000);
            }

            Thread.Sleep(100);
        }

        private static bool IsOpen(Window window)
        {
            return window.IsAvailable && window.IsEnabled;
        }

        private Application AttachToCopy(Process launcher)
        {
            var copy = FindCopy(launcher);

            if (copy is null)
                throw new IOException(this.texts.Get("Automation_ProcessNotFound"));

            return Application.Attach(copy);
        }

        /// <summary>
        /// Only what started after the launcher can be its copy. Anything else is another program: its buttons would be
        /// pressed, and it would be ended when the automation fails.
        /// </summary>
        internal static Process? FindCopy(Process launcher)
        {
            if (ProcessTree.GetStartTime(launcher) is not { } startedAt)
                return null;

            var children = ProcessTree.GetChildren(launcher.Id, startedAt);
            var child = children.FirstOrDefault(process => IsNsisCopy(GetName(process))) ?? children.FirstOrDefault();

            if (child is not null)
                return child;

            // The newest copy is most likely ours.
            return Process.GetProcesses()
                .Where(process => IsNsisCopy(GetName(process)) && ProcessTree.GetStartTime(process) >= startedAt)
                .MaxBy(ProcessTree.GetStartTime);
        }

        private static Process? TryGetProcess(int id)
        {
            try
            {
                return Process.GetProcessById(id);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static string GetName(Process process)
        {
            try
            {
                return process.ProcessName;
            }
            catch (InvalidOperationException)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// "Au_", "Bu_", ... in old NSIS versions, "Un_A", "Un_B", ... and "Un" since 3.0.
        /// </summary>
        internal static bool IsNsisCopy(string processName)
        {
            if (processName.Length == 3 && processName.EndsWith("u_", StringComparison.Ordinal))
                return true;

            return processName == "Un" || (processName.Length == 4 && processName.StartsWith("Un_", StringComparison.Ordinal));
        }

        private void RunWindow(Application app, Window window, HashSet<string> seenPopups, Action<string> report)
        {
            report(string.Format(this.texts.Get("Automation_Window"), window.Title));
            WaitForWindow(window);

            while (IsOpen(window))
            {
                this.PressNext(window, report);
                WaitForWindow(window);
                this.CheckPopup(app, window, seenPopups, report);
            }

            report(this.texts.Get("Automation_WindowClosed"));
        }

        /// <summary>
        /// A popup disables the main window, so the next round of <see cref="Run"/> clicks it. The same popup twice means
        /// the uninstaller asks again and again: give up.
        /// </summary>
        private void CheckPopup(Application app, Window window, HashSet<string> seenPopups, Action<string> report)
        {
            var popup = app.GetAllTopLevelWindows(this.automation).FirstOrDefault(other => !other.Equals(window)) ?? window.ModalWindows.FirstOrDefault();

            if (popup is null)
                return;

            var size = popup.BoundingRectangle;
            var names = string.Join(';', popup.FindAllChildren().Select(child => child.Properties.Name.ValueOrDefault));

            if (!seenPopups.Add($"{names}|{popup.Title}|{size.Width}|{size.Height}"))
                throw new InvalidOperationException(this.texts.Get("Automation_PopupAgain"));

            report(string.Format(this.texts.Get("Automation_Popup"), popup.Title));
        }

        private void PressNext(Window window, Action<string> report)
        {
            report(this.texts.Get("Automation_Buttons"));

            var buttons = window
                .FindAllChildren(condition => condition.ByControlType(ControlType.Button))
                .Select(element => new WindowButton(element))
                .ToList();
            var next = ButtonChoice.Pick(buttons);

            if (next is null)
                return;

            this.SelectSafeOptions(window, report);
            report(string.Format(this.texts.Get("Automation_Press"), next.Name));

            // Enter on the focused button: no need to move the user's mouse.
            window.Focus();
            next.Element.Focus();
            Keyboard.Type(VirtualKeyShort.RETURN);
        }

        /// <summary>
        /// "Reboot later" on the last NSIS page, never "Reboot now".
        /// </summary>
        private void SelectSafeOptions(Window window, Action<string> report)
        {
            var options = window
                .FindAllChildren(condition => condition.ByControlType(ControlType.RadioButton))
                .Select(element => element.AsRadioButton())
                .Where(option => option.IsEnabled)
                .ToList();

            var safe = options.Where(option => option.Properties.AutomationId.ValueOrDefault == NsisRebootLaterId).ToList();
            var isRebootNow = options.Any(option => option.Properties.AutomationId.ValueOrDefault == NsisRebootNowId && option.IsChecked);

            if (safe.Count == 0 && isRebootNow)
                safe = [.. options.Where(option => option.Properties.AutomationId.ValueOrDefault != NsisRebootNowId)];

            foreach (var option in safe)
            {
                report(string.Format(this.texts.Get("Automation_Option"), option.Name));
                option.IsChecked = true;
            }
        }

        private void Place(IReadOnlyList<Window> windows)
        {
            foreach (var window in windows)
            {
                if (this.hideWindows)
                    Try(() => UninstallerWindows.Hide(window));
                else
                    Try(() => UninstallerWindows.Center(window));
            }
        }

        private static void Try(Action move)
        {
            try
            {
                move();
            }
            catch (Exception ex)
            {
                // The window closed in the meantime.
                AppLog.For(typeof(WindowAutomation)).LogDebug("A window could not be moved: {Reason}", ex.Message);
            }
        }

        private void Remember(List<Window> windows)
        {
            lock (this.windowsLock)
                this.knownWindows.UnionWith(windows);
        }

        private void Forget(List<Window> windows)
        {
            lock (this.windowsLock)
                this.knownWindows.ExceptWith(windows);
        }
    }
}
