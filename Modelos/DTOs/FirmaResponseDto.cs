using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace FirmanteSinCuenta.Modelos.DTOs
{
    /// <summary>
    /// Respuesta del backend tras incrustar la firma en el PDF.
    /// </summary>
    public class FirmaResponseDto
    {
        /// <summary>
        /// Identificador de la transacción.
        /// </summary>
        [JsonPropertyName("transactionId")]
        [JsonProperty("transactionId")]
        public string TransactionId { get; set; } = string.Empty;

        /// <summary>
        /// Indica si la operación fue exitosa.
        /// </summary>
        [JsonPropertyName("success")]
        [JsonProperty("success")]
        public bool Success { get; set; }

        /// <summary>
        /// Mensaje de error o información adicional.
        /// </summary>
        [JsonPropertyName("mensaje")]
        [JsonProperty("mensaje")]
        public string Mensaje { get; set; } = string.Empty;

        /// <summary>
        /// Documento PDF firmado en Base64 (si success = true).
        /// </summary>
        [JsonPropertyName("signedPdfBase64")]
        [JsonProperty("signedPdfBase64")]
        public string SignedPdfBase64 { get; set; } = string.Empty;
    }
}
