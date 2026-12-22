/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the WUA uninstall result BCU's WinUpdateHelper
    checked (ResultCode, HResult) as a record.
*/

namespace VR.MassPackagePurger.Helpers.WindowsUpdate
{
    /// <summary>
    /// What the Windows Update Agent answered to an uninstall.
    /// </summary>
    /// <param name="ResultCode">WUA OperationResultCode: 0 not started, 1 in progress, 2 succeeded, 3 succeeded with
    /// errors, 4 failed, 5 aborted.</param>
    /// <param name="HResult">The error code when it failed.</param>
    public sealed record UninstallOutcome(int ResultCode, int HResult);
}