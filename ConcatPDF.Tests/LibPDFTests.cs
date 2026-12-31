using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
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
            var info = new PdfEncryptInfo(PdfEncryptionMethod.RC4_128, "u", "ひみつ", 0);
            var file = MakePdf("a", 1);
            Assert.ThrowsExactly<ArgumentException>(() => Concatenate(file, info, new PdfConcatenatorOption()));
        }

        [TestMethod]
        [DataRow("secret")]
        [DataRow("caf\u00e9")]
        public void EncryptsWithPassword(string password)
        {
            var pdf = Concatenate(MakePdf("a", 2), new PdfEncryptInfo(PdfEncryptionMethod.RC4_128, "u", password, 0), new PdfConcatenatorOption());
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

        private static Dictionary<string, object> Bookmark(string title, int page, params Dictionary<string, object>[] kids)
        {
            var bookmark = new Dictionary<string, object> { { "Title", title } };
            if (page > 0)
            {
                bookmark["Action"] = "GoTo";
                bookmark["Page"] = page + " Fit";
            }
            if (kids.Length > 0)
                bookmark["Kids"] = new List<Dictionary<string, object>>(kids);
            return bookmark;
        }

        /// <summary>Returns bookmarks as "title:page(kids)".</summary>
        private static string Describe(IList<Dictionary<string, object>> bookmarks)
        {
            if (bookmarks == null)
                return "";
            return string.Join(",", bookmarks.Select(b =>
                b["Title"] + (b.ContainsKey("Page") ? ":" + ((string)b["Page"]).Split(' ')[0] : "")
                + (b.ContainsKey("Kids") ? "(" + Describe((IList<Dictionary<string, object>>)b["Kids"]) + ")" : "")));
        }

        [TestMethod]
        public void SplitKeepsNestedBookmarks()
        {
            var path = InDir("b.pdf");
            using (var stream = File.Create(path))
            {
                var reader = new PdfReader(MakePdf("a", 4));
                var stamper = new PdfStamper(reader, stream);
                stamper.Outlines = new List<Dictionary<string, object>>
                {
                    Bookmark("A", 1, Bookmark("A1", 1), Bookmark("A2", 2, Bookmark("A2a", 3))),
                    Bookmark("B", 0, Bookmark("B1", 3)),
                };
                stamper.Close();
                reader.Close();
            }

            var files = new PdfSplitter().Split(path, InDir("out"));

            Assert.AreEqual("a1|a2|a3|a4", string.Join("|", files.Select(f => PagesOf(f))));
            var bookmarks = files.Select(f =>
            {
                var reader = new PdfReader(f);
                try
                {
                    return Describe(SimpleBookmark.GetBookmark(reader));
                }
                finally
                {
                    reader.Close();
                }
            });
            // Parents on other pages are kept without a destination. B never had one, so it is kept on every page.
            Assert.AreEqual("A:1(A1:1),B|A(A2:1),B|A(A2(A2a:1)),B(B1:1)|B", string.Join("|", bookmarks));
        }

        [TestMethod]
        [DataRow("i.png", false, false, 173, 123)]
        [DataRow("i.png", false, true, 173, 123)]
        [DataRow("i.tif", false, true, 173, 123)]
        [DataRow("i.png", true, false, 595, 842)]
        [DataRow("i.png", true, true, 842, 595)]
        [DataRow("i.tif", true, true, 842, 595)]
        public void ImagePageSize(string name, bool a4, bool landscape, int width, int height)
        {
            using (var bitmap = new Bitmap(100, 50))
            {
                bitmap.SetResolution(72, 72);
                bitmap.Save(InDir(name), name.EndsWith("png") ? ImageFormat.Png : ImageFormat.Tiff);
            }
            var option = new PdfConcatenatorOption { Landscape = landscape };
            if (a4)
                option.SetPageSize(iTextSharp.text.PageSize.A4);

            var reader = new PdfReader(Concatenate(InDir(name), null, option));
            Assert.AreEqual(1, reader.NumberOfPages);
            var size = reader.GetPageSizeWithRotation(1);
            reader.Close();
            Assert.AreEqual(width, size.Width, 1);
            Assert.AreEqual(height, size.Height, 1);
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
