namespace NFe.Danfe.PdfClown.Modelo
{
    public class CalculoImpostoViewModel
    {
        /// <summary>Valor total da CBS informado em gCBS/vCBS.</summary>
        public decimal? ValorCbs { get; set; }
        /// <summary>Valor total do IBS da UF informado em gIBSUF/vIBSUF.</summary>
        public decimal? ValorIbsUf { get; set; }
        /// <summary>Valor total do IBS municipal informado em gIBSMun/vIBSMun.</summary>
        public decimal? ValorIbsMunicipio { get; set; }
        /// <summary>Valor total do Imposto Seletivo informado em ISTot/vIS.</summary>
        public decimal? ValorImpostoSeletivo { get; set; }
        /// <summary>Valor total do IBS monofásico informado em gMono/vIBSMono.</summary>
        public decimal? ValorIbsMono { get; set; }
        /// <summary>Valor total da CBS monofásica informado em gMono/vCBSMono.</summary>
        public decimal? ValorCbsMono { get; set; }
        /// <summary>Valor total do IBS monofásico por retenção.</summary>
        public decimal? ValorIbsMonoReten { get; set; }
        /// <summary>Valor total da CBS monofásica por retenção.</summary>
        public decimal? ValorCbsMonoReten { get; set; }

        /// <summary>
        /// <para>Base de Cálculo do ICMS</para>
        /// <para>Tag vBC</para>
        /// </summary>
        public double BaseCalculoIcms { get; set; }

        /// <summary>
        /// <para>Valor Total do ICMS</para>
        /// <para>Tag vICMS</para>
        /// </summary>
        public double ValorIcms { get; set; }

        /// <summary>
        /// <para>Tag vICMSUFDest</para>
        /// </summary>
        public double? vICMSUFDest { get; set; }

        /// <summary>
        /// <para>Tag vICMSUFRemet</para>
        /// </summary>
        public double? vICMSUFRemet { get; set; }

        /// <summary>
        /// <para>Tag vFCPUFDest</para>
        /// </summary>
        public double? vFCPUFDest { get; set; }

        public double? vFCP { get; set; }
        public double? vFCPST { get; set; }
        public double? qBCMono { get; set; }
        public double? vICMSMono { get; set; }
        public double? qBCMonoReten { get; set; }
        public double? vICMSMonoReten { get; set; }

        /// <summary>
        /// <para>Base de Cálculo do ICMS ST</para>
        /// <para>Tag vBCST</para>
        /// </summary>
        public double BaseCalculoIcmsSt { get; set; }

        /// <summary>
        /// <para>Valor Total do ICMS ST</para>
        /// <para>Tag vST</para>
        /// </summary>
        public double ValorIcmsSt { get; set; }

        /// <summary>
        /// <para>Valor Total dos produtos e serviços</para>
        /// <para>Tag vProd</para>
        /// </summary>
        public double? ValorTotalProdutos { get; set; }

        /// <summary>
        /// <para>Valor Total do Frete</para>
        /// <para>Tag vFrete</para>
        /// </summary>
        public double ValorFrete { get; set; }

        /// <summary>
        /// <para>Valor Total do Seguro</para>
        /// <para>Tag vSeg</para>
        /// </summary>
        public double ValorSeguro { get; set; }

        /// <summary>
        /// <para>Valor Total do Desconto </para>
        /// <para>Tag vDesc</para>
        /// </summary>
        public double Desconto { get; set; }

        /// <summary>
        /// <para>Outras Despesas acessórias</para>
        /// <para>Tag vOutro</para>
        /// </summary>
        public double OutrasDespesas { get; set; }

        /// <summary>
        /// Valor do imposto de importação.
        /// </summary>
        public double ValorII { get; set; }

        /// <summary>
        /// <para>Valor Total do IPI</para>
        /// <para>Tag vIPI</para>
        /// </summary>
        public double ValorIpi { get; set; }

        /// <summary>
        /// Valor do PIS
        /// </summary>
        public double ValorPis { get; set; }

        /// <summary>
        /// Valor do COFINS
        /// </summary>
        public double ValorCofins { get; set; }

        /// <summary>
        /// <para>Valor Total da NF-e </para>
        /// <para>Tag vNF</para>
        /// </summary>
        public double ValorTotalNota { get; set; }


        /// <summary>
        /// <para>Valor aproximado total de tributos federais, estaduais e municipais (NT 2013.003)</para>
        /// <para>Tag vTotTrib</para>
        /// </summary>
        public double? ValorAproximadoTributos { get; set; }
    }
}
