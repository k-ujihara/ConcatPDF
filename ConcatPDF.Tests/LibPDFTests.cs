using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using iTextSharp.text.pdf;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ujihara.PDF;

namespace Ujihara.ConcatPDF.Tests
{
    [TestClass]
    public class LibPDFTests : TestFiles
    {
        private static byte[] Concatenate(string file, PdfEncryptInfo encryptInfo, PdfConcatenatorOption option, params PageRange[] ranges)
        {
            var stream = new MemoryStream();
            using (var con = new PdfConcatenator(stream, encryptInfo))
            {
                var reader = con.CreatePdfReader(file, option);
                con.Append(reader, "title", ranges.Length == 0 ? null : ranges, option);
                con.Close();
                reader.Close();
            }
            return stream.ToArray();
        }

        private static byte[] Concatenate(string file, params PageRange[] ranges)
        {
            return Concatenate(file, null, new PdfConcatenatorOption(), ranges);
        }

        [TestMethod]
        [DataRow(3, 3, 1, 1, "a3,a1")]
        [DataRow(1, 3, 2, 3, "a1,a2,a3,a2,a3")]
        [DataRow(1, 1, 3, 3, "a1,a3")]
        [DataRow(-1, -1, 1, 1, "a5,a1")]
        public void TwoRangesKeepTheirOrder(int start1, int end1, int start2, int end2, string expected)
        {
            var pdf = Concatenate(MakePdf("a", 5), new PageRange(start1, end1), new PageRange(start2, end2));
            Assert.AreEqual(expected, PagesOf(pdf));
        }

        [TestMethod]
        [DataRow(5, 2, "a2,a3,a4,a5")]
        [DataRow(-9, -9, "a1")]
        [DataRow(-9, 2, "a1,a2")]
        [DataRow(4, int.MaxValue, "a4,a5")]
        public void ReversedOrOutOfBoundsRangeIsNormalized(int start, int end, string expected)
        {
            Assert.AreEqual(expected, PagesOf(Concatenate(MakePdf("a", 5), new PageRange(start, end))));
        }

        [TestMethod]
        public void OutlinesPointToThePagesOfEachRange()
        {
            var option = new PdfConcatenatorOption(true, false, "/Fit");
            var pdf = Concatenate(MakePdf("a", 5), null, option, new PageRange(3, 4), new PageRange(1, 1));
            var bookmarks = SimpleBookmark.GetBookmark(new PdfReader(pdf));
            Assert.AreEqual(2, bookmarks.Count);
            Assert.AreEqual("1 Fit", bookmarks[0]["Page"]);
            Assert.AreEqual("3 Fit", bookmarks[1]["Page"]);
        }

        private class FullDiskStream : MemoryStream
        {
            private void Check(int count)
            {
                if (Length + count > 1200)
                    throw new IOException("disk full");
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                Check(count);
                base.Write(buffer, offset, count);
            }

            public override void WriteByte(byte value)
            {
                Check(1);
                base.WriteByte(value);
            }
        }

        [TestMethod]
        public void CloseReportsWriteFailure()
        {
            var option = new PdfConcatenatorOption();
            var con = new PdfConcatenator(new FullDiskStream());
            con.Append(con.CreatePdfReader(MakePdf("a", 5), option), "a", null, option);
            Assert.ThrowsExactly<IOException>(() => con.Close());
            con.Dispose(); // never throws
        }

        [TestMethod]
        public void PasswordWhichCannotBeEncodedIsRejected()
        {
            var info = new PdfEncryptInfo(128, "u", "ひみつ", 0);
            var file = MakePdf("a", 1);
            Assert.ThrowsExactly<ArgumentException>(() => Concatenate(file, info, new PdfConcatenatorOption()));
        }

        [TestMethod]
        [DataRow("secret")]
        [DataRow("caf\u00e9")]
        public void EncryptsWithPassword(string password)
        {
            var pdf = Concatenate(MakePdf("a", 2), new PdfEncryptInfo(128, "u", password, 0), new PdfConcatenatorOption());
            Assert.AreEqual("a1,a2", PagesOf(pdf, password));
            Assert.ThrowsExactly<iTextSharp.text.exceptions.BadPasswordException>(() => PagesOf(pdf, "caf?"));
        }

        [TestMethod]
        [DataRow("a.pdf", "i.png", 4)]
        [DataRow("i.png", "a.pdf", 4)]
        [DataRow("a.pdf", "a.pdf", 6)]
        public void TiffHasAllPages(string first, string second, int expected)
        {
            MakePdf("a", 3);
            using (var bitmap = new Bitmap(50, 50))
                bitmap.Save(InDir("i.png"), ImageFormat.Png);

            using (var stream = File.Create(InDir("o.tif")))
            using (var con = new TiffConcatenator(stream, 72))
            {
                con.Append(InDir(first));
                con.Append(InDir(second));
                con.Close();
            }

            using (var image = Image.FromFile(InDir("o.tif")))
                Assert.AreEqual(expected, image.GetFrameCount(FrameDimension.Page));
        }

        [TestMethod]
        public void AtomicOutputFileKeepsExistingFileUntilCommit()
        {
            var path = InDir("x.txt");
            File.WriteAllText(path, "old");
            using (var output = new AtomicOutputFile(path))
                output.Stream.WriteByte((byte)'n');
            Assert.AreEqual("old", File.ReadAllText(path));

            using (var output = new AtomicOutputFile(path))
            {
                output.Stream.WriteByte((byte)'n');
                output.Commit();
            }
            Assert.AreEqual("n", File.ReadAllText(path));
            Assert.HasCount(1, Directory.GetFiles(Dir)); // no temporary files are left
        }
    }
}
