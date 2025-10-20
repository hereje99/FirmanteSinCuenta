/**
 * Helpers para certificados (.cer) y claves (.key).
 * Nota: los .key de la FIEL SAT están cifrados con 3DES DER propietario.
 * Esto NO se puede descifrar con pkijs/forge directamente.
 * Requiere un módulo WebAssembly (OpenSSL compilado a WASM) o un servicio seguro.
 */

function parseCer(certBuffer) {
    try {
        const asn1 = asn1js.fromBER(certBuffer);
        if (asn1.offset === -1) throw new Error("Certificado inválido");

        // Retornamos el objeto ASN.1 crudo
        return asn1.result;
    } catch (err) {
        console.error("Error parseando .cer", err);
        return null;
    }
}

// Placeholder: sin implementación del descifrado .key SAT
async function decryptKeyFiel(keyBuffer, password) {
    throw new Error("Descifrado de .key FIEL no implementado. Requiere WASM/OpenSSL.");
}
