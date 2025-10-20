using System;
using System.Collections.Concurrent;

namespace FirmanteSinCuenta.Core.Storage
{
    /// <summary>
    /// Almacena temporalmente los PDFs preparados
    /// antes de ser firmados.
    /// </summary>
    public class TempDocumentStore
    {
        private readonly ConcurrentDictionary<string, byte[]> _storage = new();

        /// <summary>
        /// Guarda el PDF preparado.
        /// </summary>
        public byte[] SavePrepared(string transactionId, byte[] pdfBytes)
        {
            _storage[transactionId] = pdfBytes;
            return pdfBytes;
        }

        /// <summary>
        /// Obtiene el PDF preparado.
        /// </summary>
        public byte[]? GetPrepared(string transactionId)
        {
            return _storage.TryGetValue(transactionId, out var pdfBytes) ? pdfBytes : null;
        }

        /// <summary>
        /// Elimina un documento preparado (ej. al completar firma).
        /// </summary>
        public void Remove(string transactionId)
        {
            _storage.TryRemove(transactionId, out _);
        }
    }
}
