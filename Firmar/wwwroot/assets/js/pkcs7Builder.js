/**
 * Construye un contenedor PKCS#7 (CMS SignedData) usando pkijs.
 * Firma el hash (SHA-256) recibido del backend.
 */
async function buildPkcs7(hashBase64, certBuffer, keyBuffer, password) {
    const hash = pvutils.stringToArrayBuffer(atob(hashBase64));

    // Parsear certificado
    const asn1 = asn1js.fromBER(certBuffer);
    const cert = new pkijs.Certificate({ schema: asn1.result });

    // ❌ Importante: Aquí falta descifrar el .key FIEL y convertirlo a CryptoKey
    // Como demo: generamos una clave RSA temporal para pruebas.
    const keyPair = await crypto.subtle.generateKey(
        { name: "RSASSA-PKCS1-v1_5", modulusLength: 2048, publicExponent: new Uint8Array([1, 0, 1]), hash: "SHA-256" },
        true,
        ["sign", "verify"]
    );

    // Crear SignedData
    const cmsSigned = new pkijs.SignedData({
        version: 1,
        encapContentInfo: new pkijs.EncapsulatedContentInfo({
            eContentType: "1.2.840.113549.1.7.1" // data
        }),
        certificates: [cert],
        signerInfos: []
    });

    // Construir authenticatedAttributes
    const attrs = new pkijs.Attribute({
        type: "1.2.840.113549.1.9.3", // contentType
        values: [new asn1js.ObjectIdentifier({ value: "1.2.840.113549.1.7.1" })]
    });

    const digestAttr = new pkijs.Attribute({
        type: "1.2.840.113549.1.9.4", // messageDigest
        values: [new asn1js.OctetString({ valueHex: hash })]
    });

    const signingTimeAttr = new pkijs.Attribute({
        type: "1.2.840.113549.1.9.5", // signingTime
        values: [new asn1js.UTCTime({ valueDate: new Date() })]
    });

    const signerInfo = new pkijs.SignerInfo({
        version: 1,
        sid: new pkijs.IssuerAndSerialNumber({
            issuer: cert.issuer,
            serialNumber: cert.serialNumber
        }),
        signedAttrs: new pkijs.SignedAttributes({
            attributes: [attrs, digestAttr, signingTimeAttr]
        })
    });

    // Firmar atributos con la clave privada
    await signerInfo.sign(keyPair.privateKey, 0, "SHA-256");

    cmsSigned.signerInfos.push(signerInfo);

    // Construir ContentInfo
    const cmsContent = new pkijs.ContentInfo({
        contentType: "1.2.840.113549.1.7.2", // signedData
        content: cmsSigned.toSchema(true)
    });

    // Codificar a DER -> Base64
    const cmsDer = cmsContent.toSchema().toBER(false);
    return pvutils.toBase64(cmsDer);
}
