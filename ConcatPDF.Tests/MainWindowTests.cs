using System;
using System.Collections;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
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
        [DataRow("en-US")]
        [DataRow("ja-JP")]
        public void WindowSizeIsUsable(string culture)
        {
            var oldCulture = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new CultureInfo(culture);
            try
            {
                var window = new MainWindow(new string[0]);
                GC.SuppressFinalize(window);
                Assert.AreNotEqual(IntPtr.Zero, window.Handle); // scales the window as when it is shown
                var list = (FileListBox)Field("fileListBox1").GetValue(window);

                Call(window, "SetWindowSize", null, null);
                Assert.AreEqual(new Size(600, 400), window.ClientSize);
                Assert.AreEqual(600, list.Right);

                Call(window, "SetWindowSize", 700, 500);
                Assert.AreEqual(new Size(700, 500), window.Size);

                Call(window, "SetWindowSize", 416, 39); // older versions may have saved this size
                Assert.AreEqual(new Size(416, 240), window.Size);
                Assert.IsTrue(list.Height > 50, "Height of the list is " + list.Height);
            }
            finally
            {
                Thread.CurrentThread.CurrentUICulture = oldCulture;
            }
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
