using Core.Utils;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Signatures;
using Microsoft.AspNetCore.Mvc;
using Modelos.DTOs;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Path = System.IO.Path;

namespace REST_FSC.Controllers
{
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class FirmaController : ControllerBase
    {
        // Cache temporal: token -> archivo PDF con placeholder
        private static readonly Dictionary<string, string> _cache = new();

        /// <summary>
        /// 1️⃣ Genera PDF con placeholder y devuelve el hash SHA-256 a firmar
        /// </summary>
        [HttpPost]
        public IActionResult ObtenHASH([FromBody] HashRequest req)
        {
            try
            {
                // 1. Guardar PDF base64 en archivo temporal
                var pdfBytes = Convert.FromBase64String(req.PdfBase64);
                var tempSrc = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_src.pdf");
                System.IO.File.WriteAllBytes(tempSrc, pdfBytes);

                // 2. Crear PDF temporal con espacio para firma (placeholder)
                var tempEmpty = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_empty.pdf");
                using (var reader = new PdfReader(tempSrc))
                using (var fos = new FileStream(tempEmpty, FileMode.Create, FileAccess.Write))
                {
                    var signer = new PdfSigner(reader, fos, new StampingProperties().UseAppendMode());

                    signer.SetFieldName("Signature1");
                    signer.GetSignatureAppearance()
                        .SetReason("Firma digital de aceptación")
                        .SetPageRect(new Rectangle(100, 100, 200, 100))
                        .SetPageNumber(1);

                    var blank = new ExternalBlankSignatureContainer(
                        iText.Kernel.Pdf.PdfName.Adobe_PPKLite,
                        iText.Kernel.Pdf.PdfName.Adbe_pkcs7_detached);

                    signer.SignExternalContainer(blank, 8192); // espacio reservado
                }

                // 3. Leer bytes y extraer ByteRange
                var full = System.IO.File.ReadAllBytes(tempEmpty);
                var text = Encoding.ASCII.GetString(full);
                var match = Regex.Match(text, @"/ByteRange\s*\[\s*(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s*\]");
                if (!match.Success)
                    return StatusCode(500, "No se encontró ByteRange en el PDF.");

                long a = long.Parse(match.Groups[1].Value);
                long b = long.Parse(match.Groups[2].Value);
                long c = long.Parse(match.Groups[3].Value);
                long d = long.Parse(match.Groups[4].Value);

                // 4. Calcular hash SHA-256 sobre los dos segmentos concatenados
                using var sha256 = SHA256.Create();
                sha256.TransformBlock(full, (int)a, (int)b, full, 0);
                sha256.TransformFinalBlock(full, (int)c, (int)d);
                var hash = sha256.Hash!;
                var hashB64 = Convert.ToBase64String(hash);

                // 5. Guardar PDF con placeholder en cache
                _cache[req.Token] = tempEmpty;
                try { System.IO.File.Delete(tempSrc); } catch { }

                return Ok(new { Hash = hashB64 });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al preparar HASH: {ex.Message}");
            }
        }

        /// <summary>
        /// 2️⃣ Recibe el PKCS#7 firmado y lo inyecta en el PDF
        /// </summary>
        [HttpPost]
        public IActionResult CierraFirma([FromBody] FirmaFinalRequest req)
        {
            if (!_cache.ContainsKey(req.Token))
                return BadRequest("Token inválido o expirado."); 

            var emptyTemp = _cache[req.Token];
            var finalTemp = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_signed.pdf");

            try
            {
                var pkcs7 = Convert.FromBase64String(req.Pkcs7Base64);
                var container = new ExternalSignatureContainer(pkcs7);

                using (var reader = new PdfReader(emptyTemp))
                using (var os = new FileStream(finalTemp, FileMode.Create, FileAccess.Write))
                using (var pdfDoc = new PdfDocument(reader, new PdfWriter(os)))
                {
                    PdfSigner.SignDeferred(pdfDoc, "Signature1", os, container);
                }

                var finalBytes = System.IO.File.ReadAllBytes(finalTemp);

                try { System.IO.File.Delete(emptyTemp); } catch { }
                try { System.IO.File.Delete(finalTemp); } catch { }
                _cache.Remove(req.Token);

                return File(finalBytes, "application/pdf", "documento_firmado.pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al cerrar firma: {ex.Message}");
            }
        }
    }
}
