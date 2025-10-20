using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace FirmanteSinCuenta.Modelos.DTOs
{
    /// <summary>
    /// Petición enviada desde el cliente al backend
    /// para incrustar la firma en el PDF.
    /// </summary>
    public class FirmaRequestDto
    {
        /// <summary>
        /// Identificador de la transacción (mismo de HashResponseDto).
        /// </summary>
        [JsonPropertyName("transactionId")]
        [JsonProperty("transactionId")]
        public string TransactionId { get; set; } = string.Empty;

        /// <summary>
        /// Contenedor de firma PKCS#7/CMS en Base64 generado en el navegador.
        /// </summary>
        [JsonPropertyName("pkcs7Base64")]
        [JsonProperty("pkcs7Base64")]
        public string Pkcs7Base64 { get; set; } = string.Empty;

        /// <summary>
        /// Certificado del firmante (.cer) en Base64 (para validación opcional).
        /// </summary>
        [JsonPropertyName("certificadoBase64")]
        [JsonProperty("certificadoBase64")]
        public string CertificadoBase64 { get; set; } = string.Empty;

        /// <summary>
        /// Fecha/hora de la firma según el cliente (opcional).
        /// </summary>
        [JsonPropertyName("fechaFirmaUtc")]
        [JsonProperty("fechaFirmaUtc")]
        public DateTime? FechaFirmaUtc { get; set; }
    }
}
