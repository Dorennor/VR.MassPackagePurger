/*
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): unused members deleted.
*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Klocman.Tools
{
    /// <summary>
    /// Algorithm by Siderite
    /// https://siderite.blogspot.com/2014/11/super-fast-and-accurate-string-distance.html#at2217133354
    /// </summary>
    public class Sift4
    {
        private readonly Options _options;

        public Sift4(Options options)
        {
            if (options == null) options = new Options();
            if (options.Tokenizer == null)
            {
                options.Tokenizer = s => s == null
                    ? Array.Empty<string>()
                    : s.ToCharArray().Select(c => c.ToString()).ToArray();
            }
            if (options.TokenMatcher == null)
            {
                options.TokenMatcher = (t1, t2) => t1 == t2;
            }
            if (options.MatchingEvaluator == null)
            {
                options.MatchingEvaluator = (t1, t2) => 1;
            }
            if (options.LocalLengthEvaluator == null)
            {
                options.LocalLengthEvaluator = l => l;
            }
            if (options.TranspositionCostEvaluator == null)
            {
                options.TranspositionCostEvaluator = (c1, c2) => 1;
            }
            if (options.TranspositionsEvaluator == null)
            {
                options.TranspositionsEvaluator = (l, t) => l - t;
            }
            _options = options;
        }

        /// <summary>
        /// Standard Sift algorithm, using strings and taking only maxOffset as a parameter
        /// </summary>
        /// <param name="s1"></param>
        /// <param name="s2"></param>
        /// <param name="maxOffset"></param>
        /// <returns></returns>
        public static int SimplestDistance(string s1, string s2, int maxOffset)
        {
            var l1 = s1 == null ? 0 : s1.Length;
            var l2 = s2 == null ? 0 : s2.Length;

            if (l1 == 0) return l2;
            if (l2 == 0) return l1;

            var c1 = 0;  //cursor for string 1
            var c2 = 0;  //cursor for string 2
            var lcss = 0;  //largest common subsequence
            var localCs = 0; //local common substring

            while ((c1 < l1) && (c2 < l2))
            {
                if (s1![c1] == s2![c2])
                {
                    localCs++;
                }
                else
                {
                    lcss += localCs;
                    localCs = 0;
                    if (c1 != c2)
                    {
                        c1 = c2 = Math.Max(c1, c2);
                    }
                    //if matching tokens are found, remove 1 from both cursors (they get incremented at the end of the loop)
                    //so that we can have only one code block handling matches
                    for (var i = 0; i < maxOffset && (c1 + i < l1 && c2 + i < l2); i++)
                    {
                        if ((c1 + i < l1) && s1[c1 + i] == s2[c2])
                        {
                            c1 += i - 1;
                            c2--;
                            break;
                        }
                        if ((c2 + i < l2) && s1[c1] == s2[c2 + i])
                        {
                            c1--;
                            c2 += i - 1;
                            break;
                        }
                    }
                }
                c1++;
                c2++;
            }
            lcss += localCs;
            return Math.Max(l1, l2) - lcss;
        }

        public class Options
        {
            /// <summary>
            /// The function that turns strings into a list of tokens (also strings)
            /// </summary>
            public Func<string, string[]> Tokenizer { get; set; }

            /// <summary>
            /// The function that determines if two tokens are matching (similar to characters being the same in the simple algorithm)
            /// </summary>
            public Func<string, string, bool> TokenMatcher { get; set; }

            /// <summary>
            /// The function that determines the value of a match of two tokens (the equivalent of adding 1 to the lcss when two characters match)
            /// This assumes that the TokenMatcher function is a lot less expensive than this evaluator. If that is not the case,
            /// you can optimize the speed of the algorithm by using only the matching evaluator and then calculating if two tokens match on the returned value.
            /// </summary>
            public Func<string, string, double> MatchingEvaluator { get; set; }

            /// <summary>
            /// Determines if the local value (computed on subsequent matched tokens) must be modified.
            /// In case one wants to reward longer matched substrings, for example, this is what you need to change.
            /// </summary>
            public Func<double, double> LocalLengthEvaluator { get; set; }

            /// <summary>
            /// The function determining the cost of an individual transposition, based on its counter positions.
            /// </summary>
            public Func<int, int, double> TranspositionCostEvaluator { get; set; }

            /// <summary>
            /// The function determining how the cost of transpositions affects the final result
            /// Change it if it doesn't suit you.
            /// </summary>
            public Func<double, double, double> TranspositionsEvaluator { get; set; }
        }
    }
}