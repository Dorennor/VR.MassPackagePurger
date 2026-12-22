/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details
{
    /// <summary>
    /// Finds one kind of detail about an app.
    /// </summary>
    internal interface IAppDetail
    {
        /// <summary>
        /// The detail is missing and what it is found with is known. Must be quick: asked again after every other detail.
        /// </summary>
        bool IsNeeded(AppEntry app);

        void Add(AppEntry app);
    }
}
