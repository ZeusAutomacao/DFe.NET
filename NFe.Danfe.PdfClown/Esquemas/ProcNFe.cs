using System.Xml.Serialization;
using NFe.Danfe.PdfClown.Structs;

namespace NFe.Danfe.PdfClown.Esquemas
{
    /// <summary>
    /// NF-e processada
    /// </summary>
    [XmlType(Namespace = Namespaces.NFe)]
    [XmlRoot("nfeProc", Namespace = Namespaces.NFe, IsNullable = false)]
    public class ProcNFe
    {
        public NFe NFe { get; set; }

        public ProtNFe protNFe { get; set; }

        [XmlAttribute]
        public string versao { get; set; }
    }


    /// <summary>
    /// Identificação do Ambiente
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public enum TAmb
    {
        [XmlEnum("1")]
        Producao = 1,

        [XmlEnum("2")]
        Homologacao = 2,
    }

    /// <summary>
    /// Dados do protocolo de status
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class InfProt
    {

        /// <summary>
        /// Identificação do Ambiente
        /// </summary>
        public TAmb tpAmb { get; set; }

        public string verAplic { get; set; }
        public string chNFe { get; set; }

        public DateTimeOffsetIso8601 dhRecbto { get; set; }

        public string nProt { get; set; }
        public int cStat { get; set; }
        public string xMotivo { get; set; }

        [XmlAttribute(DataType = "ID")]
        public string Id { get; set; }
    }


    /// <summary>
    /// Tipo Protocolo de status resultado do processamento da NF-e<
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class ProtNFe
    {
        public InfProt infProt { get; set; }

        [XmlAttribute]
        public string versao { get; set; }
    }



    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public class NFe
    {
        public InfNFe infNFe { get; set; }
        public InformacoesSuplementares? infNFeSupl { get; set; }
    }

    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public class InformacoesSuplementares
    {
        public string? qrCode { get; set; }
    }


    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public class Endereco
    {
        /// <summary>
        /// Logradouro
        /// </summary>
        public string xLgr { get; set; }

        /// <summary>
        /// Número
        /// </summary>
        public string nro { get; set; }

        /// <summary>
        /// Complemento
        /// </summary>
        public string xCpl { get; set; }

        /// <summary>
        /// Bairro
        /// </summary>
        public string xBairro { get; set; }

        /// <summary>
        /// Código do município 
        /// </summary>
        public string cMun { get; set; }

        /// <summary>
        /// Nome do município
        /// </summary>
        public string xMun { get; set; }

        /// <summary>
        /// Sigla da UF
        /// </summary>
        public string UF { get; set; }

        /// <summary>
        /// Código do CEP
        /// </summary>
        public string CEP { get; set; }

        /// <summary>
        /// Telefone
        /// </summary>
        public string fone { get; set; }
    }

    /// <summary>
    /// Nota Técnica 2018.005
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public class LocalEntregaRetirada : Endereco
    {
        public string CNPJ { get; set; }
        public string CPF { get; set; }

        /// <summary>
        /// Razão Social ou Nome do Expedidor/Recebedor
        /// </summary>
        public string xNome { get; set; }

        /// <summary>
        /// Inscrição Estadual do Estabelecimento Expedidor/Recebedor
        /// </summary>
        public string IE { get; set; }
    }


    public class Empresa
    {
        public string CNPJ { get; set; }
        public string CPF { get; set; }
        public string xNome { get; set; }
        public string IE { get; set; }
        public string IEST { get; set; }
        public string email { get; set; }

