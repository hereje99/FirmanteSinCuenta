using iText.Kernel.Pdf;
using iText.Signatures;
using System.IO;

public sealed class MyExternalSignatureContainer : IExternalSignatureContainer
{
    private readonly byte[] _cms;

    public MyExternalSignatureContainer(byte[] cms) => _cms = cms;

    // Devuelve el CMS generado en el cliente (sin modificar nada).
    public byte[] Sign(Stream data) => _cms;

    // No tocar el diccionario: A ya definió Filter/SubFilter.
    public void ModifySigningDictionary(PdfDictionary signDic) { }
}