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

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Danfe.QuestPdf.ImpressaoEventoNfe;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace NFe.Danfe.QuestPdf.Testes.ImpressaoEventoNfe;

[TestClass]
public class EventoNfeDocumentTesteUnitario
{
    private const string TituloCartaCorrecao = "CARTA DE CORREÇÃO ELETRÔNICA";
    private const string TituloCondicoesUso = "CONDIÇÕES DE USO";

    [ClassInitialize]
    public static void ConfigurarQuestPdf(TestContext _)
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    [TestMethod]
    public void DadoEventoDeCancelamentoQuandoGerarDocumentoEntaoNaoDeveImprimirTextosDaCartaDeCorrecao()
    {
        const string xJust = "Cancelamento da NF-e por erro na digitação dos dados do destinatário";
        var xmlEvento = MontarXmlEvento("110111",
            "<descEvento>Cancelamento</descEvento>" +
            "<nProt>142260000000001</nProt>" +
            $"<xJust>{xJust}</xJust>");

        var documento = new EventoNfeDocument(XmlNfe, xmlEvento, null);
        var textoImpresso = ObterTextoImpresso(documento);

        Assert.AreEqual("CANCELAMENTO DE NF-e", ObterTituloImpresso(documento));
        Assert.IsFalse(textoImpresso.Contains(Normalizar(TituloCartaCorrecao)));
        Assert.IsFalse(textoImpresso.Contains(Normalizar(TituloCondicoesUso)));
        Assert.IsTrue(textoImpresso.Contains("110111"));
        Assert.IsTrue(textoImpresso.Contains(Normalizar(xJust)));
    }

    [TestMethod]
    public void DadaCartaDeCorrecaoQuandoGerarDocumentoEntaoDeveImprimirTituloECondicoesDeUso()
    {
        const string xCorrecao = "Correção ortográfica nas informações complementares: onde se lê entrege, leia-se entregue";
        var xmlEvento = MontarXmlEvento("110110",
            "<descEvento>Carta de Correção</descEvento>" +
            $"<xCorrecao>{xCorrecao}</xCorrecao>" +
            "<xCondUso>A Carta de Correção é disciplinada pelo § 1º-A do art. 7º do Convênio S/N, de 15 de dezembro de 1970 e pode ser utilizada para regularização de erro ocorrido na emissão de documento fiscal, desde que o erro não esteja relacionado com: I - as variáveis que determinam o valor do imposto tais como: base de cálculo, alíquota, diferença de preço, quantidade, valor da operação ou da prestação; II - a correção de dados cadastrais que implique mudança do remetente ou do destinatário; III - a data de emissão ou de saída.</xCondUso>");

        var documento = new EventoNfeDocument(XmlNfe, xmlEvento, null);
        var textoImpresso = ObterTextoImpresso(documento);

        Assert.AreEqual(TituloCartaCorrecao, ObterTituloImpresso(documento));
        Assert.IsTrue(textoImpresso.Contains(Normalizar(TituloCartaCorrecao)));
        Assert.IsTrue(textoImpresso.Contains(Normalizar(TituloCondicoesUso)));
        Assert.IsTrue(textoImpresso.Contains("110110"));
        Assert.IsTrue(textoImpresso.Contains(Normalizar(xCorrecao)));
    }

    [TestMethod]
    public void DadoEventoDeCienciaDaOperacaoQuandoGerarDocumentoEntaoNaoDeveImprimirTextosDaCartaDeCorrecao()
    {
        var xmlEvento = MontarXmlEvento("210210", "<descEvento>Ciencia da Operacao</descEvento>");

        var documento = new EventoNfeDocument(XmlNfe, xmlEvento, null);
        var textoImpresso = ObterTextoImpresso(documento);

        Assert.AreEqual("Ciencia da Operacao", ObterTituloImpresso(documento));
        Assert.IsFalse(textoImpresso.Contains(Normalizar(TituloCartaCorrecao)));
        Assert.IsFalse(textoImpresso.Contains(Normalizar(TituloCondicoesUso)));
        Assert.IsTrue(textoImpresso.Contains("210210"));
        Assert.IsTrue(textoImpresso.Contains(Normalizar("Ciencia da Operacao")));
    }

    private static string ObterTextoImpresso(EventoNfeDocument documento)
    {
        var textos = documento.GenerateSvg()
            .SelectMany(svg => XDocument.Parse(svg).Descendants().Where(e => e.Name.LocalName == "text"))
            .Select(e => e.Value);

        return Normalizar(string.Concat(textos));
    }

    // No SVG cada linha impressa é um <text>; o título fica entre a chave de acesso e o rótulo "ÓRGÃO".
    private static string ObterTituloImpresso(EventoNfeDocument documento)
    {
        var linhas = XDocument.Parse(documento.GenerateSvg().First()).Descendants()
            .Where(e => e.Name.LocalName == "text")
            .Select(e => Regex.Replace(e.Value, @"\s+", " ").Trim())
            .SkipWhile(texto => texto != ChaveAcesso)
            .Skip(1)
            .TakeWhile(texto => texto != "ÓRGÃO");

        return string.Join(" ", linhas);
    }

    private static string Normalizar(string texto)
    {
        return Regex.Replace(texto, @"\s+", string.Empty);
    }

