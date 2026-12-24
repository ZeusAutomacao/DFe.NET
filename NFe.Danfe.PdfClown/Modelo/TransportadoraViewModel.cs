namespace NFe.Danfe.PdfClown.Modelo
{
    public class TransportadoraViewModel : EmpresaViewModel
    {
        internal bool PossuiDados => ModalidadeFrete != 9 ||
            QuantidadeVolumes.HasValue || PesoBruto.HasValue || PesoLiquido.HasValue ||
            new[] { RazaoSocial, CnpjCpf, Ie, EnderecoLogadrouro, Municipio, EnderecoUf,
                Placa, VeiculoUf, CodigoAntt, Especie, Marca, Numeracao }.Any(s => !string.IsNullOrWhiteSpace(s));

        public static readonly Dictionary<int, string> ModalidadesFrete = new Dictionary<int, string>()
        {
            {0, "Por conta Remetente"},
            {1, "Por conta Destinatário"},
            {2, "Por conta Terceiros"},
            {3, "Próprio, por conta Rem."},
            {4, "Próprio, por conta Dest."},
            {9, "Sem Transporte"}
        };

        /// <summary>
        /// <para>Modalidade do frete.</para>
        /// <para>Tag modFrete</para>
        /// </summary>
        public int ModalidadeFrete { get; set; }

        /// <summary>
        /// <para>Registro Nacional de Transportador de Carga (ANTT).</para>
        /// <para>Tag RNTC</para>
        /// </summary>
        public string CodigoAntt { get; set; }

        /// <summary>
        /// <para>Placa do Veículo.</para>
        /// <para>Tag placa</para>
        /// </summary>
        public string Placa { get; set; }

        /// <summary>
        /// <para>Sigla da UF do Veículo</para>
        /// <para>Tag UF</para>
        /// </summary>
        public string VeiculoUf { get; set; }

        /// <summary>
        /// <para>Quantidade de volumes transportados.</para>
        /// <para>Tag qVol</para>
        /// </summary>
        public Double? QuantidadeVolumes { get; set; }

        /// <summary>
        /// <para>Espécie dos volumes transportados.</para>
        /// <para>Tag esp</para>
        /// </summary>
        public string Especie { get; set; }

        /// <summary>
        /// <para>Marca dos volumes transportados.</para>
        /// <para>Tag marca</para>
        /// </summary>
        public string Marca { get; set; }

        /// <summary>
        /// <para>Numeração dos volumes transportados.</para>
        /// <para>Tag nVol</para>
        /// </summary>
        public string Numeracao { get; set; }

        /// <summary>
        /// <para>Peso Líquido (em kg).</para>
        /// <para>Tag pesoL</para>
        /// </summary>
        public Double? PesoLiquido { get; set; }

        /// <summary>
        /// <para>Peso Bruto (em kg).</para>
        /// <para>Tag pesoB</para>
        /// </summary>
        public Double? PesoBruto { get; set; }

        /// <summary>
        ///     Modalidade do frete como o campo "FRETE POR CONTA" do quadro
        ///     "TRANSPORTADOR / VOLUMES TRANSPORTADOS" do DANFE deve exibi-la: o código seguido do
        ///     nome da modalidade (ver <see cref="ModalidadesFrete"/>). A modalidade 9
        ///     ("Sem Transporte") não é impressa.
        /// </summary>
        public string ModalidadeFreteString
        {
            get
            {
                string result = "";

                if (ModalidadesFrete.ContainsKey(ModalidadeFrete))
                {
                    result = $"{ModalidadeFrete}-{ModalidadesFrete[ModalidadeFrete]}";
                    if (ModalidadeFrete == 9) result = string.Empty;
                }
                else
                {
                    result = $"({ModalidadeFrete})";
                }

                return result;
            }
        }
    }
}
