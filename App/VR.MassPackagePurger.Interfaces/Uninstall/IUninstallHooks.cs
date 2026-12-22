namespace VR.MassPackagePurger.Interfaces.Uninstall
{
    /// <summary>
    /// What runs around an uninstall batch: system restore point, the user's external commands, keeping the PC awake.
    /// </summary>
    public interface IUninstallHooks
    {
        /// <summary>
        /// Starts a restore point (finished by <see cref="EndRestorePoint"/>). Returns null on success, else the reason.
        /// </summary>
        Task<string?> BeginRestorePointAsync(int appCount);

        void EndRestorePoint();

        /// <summary>
        /// Runs each line as a command and waits for it. Returns one message per line that failed.
        /// </summary>
        Task<IReadOnlyList<string>> RunCommandsAsync(string commands);

        /// <summary>
        /// Keeps the PC from sleeping until the result is disposed.
        /// </summary>
        IDisposable KeepAwake();
    }
}