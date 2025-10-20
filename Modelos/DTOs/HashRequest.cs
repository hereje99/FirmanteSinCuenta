using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Modelos.DTOs
{
    public class HashRequest
    {
        public string PdfBase64 { get; set; }
        public string Token { get; set; }
    }
}
