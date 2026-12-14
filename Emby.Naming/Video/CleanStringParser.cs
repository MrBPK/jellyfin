using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Emby.Naming.Video
{
    /// <summary>
    /// <see href="http://kodi.wiki/view/Advancedsettings.xml#video" />.
    /// </summary>
    public static partial class CleanStringParser
    {
        // A full address, or "www." + one name + one ending. Further dotted words are left alone
        // because in "www.site.com.Movie.Name" they are the title.
        private const string UrlPattern = @"(?:https?://[^\s\]\)\}]+|www\.[a-z0-9-]+\.[a-z]{2,}(?![a-z0-9]))";

        // A bare "name.ending" is only treated as a site inside [] or {}, e.g. [YTS.MX]:
        // anywhere else it cannot be told apart from dotted titles such as "Back.to.the.Future".
        private const string DomainPattern = @"[a-z0-9-]+(?:\.[a-z0-9-]+)*\.[a-z]{2,}";

        private static readonly char[] _leadingSeparators = [' ', '-', '\u2013', '\u2014', '|', ':', '~', '_', ',', '.'];

        private static readonly char[] _trailingSeparators = [' ', '-', '\u2013', '\u2014', '|', ':', '~', '_', ','];

        /// <summary>
        /// Attempts to extract clean name with regular expressions.
        /// </summary>
        /// <param name="name">Name of file.</param>
        /// <param name="expressions">List of regex to parse name and year from.</param>
        /// <param name="newName">Parsing result string.</param>
        /// <returns>True if parsing was successful.</returns>
        public static bool TryClean([NotNullWhen(true)] string? name, IReadOnlyList<Regex> expressions, out string newName)
        {
            if (string.IsNullOrEmpty(name))
            {
                newName = string.Empty;
                return false;
            }

            // Iteratively apply the regexps to clean the string.
            bool cleaned = false;
            for (int i = 0; i < expressions.Count; i++)
            {
                if (TryClean(name, expressions[i], out newName))
                {
                    cleaned = true;
                    name = newName;
                }
            }

            newName = cleaned ? name : string.Empty;
            return cleaned;
        }

        /// <summary>
        /// Removes website addresses and bracketed site tags, such as "www.site.com - " or "[YTS.MX]", from a name.
        /// </summary>
        /// <param name="name">Name of a file or folder, or a title.</param>
        /// <returns>The name without them. The name is returned unchanged when it has none, or when nothing else would be left.</returns>
        public static string StripUrls(string name)
        {
            if (string.IsNullOrEmpty(name) || !UrlRegex().IsMatch(name))
            {
                return name;
            }

            var stripped = string.Join(' ', UrlRegex().Replace(name, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .TrimStart(_leadingSeparators)
                .TrimEnd(_trailingSeparators);

            return stripped.Length == 0 ? name : stripped;
        }

        [GeneratedRegex(
            @"[\s\-\u2013\u2014|:~_]*(?:\[\s*(?:" + UrlPattern + "|" + DomainPattern + @")\s*\]|\{\s*(?:" + UrlPattern + "|" + DomainPattern + @")\s*\}|\(\s*" + UrlPattern + @"\s*\)|" + UrlPattern + ")",
            RegexOptions.IgnoreCase)]
        private static partial Regex UrlRegex();

        private static bool TryClean(string name, Regex expression, out string newName)
        {
            var match = expression.Match(name);
            if (match.Success && match.Groups.TryGetValue("cleaned", out var cleaned))
            {
                newName = cleaned.Value.Trim();
                return true;
            }

            newName = string.Empty;
            return false;
        }
    }
}
