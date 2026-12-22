using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Classes.Informacoes.Detalhe;
using NFe.Classes.Informacoes.Detalhe.Tributacao;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Compartilhado.InformacoesIbsCbs;

namespace NFe.Classes.Testes;

/// <summary>NT 2025.002-RTC v1.60 (PL_010i v1.02): grupos novos do item, estorno e transferência de crédito.</summary>
[TestClass]
public class Nt2025002V160Testes
{
    private static readonly XNamespace N = SchemaTesteAuxiliar.NamespaceNFe;
    private const string ChaveA = "35260112345678000195550010000000011000000011";
    private const string ChaveB = "35260112345678000195550010000000021000000022";

    private static det NovoDet() => new()
    {
        nItem = 1,
        prod = new prod
        {
            cProd = "1", cEAN = "SEM GTIN", xProd = "PRODUTO FICTICIO", NCM = "21069090", CFOP = 5102,
            uCom = "UN", qCom = 1, vUnCom = 10, vProd = 10, cEANTrib = "SEM GTIN", uTrib = "UN", qTrib = 1, vUnTrib = 10,
            indTot = IndicadorTotal.ValorDoItemCompoeTotalNF
        },
        imposto = new imposto()
    };

    private static XElement SerializarDet(det d)
    {
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(d));
        var rejeicoes = SchemaTesteAuxiliar.ValidarDet(xml.ToString());
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
        return xml;
    }

    private static string[] Nomes(XElement e) => e.Elements().Select(x => x.Name.LocalName).ToArray();

    [TestMethod]
    public void DadoItemComGPagAntecipado_QuandoSerializar_EntaoGRefNFeVemDepoisDeDFeReferenciado()
    {
        var d = NovoDet();
        Assert.IsNull(SerializarDet(d).Element(N + "gPagAntecipado"));

        d.vItem = 10;
        d.DFeReferenciado = new DFeReferenciado { chaveAcesso = ChaveA };
        d.gPagAntecipado = new gPagAntecipadoItem
        {
            gRefNFe = new List<gRefNFe> { new() { refNFe = ChaveA }, new() { refNFe = ChaveB } }
        };
        var xml = SerializarDet(d);
        CollectionAssert.AreEqual(new[] { "prod", "imposto", "vItem", "DFeReferenciado", "gPagAntecipado" }, Nomes(xml));
        var refs = xml.Element(N + "gPagAntecipado")!.Elements(N + "gRefNFe").Select(g => (string)g.Element(N + "refNFe")!).ToArray();
        CollectionAssert.AreEqual(new[] { ChaveA, ChaveB }, refs);
    }

    [TestMethod]
    public void DadoGEstornoCredComDPerda_QuandoSerializar_EntaoDPerdaVemDepoisDeVCBSEstCred()
    {
        var g = new gEstornoCred { vIBSEstCred = 1.5m, vCBSEstCred = 2.5m };
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(g));
        CollectionAssert.AreEqual(new[] { "vIBSEstCred", "vCBSEstCred" }, Nomes(xml));
        Assert.AreEqual(0, SchemaTesteAuxiliar.ValidarTipoBasico(xml, "TEstornoCred_NFe").Count);

        g.dPerda = new DateTime(2027, 1, 15);
        xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(g));
        CollectionAssert.AreEqual(new[] { "vIBSEstCred", "vCBSEstCred", "dPerda" }, Nomes(xml));
        Assert.AreEqual("2027-01-15", (string)xml.Element(N + "dPerda")!);
        var rejeicoes = SchemaTesteAuxiliar.ValidarTipoBasico(xml, "TEstornoCred_NFe");
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
        Assert.AreEqual(new DateTime(2027, 1, 15), SchemaTesteAuxiliar.Desserializar<gEstornoCred>(xml.ToString()).dPerda);
    }

    [TestMethod]
    public void DadoItemComVariosDFeReferenciado_QuandoSerializar_EntaoCadaUmTrazIndRefPerda()
    {
        var d = NovoDet();
        d.DFeReferenciados = new List<DFeReferenciado>
        {
            new() { chaveAcesso = ChaveA, nItem = 1, indRefPerda = IndRefPerda.IbsCbs },
            new() { chaveAcesso = ChaveB, nItem = 2, indRefPerda = IndRefPerda.IbsCbsEIcms }
        };
        var refs = SerializarDet(d).Elements(N + "DFeReferenciado").ToArray();
        Assert.AreEqual(2, refs.Length);
        CollectionAssert.AreEqual(new[] { "chaveAcesso", "nItem", "indRefPerda" }, Nomes(refs[0]));
        Assert.AreEqual("1", (string)refs[0].Element(N + "indRefPerda")!);
        Assert.AreEqual("3", (string)refs[1].Element(N + "indRefPerda")!);
    }

    [TestMethod]
    public void DadoAtalhoDFeReferenciado_QuandoSerializarELer_EntaoXmlAnteriorEListaPreenchida()
    {
        var d = NovoDet();
        d.DFeReferenciado = new DFeReferenciado { chaveAcesso = ChaveA, nItem = 3 };
        var xml = SerializarDet(d);
        Assert.AreEqual(1, xml.Elements(N + "DFeReferenciado").Count());
        Assert.IsNull(xml.Element(N + "DFeReferenciado")!.Element(N + "indRefPerda"));

        var lido = SchemaTesteAuxiliar.Desserializar<det>(xml.ToString());
        Assert.AreEqual(1, lido.DFeReferenciados.Count);
        Assert.AreEqual(ChaveA, lido.DFeReferenciado.chaveAcesso);

        d.DFeReferenciado = null;
        Assert.IsNull(SerializarDet(d).Element(N + "DFeReferenciado"));
    }

    [TestMethod]
    public void DadoGTransfCredComCompetApur_QuandoSerializar_EntaoCompetApurVemAntesDeVIBS()
    {
        var g = new gTransfCred { competApur = new DateTime(2027, 1, 1), vIBS = 1.25m, vCBS = 2.5m };
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(g));
        CollectionAssert.AreEqual(new[] { "competApur", "vIBS", "vCBS" }, Nomes(xml));
        Assert.AreEqual("2027-01", (string)xml.Element(N + "competApur")!);
        var rejeicoes = SchemaTesteAuxiliar.ValidarTipoBasico(xml, "TTransfCred");
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
    }
}
