using RDCore.SDK.Model.Source;
using RDCore.SDK.Platform.Protocol;

namespace RDCore.Tests.Platform;

[TestClass]
public sealed class RefactorTextEditApplyTests
{
    // an edit is written startLine:startCharacter-endLine:endCharacter=text, and the edits are separated by |.
    private static List<RefactorTextEdit> Edits(string written) => [.. written.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(edit =>
    {
        var sides = edit.Split('=', 2);
        var numbers = sides[0].Split(':', '-').Select(int.Parse).ToArray();
        return new RefactorTextEdit { Range = new SourceRange(numbers[0], numbers[1], numbers[2], numbers[3]), NewText = sides[1] };
    })];

    [TestMethod]
    [DataRow("abc", "", "abc", DisplayName = "no edit")]
    [DataRow("", "0:0-0:0=x", "x", DisplayName = "an empty text")]
    [DataRow("a\r\nb\nc\rd", "3:0-3:1=D|1:0-1:1=B|2:1-2:1=!", "a\r\nB\nc!\rD", DisplayName = "each line end, in any order")]
    [DataRow("a\r\nb", "0:1-1:0=", "ab", DisplayName = "a line end is deleted whole")]
    [DataRow("a\n", "1:0-1:0=b", "a\nb", DisplayName = "after the last line end")]
    [DataRow("ab", "0:1-0:1=1|0:1-0:1=2", "a12b", DisplayName = "inserts at one position keep their order")]
    [DataRow("abc", "0:1-0:1=<|0:1-0:2=B|0:2-0:2=>", "a<B>c", DisplayName = "inserts at both ends of a replacement")]
    [DataRow("abc\r\nd", "0:4-0:4=!|1:0-1:2147483647=D", "abc!\r\nD", DisplayName = "a character past the end of a line is that end")]
    [DataRow("\U0001F600b", "0:2-0:3=B", "\U0001F600B", DisplayName = "UTF-16 code units")]
    public void TheEdits_AreOfTheTextBeforeAnyOfThem(string text, string edits, string expected)
        => Assert.AreEqual(expected, RefactorTextEdit.Apply(text, Edits(edits)));

    [TestMethod]
    [DataRow("0:0-0:2=x|0:1-0:3=y", DisplayName = "overlapping")]
    [DataRow("0:0-0:3=x|0:1-0:1=y", DisplayName = "an insert inside a replacement")]
    [DataRow("0:2-0:1=x", DisplayName = "ends before it starts")]
    [DataRow("2:0-2:0=x", DisplayName = "after the last line")]
    public void EditsThatDoNotFitTheText_AreRefused(string edits)
        => Assert.Throws<ArgumentException>(() => RefactorTextEdit.Apply("abc\r\nd", Edits(edits)));
}
