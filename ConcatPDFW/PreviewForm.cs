using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;

using Ujihara.PDF;
using System.IO;
using System.Security;

namespace Ujihara.ConcatPDF
{
    public partial class PreviewForm : Form
    {
        PDFLibNet.PDFWrapper pdfDoc = new PDFLibNet.PDFWrapper("");
        string currentUrlOfPdf = null;
        bool isPdf;
        int pageCount;
        int currentPage;    // 1-based
        int wheelDelta;
        public ListenPasswordWithFileNameHandler QueryPassword;

        public PreviewForm()
        {
            InitializeComponent();
            UpdateNavigation();
        }

        /// <summary>
        /// Shows the first page of a PDF or image file.
        /// </summary>
        public void LoadImage(string url, ref byte[] password)
        {
            if (currentUrlOfPdf == url)
                return;

            Clear();
            try
            {
                var bytes = LibPDFTools.GetBytes(url);
                isPdf = LibPDFTools.GetImageFileType(bytes) == ImageFileType.PDF;
                if (isPdf)
                {
                    LoadPdf(url, bytes, ref password);
                    pageCount = pdfDoc.PageCount;
                }
                else
                {
                    // The stream has to be kept open while the image is used.
                    var image = Image.FromStream(new MemoryStream(bytes));
                    pictureBox.Image = image;
                    // Pages of TIFF. Other formats, including animated GIF, have one page.
                    pageCount = Array.IndexOf(image.FrameDimensionsList, FrameDimension.Page.Guid) >= 0
                        ? image.GetFrameCount(FrameDimension.Page) : 1;
                }
                ShowPage(1);
                currentUrlOfPdf = url;
            }
            catch (Exception)
            {
                Clear();
                throw;
            }
        }

        private void LoadPdf(string url, byte[] bytes, ref byte[] password)
        {
            byte[] newPassword = password;
            while (true)
            {
                try
                {
                    if (newPassword != null)
                        pdfDoc.OwnerPassword = iTextSharp.text.pdf.PdfEncodings.ConvertToString(newPassword, iTextSharp.text.pdf.PdfObject.TEXT_PDFDOCENCODING);
                    // PDFLibNet does not close encrypted files opened by their paths.
                    if (!pdfDoc.LoadPDF(new MemoryStream(bytes)))
                        throw new IOException("Cannot open " + url);
                    password = newPassword;
                    return;
                }
                catch (SecurityException)
                {
                    if (QueryPassword == null)
                        throw;
                    newPassword = QueryPassword(url);
                    if (newPassword == null)
                        throw;
                }
            }
        }

        private void Clear()
        {
            SetImage(null);
            currentUrlOfPdf = null;
            pageCount = 0;
            currentPage = 0;
            wheelDelta = 0;
            UpdateNavigation();
        }

        private void SetImage(Image image)
        {
            var oldImage = pictureBox.Image;
            pictureBox.Image = image;
            if (oldImage != null)
                oldImage.Dispose();
        }

        /// <summary>
        /// Shows a page. Page numbers out of the file are changed to the first or the last page.
        /// </summary>
        private void ShowPage(int page)
        {
            page = Math.Max(1, Math.Min(page, pageCount));
            if (pageCount == 0 || page == currentPage)
                return;

            if (isPdf)
            {
                SetImage(RenderPdfPage(page));
            }
            else if (pageCount > 1)
            {
                pictureBox.Image.SelectActiveFrame(FrameDimension.Page, page - 1);
                pictureBox.Invalidate();
            }
            currentPage = page;
            UpdateNavigation();
        }

        private Image RenderPdfPage(int page)
        {
            pdfDoc.CurrentPage = page;
            pdfDoc.CurrentX = 0;
            pdfDoc.CurrentY = 0;
            pdfDoc.RenderDPI = 72;
            using (var oPictureBox = new PictureBox())
            {
                pdfDoc.RenderPage(oPictureBox.Handle);

                var pageBuffer = new Bitmap(pdfDoc.PageWidth, pdfDoc.PageHeight);
                pdfDoc.ClientBounds = new System.Drawing.Rectangle(0, 0, pdfDoc.PageWidth, pdfDoc.PageHeight);
                using (var g = Graphics.FromImage(pageBuffer))
                {
                    var hdc = g.GetHdc();
                    pdfDoc.DrawPageHDC(hdc);
                    g.ReleaseHdc();
                }
                return pageBuffer;
            }
        }

        private void UpdateNavigation()
        {
            pageLabel.Text = pageCount == 0 ? "" : currentPage + " / " + pageCount;
            previousButton.Enabled = currentPage > 1;
            nextButton.Enabled = currentPage < pageCount;
        }

        private void previousButton_Click(object sender, EventArgs e)
        {
            ShowPage(currentPage - 1);
        }

        private void nextButton_Click(object sender, EventArgs e)
        {
            ShowPage(currentPage + 1);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.PageUp:
                case Keys.Left:
                case Keys.Up:
                    ShowPage(currentPage - 1);
                    return true;
                case Keys.PageDown:
                case Keys.Right:
                case Keys.Down:
                    ShowPage(currentPage + 1);
                    return true;
                case Keys.Home:
                    ShowPage(1);
                    return true;
                case Keys.End:
                    ShowPage(pageCount);
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            // Touch pads send fractions of a notch.
            wheelDelta += e.Delta;
            int notches = wheelDelta / SystemInformation.MouseWheelScrollDelta;
            if (notches != 0)
            {
                wheelDelta -= notches * SystemInformation.MouseWheelScrollDelta;
                ShowPage(currentPage - notches);
            }
        }

        private void PreviewForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            SetImage(null);
            pdfDoc.Dispose();
        }
    }
}
