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
using System.Security.Cryptography.Pkcs;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Cms;
using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Asn1.Oiw;
using X509AlgId = Org.BouncyCastle.Asn1.X509.AlgorithmIdentifier;
using DerNull = Org.BouncyCastle.Asn1.DerNull;
using NistOids = Org.BouncyCastle.Asn1.Nist.NistObjectIdentifiers;
using PkcsOids = Org.BouncyCastle.Asn1.Pkcs.PkcsObjectIdentifiers;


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
        //[HttpPost]
        //public IActionResult ObtenHASH([FromBody] HashRequest req)
        //{
        //    try
        //    {
        //        // 1. Guardar PDF base64 en archivo temporal
        //        var pdfBytes = Convert.FromBase64String(req.PdfBase64);
        //        var tempSrc = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_src.pdf");
        //        System.IO.File.WriteAllBytes(tempSrc, pdfBytes);

        //        // 2. Crear PDF temporal con espacio para firma (placeholder)
        //        var tempEmpty = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_empty.pdf");
        //        using (var reader = new PdfReader(tempSrc))
        //        using (var fos = new FileStream(tempEmpty, FileMode.Create, FileAccess.Write))
        //        {
        //            var signer = new PdfSigner(reader, fos, new StampingProperties().UseAppendMode());

        //            signer.SetFieldName("Signature1");
        //            signer.GetSignatureAppearance()
        //                .SetReason("Firma digital de aceptación")
        //                .SetPageRect(new Rectangle(100, 100, 200, 100))
        //                .SetPageNumber(1);

        //            var blank = new ExternalBlankSignatureContainer(
        //                iText.Kernel.Pdf.PdfName.Adobe_PPKLite,
        //                iText.Kernel.Pdf.PdfName.Adbe_pkcs7_detached);

        //            //signer.SignExternalContainer(blank, 8192); // espacio reservado
        //            //signer.SignExternalContainer(blank, 32768); // espacio reservado (32 KB)
        //            signer.SignExternalContainer(blank, 65536); // 64 KB
        //        }

        //        // 3. Leer bytes y extraer ByteRange
        //        var full = System.IO.File.ReadAllBytes(tempEmpty);
        //        var text = Encoding.ASCII.GetString(full);
        //        var match = Regex.Match(text, @"/ByteRange\s*\[\s*(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s*\]");
        //        if (!match.Success)
        //            return StatusCode(500, "No se encontró ByteRange en el PDF.");

        //        long a = long.Parse(match.Groups[1].Value);
        //        long b = long.Parse(match.Groups[2].Value);
        //        long c = long.Parse(match.Groups[3].Value);
        //        long d = long.Parse(match.Groups[4].Value);

        //        // 4. Calcular hash SHA-256 sobre los dos segmentos concatenados
        //        using var sha256 = SHA256.Create();
        //        sha256.TransformBlock(full, (int)a, (int)b, full, 0);
        //        sha256.TransformFinalBlock(full, (int)c, (int)d);
        //        var hash = sha256.Hash!;
        //        var hashB64 = Convert.ToBase64String(hash);

        //        // 5. Guardar PDF con placeholder en cache
        //        _cache[req.Token] = tempEmpty;
        //        try { System.IO.File.Delete(tempSrc); } catch { }

        //        return Ok(new { Hash = hashB64 });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, $"Error al preparar HASH: {ex.Message}");
        //    }
        //}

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

                    // SHA-256 (detached) compatible con Acrobat
                    var blank = new ExternalBlankSignatureContainer(
                        PdfName.Adobe_PPKLite,
                        PdfName.Adbe_pkcs7_detached
                    );

                    // reserva 64 KB
                    signer.SignExternalContainer(blank, 65536);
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

                // 4. Calcular hash **SHA-256** sobre los dos segmentos (bytes firmados)
                using var sha256 = SHA256.Create();
                sha256.TransformBlock(full, (int)a, (int)b, null, 0);
                sha256.TransformFinalBlock(full, (int)c, (int)d);
                var serverHashB64 = Convert.ToBase64String(sha256.Hash!);

                // 5. Guardar PDF con placeholder en cache
                _cache[req.Token] = tempEmpty;
                try { System.IO.File.Delete(tempSrc); } catch { }

                // log como el POC
                Console.WriteLine($"[HASH] token={req.Token} reservado=65536 bytes hashA={serverHashB64}");

                // 6. devolver hash + bytes a firmar (también en SHA1)
                var dataToSign = full
                    .Skip((int)a).Take((int)b)
                    .Concat(full.Skip((int)c).Take((int)d))
                    .ToArray();

                return Ok(new
                {
                    hash = serverHashB64,
                    dataToSign = Convert.ToBase64String(dataToSign)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al preparar HASH: {ex.Message}");
            }
        }




        /// <summary>
        /// 2️⃣ Recibe el PKCS#7 firmado y lo inyecta en el PDF
        /// </summary>
        //[HttpPost]
        //public IActionResult CierraFirma([FromBody] FirmaFinalRequest req)
        //{
        //    if (!_cache.ContainsKey(req.Token))
        //        return BadRequest("Token inválido o expirado."); 

        //    var emptyTemp = _cache[req.Token];
        //    var finalTemp = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_signed.pdf");

        //    try
        //    {
        //        var pkcs7 = Convert.FromBase64String(req.Pkcs7Base64);
        //        var container = new MyExternalSignatureContainer(pkcs7);

        //        using (var reader = new PdfReader(emptyTemp))
        //        using (var os = new FileStream(finalTemp, FileMode.Create, FileAccess.Write))
        //        using (var pdfDoc = new PdfDocument(reader, new PdfWriter(os)))
        //        {
        //            PdfSigner.SignDeferred(pdfDoc, "Signature1", os, container);
        //        }

        //        var finalBytes = System.IO.File.ReadAllBytes(finalTemp);

        //        try { System.IO.File.Delete(emptyTemp); } catch { }
        //        try { System.IO.File.Delete(finalTemp); } catch { }
        //        _cache.Remove(req.Token);

        //        return File(finalBytes, "application/pdf", "documento_firmado.pdf");
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, $"Error al cerrar firma: {ex.Message}");
        //    }
        //}

        [HttpPost]
        public IActionResult CierraFirma([FromBody] FirmaFinalRequest req)
        {
            if (!_cache.ContainsKey(req.Token))
                return BadRequest("Token inválido o expirado.");

            var emptyTemp = _cache[req.Token];
            var finalTemp = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_signed.pdf");

            try
            {
                // ===== A. recalcular hash del PDF reservado (el que tiene el hueco) =====
                var preparedBytes = System.IO.File.ReadAllBytes(emptyTemp);
                var txt = Encoding.ASCII.GetString(preparedBytes);
                var m = Regex.Match(txt, @"/ByteRange\s*\[\s*(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s*\]");
                if (!m.Success)
                    return StatusCode(500, "No se encontró ByteRange en el PDF reservado.");

                var a = int.Parse(m.Groups[1].Value);
                var b = int.Parse(m.Groups[2].Value);
                var c = int.Parse(m.Groups[3].Value);
                var d = int.Parse(m.Groups[4].Value);

                // ahora en SHA-256 (debe coincidir con lo reservado)
                using var sha = SHA256.Create();
                sha.TransformBlock(preparedBytes, a, b, null, 0);
                sha.TransformFinalBlock(preparedBytes, c, d);
                var serverHash = sha.Hash!;
                var serverHashB64 = Convert.ToBase64String(serverHash);
                Console.WriteLine($"[CierraFirma] token={req.Token} hashServidor={serverHashB64}");

                // ===== B. decidir de dónde sale el CMS que vamos a meter =====
                byte[] cmsFinal;

                // ----- B1. ruta nueva: vino firma cruda + cer (del SAT) -----
                if (!string.IsNullOrWhiteSpace(req.SignatureRawBase64) &&
                    !string.IsNullOrWhiteSpace(req.CertBase64))
                {
                    var sigBytes = Convert.FromBase64String(req.SignatureRawBase64); // RSA(hash)
                    var certBytes = Convert.FromBase64String(req.CertBase64);        // DER

                    // leer cert BC
                    var certParser = new Org.BouncyCastle.X509.X509CertificateParser();
                    var bcCert = certParser.ReadCertificate(certBytes);

                    // 1. atributos firmados (orden clásico: contentType, messageDigest, signingTime)
                    var signedAttrsVec = new Org.BouncyCastle.Asn1.Asn1EncodableVector();

                    // content-type = data
                    signedAttrsVec.Add(new Org.BouncyCastle.Asn1.Cms.Attribute(
                        Org.BouncyCastle.Asn1.Cms.CmsAttributes.ContentType,
                        new Org.BouncyCastle.Asn1.DerSet(Org.BouncyCastle.Asn1.Pkcs.PkcsObjectIdentifiers.Data)
                    ));

                    // message-digest = hash que acabamos de calcular del PDF reservado
                    signedAttrsVec.Add(new Org.BouncyCastle.Asn1.Cms.Attribute(
                        Org.BouncyCastle.Asn1.Cms.CmsAttributes.MessageDigest,
                        new Org.BouncyCastle.Asn1.DerSet(new Org.BouncyCastle.Asn1.DerOctetString(serverHash))
                    ));

                    // signing-time (opcional, pero Acrobat lo muestra)
                    signedAttrsVec.Add(new Org.BouncyCastle.Asn1.Cms.Attribute(
                        Org.BouncyCastle.Asn1.Cms.CmsAttributes.SigningTime,
                        new Org.BouncyCastle.Asn1.DerSet(new Org.BouncyCastle.Asn1.Cms.Time(DateTime.UtcNow))
                    ));

                    var signedAttrsSet = new Org.BouncyCastle.Asn1.DerSet(signedAttrsVec);

                    // 2. identificador del firmante = issuer+serial del certificado SAT
                    var sid = new Org.BouncyCastle.Asn1.Cms.SignerIdentifier(
                        new Org.BouncyCastle.Asn1.Cms.IssuerAndSerialNumber(
                            bcCert.IssuerDN,
                            bcCert.SerialNumber
                        )
                    );

                    // 3. algoritmos (antes IdSha1 / Sha1WithRsaEncryption)
                    var digAlgId = new X509AlgId(NistOids.IdSha256, DerNull.Instance);
                    var sigAlgId = new X509AlgId(PkcsOids.Sha256WithRsaEncryption, DerNull.Instance);

                    // 4. signerInfo
                    var signerInfo = new Org.BouncyCastle.Asn1.Cms.SignerInfo(
                        sid,
                        digAlgId,
                        signedAttrsSet,
                        sigAlgId,
                        new Org.BouncyCastle.Asn1.DerOctetString(sigBytes), // firma cruda que vino del front
                        null
                    );

                    // 5. meter el certificado dentro del CMS (esto es lo que nos faltaba 👇)
                    var certSet = new Org.BouncyCastle.Asn1.DerSet(bcCert.CertificateStructure);

                    // 6. construir SignedData → ContentInfo
                    var digestAlgos = new Org.BouncyCastle.Asn1.DerSet(digAlgId);
                    var signerInfos = new Org.BouncyCastle.Asn1.DerSet(signerInfo);
                    var encapContentInfo = new Org.BouncyCastle.Asn1.Cms.ContentInfo(
                        Org.BouncyCastle.Asn1.Pkcs.PkcsObjectIdentifiers.Data,
                        null // detached
                    );

                    var signedData = new Org.BouncyCastle.Asn1.Cms.SignedData(
                        digestAlgos,
                        encapContentInfo,
                        certSet,
                        null,
                        signerInfos
                    );

                    var cms = new Org.BouncyCastle.Asn1.Cms.ContentInfo(
                        Org.BouncyCastle.Asn1.Pkcs.PkcsObjectIdentifiers.SignedData,
                        signedData
                    );

                    cmsFinal = cms.GetEncoded();
                    Console.WriteLine($"[CMS] rebuilt len={cmsFinal.Length}");
                }
                else
                {
                    // ----- B2. ruta vieja: el front sí mandó pkcs7 completo -----
                    if (string.IsNullOrWhiteSpace(req.Pkcs7Base64))
                        return BadRequest("No se recibió pkcs7Base64 ni firma cruda.");

                    var pkcs7 = Convert.FromBase64String(req.Pkcs7Base64);

                    // intentar normalizar con BC
                    try
                    {
                        var bcCms = new Org.BouncyCastle.Cms.CmsSignedData(pkcs7);
                        cmsFinal = bcCms.GetEncoded();
                        Console.WriteLine($"[CMS] normalized len={cmsFinal.Length}");
                    }
                    catch
                    {
                        cmsFinal = pkcs7;
                        Console.WriteLine("[CMS] no se pudo normalizar, usando CMS original");
                    }

                    // validar que el messageDigest que viene adentro coincide con el del PDF
                    try
                    {
                        var signed = new System.Security.Cryptography.Pkcs.SignedCms();
                        signed.Decode(cmsFinal);
                        var si = signed.SignerInfos[0];
                        Console.WriteLine($"[CMS] SignerInfos count = {signed.SignerInfos.Count}");
                        foreach (var attr in si.SignedAttributes)
                        {
                            Console.WriteLine($"[CMS] signedAttr: {attr.Oid.Value} ({attr.Oid.FriendlyName})");
                            if (attr.Oid.Value == "1.2.840.113549.1.9.4") // messageDigest
                            {
                                var oct = attr.Values[0].RawData;
                                byte[] digestBytes;
                                if (oct.Length >= 2 && oct[0] == 0x04 && (oct[1] == 0x14 || oct[1] == 0x20))
                                    digestBytes = oct.Skip(2).ToArray(); // quita tag+len
                                else
                                    digestBytes = oct;

                                var mdB64 = Convert.ToBase64String(digestBytes);
                                Console.WriteLine($"[CMS] messageDigest (OCTET) B64 = {mdB64}");
                                if (mdB64 != serverHashB64)
                                    return BadRequest("messageDigest del CMS no coincide con el PDF reservado.");
                            }
                        }
                    }
                    catch (Exception exCms)
                    {
                        Console.WriteLine("[CMS] error al decodificar CMS: " + exCms.Message);
                    }
                }

                // ===== C. validar hueco en el PDF =====
                string sigName;
                int reservedBinLen;
                using (var preReader = new PdfReader(emptyTemp))
                using (var preDoc = new PdfDocument(preReader))
                {
                    var su = new SignatureUtil(preDoc);
                    var names = su.GetSignatureNames();
                    sigName = names.Contains("Signature1") ? "Signature1" : names[0];

                    var dict = su.GetSignatureDictionary(sigName);
                    var subFilter = dict.GetAsName(PdfName.SubFilter);
                    var contents = dict.GetAsString(PdfName.Contents);
                    var byteRangeArr = dict.GetAsArray(PdfName.ByteRange);

                    reservedBinLen = (contents != null ? contents.GetValueBytes().Length : 0) / 2;
                    Console.WriteLine($"[PRE] sigName={sigName} SubFilter={subFilter} reservedBinLen={reservedBinLen} byteRange={byteRangeArr}");
                    Console.WriteLine($"[PRE] cmsLen={cmsFinal.Length}");

                    if (cmsFinal.Length > reservedBinLen)
                        return BadRequest($"CMS ({cmsFinal.Length}) excede espacio reservado ({reservedBinLen}).");
                }

                // ===== D. inyectar CMS en append =====
                using (var reader = new PdfReader(emptyTemp))
                using (var os = new FileStream(finalTemp, FileMode.Create, FileAccess.Write))
                using (var pdfDoc = new PdfDocument(reader, new PdfWriter(os), new StampingProperties().UseAppendMode()))
                {
                    var container = new MyExternalSignatureContainer(cmsFinal);
                    PdfSigner.SignDeferred(pdfDoc, sigName, os, container);
                }

                // ===== E. post-check para ver cuánto quedó en Contents =====
                using (var postReader = new PdfReader(finalTemp))
                using (var postDoc = new PdfDocument(postReader))
                {
                    var su2 = new SignatureUtil(postDoc);
                    var dict2 = su2.GetSignatureDictionary("Signature1");
                    var contents2 = dict2.GetAsString(PdfName.Contents);
                    int postHexLen = contents2 != null ? contents2.GetValueBytes().Length : 0;
                    Console.WriteLine($"[POST] contentsHexLen={postHexLen} (bin={postHexLen / 2})");
                }

                var finalBytes = System.IO.File.ReadAllBytes(finalTemp);

                // ===== F. verificación técnica (iText) =====
                using (var vr = new PdfReader(finalTemp))
                using (var vd = new PdfDocument(vr))
                {
                    var su = new SignatureUtil(vd);
                    var name = su.GetSignatureNames().First();
                    var pk = su.ReadSignatureData(name);

                    Console.WriteLine($"[VERIFY] name={name}");
                    Console.WriteLine($"[VERIFY] integrity={pk.VerifySignatureIntegrityAndAuthenticity()}");
                }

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
