public class FirmaFinalRequest
{
    public string Token { get; set; } = string.Empty;

    // ruta vieja (como antes)
    public string? Pkcs7Base64 { get; set; }

    // ruta nueva: el front te manda la firma cruda (RSA(PKCS#1 v1.5) sobre el hash)
    public string? SignatureRawBase64 { get; set; }

    // y el certificado .cer en base64 para poder armar el CMS aquí
    public string? CertBase64 { get; set; }
}
