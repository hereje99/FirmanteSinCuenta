using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Modelos.DTOs
{
    public class FirmaFinalRequest
    {
        public string Token { get; set; }
        public string Pkcs7Base64 { get; set; }
    }
}
