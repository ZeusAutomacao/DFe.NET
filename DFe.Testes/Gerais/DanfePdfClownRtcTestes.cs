using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Danfe.PdfClown;
using NFe.Danfe.PdfClown.Modelo;
using org.pdfclown.tools;

namespace DFe.Testes.Gerais
{
    [TestClass]
    public class DanfePdfClownRtcTestes
    {
        private const string Chave = "35261012345678000199550010000012341000012340";

        private static DanfeViewModel LerNota(string totais = "", string suplemento = "", string transporte = "<modFrete>9</modFrete>")
        {
            var xml = $@"<nfeProc xmlns='http://www.portalfiscal.inf.br/nfe' versao='4.00'>
<NFe><infNFe Id='NFe{Chave}' versao='4.00'>
<ide><mod>55</mod><tpImp>1</tpImp><tpEmis>1</tpEmis><tpAmb>1</tpAmb></ide>
<emit><xNome>Empresa Exemplo</xNome><xFant>Fantasia</xFant><CRT>3</CRT></emit><dest><xNome>Cliente</xNome></dest>
<det nItem='1'><prod><cProd>REF-026</cProd><xProd>Produto</xProd><NCM>12345678</NCM><CFOP>5102</CFOP>
<uCom>UN</uCom><qCom>1.2345</qCom><vUnCom>1.234567891</vUnCom><vProd>1.52</vProd></prod>
<imposto><ICMS><ICMS40><orig>0</orig><CST>40</CST></ICMS40></ICMS>
<IBSCBS><cClassTrib>000001</cClassTrib><gIBSCBS><gIBSUF><pIBSUF>1</pIBSUF>
<gRed><pAliqEfet>0.0432</pAliqEfet></gRed><vIBSUF>0</vIBSUF></gIBSUF></gIBSCBS></IBSCBS></imposto></det>
<total><ICMSTot>{totais}</ICMSTot></total><transp>{transporte}</transp></infNFe>{suplemento}</NFe>
<protNFe><infProt><dhRecbto>2026-11-30T12:00:00-03:00</dhRecbto><cStat>100</cStat></infProt></protNFe></nfeProc>";
            return DanfeViewModelCreator.CriarDeStringXml(xml);
        }

        private static string Imprimir(DanfeViewModel modelo)
        {
            using var danfe = new DanfeDoc(modelo);
            danfe.Gerar();
            var extrator = new TextExtractor(sorted: false, dehyphenated: false);
            return string.Join("\n", extrator.Extract(danfe.File.Document.Pages[0]).Values
                .SelectMany(grupo => grupo).Select(trecho => trecho.Text));
        }

        [TestMethod]
        public void Rtc_ImprimeValoresDoXmlComPrecisaoEQuadrosNaOrdem()
        {
            var modelo = LerNota("<vFCP>2.01</vFCP><vFCPST>3.02</vFCPST><vICMSUFDest>4.03</vICMSUFDest>" +
                "<vFCPUFDest>5.04</vFCPUFDest><qBCMono>1000.1234</qBCMono><vICMSMono>1470</vICMSMono>" +
                "<qBCMonoReten>77.4321</qBCMonoReten><vICMSMonoReten>9.08</vICMSMonoReten>",
                "<infNFeSupl><qrCode>https://example.org/consulta?a=1&amp;b=2</qrCode></infNFeSupl>",
                "<modFrete>9</modFrete><vol><esp>CAIXA</esp></vol>");
            modelo.ExibirIcmsInterestadual = false;
            Assert.AreEqual("https://example.org/consulta?a=1&b=2", modelo.QrCode);
            var pdf = Imprimir(modelo);
            foreach (var valor in new[] { "REF-026", "1,2345", "1,234567891", "0,0432%", "2,01", "3,02",
                "4,03", "5,04", "1.000,1234", "1.470,00", "77,4321", "9,08", "CAIXA", "QR CODE", "3 - REGIME NORMAL" })
                StringAssert.Contains(pdf, valor);
            int anterior = -1;
            foreach (var titulo in new[] { "TOTAL DOS PRODUTOS E TOTAL DA NOTA", "TOTAL DO ICMS / IPI",
                "TOTAL DO IBS/CBS/IS", "TRANSPORTADOR / VOLUMES TRANSPORTADOS", "DADOS DOS PRODUTOS / SERVIÇOS" })
            {
                int atual = pdf.IndexOf(titulo, System.StringComparison.Ordinal);
                Assert.IsTrue(atual > anterior, titulo);
                anterior = atual;
            }
        }

        [TestMethod]
        public void Rtc_SuprimeQuadrosSemDadosEMantemZeroExplicitoDaMonofasia()
        {
            var modelo = LerNota("<vFCP>0</vFCP><qBCMono>0</qBCMono>");
            var pdf = Imprimir(modelo);
            StringAssert.Contains(pdf, "BC (QTD.) ICMS MONOFÁSICO");
            foreach (var titulo in new[] { "VALOR DO FCP", "TRANSPORTADOR / VOLUMES TRANSPORTADOS", "QR CODE", "FATURA / DUPLICATA" })
                Assert.IsFalse(pdf.Contains(titulo), titulo);
            modelo.ExibirTributosRtc = false;
            pdf = Imprimir(modelo);
            StringAssert.Contains(pdf, "CÁLCULO DO IMPOSTO");
            StringAssert.Contains(pdf, "TRANSPORTADOR / VOLUMES TRANSPORTADOS");
            Assert.IsFalse(pdf.Contains("TOTAL DO IBS/CBS/IS"));
        }
    }
}
