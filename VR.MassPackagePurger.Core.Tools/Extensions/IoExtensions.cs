/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): unused members deleted.
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Klocman.Extensions
{
    public static class IoExtensions
    {
        public static string GetNameWithoutExtension(this FileSystemInfo obj)
        {
            return Path.GetFileNameWithoutExtension(obj.Name);
        }
    }
}