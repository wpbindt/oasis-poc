using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Oasis.Legacy.ApprovalTests.Support;

public sealed class NotApproved(string message) : Exception(message);

/// <summary>
/// A small approval tester: render what happened, compare it with the approved
/// rendering, and on a mismatch write the new one next to it so it can be read and, if
/// it is right, renamed.
///
/// Hand-rolled on purpose. The approved files are the contract these tests exist to
/// state, so it is worth being able to see exactly how they are produced — and it keeps
/// the POC free of a snapshot library's own versioning and licensing.
/// </summary>
public static class Approver
{
    static readonly JsonSerializerOptions Readable = new() { WriteIndented = true };

    static readonly Regex AnyGuid = new(
        "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}",
        RegexOptions.Compiled);

    public static Task Approve(object actual, string name, [CallerFilePath] string testFile = "")
    {
        var approvals = Path.Combine(Path.GetDirectoryName(testFile)!, "Approvals");
        Directory.CreateDirectory(approvals);

        var approvedFile = Path.Combine(approvals, $"{name}.approved.txt");
        var receivedFile = Path.Combine(approvals, $"{name}.received.txt");

        var received = Scrubbed(JsonSerializer.Serialize(actual, Readable)).ReplaceLineEndings("\n");
        var approved = File.Exists(approvedFile)
            ? File.ReadAllText(approvedFile).ReplaceLineEndings("\n")
            : null;

        if (received == approved)
        {
            // Nothing to look at any more; a stale received file would only mislead.
            File.Delete(receivedFile);
            return Task.CompletedTask;
        }

        File.WriteAllText(receivedFile, received);

        throw new NotApproved(approved is null
            ? $"""
               {name} has no approved result yet. The run produced:

               {received}

               Approve it by renaming:
                 {receivedFile}
               to
                 {approvedFile}
               """
            : $"""
               {name} did not match what was approved.

               {Difference(approved, received)}

               Approve the new result by renaming:
                 {receivedFile}
               over
                 {approvedFile}
               """);
    }

    /// <summary>
    /// Every user and todo list gets a fresh id, so the raw text would never match
    /// twice. Numbering each distinct id in order of first appearance still pins that
    /// the id handed out by one call is the one that comes back from the next.
    /// </summary>
    static string Scrubbed(string text)
    {
        var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        return AnyGuid.Replace(text, match =>
        {
            if (!seen.TryGetValue(match.Value, out var placeholder))
            {
                placeholder = $"Guid_{seen.Count + 1}";
                seen[match.Value] = placeholder;
            }

            return placeholder;
        });
    }

    static string Difference(string approved, string received)
    {
        var expected = approved.Split('\n');
        var actual = received.Split('\n');
        var report = new StringBuilder();

        for (var line = 0; line < Math.Max(expected.Length, actual.Length); line++)
        {
            var left = line < expected.Length ? expected[line] : "(no such line)";
            var right = line < actual.Length ? actual[line] : "(no such line)";

            if (left == right) continue;

            report.AppendLine($"  line {line + 1}:");
            report.AppendLine($"    approved: {left.Trim()}");
            report.AppendLine($"    received: {right.Trim()}");
        }

        return report.ToString();
    }
}
