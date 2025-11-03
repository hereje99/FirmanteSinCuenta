async function toBase64(file) {
    return new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => {
            const base64 = reader.result.split(',')[1];
            resolve(base64);
        };
        reader.onerror = error => reject(error);
        reader.readAsDataURL(file);
    });
}

async function toBase64(file) {
    return new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result.split(',')[1]);
        reader.onerror = reject;
        reader.readAsDataURL(file);
    });
}

async function firmarPdfConFIEL(pdfFile, cerFile, keyFile, password) {
    const pdfBase64 = await toBase64(pdfFile);
    const cerBase64 = await toBase64(cerFile);
    const keyBase64 = await toBase64(keyFile);
    const token = crypto.randomUUID();

    // 1) pedir bytes a firmar (dataToSign)
    const resp = await fetch('https://localhost:7039/api/Firma/ObtenHASH', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ pdfBase64, token })
    });
    if (!resp.ok) { alert("Error al obtener hash: " + await resp.text()); return; }
    const data = await resp.json();
    const dataToSignB64 =
        data.dataToSign || data.DataToSign ||
        (data.data && data.data.dataToSign) ||
        (data.Data && data.Data.DataToSign);
    if (!dataToSignB64) { alert("El backend no devolvió dataToSign"); return; }

    const forge = window.forge, pki = forge.pki;

    // ----- certificado -----
    const certPem =
        '-----BEGIN CERTIFICATE-----\n' +
        cerBase64.match(/.{1,64}/g).join('\n') +
        '\n-----END CERTIFICATE-----';
    const cert = pki.certificateFromPem(certPem);

    // ----- clave privada .key (DER PKCS#8 cifrada SAT) -----
    const keyDer = forge.util.decode64(keyBase64);
    const asn1 = forge.asn1.fromDer(keyDer);
    const privInfo = pki.decryptPrivateKeyInfo(asn1, password);
    const privateKey = pki.privateKeyFromAsn1(privInfo);

    // ----- bytes exactos que reportó el backend -----
    const toSignBin = forge.util.decode64(dataToSignB64);        
    const p7 = forge.pkcs7.createSignedData();
    // añade el contenido externo (no se incrusta porque usamos detached)
    p7.content = forge.util.createBuffer(toSignBin, 'raw');

    p7.addCertificate(cert);
    p7.addSigner({
        key: privateKey,
        certificate: cert,
        digestAlgorithm: forge.pki.oids.sha256
    });

    // fuerza SHA-256 para el digest
    p7.sign({ detached: true, md: forge.md.sha256.create() });

    const der = forge.asn1.toDer(p7.toAsn1()).getBytes();
    const pkcs7Base64 = forge.util.encode64(der);

    // 3) mandar CMS al backend para inyección diferida
    const resFinal = await fetch('https://localhost:7039/api/Firma/CierraFirma', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ token, pkcs7Base64 })
    });

    if (!resFinal.ok) { alert('Error al cerrar firma: ' + await resFinal.text()); return; }

    const blob = await resFinal.blob();
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'documento_firmado.pdf';
    a.click();
    URL.revokeObjectURL(url);
}
