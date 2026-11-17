using System;
using System.Text.RegularExpressions;

namespace Louis.CustomPackages.CommandLineInterface.Core {
    public static class CommandPrivacy {
        // Inspect without tokenizing: malformed quotes/arguments must also
        // be excluded from history. Detect nested commands conservatively.
        public static bool IsSensitive(string input, ICommandRegistry registry) {
            if (string.IsNullOrEmpty(input) || registry == null) return false;
            foreach (var entry in registry.Schemas) {
                if (!entry.Value.SensitiveArguments) continue;
                if (Regex.IsMatch(input,
                    @"(?<![A-Za-z0-9_])" + Regex.Escape(entry.Key) +
                    @"(?![A-Za-z0-9_])", RegexOptions.IgnoreCase))
                    return true;
            }
            return false;
        }

        public static string Error(string input, ICommandRegistry registry, Exception error) {
            return IsSensitive(input, registry)
                ? "Sensitive command failed. Check its usage with help; arguments are hidden."
                : error.ToString();
        }
    }
}