        [XmlIgnore]
        public virtual Endereco Endereco { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Destinatario : Empresa
    {
        public string ISUF { get; set; }
        //public string email;

        [XmlElement("enderDest")]
        public override Endereco Endereco { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Emitente : Empresa
    {
        public string xFant { get; set; }
        public string IM { get; set; }
        public string CNAE { get; set; }

        [XmlElement("enderEmit")]
        public override Endereco Endereco { get; set; }

        /// <summary>
        /// Código de Regime Tributário
        /// </summary>
        public string CRT { get; set; }
    }


    /// <summary>
    /// Dados dos produtos e serviços da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Produto
    {
        public string cProd { get; set; }
        public string cEAN { get; set; }
        public string xProd { get; set; }
        public string NCM { get; set; }
        public string EXTIPI { get; set; }
        public int CFOP { get; set; }
        public string uCom { get; set; }
        public double qCom { get; set; }
        [XmlIgnore]
        public double vUnCom
        {
            get => (double)ValorUnitarioXml;
            set => ValorUnitarioXml = (decimal)value;
        }

        [XmlElement("vUnCom")]
        public decimal ValorUnitarioXml { get; set; }
        public double vProd { get; set; }
        public string cEANTrib { get; set; }
        public string uTrib { get; set; }
        public string qTrib { get; set; }
        public string vUnTrib { get; set; }
        public string vFrete { get; set; }
        public string vSeg { get; set; }
        public string vDesc { get; set; }
        public string vOutro { get; set; }
        public string xPed { get; set; }
        public string nItemPed { get; set; }
        public string nFCI { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class ImpostoICMS
    {
        public string orig { get; set; }
        public string CST { get; set; }
        public string CSOSN { get; set; }
        public double vBC
        {
            get => BaseIcmsInformado.GetValueOrDefault();
            set => BaseIcmsInformado = value;
        }
        internal double? BaseIcmsInformado { get; set; }
        public double pICMS
        {
            get => AliquotaIcmsInformado.GetValueOrDefault();
            set => AliquotaIcmsInformado = value;
        }
        internal double? AliquotaIcmsInformado { get; set; }
        public double vICMS
        {
            get => ValorIcmsInformado.GetValueOrDefault();
            set => ValorIcmsInformado = value;
        }
        internal double? ValorIcmsInformado { get; set; }
    }

    public class ImpostoICMS00 : ImpostoICMS { }
    public class ImpostoICMS02 : ImpostoICMS { }
    public class ImpostoICMS10 : ImpostoICMS { }
    public class ImpostoICMS15 : ImpostoICMS { }
    public class ImpostoICMS20 : ImpostoICMS { }
    public class ImpostoICMS30 : ImpostoICMS { }
    public class ImpostoICMS40 : ImpostoICMS { }
    public class ImpostoICMS51 : ImpostoICMS { }
    public class ImpostoICMS53 : ImpostoICMS { }
    public class ImpostoICMS60 : ImpostoICMS { }
    public class ImpostoICMS61 : ImpostoICMS { }
    public class ImpostoICMS70 : ImpostoICMS { }
    public class ImpostoICMS90 : ImpostoICMS { }
    public class ImpostoICMSPart : ImpostoICMS { }
    public class ImpostoICMSSN101 : ImpostoICMS { }
    public class ImpostoICMSSN102 : ImpostoICMS { }
    public class ImpostoICMSSN201 : ImpostoICMS { }
    public class ImpostoICMSSN202 : ImpostoICMS { }
    public class ImpostoICMSSN500 : ImpostoICMS { }
    public class ImpostoICMSSN900 : ImpostoICMS { }
    public class ImpostoICMSST : ImpostoICMS { }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ProdutoICMS
    {

        [XmlElement("ICMS00", typeof(ImpostoICMS00))]
        [XmlElement("ICMS02", typeof(ImpostoICMS02))]
        [XmlElement("ICMS10", typeof(ImpostoICMS10))]
        [XmlElement("ICMS15", typeof(ImpostoICMS15))]
        [XmlElement("ICMS20", typeof(ImpostoICMS20))]
        [XmlElement("ICMS30", typeof(ImpostoICMS30))]
        [XmlElement("ICMS40", typeof(ImpostoICMS40))]
        [XmlElement("ICMS51", typeof(ImpostoICMS51))]
        [XmlElement("ICMS53", typeof(ImpostoICMS53))]
        [XmlElement("ICMS60", typeof(ImpostoICMS60))]
        [XmlElement("ICMS61", typeof(ImpostoICMS61))]
        [XmlElement("ICMS70", typeof(ImpostoICMS70))]
        [XmlElement("ICMS90", typeof(ImpostoICMS90))]
        [XmlElement("ICMSPart", typeof(ImpostoICMSPart))]
        [XmlElement("ICMSSN101", typeof(ImpostoICMSSN101))]
        [XmlElement("ICMSSN102", typeof(ImpostoICMSSN102))]
        [XmlElement("ICMSSN201", typeof(ImpostoICMSSN201))]
        [XmlElement("ICMSSN202", typeof(ImpostoICMSSN202))]
        [XmlElement("ICMSSN500", typeof(ImpostoICMSSN500))]
        [XmlElement("ICMSSN900", typeof(ImpostoICMSSN900))]
        [XmlElement("ICMSST", typeof(ImpostoICMSST))]
        public ImpostoICMS ICMS;
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ProdutoIPI
    {
        public string clEnq { get; set; }
        public string CNPJProd { get; set; }
        public string cSelo { get; set; }
        public string qSelo { get; set; }
        public string cEnq { get; set; }
        public IPITrib IPITrib { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class IPITrib
    {
        public string CST { get; set; }
        public double? pIPI { get; set; }
        public double? qUnid { get; set; }
        public double? vBC { get; set; }
        public double? vUnid { get; set; }
        public double? vIPI { get; set; }
    }

    /// <summary>
    /// Tributos incidentes nos produtos ou serviços da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ProdutoImposto
    {
        public string vTotTrib { get; set; }
        public ProdutoICMS ICMS { get; set; }
        public ProdutoIPI IPI { get; set; }
        public ImpostoSeletivo IS { get; set; }
        public ImpostoIbsCbs IBSCBS { get; set; }
    }

    /// <summary>Dados de ImpostoSeletivo para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class ImpostoSeletivo
    {
        /// <summary>Conteúdo da tag vBCIS informado no XML; ausente permanece sem valor.</summary>
        public decimal? vBCIS { get; set; }
        /// <summary>Conteúdo da tag pIS informado no XML; ausente permanece sem valor.</summary>
        public decimal? pIS { get; set; }
        /// <summary>Conteúdo da tag vIS informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIS { get; set; }
    }

    /// <summary>Dados de ImpostoIbsCbs para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class ImpostoIbsCbs
    {
        /// <summary>Conteúdo da tag CST informado no XML; ausente permanece sem valor.</summary>
        public string CST { get; set; }
        /// <summary>Conteúdo da tag cClassTrib informado no XML; ausente permanece sem valor.</summary>
        public string cClassTrib { get; set; }
        /// <summary>Conteúdo da tag gIBSCBS informado no XML; ausente permanece sem valor.</summary>
        public GrupoIbsCbs gIBSCBS { get; set; }
    }

    /// <summary>Dados de GrupoIbsCbs para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class GrupoIbsCbs
    {
        /// <summary>Conteúdo da tag vBC informado no XML; ausente permanece sem valor.</summary>
        public decimal? vBC { get; set; }
        /// <summary>Conteúdo da tag gIBSUF informado no XML; ausente permanece sem valor.</summary>
        public GrupoIbsUf gIBSUF { get; set; }
        /// <summary>Conteúdo da tag gIBSMun informado no XML; ausente permanece sem valor.</summary>
        public GrupoIbsMunicipio gIBSMun { get; set; }
        /// <summary>Conteúdo da tag gCBS informado no XML; ausente permanece sem valor.</summary>
        public GrupoCbs gCBS { get; set; }
    }

    /// <summary>Dados de ReducaoAliquota para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class ReducaoAliquota
    {
        /// <summary>Conteúdo da tag pAliqEfet informado no XML; ausente permanece sem valor.</summary>
        public decimal? pAliqEfet { get; set; }
    }

    /// <summary>Dados de GrupoIbsUf para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class GrupoIbsUf
    {
        /// <summary>Conteúdo da tag pIBSUF informado no XML; ausente permanece sem valor.</summary>
        public decimal? pIBSUF { get; set; }
        /// <summary>Conteúdo da tag gRed informado no XML; ausente permanece sem valor.</summary>
        public ReducaoAliquota gRed { get; set; }
        /// <summary>Conteúdo da tag vIBSUF informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIBSUF { get; set; }
    }

    /// <summary>Dados de GrupoIbsMunicipio para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class GrupoIbsMunicipio
    {
        /// <summary>Conteúdo da tag pIBSMun informado no XML; ausente permanece sem valor.</summary>
        public decimal? pIBSMun { get; set; }
        /// <summary>Conteúdo da tag gRed informado no XML; ausente permanece sem valor.</summary>
        public ReducaoAliquota gRed { get; set; }
        /// <summary>Conteúdo da tag vIBSMun informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIBSMun { get; set; }
    }

    /// <summary>Dados de GrupoCbs para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class GrupoCbs
    {
        /// <summary>Conteúdo da tag pCBS informado no XML; ausente permanece sem valor.</summary>
        public decimal? pCBS { get; set; }
        /// <summary>Conteúdo da tag gRed informado no XML; ausente permanece sem valor.</summary>
        public ReducaoAliquota gRed { get; set; }
        /// <summary>Conteúdo da tag vCBS informado no XML; ausente permanece sem valor.</summary>
        public decimal? vCBS { get; set; }
    }

    /// <summary>
    /// Dados dos detalhes da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class Detalhe
    {
        public Produto prod { get; set; }
        public ProdutoImposto imposto { get; set; }
        public string infAdProd { get; set; }

        [XmlAttribute]
        public string nItem { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Duplicata
    {
        public string nDup { get; set; }
        public DateTime? dVenc { get; set; }
        public double? vDup { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Fatura
    {
        public string nFat { get; set; }
        public string vOrig { get; set; }
        public string vDesc { get; set; }
        public string vLiq { get; set; }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Cobranca
    {
        public Fatura fat { get; set; }

        [XmlElement("dup")]
        public List<Duplicata> dup { get; set; }

        public Cobranca()
        {
            dup = new List<Duplicata>();
        }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ObsCont
    {
        public string xTexto { get; set; }

        [XmlAttribute]
        public string xCampo { get; set; }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ObsFisco
    {
        public string xTexto { get; set; }

        [XmlAttribute]
        public string xCampo { get; set; }
    }


    /// <summary>
    /// Informações adicionais da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class InfAdic
    {
        public string infAdFisco { get; set; }
        public string infCpl { get; set; }

        [XmlElement("obsCont")]
        public List<ObsCont> obsCont { get; set; }

        [XmlElement("obsFisco")]
        public List<ObsFisco> obsFisco { get; set; }

        public InfAdic()
        {
            obsCont = new List<ObsCont>();
            obsFisco = new List<ObsFisco>();
        }

    }


    /// <summary>
    /// Grupo de Valores Totais referentes ao ICMS
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ICMSTotal
    {
        /// <summary>
        /// Base de Cálculo do ICMS 
        /// </summary>
        public double vBC { get; set; }

        /// <summary>
        /// Valor Total do ICMS 
        /// </summary>
        public double vICMS { get; set; }

        /// <summary>
        /// Valor total do ICMS Interestadual para a UF de destino
        /// </summary>
        public double? vICMSUFDest { get; set; }

        /// <summary>
        /// Valor total do ICMS Interestadual para a UF do remetente
        /// </summary>
        public double? vICMSUFRemet { get; set; }

        /// <summary>
        /// Valor total do ICMS relativo Fundo de Combate à Pobreza(FCP) da UF de destino
        /// </summary>
        public double? vFCPUFDest { get; set; }

        public double? vFCP { get; set; }
        public double? vFCPST { get; set; }
        public double? qBCMono { get; set; }
        public double? vICMSMono { get; set; }
        public double? qBCMonoReten { get; set; }
        public double? vICMSMonoReten { get; set; }

        /// <summary>
        /// Base de Cálculo do ICMS ST 
        /// </summary>
        public double vBCST { get; set; }

        /// <summary>
        /// Valor Total do ICMS ST 
        /// </summary>
        public double vST { get; set; }

        /// <summary>
        /// Valor Total dos produtos e serviços
        /// </summary>
        public double vProd { get; set; }

        /// <summary>
        /// Valor Total do Frete 
        /// </summary>
        public double vFrete { get; set; }

        /// <summary>
        /// Valor Total do Seguro
        /// </summary>
        public double vSeg { get; set; }

        /// <summary>
        /// Valor Total do Desconto
        /// </summary>
        public double vDesc { get; set; }

        /// <summary>
        /// Valor Total do II 
        /// </summary>
        public double vII { get; set; }

        /// <summary>
        /// Valor Total do IPI 
        /// </summary>
        public double vIPI { get; set; }

        /// <summary>
        /// Valor do PIS 
        /// </summary>
        public double vPIS { get; set; }

        /// <summary>
        /// Valor do COFINS 
        /// </summary>
        public double vCOFINS { get; set; }

        /// <summary>
        /// Outras Despesas acessórias 
        /// </summary>
        public double vOutro { get; set; }

        /// <summary>
        /// Valor Total da NF-e 
        /// </summary>
        public double vNF { get; set; }


        public double? vTotTrib { get; set; }
    }

    /// <summary>
    /// Totais referentes ao ISSQN
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ISSQNTotal
    {
        public double? vServ { get; set; }
        public double? vBC { get; set; }
        public double? vISS { get; set; }
        public double? vPIS { get; set; }
        public double? vCOFINS { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Total
    {
        public ICMSTotal ICMSTot { get; set; }
        public ISSQNTotal ISSQNtot { get; set; }
        public TotalImpostoSeletivo ISTot { get; set; }
        public TotalIbsCbs IBSCBSTot { get; set; }
    }

    /// <summary>Dados de TotalImpostoSeletivo para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class TotalImpostoSeletivo
    {
        /// <summary>Conteúdo da tag vIS informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIS { get; set; }
    }

    /// <summary>Dados de TotalIbsCbs para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class TotalIbsCbs
    {
        /// <summary>Conteúdo da tag gIBS informado no XML; ausente permanece sem valor.</summary>
        public TotalIbs gIBS { get; set; }
        /// <summary>Conteúdo da tag gCBS informado no XML; ausente permanece sem valor.</summary>
        public TotalCbs gCBS { get; set; }
        /// <summary>Conteúdo da tag gMono informado no XML; ausente permanece sem valor.</summary>
        public TotalMonofasico gMono { get; set; }
    }

    /// <summary>Dados de TotalIbs para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class TotalIbs
    {
        /// <summary>Conteúdo da tag vIBS informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIBS { get; set; }
        /// <summary>Conteúdo da tag gIBSUF informado no XML; ausente permanece sem valor.</summary>
        public TotalIbsUf gIBSUF { get; set; }
        /// <summary>Conteúdo da tag gIBSMun informado no XML; ausente permanece sem valor.</summary>
        public TotalIbsMunicipio gIBSMun { get; set; }
    }

    /// <summary>Dados de TotalIbsUf para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class TotalIbsUf
    {
        /// <summary>Valor informado na tag vIBSUF do total da NF-e.</summary>
        /// <summary>Conteúdo da tag vIBSUF informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIBSUF { get; set; }
    }
    /// <summary>Dados de TotalIbsMunicipio para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class TotalIbsMunicipio
    {
        /// <summary>Valor informado na tag vIBSMun do total da NF-e.</summary>
        /// <summary>Conteúdo da tag vIBSMun informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIBSMun { get; set; }
    }
    /// <summary>Dados de TotalCbs para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class TotalCbs
    {
        /// <summary>Valor informado na tag vCBS do total da NF-e.</summary>
        /// <summary>Conteúdo da tag vCBS informado no XML; ausente permanece sem valor.</summary>
        public decimal? vCBS { get; set; }
    }
    /// <summary>Dados de TotalMonofasico para leitura e impressão do XML da NF-e.</summary>
    [XmlType(Namespace = Namespaces.NFe)]
    public class TotalMonofasico
    {
        /// <summary>Conteúdo da tag vIBSMono informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIBSMono { get; set; }
        /// <summary>Conteúdo da tag vCBSMono informado no XML; ausente permanece sem valor.</summary>
        public decimal? vCBSMono { get; set; }
        /// <summary>Conteúdo da tag vIBSMonoReten informado no XML; ausente permanece sem valor.</summary>
        public decimal? vIBSMonoReten { get; set; }
        /// <summary>Conteúdo da tag vCBSMonoReten informado no XML; ausente permanece sem valor.</summary>
        public decimal? vCBSMonoReten { get; set; }
    }


    /// <summary>
    /// Modalidade do frete
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public enum ModalidadeFrete
    {

        [XmlEnum("0")]
        PorContaRemetente = 0,

        [XmlEnum("1")]
        PorContaDestinatario = 1,

        [XmlEnum("2")]
        PorContaTerceiros = 2,

        [XmlEnum("3")]
        ProprioContaRemetente = 3,

        [XmlEnum("4")]
        ProprioContaDestinatario = 4,

        [XmlEnum("9")]
        SemTransporte = 9,
    }


    /// <summary>
    /// Dados do transportador
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Transportador
    {
        public string CNPJ { get; set; }
        public string CPF { get; set; }
        public string xNome { get; set; }
        public string IE { get; set; }
        public string xEnder { get; set; }
        public string xMun { get; set; }
        public string UF { get; set; }
    }


    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class Veiculo
    {
        public string placa { get; set; }
        public string UF { get; set; }
        public string RNTC { get; set; }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Volume
    {
        public double? qVol { get; set; }
        public string esp { get; set; }
        public string marca { get; set; }
        public string nVol { get; set; }
        public double? pesoL { get; set; }
        public double? pesoB { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Transporte
    {
        public ModalidadeFrete modFrete { get; set; }
        public Transportador transporta { get; set; }

        public string balsa { get; set; }
        public string vagao { get; set; }

        public Veiculo reboque { get; set; }
        public Veiculo veicTransp { get; set; }

        [XmlElement("vol")]
        public List<Volume> vol { get; set; }

        public Transporte()
        {
            vol = new List<Volume>();
        }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class InfNFe
    {
        public Identificacao ide { get; set; }
        public Emitente emit { get; set; }
        public Destinatario dest { get; set; }

        /// <summary>
        /// Identificação do Local de retirada 
        /// </summary>
        public LocalEntregaRetirada retirada { get; set; }

        /// <summary>
        /// Identificação do Local de entrega 
        /// </summary>
        public LocalEntregaRetirada entrega { get; set; }


        [XmlElement("det")]
        public List<Detalhe> det { get; set; }

        public Total total { get; set; }
        public Transporte transp { get; set; }
        public Cobranca cobr { get; set; }
        public InfAdic infAdic { get; set; }
        [XmlAttribute]
        public string versao { get; set; }

        /// <summary>
        /// Informação adicional de compra
        /// </summary>
        public InfCompra compra { get; set; }

        [XmlAttribute(DataType = "ID")]
        public string Id { get; set; }

        public InfNFe()
        {
            det = new List<Detalhe>();
        }

        [XmlIgnore]
        public Versao Versao
        {
            get
            {
                return Versao.Parse(versao);
            }
        }
    }

    /// <summary>
    /// Informações de Compras
    /// </summary>
    [XmlType(AnonymousType = true, Namespace = "http://www.portalfiscal.inf.br/nfe")]
    public partial class InfCompra
    {

        /// <summary>
        /// Nota de Empenho
        /// </summary>
        public string xNEmp { get; set; }

        /// <summary>
        /// Pedido
        /// </summary>
        public string xPed { get; set; }

        /// <summary>
        /// Contrato
        /// </summary>
        public string xCont { get; set; }
    }

    /// <summary>
    /// Forma de emissão da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = "http://www.portalfiscal.inf.br/nfe")]
    public enum FormaEmissao
    {

        [XmlEnum("1")]
        Normal = 1,

        [XmlEnum("2")]
        ContingenciaFS = 2,

        [XmlEnum("3")]
        ContingenciaSCAN = 3,

        [XmlEnum("4")]
        ContingenciaDPEC = 4,

        [XmlEnum("5")]
        ContingenciaFSDA = 5,

        [XmlEnum("6")]
        ContingenciaSVCAN = 6,

        [XmlEnum("7")]
        ContingenciaSVCRS = 7,

        [XmlEnum("9")]
        ContingenciaOffLineNFCe = 9,
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Identificacao
    {

        public string natOp { get; set; }

        /// <summary>
        /// Código do modelo do Documento Fiscal. 55 = NF-e; 65 = NFC-e.
        /// </summary>
        public int mod { get; set; }

        public short serie { get; set; }
        public int nNF { get; set; }
        public DateTime? dEmi { get; set; }


        #region DataHora Emissão e Saída v2-

        /// <summary>
        /// Data de Saída/Entrada, NFe2
        /// </summary>
        public DateTime? dSaiEnt { get; set; }

        /// <summary>
        /// Hora de Saída/Entrada, NFe2
        /// </summary>
        public string hSaiEnt { get; set; }

        #endregion

        #region DataHora Emissão e Saída v3+

        /// <summary>
        /// Data e Hora de Emissão, NFe v3
        /// </summary>
        public DateTimeOffsetIso8601? dhEmi { get; set; }

        /// <summary>
        /// Data e Hora de Saída/Entrada, NFe v3
        /// </summary>
        public DateTimeOffsetIso8601? dhSaiEnt { get; set; }

        #endregion

        public Tipo tpNF { get; set; }

        /// <summary>
        /// Tipo de Impressao
        /// </summary>
        public int tpImp { get; set; }

        /// <summary>
        /// Forma de emissão da NF-e
        /// </summary>
        public FormaEmissao tpEmis { get; set; }

        public TAmb tpAmb { get; set; }

        /// <summary>
        /// Data e Hora da entrada em contingência
        /// </summary>
        public DateTimeOffsetIso8601? dhCont { get; set; }

        /// <summary>
        /// Justificativa da entrada em contingência 
        /// </summary>
        public string xJust { get; set; }

        /// <summary>
        /// Grupo de informação das NF/NF-e referenciadas
        /// </summary>
        [XmlElement("NFref")]
        public List<NFReferenciada> NFref { get; set; }

        public Identificacao()
        {
            NFref = new List<NFReferenciada>();
        }
    }



    /// <summary>
    /// Tipo do Documento Fiscal
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public enum Tipo
    {

        [XmlEnum("0")]
        Entrada = 0,
        [XmlEnum("1")]
        Saida = 1,
    }
}
