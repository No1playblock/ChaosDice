using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class UiStringUnicodeGuardTests
    {
        [Test]
        public void UiStrings_UseOnlyAsciiOrKoreanCharacters()
        {
            var scriptsRoot = Path.Combine(Application.dataPath, "Scripts");
            var violations = new List<string>();

            foreach (var path in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                var lineNumber = 0;
                foreach (var line in File.ReadLines(path))
                {
                    lineNumber++;
                    if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    for (var index = 0; index < line.Length; index++)
                    {
                        var codePoint = char.ConvertToUtf32(line, index);
                        if (char.IsHighSurrogate(line[index]))
                        {
                            index++;
                        }

                        if (IsAllowed(codePoint))
                        {
                            continue;
                        }

                        violations.Add(
                            $"{ToAssetPath(path)}:{lineNumber}: U+{codePoint:X4} '{char.ConvertFromUtf32(codePoint)}'");
                    }
                }
            }

            Assert.That(
                violations,
                Is.Empty,
                "Unsupported Unicode characters found:" + Environment.NewLine
                + string.Join(Environment.NewLine, violations));
        }

        private static bool IsAllowed(int codePoint)
        {
            return codePoint <= 0x7F
                   || codePoint >= 0xAC00 && codePoint <= 0xD7A3
                   || codePoint >= 0x3131 && codePoint <= 0x318E
                   || codePoint == 0xFEFF;
        }

        private static string ToAssetPath(string path)
        {
            var relative = path.Substring(Application.dataPath.Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Replace('\\', '/');
            return "Assets/" + relative;
        }
    }
}
