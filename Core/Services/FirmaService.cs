using System;
using System.IO;
using FirmanteSinCuenta.Core.Storage;
using FirmanteSinCuenta.Modelos.DTOs;
using iText.Kernel.Pdf;
using iText.Signatures;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Annot;
using iText.Kernel.Pdf.Xobject;
using iText.Kernel.Pdf.Extgstate;
using iText.Kernel.Pdf.Tagutils;

namespace FirmanteSinCuenta.Core.Services
{
    /// <summary>
    /// Servicio encargado de incrustar el contenedor de firma
    /// PKCS#7 en el PDF preparado.
    /// </summary>
    public class FirmaService
    {
        private readonly TempDocumentStore _store;

        public FirmaService(TempDocumentStore store)
        {
            _store = store;
        }

        /// <summary>
        /// Incrusta la firma recibida del cliente en el PDF preparado.
        /// </summary>
        /// <param name="request">FirmaRequestDto con PKCS#7 en Base64</param>
        /// <returns>FirmaResponseDto con PDF final firmado</returns>
        public FirmaResponseDto IncrustarFirma(FirmaRequestDto request)
        {
            var preparedBytes = _store.GetPrepared(request.TransactionId);
            if (preparedBytes == null)
            {
                return new FirmaResponseDto
                {
                    TransactionId = request.TransactionId,
                    Success = false,
                    Mensaje = "No se encontró el documento preparado."
                };
            }

            byte[] signatureBytes;
            try
            {
                signatureBytes = Convert.FromBase64String(request.Pkcs7Base64);
            }
            catch (FormatException)
            {
                return new FirmaResponseDto
                {
                    TransactionId = request.TransactionId,
                    Success = false,
                    Mensaje = "pkcs7Base64 inválido."
                };
            }

            // Creamos streams en memoria para el PDF preparado y el resultado firmado
            using var preparedStream = new MemoryStream(preparedBytes);
            using var signedStream = new MemoryStream();

            // Construimos un PdfSigner apuntando al stream de salida
            var reader = new PdfReader(preparedStream);
            var signer = new PdfSigner(reader, signedStream, new StampingProperties());

            // Contenedor externo que devolverá el CMS (PKCS#7) tal cual lo recibió el servidor
            var external = new ExternalSignatureContainer(signatureBytes);

            // CORRECCIÓN: SignDeferred es estático en PdfSigner. Llamar con el PdfDocument.
            // Esto aplica el CMS que vino del cliente en el campo de firma reservado ("Signature1").
            PdfSigner.SignDeferred(signer.GetDocument(), "Signature1", signedStream, external);

            // Obtener bytes del PDF ya firmado
            signedStream.Flush();
            signedStream.Position = 0;
            var signedPdf = signedStream.ToArray();

            // (Opcional) eliminar el documento preparado del store si ya no es necesario
            _store.Remove(request.TransactionId);

            return new FirmaResponseDto
            {
                TransactionId = request.TransactionId,
                Success = true,
                Mensaje = "Documento firmado correctamente.",
                SignedPdfBase64 = Convert.ToBase64String(signedPdf)
            };
        }
    }

    /// <summary>
    /// Contenedor externo usado para incrustar la firma PKCS#7
    /// ya construida en el cliente.
    /// </summary>
    public class ExternalSignatureContainer : IExternalSignatureContainer
    {
        private readonly byte[] _cmsSignature;

        public ExternalSignatureContainer(byte[] cmsSignature)
        {
            _cmsSignature = cmsSignature ?? throw new ArgumentNullException(nameof(cmsSignature));
        }

        /// <summary>
        /// Devuelve el CMS proporcionado por el cliente — iText lo insertará en el PDF.
        /// </summary>
        public byte[] Sign(Stream data)
        {
            // data contiene los bytes que iText puso para ser firmados (no es necesario usarlos aquí
            // porque el cliente ya generó el CMS correcto).
            return _cmsSignature;
        }

        /// <summary>
        /// Permite ajustar el diccionario de firma; establecemos SubFilter/Filter por seguridad.
        /// </summary>
        public void ModifySigningDictionary(iText.Kernel.Pdf.PdfDictionary signDic)
        {
            // Aseguramos que el campo tenga los valores esperados para una firma PKCS#7 detached.
            signDic.Put(iText.Kernel.Pdf.PdfName.Filter, new iText.Kernel.Pdf.PdfName("Adobe.PPKLite"));
            signDic.Put(iText.Kernel.Pdf.PdfName.SubFilter, new iText.Kernel.Pdf.PdfName("adbe.pkcs7.detached"));
        }
    }
}
