using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Classes.Informacoes;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Compartilhado.InformacoesIbsCbs;
using NFe.Classes.Informacoes.Pagamento;

namespace NFe.Classes.Testes;

[TestClass]
public class ComplementosPl010hTestes
{
    private static readonly XNamespace N = SchemaTesteAuxiliar.NamespaceNFe;

    [TestMethod]
    public void PagamentoVinculadoPreservaAtributosParticipantesEOmissaoDaListaVazia()
    {
        var nota = new infNFe { gPgtoVinc = new List<gPgtoVincItem>() };
        Assert.IsNull(XElement.Parse(SchemaTesteAuxiliar.Serializar(nota)).Element(N + "gPgtoVinc"));
        nota.gPgtoVinc.Add(new gPgtoVincItem
        {
            nPag = "1", idTransacao = "TRANSACAO123", tpMeioPgto = "17",
            CNPJReceb = "12345678000195", CNPJBasePSP = "12345678"
        });
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(nota));
        var pagamento = xml.Element(N + "gPgtoVinc")!.Element(N + "gPgto")!;
        Assert.AreEqual("1", (string?)pagamento.Attribute("nPag"));
        Assert.AreEqual("TRANSACAO123", (string?)pagamento.Attribute("idTransacao"));
        CollectionAssert.AreEqual(new[] { "tpMeioPgto", "CNPJReceb", "CNPJBasePSP" },
            pagamento.Elements().Select(e => e.Name.LocalName).ToArray());
        Assert.AreEqual("12345678", SchemaTesteAuxiliar.Desserializar<infNFe>(xml.ToString()).gPgtoVinc.Single().CNPJBasePSP);
    }

    [TestMethod]
    public void MonofasiaSerializaAdRemAdValoremEValoresComSuasPrecisoes()
    {
        var tributo = new gIBSCBSMono
        {
            gIBSMonoAdRem = new gIBSMonoAdRem
            {
                gMonoPadrao = new gMonoPadraoIBSAdRem { qBCMono = 1.23456m, adRemIBS = 0.45678m, vIBSMono = 3.456m }
            },
            gCBSMonoAdValorem = new gCBSMonoAdValorem
            {
                gMonoReten = new gMonoRetenCBSAdValorem { vBCMonoReten = 1.236m, pAliqMonoReten = 2.34567m, vCBSMonoReten = 0m }
            }
        };
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(tributo));
        CollectionAssert.AreEqual(new[] { "gIBSMonoAdRem", "gCBSMonoAdValorem", "vTotIBSMonoItem", "vTotCBSMonoItem" },
            xml.Elements().Select(e => e.Name.LocalName).ToArray());
        Assert.AreEqual(1.2346m, (decimal)xml.Descendants(N + "qBCMono").Single());
        Assert.AreEqual(0.4568m, (decimal)xml.Descendants(N + "adRemIBS").Single());
        Assert.AreEqual(3.46m, (decimal)xml.Descendants(N + "vIBSMono").Single());
        Assert.AreEqual(1.24m, (decimal)xml.Descendants(N + "vBCMonoReten").Single());
        Assert.AreEqual(2.3457m, (decimal)xml.Descendants(N + "pAliqMonoReten").Single());
        Assert.AreEqual(0m, (decimal)xml.Descendants(N + "vCBSMonoReten").Single());
        Assert.IsNull(xml.Descendants(N + "gMonoRet").FirstOrDefault());
    }
}
