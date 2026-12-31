using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ujihara.ConcatPDF.Tests
{
    /// <summary>Gives each test its own directory and helpers to make and read files.</summary>
    public abstract class TestFiles
    {
        protected string Dir { get; private set; }

        [TestInitialize]
        public void CreateDirectory()
        {
            Dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ConcatPDF.Tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Dir);
        }

        [TestCleanup]
        public void DeleteDirectory()
        {
            Directory.Delete(Dir, true);
        }

        protected string InDir(string name)
        {
            return System.IO.Path.Combine(Dir, name);
        }

        /// <summary>Makes a PDF whose pages have the text "{prefix}1", "{prefix}2"...</summary>
        protected string MakePdf(string prefix, int pages)
        {
            var path = InDir(prefix + ".pdf");
            using (var stream = File.Create(path))
            {
                var document = new Document();
                PdfWriter.GetInstance(document, stream);
                document.Open();
                for (int i = 1; i <= pages; i++)
                {
                    document.Add(new Paragraph(prefix + i));
                    document.NewPage();
                }
                document.Close();
            }
            return path;
        }

        protected static string PagesOf(string path, string password = null)
        {
            return PagesOf(File.ReadAllBytes(path), password);
        }

        protected static string PagesOf(byte[] pdf, string password = null)
        {
            var reader = password == null ? new PdfReader(pdf) : new PdfReader(pdf, PdfEncodings.ConvertToBytes(password, "PDF"));
            try
            {
                return string.Join(",", Enumerable.Range(1, reader.NumberOfPages)
                    .Select(n => PdfTextExtractor.GetTextFromPage(reader, n).Trim()));
            }
            finally
            {
                reader.Close();
            }
        }

        protected static int Run(string exe, params string[] args)
        {
            var info = new ProcessStartInfo(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(TestFiles).Assembly.Location), exe))
            {
                Arguments = string.Join(" ", args.Select(a => "\"" + a + "\"")),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            };
            using (var process = Process.Start(info))
            {
                process.StandardOutput.ReadToEnd();
                Assert.IsTrue(process.WaitForExit(30000), exe + " did not exit.");
                return process.ExitCode;
            }
        }
    }
}
