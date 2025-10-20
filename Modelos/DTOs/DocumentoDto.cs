using System;
using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace FirmanteSinCuenta.Modelos.DTOs
{
    /// <summary>
    /// DTO que representa un documento enviado al servicio para preparar/firmar.
    /// Las propiedades JSON están configuradas para devolver nombres con la primera
    /// letra en minúscula, tal como requiere la API.
    /// </summary>
    public class DocumentoDto
    {
        /// <summary>
        /// Identificador único de la transacción/documento (GUID como string).
        /// </summary>
        [JsonPropertyName("id")]
        [JsonProperty("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Nombre del archivo (p. ej. "contrato.pdf").
        /// </summary>
        [JsonPropertyName("nombre")]
        [JsonProperty("nombre")]
        public string Nombre { get; set; } = string.Empty;

        /// <summary>
        /// Contenido del documento codificado en Base64 (PDF).
        /// </summary>
        [JsonPropertyName("contenidoBase64")]
        [JsonProperty("contenidoBase64")]
        public string ContenidoBase64 { get; set; } = string.Empty;

        /// <summary>
        /// Tipo MIME del documento. Por defecto "application/pdf".
        /// </summary>
        [JsonPropertyName("mimeType")]
        [JsonProperty("mimeType")]
        public string MimeType { get; set; } = "application/pdf";

        /// <summary>
        /// Tamaño en bytes del documento original (opcional, para uso informativo).
        /// </summary>
        [JsonPropertyName("tamanoBytes")]
        [JsonProperty("tamanoBytes")]
        public long TamanoBytes { get; set; }

        /// <summary>
        /// Fecha de creación/registro del DTO en UTC.
        /// </summary>
        [JsonPropertyName("fechaCreacionUtc")]
        [JsonProperty("fechaCreacionUtc")]
        public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;
    }
}
