async function toBase64(file) {
    return await new Promise((resolve, reject) => {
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

    // 1️⃣ Solicitar HASH al servidor
    const resp = await fetch('https://localhost:7039/api/Firma/ObtenHASH', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ PdfBase64: pdfBase64, Token: token })
    });

    if (!resp.ok) {
        const txt = await resp.text();
        throw new Error("Error al obtener hash: " + txt);
    }

    const data = await resp.json();

    if (!data || !data.hash) {
        console.error("Respuesta inesperada:", data);
        throw new Error("El servidor no devolvió un hash válido");
    }

    console.log("HASH recibido:", data.hash);
    const hashB64 = data.hash;

    // 2️⃣ Construir objetos Forge
    const pki = forge.pki;
    const certPem = '-----BEGIN CERTIFICATE-----\n' +
        cerBase64.match(/.{1,64}/g).join('\n') +
        '\n-----END CERTIFICATE-----';
    const cert = pki.certificateFromPem(certPem);
    const keyDer = forge.util.decode64(keyBase64);
    const asn1 = forge.asn1.fromDer(keyDer);
    const privInfo = pki.decryptPrivateKeyInfo(asn1, password);
    const privateKey = pki.privateKeyFromAsn1(privInfo);
    

    // 3️⃣ Crear PKCS#7 detached sobre el hash recibido
    const p7 = forge.pkcs7.createSignedData();
    p7.content = forge.util.createBuffer(''); 
    p7.addCertificate(cert);
    console.log('1');
    const hashBytes = forge.util.decode64(hashB64);   //Aquí sucede el error: Uncaught (in promise) TypeError: can't access property "replace", e is undefined
    console.log('2'); //ya llega hasta esta línea


    p7.addSigner({
        key: privateKey,
        certificate: cert,
        digestAlgorithm: forge.pki.oids.sha256,
        authenticatedAttributes: [
            { type: forge.pki.oids.contentType, value: forge.pki.oids.data },
            { type: forge.pki.oids.messageDigest, value: hashBytes },
            { type: forge.pki.oids.signingTime, value: new Date() }
        ]
    });


    p7.sign({ detached: true });

    // 4️⃣ Convertir PKCS#7 a Base64 (DER)
    const pkcs7Der = forge.asn1.toDer(p7.toAsn1()).getBytes();
    const pkcs7B64 = forge.util.encode64(pkcs7Der);


    // 5️⃣ Enviar al backend para insertar firma
    const resFinal = await fetch('https://localhost:7039/api/Firma/CierraFirma', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ Token: token, Pkcs7Base64: pkcs7B64 })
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