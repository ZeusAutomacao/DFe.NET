using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Classes.Informacoes;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Compartilhado.InformacoesIbsCbs;
using NFe.Classes.Informacoes.Pagamento;

namespace NFe.Classes.Testes;

[TestClass]
public class ComplementosPl010gTestes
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
        var grupo = xml.Element(N + "gPgtoVinc")!;
        var pagamento = grupo.Element(N + "gPgto")!;
        var rejeicoes = SchemaTesteAuxiliar.ValidarPagamentoVinculado(grupo);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
        Assert.AreEqual("1", (string?)pagamento.Attribute("nPag"));
        Assert.AreEqual("TRANSACAO123", (string?)pagamento.Attribute("idTransacao"));
        CollectionAssert.AreEqual(new[] { "tpMeioPgto", "CNPJReceb", "CNPJBasePSP" },
            pagamento.Elements().Select(e => e.Name.LocalName).ToArray());
        Assert.AreEqual("12345678", SchemaTesteAuxiliar.Desserializar<infNFe>(xml.ToString()).gPgtoVinc.Single().CNPJBasePSP);

        pagamento.Attribute("idTransacao")!.Remove();
        Assert.IsTrue(SchemaTesteAuxiliar.ValidarPagamentoVinculado(grupo).Any(m => m.Contains("idTransacao")));
    }

    [TestMethod]
    public void DadasDuasTransacoesDePagamentoQuandoSerializarEntaoDeveGerarUmUnicoGrupoGPgtoVincValidoComOsDadosDasTransacoesNaOrdemInformada()
    {
        // Arrange
        var nota = new infNFe
        {
            gPgtoVinc = DuasTransacoesDePagamento.Select(t => new gPgtoVincItem
            {
                nPag = t.nPag, idTransacao = t.idTransacao, tpMeioPgto = t.tpMeioPgto,
                CNPJReceb = t.CNPJReceb, CNPJBasePSP = t.CNPJBasePSP
            }).ToList()
        };

        // Act
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(nota));

        // Assert
        var grupo = xml.Elements(N + "gPgtoVinc").Single();
        var rejeicoes = SchemaTesteAuxiliar.ValidarPagamentoVinculado(grupo);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
        
        var pagamentos = grupo.Elements().ToArray();
        CollectionAssert.AreEqual(new[] { "gPgto", "gPgto" }, pagamentos.Select(p => p.Name.LocalName).ToArray());
        CollectionAssert.AreEqual(DuasTransacoesDePagamento, 
            pagamentos.Select(p => ((string?)p.Attribute("nPag"), (string?)p.Attribute("idTransacao"), (string?)p.Element(N + "tpMeioPgto"),
                                             (string?)p.Element(N + "CNPJReceb"), (string?)p.Element(N + "CNPJBasePSP"))).ToArray());
    }

    [TestMethod]
    public void DadoXmlComDuasTransacoesDePagamentoQuandoDesserializarEntaoDeveCarregarOsDadosDasDuasTransacoesNaOrdemDoXml()
    {
        // Arrange
        var xml = $"<infNFe xmlns=\"{SchemaTesteAuxiliar.NamespaceNFe}\"><gPgtoVinc>" +
                        "<gPgto nPag=\"1\" idTransacao=\"BOLETO123\"><tpMeioPgto>15</tpMeioPgto>" +
                        "<CNPJReceb>12345678000195</CNPJReceb><CNPJBasePSP>12345678</CNPJBasePSP></gPgto>" +
                        "<gPgto nPag=\"2\" idTransacao=\"PIX456\"><tpMeioPgto>17</tpMeioPgto>" +
                        "<CNPJReceb>11222333000181</CNPJReceb><CNPJBasePSP>87654321</CNPJBasePSP></gPgto>" +
                        "</gPgtoVinc></infNFe>";

        // Act
        var nota = SchemaTesteAuxiliar.Desserializar<infNFe>(xml);

        // Assert
        CollectionAssert.AreEqual(DuasTransacoesDePagamento, 
                                  nota.gPgtoVinc.Select(p => (p.nPag, p.idTransacao, p.tpMeioPgto, p.CNPJReceb, p.CNPJBasePSP)).ToArray());
    }

    /// <summary>Boleto (15) e Pix (17), cada um com seu nPag, idTransacao, recebedor e PSP.</summary>
    private static readonly (string nPag, string idTransacao, string tpMeioPgto, string CNPJReceb, string CNPJBasePSP)[] DuasTransacoesDePagamento =
    {
        ("1", "BOLETO123", "15", "12345678000195", "12345678"),
        ("2", "PIX456", "17", "11222333000181", "87654321")
    };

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
        var rejeicoes = SchemaTesteAuxiliar.ValidarMonofasia(xml);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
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

    [DataTestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void EscolhasIndependentesDeIbsECbsValidamSeusQuatroSubgrupos(bool ibsAdValorem, bool cbsAdValorem)
    {
        var tributo = new gIBSCBSMono { vTotIBSMonoItem = 0.50m, vTotCBSMonoItem = 1.11m };
        var retidoIbs = new gMonoRetIBS { vIBSMonoRet = 0.93m };
        var bioIbs = new gpBioDiferencaIBS { qBCBioComb = 2.3456m, vIBSDiferenca = 0.07m };
        if (ibsAdValorem)
            tributo.gIBSMonoAdValorem = new gIBSMonoAdValorem
            {
                gMonoPadrao = new() { vBCMono = 10, pAliqMonoUF = 3.75m, vIBSMonoUF = 0.38m, pAliqMonoMun = 1.25m, vIBSMonoMun = 0.12m, vIBSMono = 0.50m },
                gMonoReten = new() { vBCMonoReten = 5, pAliqMonoReten = 2, vIBSMonoReten = 0.10m },
                gMonoRet = retidoIbs, gpBioDiferenca = bioIbs
            };
        else
            tributo.gIBSMonoAdRem = new gIBSMonoAdRem
            {
                gMonoPadrao = new() { qBCMono = 2, adRemIBS = 0.25m, vIBSMono = 0.50m },
                gMonoReten = new() { qBCMonoReten = 1, adRemIBSReten = 0.10m, vIBSMonoReten = 0.10m },
                gMonoRet = retidoIbs, gpBioDiferenca = bioIbs
            };

        var retidoCbs = new gMonoRetCBS { vCBSMonoRet = 1.27m };
        var bioCbs = new gpBioDiferencaCBS { qBCBioComb = 3.1234m, vCBSDiferenca = 0.08m };
        if (cbsAdValorem)
            tributo.gCBSMonoAdValorem = new gCBSMonoAdValorem
            {
                gMonoPadrao = new() { vBCMono = 10, pAliqMonoCBS = 11.1m, vCBSMono = 1.11m },
                gMonoReten = new() { vBCMonoReten = 5, pAliqMonoReten = 4, vCBSMonoReten = 0.20m },
                gMonoRet = retidoCbs, gpBioDiferenca = bioCbs
            };
        else
            tributo.gCBSMonoAdRem = new gCBSMonoAdRem
            {
                gMonoPadrao = new() { qBCMono = 2, adRemCBS = 0.555m, vCBSMono = 1.11m },
                gMonoReten = new() { qBCMonoReten = 1, adRemCBSReten = 0.20m, vCBSMonoReten = 0.20m },
                gMonoRet = retidoCbs, gpBioDiferenca = bioCbs
            };

        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(tributo));
        var rejeicoes = SchemaTesteAuxiliar.ValidarMonofasia(xml);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
        var ibs = xml.Element(N + (ibsAdValorem ? "gIBSMonoAdValorem" : "gIBSMonoAdRem"))!;
        var cbs = xml.Element(N + (cbsAdValorem ? "gCBSMonoAdValorem" : "gCBSMonoAdRem"))!;
        var subgrupos = new[] { "gMonoPadrao", "gMonoReten", "gMonoRet", "gpBioDiferenca" };
        CollectionAssert.AreEqual(subgrupos, ibs.Elements().Select(e => e.Name.LocalName).ToArray());
        CollectionAssert.AreEqual(subgrupos, cbs.Elements().Select(e => e.Name.LocalName).ToArray());
        Assert.AreEqual(0.93m, (decimal)ibs.Descendants(N + "vIBSMonoRet").Single());
        Assert.AreEqual(1.27m, (decimal)cbs.Descendants(N + "vCBSMonoRet").Single());
        Assert.AreEqual(0.07m, (decimal)ibs.Descendants(N + "vIBSDiferenca").Single());
        Assert.AreEqual(0.08m, (decimal)cbs.Descendants(N + "vCBSDiferenca").Single());
        var relido = SchemaTesteAuxiliar.Desserializar<gIBSCBSMono>(xml.ToString());
        Assert.IsTrue(XNode.DeepEquals(xml, XElement.Parse(SchemaTesteAuxiliar.Serializar(relido))));
    }
}
