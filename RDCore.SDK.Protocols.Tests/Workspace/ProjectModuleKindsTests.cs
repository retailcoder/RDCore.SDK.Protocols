using RDCore.SDK.Workspace;

namespace RDCore.Tests.Workspace;

[TestClass]
public sealed class ProjectModuleKindsTests
{
    [TestMethod]
    [DataRow("Forms/Form1.rdform", "Forms/Form1.xaml", DisplayName = "in a folder")]
    [DataRow("Form1.RDFORM", "Form1.xaml", DisplayName = "an extension in capitals")]
    [DataRow("My.Forms/Form1.Main.rdform", "My.Forms/Form1.Main.xaml", DisplayName = "dots in the names")]
    public void AForm_IsAModuleAndTheDocumentOfItsBaseName(string module, string document)
    {
        Assert.AreEqual(document, ProjectModuleKinds.RDFormsDocumentOf(module));
        Assert.AreEqual(module, ProjectModuleKinds.RDFormsModuleOf(document), ignoreCase: true);
    }

    [TestMethod]
    [DataRow("Forms/Form1.xaml", true)]
    [DataRow("Form1.XAML", true)]
    [DataRow("Form1.rdform", false)]
    [DataRow("Form1.xaml.bak", false)]
    [DataRow("xaml", false)]
    [DataRow(null, false)]
    public void AnRDFormsDocument_IsAFileWithTheXamlExtension_InAnyCase(string? path, bool expected)
        => Assert.AreEqual(expected, ProjectModuleKinds.IsRDFormsDocument(path));
}
