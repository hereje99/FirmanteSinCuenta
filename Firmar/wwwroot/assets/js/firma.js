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

async function firmarPdfConFIEL(pdfFile, cerFile, keyFile, password) {
    const pdfBase64 = await toBase64(pdfFile);
    const cerBase64 = await toBase64(cerFile);
    const keyBase64 = await toBase64(keyFile);
    const token = crypto.randomUUID();

    // pedir hash + dataToSign
    const resp = await fetch('https://localhost:7039/api/Firma/ObtenHASH', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ pdfBase64, token })
    });
    if (!resp.ok) throw new Error(await resp.text());
    const data = await resp.json();

    const dataToSignB64 = data.dataToSign || data.DataToSign;
    if (!dataToSignB64) throw new Error("Backend no devolvió dataToSign");
    const toSignBin = forge.util.decode64(dataToSignB64);

    // cert + key
    const certPem = '-----BEGIN CERTIFICATE-----\n' + cerBase64.match(/.{1,64}/g).join('\n') + '\n-----END CERTIFICATE-----';
    const cert = forge.pki.certificateFromPem(certPem);
    const keyDer = forge.util.decode64(keyBase64);
    const asn1 = forge.asn1.fromDer(keyDer);
    const privInfo = forge.pki.decryptPrivateKeyInfo(asn1, password);
    const privateKey = forge.pki.privateKeyFromAsn1(privInfo);

    // sha256 de los bytes reales
    //const md = forge.md.sha256.create();
    //md.update(toSignBin, 'binary');
    //const digestBin = md.digest().getBytes();

    const md = forge.md.sha1.create();
    md.update(toSignBin);
    const digestBin = md.digest().getBytes();

    // PKCS#7 detached con SOLO contentType + messageDigest
    const p7 = forge.pkcs7.createSignedData();
    p7.content = new forge.util.ByteBuffer(toSignBin);
    p7.addCertificate(cert);
    p7.addSigner({
        key: privateKey,
        certificate: cert,
        //digestAlgorithm: forge.pki.oids.sha256,
        digestAlgorithm: forge.pki.oids.sha1,
        authenticatedAttributes: [
            { type: forge.pki.oids.contentType, value: forge.pki.oids.data },
            { type: forge.pki.oids.messageDigest, value: digestBin },
            { type: forge.pki.oids.signingTime, value: new Date() }
        ]
    });
    p7.sign({ detached: true });

    const pkcs7Der = forge.asn1.toDer(p7.toAsn1()).getBytes();
    const pkcs7B64 = forge.util.encode64(pkcs7Der);

    // cerrar en B
    const resFinal = await fetch('https://localhost:7039/api/Firma/CierraFirma', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ token, pkcs7Base64: pkcs7B64 })
    });
    if (!resFinal.ok) {
        alert('Error al cerrar firma: ' + await resFinal.text());
        return;
    }

    const blob = await resFinal.blob();
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'documento_firmado.pdf';
    a.click();
    URL.revokeObjectURL(url);
}




