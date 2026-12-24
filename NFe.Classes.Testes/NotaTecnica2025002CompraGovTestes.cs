/********************************************************************************/
/* Projeto: Biblioteca ZeusNFe                                                  */
/* Biblioteca C# para emissão de Nota Fiscal Eletrônica - NFe e Nota Fiscal de  */
/* Consumidor Eletrônica - NFC-e (http://www.nfe.fazenda.gov.br)                */
/*                                                                              */
/* Direitos Autorais Reservados (c) 2014 Adenilton Batista da Silva             */
/*                                       Zeusdev Tecnologia LTDA ME             */
/*                                                                              */
/*  Você pode obter a última versão desse arquivo no GitHub                     */
/* localizado em https://github.com/adeniltonbs/Zeus.Net.NFe.NFCe               */
/*                                                                              */
/*                                                                              */
/*  Esta biblioteca é software livre; você pode redistribuí-la e/ou modificá-la */
/* sob os termos da Licença Pública Geral Menor do GNU conforme publicada pela  */
/* Free Software Foundation; tanto a versão 2.1 da Licença, ou (a seu critério) */
/* qualquer versão posterior.                                                   */
/*                                                                              */
/*  Esta biblioteca é distribuída na expectativa de que seja útil, porém, SEM   */
/* NENHUMA GARANTIA; nem mesmo a garantia implícita de COMERCIABILIDADE OU      */
/* ADEQUAÇÃO A UMA FINALIDADE ESPECÍFICA. Consulte a Licença Pública Geral Menor*/
/* do GNU para mais detalhes. (Arquivo LICENÇA.TXT ou LICENSE.TXT)              */
/*                                                                              */
/*  Você deve ter recebido uma cópia da Licença Pública Geral Menor do GNU junto*/
/* com esta biblioteca; se não, escreva para a Free Software Foundation, Inc.,  */
/* no endereço 59 Temple Street, Suite 330, Boston, MA 02111-1307 USA.          */
/* Você também pode obter uma copia da licença em:                              */
/* http://www.opensource.org/licenses/lgpl-license.php                          */
/*                                                                              */
/* Zeusdev Tecnologia LTDA ME - adenilton@zeusautomacao.com.br                  */
/* http://www.zeusautomacao.com.br/                                             */
/* Rua Comendador Francisco josé da Cunha, 111 - Itabaiana - SE - 49500-000     */
/********************************************************************************/

using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Compartilhado.InformacoesIbsCbs.InformacoesCbs;
using NFe.Classes.Informacoes.Detalhe.Tributacao.Compartilhado.Tipos;
using NFe.Classes.Informacoes.Identificacao;
using NFe.Classes.Informacoes.Identificacao.Tipos;

namespace NFe.Classes.Testes;

/// <summary>Testes da compra governamental e do gALCZFMCBS acrescentados pela NT 2025.002.</summary>
[TestClass]
public class NotaTecnica2025002CompraGovTestes
{
    private const string NamespaceNFe = SchemaTesteAuxiliar.NamespaceNFe;

    /// <summary>Verifica a serialização das referências da operação governamental tipo 3.</summary>
    [TestMethod]
    public void DadasReferenciasGovernamentaisQuandoSerializarEntaoDevePreservarOrdemEQuantidade()
    {
        // Arrange
        var compraGov = new gCompraGov
        {
            tpEnteGov = TpEnteGov.Uniao,
            tpOperGov = TpOperGov.FornecimentoComPagamentoJaRealizado,
            refDFeAnt = new List<string> { new('1', 44), new('2', 44) }
        };

        // Act
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(compraGov));

