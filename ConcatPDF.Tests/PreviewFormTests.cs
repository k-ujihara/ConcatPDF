using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using iTextSharp.text.pdf;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ujihara.ConcatPDF.Tests
{
    [TestClass]
    public class PreviewFormTests : TestFiles
    {
        // Every page has its own width, which tells the shown page.
        private static readonly int[] Widths = { 100, 200, 300 };

        private PreviewForm form;

        [TestCleanup]
        public void CloseForm()
        {
            if (form != null)
                form.Close();
        }

        private void Open(string path)
        {
            if (form == null)
            {
                form = new PreviewForm { ShowInTaskbar = false, Opacity = 0 };
                form.Show();
            }
            byte[] password = null;
            form.LoadImage(path, ref password);
        }

        private string MakePdf(string name, string password)
        {
            var path = InDir(name);
            using (var stream = File.Create(path))
            {
                var document = new iTextSharp.text.Document(new iTextSharp.text.Rectangle(Widths[0], 150));
                var writer = PdfWriter.GetInstance(document, stream);
                if (password != null)
                    writer.SetEncryption(PdfWriter.STRENGTH128BITS, password, password, 0);
                document.Open();
                foreach (var width in Widths)
                {
                    document.SetPageSize(new iTextSharp.text.Rectangle(width, 150));
                    document.NewPage();
                    writer.PageEmpty = false;
                }
                document.Close();
            }
            return path;
        }

        private string MakeTiff()
        {
            var path = InDir("t.tif");
            var pages = Widths.Select(w => new Bitmap(w, 150)).ToArray();
            var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Tiff.Guid);
            Func<EncoderValue, EncoderParameters> flag = v => new EncoderParameters(1)
                { Param = { [0] = new EncoderParameter(System.Drawing.Imaging.Encoder.SaveFlag, (long)v) } };
            pages[0].Save(path, codec, flag(EncoderValue.MultiFrame));
            foreach (var page in pages.Skip(1))
                pages[0].SaveAdd(page, flag(EncoderValue.FrameDimensionPage));
            pages[0].SaveAdd(flag(EncoderValue.Flush));
            foreach (var page in pages)
                page.Dispose();
            return path;
        }

        private T Get<T>(string field)
        {
            return (T)typeof(PreviewForm).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(form);
        }

        private void Press(Keys key)
        {
            typeof(PreviewForm).GetMethod("ProcessCmdKey", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(form, new object[] { new Message(), key });
        }

        private void Wheel(int delta)
        {
            typeof(PreviewForm).GetMethod("OnMouseWheel", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(form, new object[] { new MouseEventArgs(MouseButtons.None, 0, 0, 0, delta) });
        }

        private void AssertPage(int page)
        {
            Assert.AreEqual(page + " / 3", Get<Label>("pageLabel").Text);
            Assert.AreEqual(Widths[page - 1], Get<PictureBox>("pictureBox").Image.Width, 1);
            Assert.AreEqual(page > 1, Get<Button>("previousButton").Enabled);
            Assert.AreEqual(page < 3, Get<Button>("nextButton").Enabled);
        }

        [STATestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void TurnsPages(bool pdf)
        {
            Open(pdf ? MakePdf("p.pdf", null) : MakeTiff());
            AssertPage(1);
            Get<Button>("nextButton").PerformClick();
            AssertPage(2);
            Get<Button>("previousButton").PerformClick();
            AssertPage(1);
            Press(Keys.PageUp);
            AssertPage(1);
            Press(Keys.End);
            AssertPage(3);
            Press(Keys.PageDown);
            AssertPage(3);
            Press(Keys.Home);
            AssertPage(1);
            Wheel(-60);
            AssertPage(1);
            Wheel(-60);
            AssertPage(2);
            Wheel(120);
            AssertPage(1);
        }

        [STATestMethod]
        public void AnotherFileStartsAtItsFirstPage()
        {
            Open(MakePdf("p.pdf", null));
            Press(Keys.End);
            Open(MakeTiff());
            AssertPage(1);
            Press(Keys.End);
            Open(MakePdf("q.pdf", null));
            AssertPage(1);
        }

        [STATestMethod]
        public void NothingIsLeftWhenFileCannotBeOpened()
        {
            Open(MakePdf("p.pdf", null));
            Assert.ThrowsExactly<System.Security.SecurityException>(() => Open(MakePdf("e.pdf", "secret")));
            Assert.IsNull(Get<PictureBox>("pictureBox").Image);
            Assert.AreEqual("", Get<Label>("pageLabel").Text);
            Press(Keys.PageDown);
            Assert.IsFalse(Get<Button>("nextButton").Enabled);
            Open(InDir("p.pdf"));
            AssertPage(1);
        }
    }
}
