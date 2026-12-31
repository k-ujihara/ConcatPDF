using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using iTextSharp.text.exceptions;
using iTextSharp.text.pdf;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ujihara.PDF;

namespace Ujihara.ConcatPDF.Tests
{
    [TestClass]
    public class EncryptionTests : TestFiles
    {
        private string Encrypt(PdfEncryptionMethod method, string user = "user", string owner = "owner", int permissions = 0)
        {
            var path = InDir("e.pdf");
            using (var stream = File.Create(path))
            using (var con = new PdfConcatenator(stream, new PdfEncryptInfo(method, user, owner, permissions)))
            {
                var option = new PdfConcatenatorOption();
                var reader = con.CreatePdfReader(MakePdf("a", 2), option);
                con.Append(reader, "a", null, option);
                con.Close();
                reader.Close();
            }
            return path;
        }

        [TestMethod]
        [DataRow(PdfEncryptionMethod.RC4_40, PdfWriter.STANDARD_ENCRYPTION_40, '4')]
        [DataRow(PdfEncryptionMethod.RC4_128, PdfWriter.STANDARD_ENCRYPTION_128, '4')]
        [DataRow(PdfEncryptionMethod.AES_128, PdfWriter.ENCRYPTION_AES_128, '6')]
        [DataRow(PdfEncryptionMethod.AES_256, PdfWriter.ENCRYPTION_AES_256, '7')]
        public void EncryptsByMethod(PdfEncryptionMethod method, int cryptoMode, char version)
        {
            var path = Encrypt(method, permissions: PdfWriter.ALLOW_COPY);

            Assert.AreEqual("a1,a2", PagesOf(path, "user"));
            Assert.AreEqual("a1,a2", PagesOf(path, "owner"));
            Assert.ThrowsExactly<BadPasswordException>(() => PagesOf(path));
            Assert.ThrowsExactly<BadPasswordException>(() => PagesOf(path, "wrong"));

            var reader = new PdfReader(path, LibPDFTools.GetPasswordBytes("user"));
            Assert.AreEqual(cryptoMode, reader.GetCryptoMode() & 7);
            Assert.AreEqual(version, reader.PdfVersion);
            Assert.IsFalse(reader.IsOpenedWithFullPermissions);
            Assert.AreNotEqual(0, (int)reader.Permissions & PdfWriter.ALLOW_COPY);
            Assert.AreEqual(0, (int)reader.Permissions & PdfWriter.ALLOW_MODIFY_CONTENTS);
            reader.Close();
        }

        /// <summary>Opens files by Xpdf, which is independent of iTextSharp.</summary>
        [TestMethod]
        [DataRow(PdfEncryptionMethod.RC4_40)]
        [DataRow(PdfEncryptionMethod.RC4_128)]
        [DataRow(PdfEncryptionMethod.AES_128)]
        [DataRow(PdfEncryptionMethod.AES_256)]
        public void XpdfOpensEncryptedFile(PdfEncryptionMethod method)
        {
            // Not opened by the path, because PDFLibNet does not close encrypted files.
            var bytes = File.ReadAllBytes(Encrypt(method));
            foreach (var asOwner in new[] { true, false })
            {
                using (var stream = new MemoryStream(bytes))
                using (var pdf = new PDFLibNet.PDFWrapper(""))
                {
                    if (asOwner)
                        pdf.OwnerPassword = "owner";
                    else
                        pdf.UserPassword = "user";
                    Assert.IsTrue(pdf.LoadPDF(stream));
                    Assert.AreEqual(2, pdf.PageCount);
                    Assert.AreEqual("a2", pdf.Pages[2].Text.Trim());
                }
            }
        }

        [TestMethod]
        [DataRow("caf\u00e9")]
        [DataRow("\u3072\u307f\u3064")]
        public void Aes256RejectsNonAsciiPassword(string password)
        {
            Assert.ThrowsExactly<ArgumentException>(() => Encrypt(PdfEncryptionMethod.AES_256, owner: password));
            Assert.ThrowsExactly<ArgumentException>(() => Encrypt(PdfEncryptionMethod.AES_256, user: password));
        }

        [TestMethod]
        public void Aes256RejectsTooLongPassword()
        {
            Assert.AreEqual("a1,a2", PagesOf(Encrypt(PdfEncryptionMethod.AES_256, owner: new string('x', 127)), new string('x', 127)));
            Assert.ThrowsExactly<ArgumentException>(() => Encrypt(PdfEncryptionMethod.AES_256, owner: new string('x', 128)));
        }

        [TestMethod]
        [DataRow("aes128", PdfWriter.ENCRYPTION_AES_128)]
        [DataRow("AES256", PdfWriter.ENCRYPTION_AES_256)]
        [DataRow("128", PdfWriter.STANDARD_ENCRYPTION_128)]
        [DataRow("40", PdfWriter.STANDARD_ENCRYPTION_40)]
        public void CommandLineEncryptsAndDecrypts(string name, int cryptoMode)
        {
            var encrypted = InDir("e.pdf");
            Assert.AreEqual(0, Run("ConcatPDF.exe", "/security", name, "", "owner", "printing", "/outfile", encrypted, MakePdf("a", 2)));
            var reader = new PdfReader(encrypted, LibPDFTools.GetPasswordBytes("owner"));
            Assert.AreEqual(cryptoMode, reader.GetCryptoMode() & 7);
            Assert.IsTrue(reader.IsOpenedWithFullPermissions);
            reader.Close();

            Assert.AreEqual(0, Run("DecryptPDF.exe", "/password", "owner", encrypted, InDir("d.pdf")));
            reader = new PdfReader(InDir("d.pdf"));
            Assert.IsFalse(reader.IsEncrypted());
            reader.Close();
            Assert.AreEqual("a1,a2", PagesOf(InDir("d.pdf")));
        }

        [TestMethod]
        public void CommandLineRejectsUnknownMethod()
        {
            Assert.AreEqual(1, Run("ConcatPDF.exe", "/security", "aes", "", "owner", "/outfile", InDir("e.pdf"), MakePdf("a", 1)));
            Assert.IsFalse(File.Exists(InDir("e.pdf")));
        }

        [STATestMethod]
        [DataRow(PdfEncryptionMethod.RC4_128)]
        [DataRow(PdfEncryptionMethod.AES_128)]
        [DataRow(PdfEncryptionMethod.AES_256)]
        public void PreviewOpensEncryptedFile(PdfEncryptionMethod method)
        {
            var path = Encrypt(method);
            using (var form = new PreviewForm { ShowInTaskbar = false, Opacity = 0 })
            {
                form.Show();
                var password = LibPDFTools.GetPasswordBytes("owner");
                form.LoadImage(path, ref password);
                var label = (Label)typeof(PreviewForm).GetField("pageLabel", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(form);
                Assert.AreEqual("1 / 2", label.Text);
                File.Delete(path); // not locked by the preview
                form.Close();
            }
        }

        [STATestMethod]
        public void DialogKeepsMethod()
        {
            using (var dialog = new EncryptOptionDialog())
            {
                foreach (PdfEncryptionMethod method in Enum.GetValues(typeof(PdfEncryptionMethod)))
                {
                    dialog.EncryptionMethod = method;
                    Assert.AreEqual(method, dialog.EncryptionMethod);
                }
            }
        }
    }
}