    private static string MontarXmlEvento(string tpEvento, string detEvento)
    {
        return $@"<?xml version=""1.0"" encoding=""utf-8""?>
<procEventoNFe versao=""1.00"" xmlns=""http://www.portalfiscal.inf.br/nfe"">
  <evento versao=""1.00"">
    <infEvento Id=""ID{tpEvento}{ChaveAcesso}01"">
      <cOrgao>42</cOrgao>
      <tpAmb>2</tpAmb>
      <CNPJ>00000000000100</CNPJ>
      <chNFe>{ChaveAcesso}</chNFe>
      <dhEvento>2026-08-15T10:00:00-03:00</dhEvento>
      <tpEvento>{tpEvento}</tpEvento>
      <nSeqEvento>1</nSeqEvento>
      <verEvento>1.00</verEvento>
      <detEvento versao=""1.00"">{detEvento}</detEvento>
    </infEvento>
  </evento>
  <retEvento versao=""1.00"">
    <infEvento>
      <tpAmb>2</tpAmb>
      <verAplic>Teste</verAplic>
      <cOrgao>42</cOrgao>
      <cStat>135</cStat>
      <xMotivo>Evento registrado e vinculado a NF-e</xMotivo>
      <chNFe>{ChaveAcesso}</chNFe>
      <tpEvento>{tpEvento}</tpEvento>
      <nSeqEvento>1</nSeqEvento>
      <dhRegEvento>2026-08-15T10:00:05-03:00</dhRegEvento>
      <nProt>142260000000002</nProt>
    </infEvento>
  </retEvento>
</procEventoNFe>";
    }

    private const string ChaveAcesso = "42260800000000000100550010000000011000000010";

    private const string XmlNfe = @"<?xml version=""1.0"" encoding=""utf-8""?>
<NFe xmlns=""http://www.portalfiscal.inf.br/nfe"">
  <infNFe Id=""NFe" + ChaveAcesso + @""" versao=""4.00"">
    <ide>
      <cUF>42</cUF>
      <cNF>00000001</cNF>
      <natOp>VENDA</natOp>
      <mod>55</mod>
      <serie>1</serie>
      <nNF>1</nNF>
      <dhEmi>2026-08-14T12:00:00-03:00</dhEmi>
      <tpNF>1</tpNF>
      <idDest>1</idDest>
      <cMunFG>4209102</cMunFG>
      <tpImp>1</tpImp>
      <tpEmis>1</tpEmis>
      <cDV>0</cDV>
      <tpAmb>2</tpAmb>
      <finNFe>1</finNFe>
      <indFinal>1</indFinal>
      <indPres>1</indPres>
      <procEmi>0</procEmi>
      <verProc>Teste</verProc>
    </ide>
    <emit>
      <CNPJ>00000000000100</CNPJ>
      <xNome>EMPRESA DE TESTE</xNome>
      <enderEmit>
        <xLgr>RUA DE TESTE</xLgr>
        <nro>100</nro>
        <xBairro>CENTRO</xBairro>
        <cMun>4209102</cMun>
        <xMun>CIDADE DE TESTE</xMun>
        <UF>SC</UF>
        <CEP>00000000</CEP>
        <cPais>1058</cPais>
        <xPais>BRASIL</xPais>
        <fone>4800000000</fone>
      </enderEmit>
      <IE>000000000</IE>
      <CRT>1</CRT>
    </emit>
    <dest>
      <CNPJ>00000000000200</CNPJ>
      <xNome>DESTINATÁRIO DE TESTE</xNome>
      <enderDest>
        <xLgr>RUA DE TESTE</xLgr>
        <nro>200</nro>
        <xBairro>CENTRO</xBairro>
        <cMun>4209102</cMun>
        <xMun>CIDADE DE TESTE</xMun>
        <UF>SC</UF>
        <CEP>00000000</CEP>
        <cPais>1058</cPais>
        <xPais>BRASIL</xPais>
        <fone>4800000001</fone>
      </enderDest>
      <indIEDest>1</indIEDest>
      <IE>000000001</IE>
    </dest>
    <det nItem=""1"">
      <prod>
        <cProd>1</cProd>
        <cEAN>SEM GTIN</cEAN>
        <xProd>PRODUTO DE TESTE</xProd>
        <NCM>00000000</NCM>
        <CFOP>5102</CFOP>
        <uCom>UN</uCom>
        <qCom>1.0000</qCom>
        <vUnCom>20.0000000000</vUnCom>
        <vProd>20.00</vProd>
        <cEANTrib>SEM GTIN</cEANTrib>
        <uTrib>UN</uTrib>
        <qTrib>1.0000</qTrib>
        <vUnTrib>20.0000000000</vUnTrib>
        <indTot>1</indTot>
      </prod>
    </det>
    <total>
      <ICMSTot>
        <vBC>0.00</vBC>
        <vICMS>0.00</vICMS>
        <vICMSDeson>0.00</vICMSDeson>
        <vFCP>0.00</vFCP>
        <vBCST>0.00</vBCST>
        <vST>0.00</vST>
        <vFCPST>0.00</vFCPST>
        <vFCPSTRet>0.00</vFCPSTRet>
        <vProd>20.00</vProd>
        <vFrete>0.00</vFrete>
        <vSeg>0.00</vSeg>
        <vDesc>0.00</vDesc>
        <vII>0.00</vII>
        <vIPI>0.00</vIPI>
        <vIPIDevol>0.00</vIPIDevol>
        <vPIS>0.00</vPIS>
        <vCOFINS>0.00</vCOFINS>
        <vOutro>0.00</vOutro>
        <vNF>20.00</vNF>
      </ICMSTot>
    </total>
    <transp>
      <modFrete>9</modFrete>
    </transp>
    <pag>
      <detPag>
        <tPag>01</tPag>
        <vPag>20.00</vPag>
      </detPag>
    </pag>
  </infNFe>
</NFe>";
}