        // Assert
        CollectionAssert.AreEqual(new[] { "1", "2" }, xml.Elements(XName.Get("refDFeAnt", NamespaceNFe))
            .Select(elemento => elemento.Value[0].ToString()).ToArray());
        Assert.AreEqual("3", xml.Element(XName.Get("tpOperGov", NamespaceNFe))?.Value);
        Assert.AreEqual("tpOperGov", xml.Elements().Skip(2).First().Name.LocalName);
        var rejeicoes = SchemaTesteAuxiliar.ValidarCompraGov(xml);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
    }

    /// <summary>Verifica que a operação governamental tipo 4 não exige referências.</summary>
    [TestMethod]
    public void DadaOperacaoGovernamentalQuatroQuandoSerializarEntaoDeveOmitirReferencias()
    {
        // Arrange
        var compraGov = new gCompraGov { tpOperGov = TpOperGov.RecebimentoComFornecimentoPosterior };

        // Act
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(compraGov));

        // Assert
        Assert.AreEqual("4", xml.Element(XName.Get("tpOperGov", NamespaceNFe))?.Value);
        Assert.IsFalse(xml.Elements(XName.Get("refDFeAnt", NamespaceNFe)).Any());
        var rejeicoes = SchemaTesteAuxiliar.ValidarCompraGov(xml);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
    }

    /// <summary>Verifica que o tpEnteGov 5 (consórcio público) e 6 (Comitê Gestor do IBS) sai no XML com esse valor e é aceito pelo schema.</summary>
    [DataTestMethod]
    [DataRow(TpEnteGov.ConsorcioPublico, "5")]
    [DataRow(TpEnteGov.ComiteGestorIbs, "6")]
    public void DadoEnteGovernamentalCincoOuSeisQuandoSerializarEntaoDeveGerarTpEnteGovAceitoPeloSchema(TpEnteGov tpEnteGov, string valorEsperado)
    {
        // Arrange
        var compraGov = new gCompraGov { tpEnteGov = tpEnteGov, tpOperGov = TpOperGov.FornecimentoComPagamentoPosterior };

        // Act
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(compraGov));

        // Assert
        Assert.AreEqual(valorEsperado, xml.Element(XName.Get("tpEnteGov", NamespaceNFe))?.Value);
        var rejeicoes = SchemaTesteAuxiliar.ValidarCompraGov(xml);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
    }

    /// <summary>Verifica que o nProcSuframa nulo não sai no XML e que o schema aceita o gALCZFMCBS sem ele.</summary>
    [TestMethod]
    public void DadoNProcSuframaNuloQuandoSerializarEntaoDeveOmitirCampoEDeveSerValidoEmComparacaoAoSchema()
    {
        // Arrange
        var cbs = new gCBS
        {
            pCBS = 0m,
            gALCZFMCBS = new gALCZFMCBS
            {
                tpALCZFMCBS = TpALCZFMCBS.SemProcessoSuframa,
                pAliqEfetRegCBS = 0.90m,
                vTribRegCBS = 0.90m
            },
            vCBS = 0m
        };

        // Act
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(cbs));

        // Assert
        var grupo = xml.Element(XName.Get("gALCZFMCBS", NamespaceNFe));
        Assert.AreEqual("1", grupo?.Element(XName.Get("tpALCZFMCBS", NamespaceNFe))?.Value);
        Assert.IsFalse(xml.Descendants(XName.Get("nProcSuframa", NamespaceNFe)).Any());
        var rejeicoes = SchemaTesteAuxiliar.ValidarCbs(xml);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
    }

    /// <summary>Verifica que o nProcSuframa informado sai no XML e que o schema aceita o gALCZFMCBS com ele.</summary>
    [TestMethod]
    public void DadoNProcSuframaInformadoQuandoSerializarEntaoDeveGerarCampoEDeveSerValidoEmComparacaoAoSchema()
    {
        // Arrange
        var cbs = new gCBS
        {
            pCBS = 0m,
            gALCZFMCBS = new gALCZFMCBS
            {
                tpALCZFMCBS = TpALCZFMCBS.ComProcessoSuframa,
                nProcSuframa = "12345678",
                pAliqEfetRegCBS = 0.90m,
                vTribRegCBS = 0.90m
            },
            vCBS = 0m
        };

        // Act
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(cbs));

        // Assert
        var grupo = xml.Element(XName.Get("gALCZFMCBS", NamespaceNFe));
        Assert.AreEqual("2", grupo?.Element(XName.Get("tpALCZFMCBS", NamespaceNFe))?.Value);
        Assert.AreEqual("12345678", grupo?.Element(XName.Get("nProcSuframa", NamespaceNFe))?.Value);
        var rejeicoes = SchemaTesteAuxiliar.ValidarCbs(xml);
        Assert.AreEqual(0, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
    }

    /// <summary>Verifica que o schema rejeita o nProcSuframa com menos de 8 ou mais de 12 caracteres.</summary>
    [DataTestMethod]
    [DataRow("1234567")]
    [DataRow("1234567890123")]
    public void DadoNProcSuframaComSeteOuTrezeCaracteresQuandoValidarNoSchemaEntaoDeveSerRejeitado(string nProcSuframa)
    {
        // Arrange
        var cbs = new gCBS
        {
            pCBS = 0m,
            gALCZFMCBS = new gALCZFMCBS
            {
                tpALCZFMCBS = TpALCZFMCBS.ComProcessoSuframa,
                nProcSuframa = nProcSuframa,
                pAliqEfetRegCBS = 0.90m,
                vTribRegCBS = 0.90m
            },
            vCBS = 0m
        };
        var xml = XElement.Parse(SchemaTesteAuxiliar.Serializar(cbs));

        // Act
        var rejeicoes = SchemaTesteAuxiliar.ValidarCbs(xml);

        // Assert
        Assert.AreEqual(1, rejeicoes.Count, string.Join(Environment.NewLine, rejeicoes));
        StringAssert.Contains(rejeicoes[0], "nProcSuframa");
    }
}
