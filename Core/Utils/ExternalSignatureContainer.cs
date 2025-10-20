using iText.Kernel.Pdf;
using iText.Signatures;
using System.IO;

namespace Core.Utils
{
    public class ExternalSignatureContainer : IExternalSignatureContainer
    {
        private readonly byte[] _pkcs7;

        public ExternalSignatureContainer(byte[] pkcs7)
        {
            _pkcs7 = pkcs7 ?? throw new ArgumentNullException(nameof(pkcs7));
        }

        public byte[] Sign(Stream data) => _pkcs7;

        public void ModifySigningDictionary(PdfDictionary signDic)
        {
            // No hay que modificar nada, el diccionario ya está creado.
        }
    }
}
