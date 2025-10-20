using Microsoft.AspNetCore.Mvc;
using FirmanteSinCuenta.Modelos.DTOs;
using FirmanteSinCuenta.Core.Services;

namespace FirmanteSinCuenta.REST_FSC.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentController : ControllerBase
    {
        private readonly PdfService _pdfService;
        private readonly FirmaService _firmaService;

        public DocumentController(PdfService pdfService, FirmaService firmaService)
        {
            _pdfService = pdfService;
            _firmaService = firmaService;
        }

        /// <summary>
        /// Prepara un PDF para ser firmado: agrega campo de firma
        /// y devuelve el hash y transactionId.
        /// </summary>
        [HttpPost("preparar")]
        public ActionResult<HashResponseDto> Preparar([FromBody] DocumentoDto documento)
        {
            try
            {
                var response = _pdfService.PrepararDocumentoParaFirma(documento);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = $"Error preparando documento: {ex.Message}" });
            }
        }

        /// <summary>
        /// Incrusta la firma PKCS#7 enviada por el cliente en el PDF preparado.
        /// </summary>
        [HttpPost("incrustarFirma")]
        public ActionResult<FirmaResponseDto> IncrustarFirma([FromBody] FirmaRequestDto request)
        {
            try
            {
                var response = _firmaService.IncrustarFirma(request);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = $"Error incrustando firma: {ex.Message}" });
            }
        }
    }
}
