using RDCore.SDK.Workspace;
using System.Text;

namespace RDCore.Tests.Workspace;

[TestClass]
public sealed class ModuleFileEncodingTests
{
    // the bytes are written out: "é" in each encoding, after its byte order mark.
    [TestMethod]
    [DataRow("EFBBBFC3A9", "utf-8", "EFBBBF")]
    [DataRow("FFFEE900", "utf-16", "FFFE")]
    [DataRow("FEFF00E9", "utf-16BE", "FEFF")]
    [DataRow("FFFE0000E9000000", "utf-32", "FFFE0000")]
    [DataRow("C3A9", "utf-8", "")]
    [DataRow("E9", "windows-1252", "")]
    public void Of_ReadsTheMarkThenUtf8ThenTheCodePage(string file, string encoding, string mark)
    {
        var bytes = Convert.FromHexString(file);

        var actual = ModuleFileEncoding.Of(bytes);

        Assert.AreEqual((encoding, mark), (actual.WebName, Convert.ToHexString(actual.GetPreamble())));
        Assert.AreEqual("é", actual.GetString(bytes[actual.GetPreamble().Length..]));
        Assert.AreEqual(file, Convert.ToHexString([.. actual.GetPreamble(), .. actual.GetBytes("é")]), "written back");
    }

    [TestMethod]
    public void Of_WithACodePage_UsesItOnlyForAFileThatIsNotUtf8()
    {
        var cyrillic = CodePagesEncodingProvider.Instance.GetEncoding(1251)!;

        Assert.AreSame(cyrillic, ModuleFileEncoding.Of([0xDF], cyrillic));
        Assert.AreEqual("utf-8", ModuleFileEncoding.Of([0xD0, 0xAF], cyrillic).WebName);
        Assert.AreEqual("utf-8", ModuleFileEncoding.Of([], cyrillic).WebName);
    }

    [TestMethod]
    [DataRow("EFBBBFC3A9", "utf-8", "EFBBBF")]
    [DataRow("FFFEE900", "utf-16", "FFFE")]
    [DataRow("C3A9", "utf-8", "")]
    public void OfRDFormsDocument_ReadsTheMark_AndIsUtf8WithoutOne(string file, string encoding, string mark)
    {
        var bytes = Convert.FromHexString(file);

        var actual = ModuleFileEncoding.OfRDFormsDocument(bytes);

        Assert.AreEqual((encoding, mark), (actual.WebName, Convert.ToHexString(actual.GetPreamble())));
        Assert.AreEqual("é", actual.GetString(bytes[actual.GetPreamble().Length..]));
    }

    [TestMethod]
    public void OfRDFormsDocument_OneInACodePage_IsNotDecoded()
        => Assert.ThrowsExactly<DecoderFallbackException>(() => ModuleFileEncoding.OfRDFormsDocument([0xE9]).GetString([0xE9]));

    [TestMethod]
    [DataRow("EFBBBFE9")]
    [DataRow("FFFE00D8")]
    [DataRow("FFFE000000000011")]
    public void Of_AFileThatIsNotWhatItsMarkSays_IsNotDecoded(string file)
    {
        var bytes = Convert.FromHexString(file);
        var encoding = ModuleFileEncoding.Of(bytes);

        Assert.ThrowsExactly<DecoderFallbackException>(() => encoding.GetString(bytes[encoding.GetPreamble().Length..]));
    }

    [TestMethod]
    public void Of_ACharacterTheCodePageHasNot_IsNotWritten()
        => Assert.ThrowsExactly<EncoderFallbackException>(() => ModuleFileEncoding.Of([0xE9]).GetBytes("Я"));
}
