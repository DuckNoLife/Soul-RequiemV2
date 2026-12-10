using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace SoulRequiem.Tests
{
    // Static checks over the game's C# source (Assets/Scripts) for mistakes the compiler cannot see.
    // Why: a statement that ends up on the same line as a trailing // comment compiles fine but never runs.
    // That exact slip once dropped "list.Add(r);" in RequiemMenus.Rest.cs and left the Mantras list empty.
    // Source files come from ProjectData.CodeFiles().
    public class CodeHygieneTests
    {
        // A trailing comment, a wide run of spaces, then something that reads like a C# statement ending in ';'.
        // The wide gap is the tell-tale sign of a line break that was lost, not of prose inside a comment.
        static readonly Regex SwallowedStatement = new Regex(
            @"//.*\S {6,}(if|for|foreach|var|return|[A-Za-z_]\w*\.\w+\(|[A-Za-z_]\w*\s*=)\b.*;\s*$",
            RegexOptions.Compiled);

        [Test]
        public void No_statement_hidden_inside_a_line_comment()
        {
            var hits = new List<string>();
            foreach (var file in ProjectData.CodeFiles())
            {
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                    if (SwallowedStatement.IsMatch(lines[i]))
                        hits.Add($"{ProjectData.ToAssetPath(file)}:{i + 1}  {lines[i].Trim()}");
            }
            Assert.IsEmpty(hits, "Code was found after a // comment on the same line, so it never runs:\n" + string.Join("\n", hits));
        }
    }
}
