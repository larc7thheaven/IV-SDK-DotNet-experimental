using System.Collections.Generic;
using Manager.NativeCalls;
using Xunit;

namespace Manager.Tests
{
    public class NativeListParserTests
    {

        [Fact]
        public void Parse_ReadsEntriesAndSkipsCommentsAndBlankLines()
        {
            List<int> invalid = new List<int>();
            Dictionary<string, uint> result = NativeListParser.Parse(new[]
            {
                "// comment",
                "",
                "ABORT_ALL_GARAGE_ACTIVITY=0x5DB95843",
                "  ABSF = 0x067640F3  ",
                "lowercase=0xabcdef01",
                "NO_PREFIX=1234ABCD",
            }, (line, text) => invalid.Add(line));

            Assert.Empty(invalid);
            Assert.Equal(4, result.Count);
            Assert.Equal(0x5DB95843u, result["ABORT_ALL_GARAGE_ACTIVITY"]);
            Assert.Equal(0x067640F3u, result["ABSF"]);
            Assert.Equal(0xABCDEF01u, result["lowercase"]);
            Assert.Equal(0x1234ABCDu, result["NO_PREFIX"]);
        }

        [Fact]
        public void Parse_ReportsInvalidLinesWithTheirLineNumber()
        {
            List<int> invalid = new List<int>();
            Dictionary<string, uint> result = NativeListParser.Parse(new[]
            {
                "GOOD=0x1",
                "NO_EQUALS",
                "BAD_HEX=0xZZ",
                "TOO_BIG=0x1FFFFFFFF",   // used to throw OverflowException out of Init
                "=0x5",
                "A=B=C",
            }, (line, text) => invalid.Add(line));

            Assert.Equal(new[] { 2, 3, 4, 5, 6 }, invalid);
            Assert.Single(result);
            Assert.Equal(1u, result["GOOD"]);
        }

        [Fact]
        public void Parse_LaterDuplicateWins()
        {
            Dictionary<string, uint> result = NativeListParser.Parse(new[] { "X=0x1", "X=0x2" }, null);
            Assert.Equal(2u, result["X"]);
        }

    }
}
