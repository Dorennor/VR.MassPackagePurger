/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the KeyValuePair of BCU's
    Misc.SeparateArgsFromCommand as a named type.
*/

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// A command line split into the program and its arguments.
    /// </summary>
    /// <param name="FileName">The program, without quotes.</param>
    /// <param name="Arguments">The rest, empty when there is none.</param>
    public sealed record SplitCommand(string FileName, string Arguments);
}