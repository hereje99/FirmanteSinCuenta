using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace FirmanteSinCuenta.Modelos.DTOs
{
    /// <summary>
    /// Respuesta devuelta por el backend en la fase de preparación.
    /// Incluye el hash del documento a firmar y el identificador de transacción.
    /// </summary>
    public class HashResponseDto
    {
        /// <summary>
        /// Identificador único de la transacción.
        /// </summary>
        [JsonPropertyName("transactionId")]
        [JsonProperty("transactionId")]
        public string TransactionId { get; set; } = string.Empty;

        /// <summary>
        /// Algoritmo usado para calcular el hash (ej. "SHA256").
        /// </summary>
        [JsonPropertyName("algoritmo")]
        [JsonProperty("algoritmo")]
        public string Algoritmo { get; set; } = "SHA256";

        /// <summary>
        /// Hash del documento en Base64.
        /// </summary>
        [JsonPropertyName("hashBase64")]
        [JsonProperty("hashBase64")]
        public string HashBase64 { get; set; } = string.Empty;

        /// <summary>
        /// Nombre del documento asociado (opcional).
        /// </summary>
        [JsonPropertyName("nombreDocumento")]
        [JsonProperty("nombreDocumento")]
        public string NombreDocumento { get; set; } = string.Empty;
    }
}
