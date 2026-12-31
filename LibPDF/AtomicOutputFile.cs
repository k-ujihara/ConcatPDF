using System;
using System.IO;

namespace Ujihara.PDF
{
    /// <summary>
    /// Writes to a temporary file in the same directory and replaces the destination only when <see cref="Commit"/> is called.
    /// The existing file is kept if anything fails before that, and it can be read as an input.
    /// </summary>
    public sealed class AtomicOutputFile : IDisposable
    {
        private readonly string path;
        private readonly string tempPath;

        public Stream Stream { get; private set; }

        public AtomicOutputFile(string path)
        {
            this.path = Path.GetFullPath(path);
            this.tempPath = Path.Combine(Path.GetDirectoryName(this.path), "~" + Guid.NewGuid().ToString("N") + ".tmp");
            this.Stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write);
        }

        public void Commit()
        {
            Stream.Dispose();
            if (File.Exists(path))
                File.Replace(tempPath, path, null, true);
            else
                File.Move(tempPath, path);
        }

        public void Dispose()
        {
            try
            {
                Stream.Dispose();
            }
            finally
            {
                File.Delete(tempPath); // does nothing after Commit
            }
        }
    }
}
