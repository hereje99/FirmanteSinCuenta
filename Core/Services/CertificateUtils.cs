using System;
using System.IO;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.OpenSsl;

namespace FirmanteSinCuenta.Core.Services
{
    /// <summary>
    /// Utilidades para manejo de certificados X.509.
    /// </summary>
    public static class CertificateUtils
    {
        /// <summary>
        /// Carga un certificado X.509 desde bytes DER.
        /// </summary>
        public static X509Certificate LoadCertificate(byte[] cerBytes)
        {
            var parser = new X509CertificateParser();
            return parser.ReadCertificate(cerBytes);
        }

        /// <summary>
        /// Exporta un certificado a formato PEM.
        /// </summary>
        public static string ExportToPem(X509Certificate cert)
        {
            using var sw = new StringWriter();
            var pemWriter = new PemWriter(sw);
            pemWriter.WriteObject(cert);
            pemWriter.Writer.Flush();
            return sw.ToString();
        }
    }
}
