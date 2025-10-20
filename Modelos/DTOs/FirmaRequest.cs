using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Modelos.DTOs
{

    public class FirmaRequest
    {
        public int DocumentoId { get; set; }
        public string FirmaBase64 { get; set; }
        public string CertBase64 { get; set; }
    }
}
