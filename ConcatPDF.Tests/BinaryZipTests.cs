using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ujihara.ConcatPDF.Tests
{
    /// <summary>Tests the zip file made by the Release build of ConcatPDFDeploy.</summary>
    [TestClass]
    public class BinaryZipTests : TestFiles
    {
        private string Extract()
        {
            var output = Path.GetDirectoryName(typeof(BinaryZipTests).Assembly.Location);
            var version = typeof(MainWindow).Assembly.GetName().Version.ToString(3);
            var zip = Path.GetFullPath(Path.Combine(output,
                @"..\..\..\..\..\ConcatPDFDeploy\bin\x64\Release\ConcatPDF-" + version + "-bin.zip"));
            if (!File.Exists(zip))
                Assert.Inconclusive(zip + " is not found. It is made by the Release build.");
            ZipFile.ExtractToDirectory(zip, InDir("bin"));
            return InDir("bin");
        }

        [TestMethod]
        public void HasAllAssemblies()
        {
            var bin = Extract();
            var assemblies = Directory.GetFiles(bin, "*.exe").Concat(Directory.GetFiles(bin, "*.dll"))
                .Where(f => !Path.GetFileName(f).StartsWith("msvc") && !Path.GetFileName(f).StartsWith("vcruntime"))
                .Select(f => Assembly.ReflectionOnlyLoad(File.ReadAllBytes(f))).ToArray();
            var names = assemblies.Select(a => a.GetName().Name).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "ConcatPDF", "ConcatPDFW", "DecryptPDF", "SplitPDF" }, names);

            var missing = assemblies.SelectMany(a => a.GetReferencedAssemblies()).Select(r => r.Name).Distinct()
                .Where(n => n != "mscorlib" && n != "System" && !n.StartsWith("System.") && !names.Contains(n));
            Assert.AreEqual("", string.Join(",", missing));
        }

        [TestMethod]
        [DataRow("msvcp140.dll")]
        [DataRow("vcruntime140.dll")]
        [DataRow("vcruntime140_1.dll")]
        [DataRow(@"ja\ConcatPDFW.resources.dll")]
        [DataRow(@"licenses\ConcatPDF-LICENSE.txt")]
        [DataRow(@"licenses\PDFLibNet\xpdf\COPYING3")]
        public void HasFile(string name)
        {
            Assert.IsTrue(File.Exists(Path.Combine(Extract(), name)));
        }

        [TestMethod]
        public void WorksWithoutInstallation()
        {
            var exe = Path.Combine(Extract(), "ConcatPDF.exe");
            Assert.AreEqual(0, Run(exe, "/outfile", InDir("o.pdf"), MakePdf("a", 2), MakePdf("b", 1)));
            Assert.AreEqual("a1,a2,b1", PagesOf(InDir("o.pdf")));
        }
    }
}
