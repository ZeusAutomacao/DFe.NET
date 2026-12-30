using NFe.Classes.Servicos.Consulta;
using NFe.Classes.Servicos.Tipos;
using NFe.Utils.Consulta;
using Xunit;

namespace NFe.Utils.Testes.Consulta
{
    /// <summary>
    /// Evento gerado pelo Fisco para a NF-e e a NFC-e do Simples Nacional (NT 2026.005: 412140 - Tributação do Simples Nacional).
    /// O contribuinte não envia esse evento, mas ele pode vir no retorno da consulta da nota.
    /// </summary>
    public class RetConsSitNFeEventoSimplesNacionalTestes
    {
        private const string TributosDoEvento = "<gTribItemSN nItem=\"1\"><vRBSNitem>100.00</vRBSNitem><tpRBSN>1</tpRBSN><pIBSSN>1.0000</pIBSSN><vIBSSN>1.00</vIBSSN>" +
                                                "<pCBSSN>2.0000</pCBSSN><vCBSSN>2.00</vCBSSN></gTribItemSN>" +
                                                "<gTotalSN><vRBSNtot>100.00</vRBSNtot><vIBSSNtot>1.00</vIBSSNtot><vCBSSNtot>2.00</vCBSSNtot></gTotalSN>";

        [Theory]
        [InlineData("Tributação do Simples Nacional")]
        [InlineData("Tributacao do Simples Nacional")]
        public void CarregarDeXmlString_ComEventoDeTributacaoDoSimplesNacional_DeserializaTipoEvento(string descEvento)
        {
            // Arrange
            var xml = RetConsSitNFeEventosCTeTestes.MontarRetConsSitNFe("412140", descEvento)
                                                        .Replace("</detEvento>", TributosDoEvento + "</detEvento>");

            // Act
            var retorno = new retConsSitNFe().CarregarDeXmlString(xml);

            // Assert
            var procEvento = Assert.Single(retorno.procEventoNFe);
            Assert.Equal(NFeTipoEvento.TeNfeTributacaoDoSimplesNacional, procEvento.evento.infEvento.tpEvento);
            Assert.Equal(NFeTipoEvento.TeNfeTributacaoDoSimplesNacional, procEvento.retEvento.infEvento.tpEvento);
            Assert.Equal(descEvento, procEvento.evento.infEvento.detEvento.descEvento);
        }
    }
}
