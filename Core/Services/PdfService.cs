using System;
using System.IO;
using System.Security.Cryptography;
using FirmanteSinCuenta.Modelos.DTOs;
using FirmanteSinCuenta.Core.Storage;
using iText.Kernel.Pdf;
using iText.Signatures;
using iText.Forms;
using iText.Forms.Fields;

namespace FirmanteSinCuenta.Core.Services
{
    /// <summary>
    /// Servicio para preparar documentos PDF para ser firmados
    /// usando el modelo de firma diferida (firma externa).
    /// </summary>
    public class PdfService
    {
        private readonly TempDocumentStore _store;
        private const string SignatureFieldName = "Signature1";

        public PdfService(TempDocumentStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>
        /// Prepara el PDF agregando un contenedor de firma vacío
        /// y calcula el hash (SHA-256) de los rangos de bytes que serán firmados.
        /// </summary>
        public HashResponseDto PrepararDocumentoParaFirma(DocumentoDto documento)
        {
            if (documento == null) throw new ArgumentNullException(nameof(documento));
            if (string.IsNullOrWhiteSpace(documento.ContenidoBase64))
                throw new ArgumentException("El documento no contiene datos.");

            var pdfBytes = Convert.FromBase64String(documento.ContenidoBase64);
            var transactionId = Guid.NewGuid().ToString("N");

            // 1. Crear PDF con espacio reservado para firma
            using var preparedStream = new MemoryStream();
            using (var reader = new PdfReader(new MemoryStream(pdfBytes)))
            {
                var signer = new PdfSigner(reader, preparedStream, new StampingProperties());
                signer.SetFieldName(SignatureFieldName);

                var appearance = signer.GetSignatureAppearance();
                appearance
                    .SetReason("Firma electrónica")
                    .SetLocation("MX")
                    .SetReuseAppearance(false);

                IExternalSignatureContainer external = new ExternalBlankSignatureContainer(
                    PdfName.Adobe_PPKLite,
                    PdfName.Adbe_pkcs7_detached
                );

                signer.SignExternalContainer(external, 16 * 1024); // reservar 16KB
            }

            var preparedBytes = preparedStream.ToArray();

            // 2. Calcular el hash de los rangos ByteRange
            byte[] digest;
            using (var ms = new MemoryStream(preparedBytes))
            using (var reader2 = new PdfReader(ms))
            using (var pdfDoc = new PdfDocument(reader2))
            {
                // Usar GetAllFormFields() (algunas versiones de iText lo exponen así)
                var acroForm = PdfAcroForm.GetAcroForm(pdfDoc, false);
                var fields = acroForm.GetAllFormFields(); // IDictionary<string, PdfFormField>

                if (!fields.ContainsKey(SignatureFieldName))
                    throw new InvalidOperationException("No se encontró el campo de firma en el PDF preparado.");

                var sigField = fields[SignatureFieldName];

                // Obtener el diccionario de la firma desde el widget (valor /V)
                var widgets = sigField.GetWidgets();
                if (widgets == null || widgets.Count == 0)
                    throw new InvalidOperationException("El campo de firma no contiene widgets.");

                var widget = widgets[0];
                var sigDict = widget.GetPdfObject().GetAsDictionary(PdfName.V);
                if (sigDict == null)
                    throw new InvalidOperationException("No se encontró el diccionario de firma (V) en el campo.");

                var byteRangeArray = sigDict.GetAsArray(PdfName.ByteRange);
                if (byteRangeArray == null || byteRangeArray.Size() != 4)
                    throw new InvalidOperationException("ByteRange inválido en el PDF preparado.");

                long start1 = byteRangeArray.GetAsNumber(0).LongValue();
                long length1 = byteRangeArray.GetAsNumber(1).LongValue();
                long start2 = byteRangeArray.GetAsNumber(2).LongValue();
                long length2 = byteRangeArray.GetAsNumber(3).LongValue();

                // Validaciones básicas
                if (start1 < 0 || length1 < 0 || start2 < 0 || length2 < 0)
                    throw new InvalidOperationException("ByteRange contiene valores negativos.");

                if (start1 + length1 > preparedBytes.Length || start2 + length2 > preparedBytes.Length)
                    throw new InvalidOperationException("ByteRange excede el tamaño del PDF preparado.");

                using var sha256 = SHA256.Create();
                // Hashear los dos rangos
                sha256.TransformBlock(preparedBytes, (int)start1, (int)length1, null, 0);
                sha256.TransformFinalBlock(preparedBytes, (int)start2, (int)length2);
                digest = sha256.Hash!;
            }

            // 3. Guardar el PDF preparado en memoria
            _store.SavePrepared(transactionId, preparedBytes);

            return new HashResponseDto
            {
                TransactionId = transactionId,
                Algoritmo = "SHA256",
                HashBase64 = Convert.ToBase64String(digest),
                NombreDocumento = documento.Nombre
            };
        }
    }
}
