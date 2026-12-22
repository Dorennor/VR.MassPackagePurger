/*
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): a plain Exception; the app model, its texts and helpers come from VR.MassPackagePurger.Apps.
*/

using System;


namespace UninstallTools.Uninstaller;

/// <summary>
/// Thrown when there are no usable ways of uninstalling an application entry.
/// </summary>
/// <inheritdoc />
public sealed class NoWayToUninstallException() : Exception(Localisation.UninstallError_Nowaytouninstall);