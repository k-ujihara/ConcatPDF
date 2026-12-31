/*
    Copyright 2003, 2004, 2012 by Kazuya Ujihara. 
  
    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program.  If not, see <http://www.gnu.org/licenses/>.
 */

using System;

namespace Ujihara.PDF
{
    public enum PdfEncryptionMethod
    {
        None,
        RC4_40,
        RC4_128,
        AES_128,
        /// <summary>AES-256 of Acrobat 9 (revision 5), which is the only one iTextSharp 5 supports.</summary>
        AES_256,
    }

    public class PdfEncryptInfo
    {
        public string ownerPassword { get; set; }
        public string userPassword { get; set; }
        public PdfEncryptionMethod method { get; set; }
        public int permissions { get; set; }

        public PdfEncryptInfo()
        {
        }

        public PdfEncryptInfo(PdfEncryptionMethod method, string userPassword, string ownerPassword, int permissions)
        {
            this.method = method;
            this.userPassword = userPassword;
            this.ownerPassword = ownerPassword;
            this.permissions = permissions;
        }

        /// <summary>
        /// Converts the name used in the command line. The numbers mean RC4 for compatibility.
        /// </summary>
        public static PdfEncryptionMethod ParseMethod(string name)
        {
            switch (name.ToLowerInvariant())
            {
                case "40":
                    return PdfEncryptionMethod.RC4_40;
                case "128":
                    return PdfEncryptionMethod.RC4_128;
                case "aes128":
                    return PdfEncryptionMethod.AES_128;
                case "aes256":
                    return PdfEncryptionMethod.AES_256;
                default:
                    throw new ArgumentException("Unknown encryption method '" + name + "'.");
            }
        }
    }
}
