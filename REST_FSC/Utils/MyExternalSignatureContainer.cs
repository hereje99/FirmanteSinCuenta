using iText.Kernel.Pdf;
using iText.Signatures;
using System.IO;

public class MyExternalSignatureContainer : IExternalSignatureContainer
{
    private readonly byte[] _cms;

    public MyExternalSignatureContainer(byte[] cms)
    {
        _cms = cms;
    }

    public byte[] Sign(Stream data)
    {
        // devolvemos el CMS que armó el navegador
        return _cms;
    }

    public void ModifySigningDictionary(PdfDictionary signDic)
    {
        signDic.Put(PdfName.Type, PdfName.Sig);
        signDic.Put(PdfName.Filter, PdfName.Adobe_PPKLite);
        signDic.Put(PdfName.SubFilter, PdfName.Adbe_pkcs7_detached);
    }
}
