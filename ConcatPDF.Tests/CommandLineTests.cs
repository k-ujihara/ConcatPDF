using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ujihara.ConcatPDF.Tests
{
    [TestClass]
    public class CommandLineTests : TestFiles
    {
        [TestMethod]
        public void ConcatenatesPageRanges()
        {
            var a = MakePdf("a", 5);
            var b = MakePdf("b", 2);
            Assert.AreEqual(0, Run("ConcatPDF.exe", "/outfile", InDir("o.pdf"), a + "#3,1", b));
            Assert.AreEqual("a3,a1,b1,b2", PagesOf(InDir("o.pdf")));
        }

        [TestMethod]
        public void OutputCanBeOneOfInputs()
        {
            var a = MakePdf("a", 2);
            var b = MakePdf("b", 1);
            Assert.AreEqual(0, Run("ConcatPDF.exe", "/outfile", a, a, b));
            Assert.AreEqual("a1,a2,b1", PagesOf(a));
        }

        [TestMethod]
        public void MissingInputKeepsExistingOutput()
        {
            var a = MakePdf("a", 2);
            Assert.AreEqual(1, Run("ConcatPDF.exe", "/outfile", a, InDir("missing.pdf")));
            Assert.AreEqual("a1,a2", PagesOf(a));
            Assert.HasCount(1, Directory.GetFiles(Dir));
        }

        [TestMethod]
        public void DecryptsInPlace()
        {
            var a = MakePdf("a", 2);
            var e = InDir("e.pdf");
            Assert.AreEqual(0, Run("ConcatPDF.exe", "/outfile", e, "/security", "128", "u", "m", a));
            Assert.AreEqual(0, Run("DecryptPDF.exe", "/password", "m", e, e));
            Assert.AreEqual("a1,a2", PagesOf(e));
        }

        [TestMethod]
        [DataRow("u")]
        [DataRow("wrong")]
        public void DecryptWithoutOwnerPasswordKeepsExistingOutput(string password)
        {
            var a = MakePdf("a", 2);
            var b = MakePdf("b", 1);
            var e = InDir("e.pdf");
            Assert.AreEqual(0, Run("ConcatPDF.exe", "/outfile", e, "/security", "128", "u", "m", a));
            Assert.AreEqual(1, Run("DecryptPDF.exe", "/password", password, e, b));
            Assert.AreEqual("b1", PagesOf(b));
        }
    }
}
