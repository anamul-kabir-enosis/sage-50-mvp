using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Workshop.Core.Tests.Interop
{
    [TestFixture]
    [Category("Unit")]
    public class CheckpointOrderTests
    {
        private static readonly Regex TraceLine = new Regex(@"\[trace\] CP(?<n>\d\d)\b", RegexOptions.Compiled);

        private static string RecordedLogPath()
        {
            var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }
            Assert.That(directory, Is.Not.Null, "RED: Workshop.sln was not found above the test folder");
            return Path.Combine(directory.FullName, "docs", "evidence", "WSA-03", "debug-trace.log");
        }

        private static List<int> ParseCheckpoints(IEnumerable<string> lines)
        {
            var numbers = new List<int>();
            foreach (string line in lines)
            {
                Match match = TraceLine.Match(line);
                if (match.Success)
                {
                    numbers.Add(int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture));
                }
            }
            return numbers;
        }

        [Test]
        [Description("US4-AC1")]
        public void Parse_RecordedDebugLog_CheckpointsCP01ToCP11AscendInDocumentedOrder()
        {
            string path = RecordedLogPath();
            Assert.That(File.Exists(path), Is.True, "RED: the recorded Debug log is missing: " + path);

            List<int> numbers = ParseCheckpoints(File.ReadAllLines(path));

            for (int expected = 1; expected <= 11; expected++)
            {
                Assert.That(numbers, Does.Contain(expected), "RED: no [trace] line for CP" + expected.ToString("00", CultureInfo.InvariantCulture));
            }
            for (int i = 1; i < numbers.Count; i++)
            {
                Assert.That(numbers[i], Is.GreaterThanOrEqualTo(numbers[i - 1]),
                    "RED: CP" + numbers[i].ToString("00", CultureInfo.InvariantCulture) + " follows CP" + numbers[i - 1].ToString("00", CultureInfo.InvariantCulture));
            }
            Assert.That(numbers[0], Is.EqualTo(1), "RED: the trace does not start at CP01");
            Assert.That(numbers[numbers.Count - 1], Is.EqualTo(11), "RED: the trace does not end at CP11");
        }

        [Test]
        [Description("US4-AC1")]
        public void Parse_UnorderedLines_AreReportedByTheHelper()
        {
            List<int> numbers = ParseCheckpoints(new[]
            {
                "x INFO [trace] CP02 BridgeHost::Run", "x INFO [trace] CP01 Program.Main", "x INFO noise CP05",
            });

            Assert.That(numbers, Is.EqualTo(new[] { 2, 1 }), "RED: helper did not read only [trace] lines in file order");
        }
    }
}
