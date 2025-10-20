using iText.Kernel.Pdf;
using iText.Signatures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Utils
{
    public class MyExternalSignatureContainer : IExternalSignatureContainer
    {
        private readonly byte[] _firma;
        public MyExternalSignatureContainer(byte[] firma)
        {
            _firma = firma ?? throw new ArgumentNullException(nameof(firma));
        }

        public byte[] Sign(Stream data)
        {
            return _firma;
        }

        public void ModifySigningDictionary(PdfDictionary signDic)
        {
            signDic.Put(PdfName.Filter, PdfName.Adobe_PPKLite);
            signDic.Put(PdfName.SubFilter, PdfName.ETSI_CAdES_DETACHED);
        }
    }
}
