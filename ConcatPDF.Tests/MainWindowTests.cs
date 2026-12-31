using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ujihara.ConcatPDF.Tests
{
    [TestClass]
    public class MainWindowTests : TestFiles
    {
        private static FieldInfo Field(string name)
        {
            return typeof(MainWindow).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
        }

        private static void Call(MainWindow window, string name, params object[] args)
        {
            typeof(MainWindow).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, args);
        }

        /// <summary>
        /// Opens a window without showing it. It is never disposed, because that saves the window settings of the user.
        /// </summary>
        private static MainWindow Open(params string[] args)
        {
            var window = new MainWindow(args);
            GC.SuppressFinalize(window);
            Call(window, "MainWindow_Load", window, EventArgs.Empty);
            return window;
        }

        [STATestMethod]
        public void OpensFilesOfArguments()
        {
            var unknown = InDir("x.unknown");
            File.WriteAllText(unknown, "x");
            var files = new[] { MakePdf("a", 2), unknown };
            var list = (FileListBox)Field("fileListBox1").GetValue(Open(files));
            CollectionAssert.AreEqual(files, (ICollection)list.Files);
        }

        [STATestMethod]
        public void PdfAndTiffAreCachedSeparately()
        {
            var window = Open(MakePdf("a", 2));
            try
            {
                Call(window, "Concatenate");
                Call(window, "ConcatenateAndSaveAsTiff", 72f);
                Assert.AreEqual("%PDF", Signature(window, "concatTempFile"));
                Assert.AreEqual("II*\0", Signature(window, "concatTempTiffFile"));
            }
            finally
            {
                Call(window, "notifyTouch"); // deletes the temporary files
            }
            Assert.IsNull(Field("concatTempFile").GetValue(window));
            Assert.IsNull(Field("concatTempTiffFile").GetValue(window));
        }

        private static string Signature(MainWindow window, string field)
        {
            var bytes = File.ReadAllBytes((string)Field(field).GetValue(window));
            return Encoding.ASCII.GetString(bytes, 0, 4);
        }
    }
}
