// ===================================================================
//  Empresa: DSBR - Empresa de Desenvolvimento de Sistemas 
//  Site: www.dsbrbrasil.com.br
//  Autores:  Valnei Filho v_marinpietri@yahoo.com.br
//  Data Criação: 05/06/2023
//  Todos os direitos reservados
// ===================================================================


#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using NetBarcode;
using NFe.Danfe.Html.CrossCutting;
using NFe.Danfe.Html.Dominio;
using NFe.Danfe.Html.Interfaces;

using Type = NetBarcode.Type;
#endregion

namespace NFe.Danfe.Html
{
    public class DanfeNfeHtml2 : IDanfeHtml2
    {
        #region Propriedades

        /// <inheritdoc />
        public string TipoDanfe => "NFe";

        #endregion

        #region Construtor

        /// <summary>
        /// </summary>
        /// <param name="danfe">Dados do DANFE</param>
        /// <param name="escalaFonte">
        ///     Fator multiplicador de todas as fontes do DANFE (padrão 1 = layout original). Ex.: 0,9 reduz 10% e 1,1
        ///     aumenta 10%. Aceita de <see cref="EscalaFonteMinima" /> a <see cref="EscalaFonteMaxima" />; fora disso é
        ///     ajustado ao limite. A paginação considera a escala, mas os quadros de altura fixa do cabeçalho não crescem:
        ///     valores acima de 1 podem cortar textos longos
        /// </param>
        public DanfeNfeHtml2(DanfeNFe danfe, double escalaFonte = 1.0)
        {
            _danfe = danfe;
            _escalaFonte = double.IsNaN(escalaFonte) || double.IsInfinity(escalaFonte)
                    ? 1.0
                    : Math.Min(EscalaFonteMaxima, Math.Max(EscalaFonteMinima, escalaFonte));
        }

        #endregion

        public readonly DanfeNFe _danfe;

        /// <summary>
        ///     Menor escala de fonte aceita
        /// </summary>
        public const double EscalaFonteMinima = 0.7;

        /// <summary>
        ///     Maior escala de fonte aceita
        /// </summary>
        public const double EscalaFonteMaxima = 1.3;

        private readonly double _escalaFonte;


        /// <inheritdoc />
        public Task<Documento> ObterDocHtmlAsync()
        {
            var task = Task.Run(() =>
            {
                var result = MontarDanfe(_danfe);
                return new Documento {Html = result};
            });
            return task;
        }

        /// <summary>
        ///     Número da nota no formato 000.000.000 (NT 2026.010)
        /// </summary>
        private static string FormatarNumeroNota(string numero)
        {
            if (!long.TryParse(numero, out var n) || n < 0) return numero;
            var s = n.ToString("000000000", System.Globalization.CultureInfo.InvariantCulture);
            return s.Length == 9 ? $"{s.Substring(0, 3)}.{s.Substring(3, 3)}.{s.Substring(6, 3)}" : s;
        }

        /// <summary>
        ///     Série da nota com 3 dígitos (NT 2026.010)
        /// </summary>
        private static string FormatarSerie(string serie)
        {
            return int.TryParse(serie, out var n) && n >= 0
                    ? n.ToString("000", System.Globalization.CultureInfo.InvariantCulture)
                    : serie;
        }

        /// <summary>
        ///     Peso com 3 casas decimais e a unidade (modelo da NT 2026.010)
        /// </summary>
        private static string FormatarPeso(decimal peso)
        {
            return peso.ToString("N3", new System.Globalization.CultureInfo("pt-BR")) + " kg";
        }

        /// <summary>
        ///     Texto do quadro Informações Complementares: informações de interesse do fisco (infAdFisco) seguidas das
        ///     informações complementares (infCpl), conforme MOC 7.0 Anexo II, item 3.1.8
        /// </summary>
        private static string MontarTextoInformacoesComplementares(InfAdic inf)
        {
            var partes = new[] {inf?.InfFisco, inf?.InfComplementares};
            return string.Join(" ", partes.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));
        }

        private string MontarCanhotoRecibo(DanfeNFe danfeNFe, string nfeHtml)
        {   var list = new Dictionary<string, string>();
            list.Add("[nl_invoice]", FormatarNumeroNota(danfeNFe.NumNota));
            list.Add("[ds_invoice_serie]", FormatarSerie(danfeNFe.SerieNota));
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        private string MontarCabecalho(DanfeNFe danfeNFe, string nfeHtml, string atualPage = "1", string totalPages = "1")
        {
            var list = new Dictionary<string, string>();
            list.Add("[url_logo]", !string.IsNullOrEmpty(danfeNFe.Emitente.Logo) ? danfeNFe.Emitente.Logo : LogoNFeBase64());
            list.Add("[ds_company_issuer_name]", danfeNFe.Emitente.Nome);
            var endereco = $"{danfeNFe.Emitente.Endereco.NomeEnd} {danfeNFe.Emitente.Endereco.Num}";
            var fone = string.IsNullOrWhiteSpace(danfeNFe.Emitente.Endereco.Tel)
                    ? ""
                    : $"{danfeNFe.Emitente.Endereco.Tel.FormatarTelefone()}";
            var bairro = $"{danfeNFe.Emitente.Endereco.Bairro}";
            var cep = $"{danfeNFe.Emitente.Endereco.Cep}";
            var cidade = $"{danfeNFe.Emitente.Endereco.Cidade}";
            var uf = $"{danfeNFe.Emitente.Endereco.Uf}";
            var natOper = string.IsNullOrWhiteSpace(danfeNFe.NatOperacao) ? "" :
                    danfeNFe.NatOperacao.Length > 55 ? danfeNFe.NatOperacao?.ToUpper().Substring(0, 55) :
                    danfeNFe.NatOperacao?.ToUpper();
            list.Add("[ds_company_address]", endereco);
            list.Add("[ds_company_neighborhood]", bairro);
            list.Add("[nu_company_cep]", cep);
            list.Add("[ds_company_city_name]", cidade);
            list.Add("[ds_company_uf]", uf);
            list.Add("[nl_company_phone_number]", fone);
            list.Add("[ds_danfe]", string.IsNullOrEmpty(danfeNFe.Chave) ? string.Empty : danfeNFe.Chave.FormatarEspaco(4));
            list.Add("[BarCode]", string.IsNullOrEmpty(danfeNFe.Chave) ? string.Empty : MontarCodigoBarras(danfeNFe.Chave));
            list.Add("[nl_invoice]", FormatarNumeroNota(danfeNFe.NumNota));
            list.Add("[ds_invoice_serie]", FormatarSerie(danfeNFe.SerieNota));
            list.Add("[ds_code_operation_type]", danfeNFe.TipoOper);
            list.Add("[actual_page]", atualPage);
            list.Add("[total_pages]", totalPages);
            list.Add("[_ds_transaction_nature]", natOper);
            //Sem protocolo (nota ainda não autorizada) o campo não é preenchido
            list.Add("[ds_protocol]", danfeNFe.ProtocoloUso ?? string.Empty);
            list.Add("[nl_company_ie]", danfeNFe.Emitente.Ie);
            list.Add("[nl_company_ie_st]", danfeNFe.IeSt ?? string.Empty);
            list.Add("[nl_company_cnpj_cpf]", CrossCutting.Utils.FormatarCnpjCpf(danfeNFe.Emitente.CnpjCpf));
            list.Add("[ds_company_crt]", danfeNFe.Emitente.CrtDescricao);
            //Tipo de Regime de Apuração do IBS e da CBS: a NT 2026.010 não publica tag/ID, então o valor vem do chamador.
            //Sem valor informado, imprime só o rótulo.
            list.Add("[ds_company_apuracao_ibs_cbs]", danfeNFe.TipoRegimeApuracao ?? string.Empty);
            //O quadro é sempre exibido
            nfeHtml = RemoverBloco(nfeHtml, "apuracao", false);
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        private string MontarImposto(DanfeNFe danfeNFe, string nfeHtml)
        {
            var list = new Dictionary<string, string>();
            var imposto = danfeNFe.Imposto;
            var quadros = new QuadrosTotais(imposto);

            //Campos facultativos: o quadro (marcadores ini_/fim_ do template) só é impresso quando o valor existir no XML
            nfeHtml = RemoverBloco(nfeHtml, "tributo_aprox", !quadros.TributoAproximado);
            nfeHtml = RemoverBloco(nfeHtml, "fcp", !quadros.Fcp);
            nfeHtml = RemoverBloco(nfeHtml, "fcp_st", !quadros.FcpSt);
            nfeHtml = RemoverBloco(nfeHtml, "difal", !quadros.Difal);
            nfeHtml = RemoverBloco(nfeHtml, "fcp_uf_dest", !quadros.FcpUfDest);
            nfeHtml = RemoverBloco(nfeHtml, "bc_icms_mono", !quadros.BcIcmsMono);
            nfeHtml = RemoverBloco(nfeHtml, "icms_mono", !quadros.IcmsMono);
            nfeHtml = RemoverBloco(nfeHtml, "bc_icms_mono_reten", !quadros.BcIcmsMonoReten);
            nfeHtml = RemoverBloco(nfeHtml, "icms_mono_reten", !quadros.IcmsMonoReten);
            nfeHtml = RemoverBloco(nfeHtml, "total_ibs_cbs_is", !quadros.PossuiIbsCbsIs);
            nfeHtml = RemoverBloco(nfeHtml, "ibs_mono", !quadros.IbsMono);
            nfeHtml = RemoverBloco(nfeHtml, "cbs_mono", !quadros.CbsMono);
            nfeHtml = RemoverBloco(nfeHtml, "ibs_mono_reten", !quadros.IbsMonoReten);
            nfeHtml = RemoverBloco(nfeHtml, "cbs_mono_reten", !quadros.CbsMonoReten);

            //Total dos produtos e total da nota
            list.Add("[vl_total_prod]", FormatarTotal(imposto.vProd));
            list.Add("[vl_shipping]", FormatarTotal(imposto.vFrete));
            list.Add("[vl_insurance]", FormatarTotal(imposto.vSeg));
            list.Add("[vl_discount]", FormatarTotal(imposto.vDesc));
            list.Add("[vl_other_expense]", FormatarTotal(imposto.vOutro));
            list.Add("[vl_total]", FormatarTotal(imposto.vNF));
            list.Add("[vl_total_tax_approx]", FormatarTotal(imposto.vTotTrib));
            //Total do ICMS / IPI
            list.Add("[tot_bc_icms]", FormatarTotal(imposto.vBCIMS));
            list.Add("[tot_icms]", FormatarTotal(imposto.vICMS));
            list.Add("[tot_bc_icms_st]", FormatarTotal(imposto.vBCICMSST));
            list.Add("[tot_icms_st]", FormatarTotal(imposto.vICMSST));
            list.Add("[tot_total_ipi_tax]", FormatarTotal(imposto.vIpi));
            list.Add("[tot_icms_fcp]", FormatarTotal(imposto.vFCP));
            list.Add("[tot_icms_fcp_st]", FormatarTotal(imposto.vFCPST));
            list.Add("[tot_icms_difal]", FormatarTotal(imposto.vICMSUFDest));
            list.Add("[tot_icms_fcp_uf_dest]", FormatarTotal(imposto.vFCPUFDest));
            list.Add("[tot_bc_icms_mono]", FormatarTotal(imposto.qBCMono));
            list.Add("[tot_icms_mono]", FormatarTotal(imposto.vICMSMono));
            list.Add("[tot_bc_icms_mono_reten]", FormatarTotal(imposto.qBCMonoReten));
            list.Add("[tot_icms_mono_reten]", FormatarTotal(imposto.vICMSMonoReten));
            //Total do IBS / CBS / IS (NT 2026.010). Sem o grupo correspondente no XML o campo sai em branco, sem inferir valor
            list.Add("[tot_cbs]", FormatarTotal(imposto.vCBS));
            list.Add("[tot_ibs_uf]", FormatarTotal(imposto.vIBSUF));
            list.Add("[tot_ibs_mun]", FormatarTotal(imposto.vIBSMun));
            list.Add("[tot_is]", FormatarTotal(imposto.vIS));
            list.Add("[tot_ibs_mono]", FormatarTotal(imposto.vIBSMono));
            list.Add("[tot_cbs_mono]", FormatarTotal(imposto.vCBSMono));
            list.Add("[tot_ibs_mono_reten]", FormatarTotal(imposto.vIBSMonoReten));
            list.Add("[tot_cbs_mono_reten]", FormatarTotal(imposto.vCBSMonoReten));
            //ISSQN
            var imIssqn = danfeNFe.ISsqn?.Im;
            var totalServIssqn = danfeNFe.ISsqn?.ValorIssqn;
            var baseCalcIssqn = danfeNFe.ISsqn?.BaseCalculo;
            var totalIssqn = danfeNFe.ISsqn?.ValorIssqn;
            list.Add("[ds_company_im]", imIssqn);
            list.Add("[vl_total_serv]", totalServIssqn?.ToString());
            list.Add("[tot_bc_issqn]", baseCalcIssqn?.ToString());
            list.Add("[tot_issqn]", totalIssqn?.ToString());
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        private static string Milimetros(double valor)
        {
            return valor.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string FormatarTotal(decimal? valor)
        {
            return valor?.FormatarNumeroDanfe() ?? string.Empty;
        }

        /// <summary>
        ///     Quais campos facultativos dos quadros de totais existem no XML (NT 2026.010). Usado para suprimir os campos
        ///     sem valor no HTML e para estimar a altura dos quadros na paginação
        /// </summary>
        private sealed class QuadrosTotais
        {
            public QuadrosTotais(Imposto imposto)
            {
                TributoAproximado = imposto.vTotTrib > 0;
                Fcp = imposto.vFCP.HasValue;
                FcpSt = imposto.vFCPST.HasValue;
                Difal = imposto.vICMSUFDest.HasValue;
                FcpUfDest = imposto.vFCPUFDest.HasValue;
                BcIcmsMono = imposto.qBCMono.HasValue;
                IcmsMono = imposto.vICMSMono.HasValue;
                BcIcmsMonoReten = imposto.qBCMonoReten.HasValue;
                IcmsMonoReten = imposto.vICMSMonoReten.HasValue;
                PossuiIbsCbsIs = imposto.PossuiTotaisIbsCbsIs;
                IbsMono = PossuiIbsCbsIs && imposto.vIBSMono.HasValue;
                CbsMono = PossuiIbsCbsIs && imposto.vCBSMono.HasValue;
                //Retenção: somente quando houver tributação monofásica sujeita a retenção
                IbsMonoReten = PossuiIbsCbsIs && imposto.vIBSMonoReten > 0;
                CbsMonoReten = PossuiIbsCbsIs && imposto.vCBSMonoReten > 0;
            }

            public bool TributoAproximado { get; }
            public bool Fcp { get; }
            public bool FcpSt { get; }
            public bool Difal { get; }
            public bool FcpUfDest { get; }
            public bool BcIcmsMono { get; }
            public bool IcmsMono { get; }
            public bool BcIcmsMonoReten { get; }
            public bool IcmsMonoReten { get; }
            public bool PossuiIbsCbsIs { get; }
            public bool IbsMono { get; }
            public bool CbsMono { get; }
            public bool IbsMonoReten { get; }
            public bool CbsMonoReten { get; }

            /// <summary>
            ///     Linhas do quadro "Total dos produtos e total da nota"
            /// </summary>
            public int LinhasProdutos => 2;

            /// <summary>
            ///     Linhas do quadro "Total do ICMS / IPI": a primeira com 5 campos fixos e as demais com 4 facultativos
            /// </summary>
            public int LinhasIcmsIpi
            {
                get
                {
                    var facultativos = new[]
                    {
                        Fcp, FcpSt, Difal, FcpUfDest, BcIcmsMono, IcmsMono, BcIcmsMonoReten, IcmsMonoReten
                    }.Count(c => c);
                    return 1 + (int) Math.Ceiling(facultativos / 4.0);
                }
            }

            /// <summary>
            ///     Linhas do quadro "Total do IBS / CBS / IS" (4 campos por linha; zero quando o quadro não é impresso)
            /// </summary>
            public int LinhasIbsCbsIs
            {
                get
                {
                    if (!PossuiIbsCbsIs) return 0;
                    var campos = 4 + new[] {IbsMono, CbsMono, IbsMonoReten, CbsMonoReten}.Count(c => c);
                    return (int) Math.Ceiling(campos / 4.0);
                }
            }
        }

        private string MontarFaturas(DanfeNFe danfeNFe, string nfeHtml)
        {
            var list = new Dictionary<string, string>();
            var duplicatas = MontarItensFaturas(danfeNFe);
            list.Add("[duplicates]", duplicatas);
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        private string MontarDestinatarioEmitente(DanfeNFe danfeNFe, string nfeHtml)
        {
            var list = new Dictionary<string, string>();
            var endereco = $"{danfeNFe.Destinatario.Endereco.NomeEnd} {danfeNFe.Destinatario.Endereco.Num}";
            var fone = string.IsNullOrWhiteSpace(danfeNFe.Destinatario.Endereco.Tel)
                    ? ""
                    : $"{danfeNFe.Destinatario.Endereco.Tel.FormatarTelefone()}";
            var bairro = $"{danfeNFe.Destinatario.Endereco.Bairro}";
            var cep = $"{danfeNFe.Destinatario.Endereco.Cep}";
            var cidade = $"{danfeNFe.Destinatario.Endereco.Cidade}";
            var uf = $"{danfeNFe.Destinatario.Endereco.Uf}";
            var ie = $"{danfeNFe.Destinatario.Ie}";
            var horaEntrada = danfeNFe.DataEmissao.ToString("HH:mm:ss");
            var horaSaida = danfeNFe.DataEntSaida?.ToString("HH:mm:ss");
            var hora = danfeNFe.TipoOper == "0" ? horaEntrada : horaSaida;
            list.Add("[ds_client_receiver_name]", danfeNFe.Destinatario.Nome?.ToUpper());
            list.Add("[nl_client_cnpj_cpf]", CrossCutting.Utils.FormatarCnpjCpf(danfeNFe.Destinatario.CnpjCpf));
            list.Add("[dt_invoice_issue]", danfeNFe.DataEmissao.ToString("dd/MM/yyyy"));
            list.Add("[ds_client_address]", endereco);
            list.Add("[ds_client_neighborhood]", bairro);
            list.Add("[nu_client_cep]", cep);
            list.Add("[dt_input_output]", danfeNFe.DataEntSaida?.ToString("dd/MM/yyyy"));
            list.Add("[ds_client_city_name]", cidade);
            list.Add("[nl_client_phone_number]", fone);
            list.Add("[ds_client_uf]", uf);
            list.Add("[ds_client_ie]", ie);
            list.Add("[hr_input_output]", $"{hora}");
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        private string MontarItensFaturas(DanfeNFe danfeNFe)
        {
            //Grade com 3 duplicatas por linha, cada uma com FATURA/DUPLICATA, VENCIMENTO e VALOR (modelo da NT 2026.010)
            const int duplicatasPorLinha = 3;
            var str = new StringBuilder();
            str.Append("<table cellpadding=\"0\" cellspacing=\"0\" class=\"border-table\" style=\"table-layout: fixed\"><tbody>");
            var faturas = danfeNFe.Faturas.ToList();
            for (var i = 0; i < faturas.Count; i += duplicatasPorLinha)
            {
                str.Append("<tr>");
                for (var j = 0; j < duplicatasPorLinha; j++)
                {
                    var indice = i + j;
                    if (indice < faturas.Count)
                    {
                        var item = faturas[indice];
                        str.Append($"<td style=\"width: 13.3%\"><span class=\"nf-label\">FATURA/DUPLICATA</span><span class=\"info\">{WebUtility.HtmlEncode(item.NumFatura)}</span></td>");
                        str.Append($"<td style=\"width: 11%\"><span class=\"nf-label\">VENCIMENTO</span><span class=\"info\">{item.DataVencimento:dd/MM/yyyy}</span></td>");
                        str.Append($"<td style=\"width: 9%\"><span class=\"nf-label\">VALOR</span><span class=\"info\">{item.Valor.FormatarNumeroDanfe()}</span></td>");
                    }
                    else
                    {
                        str.Append("<td style=\"width: 13.3%; border: 0\"></td><td style=\"width: 11%; border: 0\"></td><td style=\"width: 9%; border: 0\"></td>");
                    }
                }

                str.Append("</tr>");
            }

            str.Append("</tbody></table>");
            return str.ToString();
        }


        private string MontarCodigoBarras(string nFeId)
        {
            return "data:image/png;base64, " + new Barcode(nFeId, Type.Code128).GetBase64Image();
        }

        private string MontarTransportadora(DanfeNFe danfeNFe, string nfeHtml)
        {
            var list = new Dictionary<string, string>();
            var endereco = "";
            var tipoFrete = DescreverFretePorConta(danfeNFe.FretePorConta ?? danfeNFe.Transportadora?.FretePorConta);
            var bairro = "";
            var cep = "";
            var cidade = "";
            var uf = "";
            var ie = "";
            var quantidade = "";
            var especie = "";
            var marca = "";
            var numeroVolume = "";
            var pesoBruto = "";
            var pesoLiquido = "";
            if (danfeNFe.Transportadora != null)
            {
                endereco = $"{danfeNFe.Transportadora?.Endereco.NomeEnd} {danfeNFe.Transportadora?.Endereco.Num}";
                bairro = $"{danfeNFe.Transportadora?.Endereco.Bairro}";
                cep = $"{danfeNFe.Transportadora?.Endereco.Cep}";
                cidade = $"{danfeNFe.Transportadora?.Endereco.Cidade}";
                uf = $"{danfeNFe.Transportadora?.Endereco.Uf}";
                ie = $"{danfeNFe.Transportadora?.Ie}";
            }

            var volume = danfeNFe.Volumes?.FirstOrDefault();
            if (volume != null)
            {
                quantidade = volume.Quantidade?.ToString() ?? "";
                especie = volume?.Especie ?? "";
                marca = volume?.Marca ?? "";
                numeroVolume = volume?.NumeroVolume ?? "";
                pesoBruto = FormatarPeso(volume.PesoBruto);
                pesoLiquido = FormatarPeso(volume.PesoLiq);
            }
            
            list.Add("[ds_transport_carrier_name]", danfeNFe?.Transportadora?.Nome);
            list.Add("[ds_transport_code_shipping_type]", tipoFrete);
            list.Add("[ds_transport_rntc]", danfeNFe.Transportadora?.CodAntt);
            list.Add("[ds_transport_vehicle_plate]", danfeNFe.Transportadora?.Placa);
            list.Add("[ds_transport_vehicle_uf]", danfeNFe.Transportadora?.Endereco.Uf);
            list.Add("[nl_transport_cnpj_cpf]", CrossCutting.Utils.FormatarCnpjCpf(danfeNFe.Transportadora?.CnpjCpf));
            list.Add("[ds_transport_address]", $"{endereco} {bairro}");
            list.Add("[ds_transport_city]", cidade);
            list.Add("[ds_transport_uf]", uf);
            list.Add("[ds_transport_ie]", ie);
            list.Add("[nu_transport_amount_transported_volumes]", quantidade);
            list.Add("[ds_transport_type_volumes_transported]", especie);
            list.Add("[ds_transport_mark_volumes_transported]", marca);
            list.Add("[ds_transport_number_volumes_transported]", numeroVolume);
            list.Add("[vl_transport_gross_weight]", pesoBruto);
            list.Add("[vl_transport_net_weight]", pesoLiquido);
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        /// <summary>
        ///     Frete por conta no formato "código - descrição" (NT 2026.010, modBC da NF-e 4.00: modFrete)
        /// </summary>
        private static string DescreverFretePorConta(string fretePorConta)
        {
            switch (fretePorConta)
            {
                case "Emitente":
                case "Remet/Dest":
                    return "0 - Remetente";
                case "Destinatário":
                    return "1 - Destinatário";
                case "Terceiros":
                    return "2 - Terceiros";
                case "Remetente":
                    return "3 - Próprio Remetente";
                case "Próprio Destinatário":
                    return "4 - Próprio Destinatário";
                case "Sem Frete":
                    return "9 - Sem Ocorrência de Transporte";
                default:
                    return string.Empty;
            }
        }

        private string MontarInformacoesAdicionais(string informacoesComplementares, string nfeHtml)
        {
            var list = new Dictionary<string, string>();
            list.Add("[ds_additional_information]", informacoesComplementares);
            //QR Code: não é impresso. A NT 2026.010 prevê NT futura com as regras de formação do QR Code do modelo 55
            //(danfeNFe.QrCode já está mapeado para uso futuro)
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        private string MontarCreditos(DanfeNFe danfeNFe, string nfeHtml)
        {
            var list = new Dictionary<string, string>();
            list.Add("[credits]", danfeNFe.Creditos);
            return LerTemplateEsubstituirTags(nfeHtml, list);
        }

        #region Paginação

        //Alturas em milímetros, medidas na renderização A4 do leiaute (NT 2026.010). A página inicial varia conforme os
        //quadros presentes (fatura, transportador, ISSQN, linhas de totais) e o espaço restante é dado à tabela de itens.
        private const double AlturaTituloQuadroMm = 4.2;
        private const double AlturaLinhaTotalMm = 7.4;
        private const double AlturaQuadroTransportadorMm = 29.5;
        private const double AlturaQuadroIssqnMm = 11.5;
        private const double AlturaCabecalhoTabelaItensMm = 6.5;
        private const double AlturaBaseCaixaItensMm = 64;
        private const double AlturaQuadrosBaseMm = 49.6;
        private const double MargemSegurancaMm = 4;
        private const double AlturaItensPaginaSubsequenteMm = 165;
        private const double AlturaLinhaTextoMm = 2.04;
        private const double AlturaPaddingLinhaItemMm = 1.06;
        private const double AlturaLinhaRotuloValorMm = 2.25;

        private const double AlturaReservaFiscoMm = 24;
        private const double AlturaReservaFiscoMinimaMm = 9;

        /// <summary>
        ///     Medidas (mm) da primeira página, calculadas conforme os quadros presentes
        /// </summary>
        private sealed class LayoutPrimeiraPagina
        {
            public LayoutPrimeiraPagina(double alturaCaixaItensMm, double alturaReservaFiscoMm)
            {
                AlturaCaixaItensMm = alturaCaixaItensMm;
                AlturaReservaFiscoMm = alturaReservaFiscoMm;
            }

            /// <summary>
            ///     Altura da caixa da tabela de itens: o que sobra da página depois dos quadros presentes
            /// </summary>
            public double AlturaCaixaItensMm { get; }

            /// <summary>
            ///     Altura do quadro RESERVADO AO FISCO e do campo de informações complementares. Encolhe quando os quadros
            ///     presentes não deixam espaço para a tabela de itens, para que a página inicial caiba em uma folha A4
            /// </summary>
            public double AlturaReservaFiscoMm { get; }
        }

        //Altura (mm) que fica acima da caixa de itens na primeira folha (canhoto, cabeçalho e quadros), medida no layout
        //de referência: cerca de 109 mm com poucos quadros e 121 mm com todos (usado ao ampliar, para não estourar a folha).
        //Ao reduzir, o ganho também inclui o que fica abaixo dos itens: 146 foi calibrado para o quadro Dados adicionais
        //terminar perto da mesma posição da escala 1 (diferença de até ~4 mm nos casos testados)
        private const double AlturaAcimaItensEscalaReduzidaMm = 146;
        private const double AlturaAcimaItensEscalaAmpliadaMm = 121;

        /// <summary>
        ///     Espaço (mm) que a escala libera (positivo) ou consome (negativo) na caixa de itens da primeira folha
        /// </summary>
        private double AjusteAlturaItensPorEscalaMm =>
                _escalaFonte < 1.0
                        ? (1.0 - _escalaFonte) * AlturaAcimaItensEscalaReduzidaMm
                        : (1.0 - _escalaFonte) * AlturaAcimaItensEscalaAmpliadaMm;

        private LayoutPrimeiraPagina CalcularLayoutPrimeiraPagina(DanfeNFe danfeNfe, FormatoColunasItens formato)
        {
            var quadros = new QuadrosTotais(danfeNfe.Imposto);
            var usado = AlturaTituloQuadroMm + quadros.LinhasProdutos * AlturaLinhaTotalMm;
            usado += AlturaTituloQuadroMm + quadros.LinhasIcmsIpi * AlturaLinhaTotalMm;
            if (quadros.LinhasIbsCbsIs > 0) usado += AlturaTituloQuadroMm + quadros.LinhasIbsCbsIs * AlturaLinhaTotalMm;
            if (PossuiFatura(danfeNfe))
                usado += AlturaTituloQuadroMm + Math.Ceiling(danfeNfe.Faturas.Count / 3.0) * AlturaLinhaTotalMm;
            if (PossuiTransportador(danfeNfe)) usado += AlturaQuadroTransportadorMm;
            if (PossuiIssqn(danfeNfe)) usado += AlturaQuadroIssqnMm;

            var altura = AlturaBaseCaixaItensMm - (usado - AlturaQuadrosBaseMm) - MargemSegurancaMm +
                         AjusteAlturaItensPorEscalaMm;

            //O quadro Reservado ao Fisco encolhe para dar espaço aos itens: o necessário para que todos os itens caibam na
            //primeira folha ou, quando não for possível, para que pelo menos o primeiro item comece nela
            var folga = AlturaReservaFiscoMm - AlturaReservaFiscoMinimaMm;
            var alturas = danfeNfe.Produtos.Select(p => EstimarAlturaLinhaProdutoMm(p, formato)).ToList();
            var necessariaTodos = AlturaCabecalhoTabelaItensMm + alturas.Sum();
            var necessariaPrimeiro = AlturaCabecalhoTabelaItensMm + (alturas.Count > 0 ? alturas[0] : 0);
            var necessaria = necessariaTodos - altura <= folga ? necessariaTodos : necessariaPrimeiro;

            var minimo = Math.Max(0, AlturaCabecalhoTabelaItensMm - altura);
            var reducao = Math.Max(minimo, Math.Min(folga, Math.Max(0, necessaria - altura)));
            return new LayoutPrimeiraPagina(altura + reducao, Math.Max(AlturaReservaFiscoMinimaMm, AlturaReservaFiscoMm - reducao));
        }

        /// <summary>
        ///     Estima a altura (mm) da linha do produto na tabela de itens
        /// </summary>
        private double EstimarAlturaLinhaProdutoMm(Produto produto, FormatoColunasItens formato)
        {
            var tamanhoDescricao = Math.Min(120, $"{produto.Codigo} - {produto.Descricao}".Length);
            var linhasDescricao = (int) Math.Ceiling(tamanhoDescricao * _escalaFonte / 38.0);
            var linhasInfAdic = string.IsNullOrWhiteSpace(produto.InfAdic)
                    ? 0
                    : (int) Math.Ceiling(Math.Min(150, produto.InfAdic.Length) * _escalaFonte / 45.0);
            var linhasTextoItem = linhasDescricao + linhasInfAdic + 1; //+1: NCM / cClassTrib

            var linhasBases = 3 + (produto.BaseCalculoIbsCbs.HasValue ? 1 : 0); //ICMS, IS e IPI sempre + IBS/CBS
            var linhasAliquotas = formato.AliquotasEmpilhadas ? 6 : 3;
            var linhasValores = formato.ValoresEmpilhados ? 6 : 3;
            //As colunas de rótulo/valor (rtc-lin) têm line-height de 1,25em em 5 pt (~2,25 mm por linha)
            var alturaTexto = linhasTextoItem * AlturaLinhaTextoMm * _escalaFonte;
            var alturaColunas = Math.Max(linhasBases, Math.Max(linhasAliquotas, linhasValores)) *
                                AlturaLinhaRotuloValorMm * _escalaFonte;
            return Math.Max(alturaTexto, alturaColunas) + AlturaPaddingLinhaItemMm * _escalaFonte;
        }

        /// <summary>
        ///     Distribui os produtos nas páginas conforme a altura estimada de cada linha. A primeira página pode ficar sem
        ///     itens quando os quadros presentes ocupam todo o espaço
        /// </summary>
        private List<List<Produto>> DividirProdutosEmPaginas(DanfeNFe danfeNfe, double alturaCaixaPrimeiraPaginaMm,
                FormatoColunasItens formato)
        {
            var paginas = new List<List<Produto>> {new List<Produto>()};
            var limite = alturaCaixaPrimeiraPaginaMm - AlturaCabecalhoTabelaItensMm;
            var usado = 0.0;
            foreach (var produto in danfeNfe.Produtos)
            {
                var altura = EstimarAlturaLinhaProdutoMm(produto, formato);
                if (usado + altura > limite && (paginas.Count == 1 || paginas[paginas.Count - 1].Count > 0))
                {
                    paginas.Add(new List<Produto>());
                    limite = AlturaItensPaginaSubsequenteMm;
                    usado = 0;
                }

                paginas[paginas.Count - 1].Add(produto);
                usado += altura;
            }

            return paginas;
        }

        private const double AlturaRotuloInfComplMm = 4.5;
        private const int CaracteresPorLinhaInfComplPrimeiraPagina = 125;
        private const int CaracteresPorLinhaInfComplPaginaCheia = 190;

        /// <summary>
        ///     Separa o texto em duas partes: a que cabe em <paramref name="maxLinhas" /> linhas (estimadas pela quebra por
        ///     palavras) e o restante
        /// </summary>
        private static void DividirTextoPorLinhas(string texto, int maxLinhas, int caracteresPorLinha, out string parte,
                out string resto)
        {
            parte = texto ?? string.Empty;
            resto = string.Empty;
            if (string.IsNullOrWhiteSpace(texto)) return;

            var linhas = 1;
            var coluna = 0;
            var consumido = 0;
            foreach (System.Text.RegularExpressions.Match palavra in System.Text.RegularExpressions.Regex.Matches(texto,
                             @"\S+\s*"))
            {
                var tamanho = palavra.Value.TrimEnd().Length;
                var linhasPalavra = linhas;
                var colunaPalavra = coluna;
                if (colunaPalavra > 0 && colunaPalavra + tamanho > caracteresPorLinha)
                {
                    linhasPalavra++;
                    colunaPalavra = 0;
                }

                linhasPalavra += (tamanho - 1) / caracteresPorLinha;
                colunaPalavra = (colunaPalavra + palavra.Value.Length) % caracteresPorLinha;
                if (linhasPalavra > maxLinhas) break;
                linhas = linhasPalavra;
                coluna = colunaPalavra;
                consumido = palavra.Index + palavra.Length;
            }

            if (consumido >= texto.Length) return;
            parte = texto.Substring(0, consumido).TrimEnd();
            resto = texto.Substring(consumido).TrimStart();
        }

        /// <summary>
        ///     Distribui o restante das informações complementares nas folhas seguintes: na última folha de itens, se houver
        ///     espaço, e em folhas adicionais (acrescentadas a <paramref name="paginas" />) para o que sobrar.
        ///     Retorna o texto de continuação de cada página (null quando não houver)
        /// </summary>
        private List<string> DistribuirContinuacaoInfComplementares(List<List<Produto>> paginas, string restante,
                FormatoColunasItens formato)
        {
            var continuacoes = paginas.Select(p => (string) null).ToList();
            if (string.IsNullOrWhiteSpace(restante)) return continuacoes;

            const double alturaTituloEQuadro = AlturaTituloQuadroMm + AlturaRotuloInfComplMm + 1;
            if (paginas.Count > 1)
            {
                var usado = paginas[paginas.Count - 1].Sum(p => EstimarAlturaLinhaProdutoMm(p, formato));
                var linhasDisponiveis = (int) Math.Floor(
                        (AlturaItensPaginaSubsequenteMm - MargemSegurancaMm - usado - alturaTituloEQuadro) / (AlturaLinhaTextoMm * _escalaFonte));
                if (linhasDisponiveis >= 3)
                {
                    DividirTextoPorLinhas(restante, linhasDisponiveis,
                            (int) Math.Floor(CaracteresPorLinhaInfComplPaginaCheia / _escalaFonte), out var parte,
                            out restante);
                    continuacoes[continuacoes.Count - 1] = parte;
                }
            }

            var linhasPaginaCheia = (int) Math.Floor(
                    (AlturaItensPaginaSubsequenteMm - MargemSegurancaMm - alturaTituloEQuadro) / (AlturaLinhaTextoMm * _escalaFonte));
            while (!string.IsNullOrWhiteSpace(restante))
            {
                DividirTextoPorLinhas(restante, linhasPaginaCheia,
                        (int) Math.Floor(CaracteresPorLinhaInfComplPaginaCheia / _escalaFonte), out var parte,
                        out restante);
                paginas.Add(new List<Produto>());
                continuacoes.Add(parte);
            }

            return continuacoes;
        }

        private string MontarContinuacaoInfComplementares(string texto)
        {
            return "<p class=\"area-name\">Dados adicionais</p>"
                   + "<table cellpadding=\"0\" cellspacing=\"0\" class=\"boxDadosAdicionais border-table\"><tbody><tr>"
                   + "<td class=\"field infoComplementar\"><span class=\"nf-label\">INFORMAÇÕES COMPLEMENTARES (CONTINUAÇÃO)</span>"
                   + $"<span>{texto}</span></td></tr></tbody></table>";
        }

        #endregion

        /// <summary>
        /// </summary>
        /// <param name="danfeNfe"></param>
        /// <returns></returns>
        private string MontarDanfe(DanfeNFe danfeNfe)
        {
            var sbHtmlPage = new StringBuilder();
            var formato = CalcularFormatoColunasItens(danfeNfe, _escalaFonte);
            var layout = CalcularLayoutPrimeiraPagina(danfeNfe, formato);
            var paginas = DividirProdutosEmPaginas(danfeNfe, layout.AlturaCaixaItensMm, formato);

            //Informações complementares: o que não couber no quadro da primeira folha continua nas folhas seguintes (MOC 7.0 Anexo II, itens 3.1.8 e 3.5)
            var linhasPrimeiraPagina = Math.Max(1,
                    (int) Math.Floor((layout.AlturaReservaFiscoMm - AlturaRotuloInfComplMm - 0.5) / (AlturaLinhaTextoMm * _escalaFonte)));
            DividirTextoPorLinhas(MontarTextoInformacoesComplementares(danfeNfe.Inf), linhasPrimeiraPagina,
                    (int) Math.Floor(CaracteresPorLinhaInfComplPrimeiraPagina / _escalaFonte),
                    out var infComplPrimeiraPagina, out var infComplRestante);
            var continuacoes = DistribuirContinuacaoInfComplementares(paginas, infComplRestante, formato);

            var qtdMaximaPaginas = paginas.Count;
            var primeiraPagina = MontarPaginaInicial(paginas[0], "1", qtdMaximaPaginas.ToString(), layout, formato,
                    infComplPrimeiraPagina);
            primeiraPagina = MontarMarcaDagua(danfeNfe, primeiraPagina);
            if (qtdMaximaPaginas == 1)
            {
                var html2 = FinalizarProcesso(primeiraPagina);
                return html2;
            }

            //Proximas páginas
            for (var indicePagina = 1; indicePagina < qtdMaximaPaginas; indicePagina++)
            {
                var proximaPaginaHtml = MontarPaginaSubsequente(paginas[indicePagina], (indicePagina + 1).ToString(),
                        qtdMaximaPaginas.ToString(), continuacoes[indicePagina], formato);
                proximaPaginaHtml = MontarMarcaDagua(danfeNfe, proximaPaginaHtml);
                //Adiciona a primeira pagina a 2ª pagina
                if (indicePagina == 1)
                {
                    var primeiraEsegundaPagina = AdicionarProximaPagina(primeiraPagina, proximaPaginaHtml);
                    sbHtmlPage.Append(primeiraEsegundaPagina);
                }
                else
                {
                    //Adicionar proximas paginas
                    var paginaAnterior = sbHtmlPage.ToString();
                    var paginaSubseQuente = AdicionarProximaPagina(paginaAnterior, proximaPaginaHtml);
                    sbHtmlPage.Clear();
                    sbHtmlPage.Append(paginaSubseQuente);
                }
            }

            var html3 = FinalizarProcesso(sbHtmlPage.ToString());
            return html3;
        }

        /// <summary>
        ///     Valor numérico do CSS multiplicado pela escala (até 2 casas)
        /// </summary>
        private string Escalar(string valor)
        {
            return (double.Parse(valor, System.Globalization.CultureInfo.InvariantCulture) * _escalaFonte)
                    .ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        ///     Multiplica pela escala as alturas fixas em mm do template (height, min-height e line-height), para que os
        ///     quadros acompanhem a fonte. Roda sobre o template, antes das tags serem preenchidas, e por isso não altera as
        ///     alturas calculadas pela paginação
        /// </summary>
        private string AplicarEscalaAlturas(string template)
        {
            if (Math.Abs(_escalaFonte - 1.0) < 0.0001) return template;
            //Código de barras: a altura é fixa em px no <img> (única altura em px que acompanha a escala)
            template = template.Replace("height: 40px", "height: " + Escalar("40") + "px");
            return System.Text.RegularExpressions.Regex.Replace(template,
                    @"((?:min-|max-)?height|line-height)(\s*:\s*)(\d+(?:\.\d+)?)mm",
                    m => m.Groups[1].Value + m.Groups[2].Value + Escalar(m.Groups[3].Value) + "mm");
        }

        /// <summary>
        ///     Multiplica cada font-size (pt ou px) do HTML, inclusive a variável --rtc-fs, pela escala
        /// </summary>
        private string AplicarEscalaFonte(string html)
        {
            if (Math.Abs(_escalaFonte - 1.0) < 0.0001) return html;
            return System.Text.RegularExpressions.Regex.Replace(html,
                    @"(font-size|--rtc-fs)(\s*:\s*)(\d+(?:\.\d+)?)(pt|px)",
                    m => m.Groups[1].Value + m.Groups[2].Value + Escalar(m.Groups[3].Value) + m.Groups[4].Value);
        }

        /// <summary>
        ///     Finalizar processamento
        /// </summary>
        /// <param name="entidade"></param>
        /// <param name="htmlPage"></param>
        /// <returns></returns>
        private string FinalizarProcesso(string htmlPage)
        {
            var html1 = RemoveTag("[next-page]", htmlPage);
            return AplicarEscalaFonte(html1);
        }

        /// <summary>
        ///     Remove tags [nome_tag]
        /// </summary>
        /// <param name="tag"></param>
        /// <param name="htmlPage"></param>
        /// <returns></returns>
        private string RemoveTag(string tag, string htmlPage)
        {
            var dicTag = new Dictionary<string, string>();
            dicTag.Add(tag, "");
            return LerTemplateEsubstituirTags(htmlPage, dicTag);
        }

        /// <summary>
        ///     Adiciona pagina à principal
        ///     <para>Une a pagina inicial às proximas paginas</para>
        /// </summary>
        /// <param name="paginaAnterior">Pagina anterior</param>
        /// <param name="paginaProxima">Pagina proxima</param>
        /// <returns></returns>
        private string AdicionarProximaPagina(string paginaAnterior, string paginaProxima)
        {
            var replaceTag = new Dictionary<string, string>();
            replaceTag.Add("[next-page]", paginaProxima);
            return LerTemplateEsubstituirTags(paginaAnterior, replaceTag);
        }

        private string MontarMarcaDagua(DanfeNFe danfeNFe, string nfeHtml)
        {
            var list = new Dictionary<string, string>();
            string img;
            if (danfeNFe.Producao)
                switch (danfeNFe.Status)
                {
                    case  Status.Autorizada:
                        img = "";
                        break;
                    case Status.Cancelada:
                        img = $"<img class=\"imgCanceled\" src=\"{ImagemNfeCancelada()}\" alt=\"\" />";
                        break;
                    case Status.NaoAuotorizada:
                        img = $"<img class=\"imgCanceled\" src=\"{ImagemNfeHomologacao()}\" alt=\"\" />";
                        break;
                    case Status.EsperandoAutorizacao:
                        img = "";
                        break;
                    case Status.Negada:
                        img = "";
                        break;
                    case Status.Recusada:
                        img = "";
                        break;
                    default:
                        img = "";
                        break;
                }
            else
                img = $"<img class=\"imgNull\" src=\"{ImagemNfeHomologacao()}\" alt=\"\" />";
            list.Add("[marca_dagua]", img);
            var result = Substituir(nfeHtml, list);
            return result;
        }

        /// <summary>
        ///     Montar pagina inicial do relatorio
        /// </summary>
        /// <param name="produtos">Lista de produtos</param>
        /// <param name="paginaAtual">Pagina atual</param>
        /// <param name="qtdPaginasTotal">Quantidade total de paginas</param>
        /// <returns></returns>
        private string MontarPaginaInicial(List<Produto> produtos, string paginaAtual, string qtdPaginasTotal,
                LayoutPrimeiraPagina layout, FormatoColunasItens formato, string informacoesComplementares)
        {
            var htmlPagina = AplicarEscalaAlturas(Resource.danfe_model_55_nfe_page_one)
                    .Replace("[nu_altura_itens]", Milimetros(layout.AlturaCaixaItensMm))
                    .Replace("[nu_altura_reserva_fisco]", Milimetros(layout.AlturaReservaFiscoMm))
                    .Replace("[nu_altura_info_compl]", Milimetros(layout.AlturaReservaFiscoMm - AlturaRotuloInfComplMm));
            var str1 = MontarCanhotoRecibo(_danfe, htmlPagina);
            var str2 = MontarCabecalho(_danfe, str1, paginaAtual, qtdPaginasTotal);
            var str3 = MontarDestinatarioEmitente(_danfe, str2);
            var str4 = MontarFaturas(_danfe, str3);
            var str5 = MontarImposto(_danfe, str4);
            var str6 = MontarTransportadora(_danfe, str5);
            var str7 = MontarInformacoesAdicionais(informacoesComplementares, str6);
            var str8 = MontarCreditos(_danfe, str7);
            var sbProdutoPagina1 = new StringBuilder();
            foreach (var item in produtos)
                sbProdutoPagina1.Append(MontarLinhaTabelaProduto(item, formato));
            var str9 = MontarProduto(sbProdutoPagina1.ToString(), str8);
            return RemoverBlocosFacultativos(_danfe, str9);
        }

        /// <summary>
        ///     Montar paginas subsequentes à primeira página do relatório
        /// </summary>
        /// <param name="produtos"></param>
        /// <param name="paginaAtual"></param>
        /// <param name="qtdPaginasTotal"></param>
        /// <returns></returns>
        private string MontarPaginaSubsequente(List<Produto> produtos, string paginaAtual, string qtdPaginasTotal,
                string continuacaoInfComplementares, FormatoColunasItens formato)
        {
            var possuiContinuacao = !string.IsNullOrWhiteSpace(continuacaoInfComplementares);
            if (!produtos.Any() && !possuiContinuacao) return "";
            var htmlPagina = RemoverBloco(AplicarEscalaAlturas(Resource.danfe_model_55_nfe_page_next), "itens", !produtos.Any())
                    .Replace("[ds_additional_information_continuation]", possuiContinuacao
                            ? MontarContinuacaoInfComplementares(continuacaoInfComplementares)
                            : string.Empty);
            var strNext2 = MontarCabecalho(_danfe, htmlPagina, paginaAtual, qtdPaginasTotal);
            var strNext3 = MontarDestinatarioEmitente(_danfe, strNext2);
            var strNext8 = MontarCreditos(_danfe, strNext3);
            var sbProdutoPagina1 = new StringBuilder();
            foreach (var item in produtos)
                sbProdutoPagina1.Append(MontarLinhaTabelaProduto(item, formato));
            var str9 = MontarProduto(sbProdutoPagina1.ToString(), strNext8);
            return str9;
        }

        /// <summary>
        ///     Remove os quadros facultativos (NT 2026.010 item 4.4) quando não há informação no XML a apresentar.
        ///     Os marcadores <!--[ini_xxx]--> e <!--[fim_xxx]--> do template são sempre removidos
        /// </summary>
        private string RemoverBlocosFacultativos(DanfeNFe danfeNFe, string html)
        {
            html = RemoverBloco(html, "fatura", !PossuiFatura(danfeNFe));
            html = RemoverBloco(html, "transporte", !PossuiTransportador(danfeNFe));
            html = RemoverBloco(html, "issqn", !PossuiIssqn(danfeNFe));
            return html;
        }

        private static bool PossuiFatura(DanfeNFe danfeNFe)
        {
            return danfeNFe.Faturas != null && danfeNFe.Faturas.Count > 0;
        }

        private static bool PossuiTransportador(DanfeNFe danfeNFe)
        {
            return danfeNFe.Transportadora != null || (danfeNFe.Volumes != null && danfeNFe.Volumes.Count > 0);
        }

        private static bool PossuiIssqn(DanfeNFe danfeNFe)
        {
            return danfeNFe.ISsqn != null;
        }

        private string RemoverBloco(string html, string nome, bool remover)
        {
            var inicio = $"<!--[ini_{nome}]-->";
            var fim = $"<!--[fim_{nome}]-->";
            var indiceInicio = html.IndexOf(inicio, StringComparison.Ordinal);
            var indiceFim = html.IndexOf(fim, StringComparison.Ordinal);
            if (indiceInicio < 0 || indiceFim < indiceInicio) return html;
            if (remover) return html.Remove(indiceInicio, indiceFim + fim.Length - indiceInicio);
            return html.Remove(indiceFim, fim.Length).Remove(indiceInicio, inicio.Length);
        }

        private string MontarProduto(string linhasTabelaProduto, string nfeHtml)
        {
            var linhasTabela = new Dictionary<string, string>();
            linhasTabela.Add("[itens_products]", linhasTabelaProduto);
            return LerTemplateEsubstituirTags(nfeHtml, linhasTabela);
        }

        /// <summary>
        ///     Retorna uma string contendo a linha de uma tabela
        /// </summary>
        /// <param name="produto"></param>
        /// <returns></returns>
        private string MontarLinhaTabelaProduto(Produto produto, FormatoColunasItens formato)
        {
            var descricao = WebUtility.HtmlEncode($"{produto.Codigo} - {produto.Descricao}".Truncar(120));
            var infAdic = string.IsNullOrWhiteSpace(produto.InfAdic)
                    ? string.Empty
                    : $"<span class=\"rtc-inf\">{WebUtility.HtmlEncode(produto.InfAdic.Truncar(150))}</span>";
            var classificacao = $"[NCM {produto.Ncm}]";
            if (!string.IsNullOrWhiteSpace(produto.CClassTrib))
                classificacao += $" [cClassTrib {produto.CClassTrib}]";

            var sb = new StringBuilder();
            sb.Append("<tr>");
            sb.Append($"<td>{descricao}{infAdic}<span class=\"rtc-inf\">{WebUtility.HtmlEncode(classificacao)}</span></td>");
            sb.Append(
                    $"<td>{MontarLinhaRotuloValor("CST", produto.Origem)}{MontarLinhaRotuloValor("CFOP", produto.Cfop)}</td>");
            sb.Append(
                    $"<td>{MontarLinhaRotuloValor(null, produto.Quantidade.FormatarNumeroQuantidadeDanfe())}{MontarLinhaRotuloValor(null, produto.Unidade)}</td>");
            sb.Append($"<td style=\"text-align: right; font-size: 5pt\">{produto.ValorUnitario.FormatarNumeroDanfe()}</td>");
            sb.Append($"<td style=\"text-align: right; font-size: 5pt\">{produto.ValorTotal.FormatarNumeroDanfe()}</td>");

            //Bases de cálculo
            sb.Append($"<td{formato.EstiloBases}>");
            sb.Append(MontarLinhaRotuloValor("ICMS", produto.PossuiIcms ? produto.BaseCalculo.FormatarNumeroDanfe() : null, true));
            sb.Append(MontarLinhaRotuloValor("IBS / CBS", produto.BaseCalculoIbsCbs?.FormatarNumeroDanfe()));
            sb.Append(MontarLinhaRotuloValor("IS", produto.BaseCalculoIs?.FormatarNumeroDanfe(), true));
            sb.Append(MontarLinhaRotuloValor("IPI", produto.BaseCalculoIpi?.FormatarNumeroDanfe(), true));
            sb.Append("</td>");

            //Alíquotas
            sb.Append($"<td{formato.EstiloAliquotas}>");
            sb.Append(MontarPar(formato.AliquotasEmpilhadas, "ICMS", produto.PossuiIcms ? Percentual(produto.PIcms) : null, "CBS", Percentual(produto.PCbs), true));
            sb.Append(MontarPar(formato.AliquotasEmpilhadas, "IBS UF", Percentual(produto.PIbsUf), "IPI", Percentual(produto.PIpi), false, true));
            sb.Append(MontarPar(formato.AliquotasEmpilhadas, "IBS MUN", Percentual(produto.PIbsMun), "IS", Percentual(produto.PIs), false, true));
            sb.Append("</td>");

            //Valores dos tributos
            sb.Append($"<td{formato.EstiloValores}>");
            sb.Append(MontarPar(formato.ValoresEmpilhados, "ICMS", produto.PossuiIcms ? produto.VIcms.FormatarNumeroDanfe() : null, "CBS",
                    produto.VCbs?.FormatarNumeroDanfe(), true));
            sb.Append(MontarPar(formato.ValoresEmpilhados, "IBS UF", produto.VIbsUf?.FormatarNumeroDanfe(), "IPI",
                    produto.ValorIpi?.FormatarNumeroDanfe(), false, true));
            sb.Append(MontarPar(formato.ValoresEmpilhados, "IBS MUN", produto.VIbsMun?.FormatarNumeroDanfe(), "IS",
                    produto.VIs?.FormatarNumeroDanfe(), false, true));
            sb.Append("</td>");
            sb.Append("</tr>");
            return sb.ToString();
        }

        //Formato uniforme por coluna da tabela de itens: definido uma vez para todos os produtos da nota (todas as linhas
        //de uma mesma coluna usam o mesmo tamanho de fonte e o mesmo formato)
        private const double FonteMinimaColunaItensPt = 4;

        /// <summary>
        ///     Como as colunas de bases, alíquotas e valores dos tributos da tabela de itens são impressas
        /// </summary>
        private sealed class FormatoColunasItens
        {
            public FormatoColunasItens(bool aliquotasEmpilhadas, bool valoresEmpilhados, string estiloBases,
                    string estiloAliquotas, string estiloValores)
            {
                AliquotasEmpilhadas = aliquotasEmpilhadas;
                ValoresEmpilhados = valoresEmpilhados;
                EstiloBases = estiloBases;
                EstiloAliquotas = estiloAliquotas;
                EstiloValores = estiloValores;
            }

            /// <summary>
            ///     Cada par "ROTULO valor" das alíquotas ocupa uma linha (em vez de dois pares lado a lado)
            /// </summary>
            public bool AliquotasEmpilhadas { get; }

            /// <summary>
            ///     Cada par "ROTULO valor" dos valores dos tributos ocupa uma linha
            /// </summary>
            public bool ValoresEmpilhados { get; }

            public string EstiloBases { get; }
            public string EstiloAliquotas { get; }
            public string EstiloValores { get; }
        }

        /// <summary>
        ///     Define, olhando todos os produtos, como as colunas de bases, alíquotas e valores dos tributos são impressas.
        ///     Quando os pares "ROTULO valor" lado a lado não cabem na coluna, cada par passa a ocupar uma linha (empilhado);
        ///     só se ainda assim não couber a fonte é reduzida (mínimo de <see cref="FonteMinimaColunaItensPt" /> pt)
        /// </summary>
        private static FormatoColunasItens CalcularFormatoColunasItens(DanfeNFe danfeNfe, double escalaFonte = 1.0)
        {
            int Maior(int acrescimo, Func<Produto, decimal?[]> campos) => danfeNfe.Produtos
                    .SelectMany(campos).Where(v => v.HasValue)
                    .Select(v => v.Value.FormatarNumeroDanfe().Length + acrescimo).DefaultIfEmpty(0).Max();

            var bases = Maior(0, p => new[] {p.BaseCalculo, p.BaseCalculoIbsCbs, p.BaseCalculoIs, p.BaseCalculoIpi});
            var aliquotas = Maior(1, p => new[] {p.PIcms, p.PCbs, p.PIbsUf, p.PIpi, p.PIbsMun, p.PIs});
            var valores = Maior(0, p => new[] {p.VIcms, p.VCbs, p.VIbsUf, p.ValorIpi, p.VIbsMun, p.VIs});

            //Com a fonte ampliada ou reduzida cabem menos ou mais caracteres na coluna
            int Capacidade(int caracteres) => (int) Math.Floor(caracteres / escalaFonte);

            var aliquotasEmpilhadas = aliquotas > Capacidade(CapacidadeAliquotasLadoALado);
            var valoresEmpilhados = valores > Capacidade(CapacidadeValoresLadoALado);
            return new FormatoColunasItens(aliquotasEmpilhadas, valoresEmpilhados,
                    EstiloFonteColuna(bases, Capacidade(CapacidadeBases)),
                    EstiloFonteColuna(aliquotas,
                            Capacidade(aliquotasEmpilhadas ? CapacidadeAliquotasEmpilhadas : CapacidadeAliquotasLadoALado)),
                    EstiloFonteColuna(valores,
                            Capacidade(valoresEmpilhados ? CapacidadeValoresEmpilhados : CapacidadeValoresLadoALado)));
        }

        //Quantidade de caracteres do maior valor que cabe na coluna com a fonte padrão (5 pt)
        private const int CapacidadeBases = 20;
        private const int CapacidadeAliquotasLadoALado = 6;
        private const int CapacidadeAliquotasEmpilhadas = 12;
        private const int CapacidadeValoresLadoALado = 13;
        private const int CapacidadeValoresEmpilhados = 22;

        /// <summary>
        ///     Atributo style com a variável CSS --rtc-fs (fonte da coluna) quando o maior valor não cabe com a fonte padrão
        /// </summary>
        private static string EstiloFonteColuna(int maiorTexto, int capacidadeCaracteres)
        {
            if (maiorTexto <= capacidadeCaracteres) return string.Empty;
            var fonte = Math.Max(FonteMinimaColunaItensPt, Math.Floor(5.0 * capacidadeCaracteres / maiorTexto * 10) / 10);
            return $" style=\"--rtc-fs: {fonte.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}pt\"";
        }

        /// <summary>
        ///     Dois pares "ROTULO valor" lado a lado, ou um embaixo do outro quando <paramref name="empilhado" />
        /// </summary>
        private static string MontarPar(bool empilhado, string rotuloEsquerda, string valorEsquerda, string rotuloDireita,
                string valorDireita, bool exibirSempreEsquerda = false, bool exibirSempreDireita = false)
        {
            if (!empilhado)
                return MontarParRotuloValor(rotuloEsquerda, valorEsquerda, rotuloDireita, valorDireita, exibirSempreEsquerda,
                        exibirSempreDireita);
            return MontarLinhaRotuloValor(rotuloEsquerda, valorEsquerda, exibirSempreEsquerda) +
                   MontarLinhaRotuloValor(rotuloDireita, valorDireita, exibirSempreDireita);
        }

        private static string Percentual(decimal? valor)
        {
            return valor.HasValue ? $"{valor.Value.FormatarNumeroDanfe()}%" : null;
        }

        /// <summary>
        ///     Linha "ROTULO ........ valor" de uma célula da tabela de produtos. Vazio quando não há valor
        /// </summary>
        private static string MontarLinhaRotuloValor(string rotulo, string valor, bool exibirSempre = false)
        {
            if (string.IsNullOrEmpty(valor) && !exibirSempre) return string.Empty;
            return $"<div class=\"rtc-lin\"><span>{rotulo}</span><span>{valor}</span></div>";
        }

        /// <summary>
        ///     Linha com dois pares "ROTULO ... valor" lado a lado. Pares sem valor ficam em branco; vazio quando ambos não têm valor
        /// </summary>
        private static string MontarParRotuloValor(string rotuloEsquerda, string valorEsquerda, string rotuloDireita,
                string valorDireita, bool exibirSempreEsquerda = false, bool exibirSempreDireita = false)
        {
            if (string.IsNullOrEmpty(valorEsquerda) && string.IsNullOrEmpty(valorDireita) && !exibirSempreEsquerda &&
                !exibirSempreDireita) return string.Empty;
            var esquerda = string.IsNullOrEmpty(valorEsquerda) && !exibirSempreEsquerda
                    ? "<span></span>"
                    : $"<span><span>{rotuloEsquerda}</span><span>{valorEsquerda}</span></span>";
            var direita = string.IsNullOrEmpty(valorDireita) && !exibirSempreDireita
                    ? "<span></span>"
                    : $"<span><span>{rotuloDireita}</span><span>{valorDireita}</span></span>";
            return $"<div class=\"rtc-par\">{esquerda}{direita}</div>";
        }


        /// <summary>
        ///     Realizar a leitura de arquivo e substitui tags
        /// </summary>
        /// <param name="nomeTemplate"></param>
        /// <param name="dictionaryReplace"></param>
        /// <returns></returns>
        private string LerTemplateEsubstituirTags(string nomeTemplate, Dictionary<string, string> dictionaryReplace)
        {
            if (dictionaryReplace == null) return string.Empty;
            return !dictionaryReplace.Any() ? string.Empty : Substituir(nomeTemplate, dictionaryReplace);
        }

        private string Substituir(string html, Dictionary<string, string> replacesList)
        {
            var sb = new StringBuilder(html);
            foreach (var kvp in replacesList) sb.Replace(kvp.Key, kvp.Value ?? string.Empty);
            return sb.ToString();
        }

        private string ImagemNfeCancelada()
        {
            return
                    "data:image/png;base64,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";
        }

        private string ImagemNfeHomologacao()
        {
            return
                    "data:image/png;base64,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";
        }

        /// <summary>
        ///     Logotipo NFe base 64
        /// </summary>
        /// <returns></returns>
        private string LogoNFeBase64()
        {
            return
                    "data:image/png;base64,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vfqcl3sC+HpUp/RBt09ez/LKsNE+E/ezP3OdeY/KfK628H/fRymfUKY8LzHWMX4yltGe14afUi/CGDf4jwAb074Qc233fx9zco/ymP/5fyLzKPX73f+zMp+rY/7PuR079H6SdS318Sl9g7+Iyzy2Vfgxu2cYtuT9OudhxnDiYue0NXud+DP3KI+Vg39r8SFtJ23KntnI/6Myn/MuyH5b1il9R9/OumKP0VhF3Eyv59f92fvBmnDCluqVYdSDuaT7N+fy0TcYz/fnRnn1MNpA34tMGxM/856Vufe1S2hpvUA9vvS/UkoppZRSSimllFJKXU07EREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREREZE75B+Hl45q2TuOnAAAAVNta0JU+s7K/gB/pYUAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAHic7dbhaYNgFIZRB3ERB3EQF3EQB3ERB7G8gQu3piH/ignngUObT/vrTWzOU5IkSZIkSZIkSZIkSZIkSZIkSR/RcRznvu9P5znLtXf3v7pP929d13Mcx3OapsfP7Bj9LPfUvXUWy7I8XscwDH++h3TvsmOVfbNhdq3N+z21f9U3v/6N7l+263tWOeuf5XqdffvG2b+6XtP9y3O+71//1+d5fto/1+z/fWXbeu7X79u2/frM9+e//b+v+h7X96v3QK7Vd/ucRdWfHddrkiRJkiRJkiRJ+vcGAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD4QD8K+ay4UtoqZgAAKhdta0JU+s7K/gB/1PAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAHic7X0ruOwo1vaSSCwSicQikUgkFhmJxCIjkVgkEhmJjYyMjI0smX9R+5zunp7p+dT/1Ihac+k+VXvXCbAu77suVObnfTaeANqzkS3G10Zgh6PDAnBdxQVrAN+FfsPzYh3ggQoQAbYKG9CeJMF33ZPZsYTB8c18c/zxQ28AlZvdQSvVcTO2vmxPFRTgeJ1A4SjpMPBhua8rP/cJEqDcVCykX40DrzeBuHNcndvez5heQmwxKfxDEfOV0g8PK9Rr2yjuRnlOIjj1lmRQQ8xfORbI0j5PBjAmbKs0uI9JbSv+7utukHfu20cXj3LFsPiNmeABPFGqg3EJD9EUCSuvl7KFSJN9DPqhrsFlobcdf3GPua5+foJbKS6jNWODiTYs1vq4xcDBgm0Onh0EdU+g+O+oOXBc+NP9PC8bDy8/vPy3uE7EOhKek03CmwVwKbYVIBX2xJwtHNUeMnDAJw+HdUtxYAK+tM1ft+Da5sAf1S+4mfs2/DQdPH4AhQu0Hjc3U+obgcfhTt3VQlHX4dbt8+unqJR1TeD3e4+O+zXIJS5Cpk7JigsYazoYCWubTsC8bYE52A/85wIqp3WBVcV8MqiG2SU70e8RgZurHbhdRuFh15IpzwuqUkUlSFdjME1nA8Y+u/gpL3RpaJNmmPXVCdG4WIY+ysocqBLLRcvF8uMpFZbUPA8s6Tb2czTF4cB/1jWbeuBi8D+kokof8OD2XBs8GU8cTSVPIyg35DbgOqcWPQmdqur904sHWUGj98KDSA22qwiQTKBzNpvOA02DWOrI+UJjWJ0mx5hKvRN0BGW7Lsr2EvyozwkzLhhqZSiUzz/UPD+dLTHpJHCdTwE9AP1/eBQaEowL/9r9CR9dPEp0wqG3VmebmmB8SSw85LiVfeBG8w5Ral3QbyVbUGHR/QGINv0YWBJZv8084ReqPxCoWW9oAIBGnhf8MDY34YGtHzZKRvGXR1vwhQV3dimazzc/LBzkQHeOCo0Gbk3gx6bdE23MBcprPj/16MlM2mrvD7MVPYDdD9old4NaiGl6RlR4BoEQ9IQkEYGva1D2OJtFt5Bt8vgJakFPmfHU1/regKueHD5+/pKG5dzg2IaRugbpQjn6teIJhgvWpAI4Va2rSxwOQ8N2tGpi6w9MC+jl50O8Au+Aea8FoQvnHo07pG0XagtQLtQFIJf44+9Ea/EVwup3/qFV/0XCwoAz9NyowZSRlZI4eOtVwIVKyvy5cxKPoxKJnlyEswgO6Mmfjis7Bn0HBHOtGEYQ4x1RKB5LSa3u96ZY3ZuExqgKuTELy/r+K0uP+qjoZFiMH107SsSjju9jCIh4JJ2nRNHXt94PEJ6iE1hgadceIOyo69EQQGzMj/tybrBtJIGoxl7XOc6E73pCR8+eoFE9FcZuZhDka4RE6vasZTsKPKj9+BZh0/w+LLXiop6basbva4cwQp9bcCj14iS/HQC6h8egkdv2zHD9NAxuyxnLcWCUWMaT+Qn6ds+19ugY2S549UhujPuNb3KfSr6AzzWs8cHg/0jgHHWpifHq64eXjwtm4KcWDO3X12HsGJWGiVtaFxk6PjzHTUBKoznzAv0CrOIk03FdFQGhAH09SIUWDGsE0P4zxsoYuuOv+emyunS/UZM9f4IBLAk3xscGtd+7/ezq53MNxD6Q46Iz+Lbv3tw2W6bRZ5WolwxSTI3Yjaqo+RGtPxe3KAyNJnfdLjdDI35CewiCXa/TCtfil1XUVwKyDDeZ0jF/amt+gmWUY0e7v3IWy8f5H9DjRNguGxI99MtLtNzu6wjFQN1X3cexTRID+zDlgJAD4/vt6OS8MM5cBtryeH+Q8652z3HfTlqiCz4jBMYNg4SM4EJFlwmZpSmVgromedhBfXTlP0L76gtZ7G0owldJcOGBybHygPELuHy9Mpcr6P3gXDK39iDt3imQbNw4t9Z0bBgFHMFAWi5CvYCj7xgElWXxhYuNg1JT3/SBxoNtPmSYSYHp/mz+9PInTg1hhmTEokczuSWNhrwjqyk/6LzPJAUBcx8c3wkDXzU9E7LtWRzHQlIjLWsicUdQLdBlEv4i52atwQjC4SXWqS3PkzMeN+rQ5MzIONRNOZkZgc+KGYosG6zo5F8qbjtIgsH6xkUWQsaxhh3WY2y/fvjO7rHnDcudW4OOL3Nhn2e4SRUXRQgy5Sx6A9Ix2hd0gRs6kmtMxtPnzsEGoc3tHMiZCA/lo4tHKeYc1HsSN8pv8MvFbmSo+KTot/DhlXtAcvVQmD4QxmvCd4xr172+oQsjuA9rWBdmeZES1kXH95rIQanNQsI5wnVNELDb3jRQPblfBNNskpDGZ1ePrtiH3U6VFNUjll9umYdH76RwA3ALLFqFHhL/VXWbNsiT98NWppvTsLjlMEVLkTcqfLf9GF2ve538NzVGXOnUtrv6elHYFaB6IeGCxwcJdRVIgD7u//OmdXCastr29VTZo7tvM1ApiPi0W+Be1Tbj1trz42AgLZpkJhLhKj22JcTAymZZkjy/XpKD2LdgXzadqN/IfGgduMzrBTPYoT6AhDIgGVC6EPpx/9c3BxXPjrML/dUO/CxOc75qu0aZPUK1ivxgC6jtgbOVQ6fy9gRpjlWSKQFS6ZCPQEzF3wbSroSL/4kdArfHp21iPDITRkiTUnGwshzDuUa9HuXj+PdYHLppjeSOsvVPbaxHQf3dELf00n06tioavssTdQzEZgXYOh1AyqtSSJkuA/LZ74qwNsLxvLHDNo5qkOUBp2PmR09wTy0NEPqtNh1IF9L9+tzKf0udyUrm21XAzuwWOrpKx4O+nYr9yXY8Z3qO44zoBPEg8f8IMUYqcW2ZLTuTDUnyjRQANw0/A94e4k/sKFlyDdlkZccKz8lGBsoXDeWZCdL60aX/lnLF2EiWEB/LwWHsx8fboeilPhjGEAAsoZW4rzP/ixtE7FoIi7lF8crGrgHScXHw7Ng3cBuBP7iDyIzeS6wGkPfFJQ7IpySBOw/ivD8e/VGschiNNrNwUAM3YLxhmYa46V49hAeE/clS57ZfF4b1mbMpbaOExz7ARDMjHsKjDLxfJw3nSf7CHcmtdQ/Ni0PByi1SjW4QZeOvhLOyz/Mfc3OVwO5Mz8w8yK0vE7XgG1IpfEx0XzG76fLBPHX1fUUKRMh6bMLxJBRI0xEOK+9OCB1fFTLsv3MHYwHbry3yckiRVi6gGbOliPQa/87U1o8ngJHvjJmFKH0L4G8Jsu06Xeisp9s2p0ZobHexhrxAjNJ6xns2ulBfmT8MAbYNResb0t0Y0GizovbfuaODw3ai5kurDC/7QukiTdL+smg7wNfx8foX5wTQsaFvv+spZ1ICbSDDJKw1vywglEWDePwoP6o6E7ZnwFXrtYUXRrw0npnqwCAJ6OAWCPO137nDRTSMgQYhlrNxPxBs5JgHkPVBrvUOiJ8WWXa07nM6bVIeqihHB/+wWt952kdxhCt3MBEpTnr79ufhdYhZ9C3FJpWnj+jAIqJZEAk9J0mG/c4dgzjwt+gYe7uZbYgbTC9+hLmPGYPCIf6Px/v/LuNC767g2NHMQT2onvjnvLFZmcsMfHoE9PA6ZokbI8Ksf29ouTJYaoH4x7xJfDHW2GkzE0EofPmndhBmMcUDE6XWDU5LgIiaTMDNqxraLp/r0+s/0nLZXcNxQlOgXiNvFvL+LmyAJQR6AuLigYsNr8T3WdLjfmmI5JSDUK4AiHEQHut1JjcohAUc+VU7QgKhkmwgekbreNeOBrOBootNm/fL8gssfFBmDFb11qD2a4KRJ5tOuvRizJQvoSRFTpW5qgpIA0HXad77UQs9gnUtHy9U5lFBRDmTo6jSZ9XsV+3w4CVZWu+uXICf2mHUpaTjNZBPrWpyqA/L0fGp+HUiOePWQth6cIPMrNZ2bKWtbD0LgxCPHhXJuFns6Md5nxXcvjV0A/2FptIRC9dtRYOBep4r/Kod700bsb6LPqhMv2vHPYtycgw0jQP57Oqn/BQvZ/0PmkXAchL+wH5QhhimbkLfW6CuXGdbFXuhq4eSZxqj41nbA3ZSn1cnG4aHCntGZbBtMe/eAYx7CwLdd74HA0z/1TuQHTeoJiSR5/54+mPa+MPQMJ8LgY6ebt32ifPtJhH62nXFQDVzQ+gUQ9WxbZzxHzhIGIPjZWbx77nGdAySzjxQSlr/9I6wQIOP75D5yNz/6B2huxY0nUt8ro8jYA4XfRdhn2sRUk7i/6Anl35JVSHCa/JXAYCBTIybWtf1RJgETkuVwaUF98yhVeMGDKOcz8T3/d07tJpnzBLvTH5hKF3lr94hQmp26CjRZvLH9R+jv7n0XLfzQuUFfZJBdUj3UqGkoBEGzgIA1Wfr95juGk0f7guoPDeHDE+LtzrI7cpb9202de129o7dxzszjua1Pcj87ncd6ad3jG4e6Puv//j6j5cEpKQzcEv+zk2ipLalg6ire/MuAHQLriKhA/NudJoaPxPg641kafGwYsxDNrPzPbDKRQmzGaAerR7VDoUsgKUb0a5PyAqynPUwuWj+dofLRxePkjsePbrv9U1WJaUT9vebyqqIcvynAMDkwjSdSBgNHThy5NnUBkvsjYDJeLrtQRz0OsoyDdoRZcAuqawB192fME48Z53r5IP4mSeIpsruzTaj6YclwcNHzDHW1rdtfe6hXmqubu3SvdNT/TAMQ3oBi8ftTFiGM/2cyFWD9oRNO14F4v5eFX5YY7C9joABYQEa6HYDR0gFdSLh5w0xivNrTtdL/VSCPyyI2edygz3u3I6GWH02Q0IQVzbbuwCQRt8XqFzuM5ZtezQhXTn/4but19xKNG7pFNgTNUrTc4R3gtxeDKpEn/doqA+CjfSMevaCu7aj3/04/5XgHFDrlF2Xep0X8PO6MbYbeKXifhcA/LVKOCNjviWBz74TrrdjRntk85cb3d8DHbq9bx33iEB3xTCJUXNQr+O5EppfFcyBziA/CDN5QjLEkHt8vv8FNbOnuId9yz54e3EoYb+y29GCYaE/BYCO0P5RkyXyp8xswaz2NPSCpM+CeG1XSdeGgEftr6ZD6BrS9OwxEuoSkgjbEmvXUdb9jDNpSmgb3CzH/4D64/qJGku6mlKI98XE8KIVxMLI9shPAWD6yOeFyrK7ho88IfONWxCeuE532fS2YcTc+LaiWoCOwHiJXFJ0dpoB0l5aSu3dYVwoAcoeyFqZUEWWj+v/7iAxipreowWhaI7g953seQYw91MAkEwhyHkOzVEDUA/MnhDtI1JA07EmNK9hnzkQAicyyQGexIvgtkkVrEXHOFjJ+Ely1cQKNKgTlip5nv1iH89/i8u80xovI4kNeLDd0dw7xjJSfhcAqosB9eIZ1uFPN8/tomjvk9WYVY7zXginawT0DbuapeOnKOS+oCyliJ8yGIf81ynPQwf3OijZkDuXHFEzPr3+NOEp+iWI+dRiNu4XQjgB/VygFB+zAHC19ZrJ7KtlPOq67VPpuRCQgtjs2ivTanPwxHCMhLgI3yU8Jhl0ezM/jKMIrHxOBilwNxFimdQCf+7j6T/UYaRp5EQTtVdsCH+SFgGhvfCIWJefAsBa2j47dfidKaRrbwMpI1fhyM1Tmm6uY1K9ePSUe1vAc1h2MaSsOTWJEV+sGqwwS+kY9cEYihG21Zk32j6eAFRwoTWHi7jZtKRsGjOlU/wi2J3qTO69iFiQ6oXnnatb4TVt9qH4Dgy6v1EAPSJ1ffaRxnDPmCp4jWL21Ym67uOX4yNpTSuz+UC7WiGQCf63z65+auDSWZTdrBUYkaG00iQePzWKlaBtBnTqdYhdIIcljkCO992FOg40aDjbg7iYobt0dewXM8A7+grOkU+kMUEvcou/BL6ZBQobxhHPUio1wMf7/8vsadwmaiMEWR4yOrokWggoYa1k5kDfPid6Cp4UBoTXTBCsr7Os2wIX64e2qb02WpDRwDh8YBvGNt0iAuWMWAEx31+AD3oFJxAN7kYtqfe70Y/7P7D6WF4C8gtBOj8xCKIHO9jMaC9LGJ5WQif1Bwz8dk9uEh8ZzwRGU/KCvMkM9QbGpOqw78zeUXs9a2g3mcAXTeWvwHdYUflw/Fx2782Tzk8v/7Yuxfba8bkK9I1OM7fNSEtS8MlsikuWIptxHQ/ylB6JXlfcBLNogbwxd3T5HuOgC2hABwKnrNEz8GUSHzb+TnyWkhe2wamLSTt57o/zPx8DOHRbBoNb6SGRC/qltSQsH86uTK23ZZYijwV6puUlSd6GQepr3MwXEVLkbCEzdfo44NqBeRPf6z8TX55Xxem9KYNBYkPS9en1T/khcnq/hGGipDVTsc1u1pejs4gRI8IUPP00M3mP3DYiqhWg0lL96tH034NDgYJRBOW/Jj64W4+8IwpCAEjNx73fe3ahZeAF12tPw9dUyWxxKI9VSAPwzbVojw8Mu92UOBC6LEB0sLX2yMPVgkzbe3AItBmV/B+JL9gqy0wijRRkX3kMH+9/n2ssNO4LR8yW/dFiRD4swc8ub2sSIv1EO4Z8N5ZbLhUctUTWQ+0XQZyfEeQjiWnH5uls//yvic+foUnWrNAW8gji894fRL9xvV0r3hhlRQmV8pZfqy0toJmDpgvasGOpHJuz6OeAXvi/pUz0EphxsTF+EesQQ5DfQ5P/lPieQ5M5oY4IZ06NEeTz/f/7GpP1SMgEOEIWa2jq56tKwY4jWqQtYPpWgW+nmU3LYSA5chgRFyQAE+7VuhQDWi28aPNraPIfCh8/Q5Mktwn7XpbxdMSP9785ZCiROBZQ3YVd2raao9d3WxKiAXdsGOnPO7WMZJXUbpfXhvRvzkur6I1k+QxIGqbehChE+q+Fr5+hSW78ScwgTe/j/F8oAPmBvA4Z8Bqckhju8DUpNhJIL/b1zFnNMYe4ILFRUuaMax8sbsvW+1hIva0GyonwDpGDyss/FD7/GJpkZpMEAecmNrN//Py9XkV/FUqWbYsSFKrpdN7Ie6VDl7WbvcxDrAJjYL3u2TDKhXYeNR3Dwng85IPzXDlZArfd/2Ph+9fQ5H0x2jA2Ite0IdaP85/rOepkbDonlgz7MUgiwTxITrYCJl0LxDXP9o82tjnHIRZJ7TE7IpDJHvjuWXhBz9dLLZd59X9tfGh/H5oMZBwNoiJd8M/X/9vruQhVuS5ha6tnYmJ3MjSsjab9mIPAai25IFEOqszCAE9kli3WBNbBOk6KFAlkR6eXy6VN2f6l8eX496FJCVb4Rz2zV/h/IQFyNumbd9FIM/OxGLsW+9JwIvEd19uLFwwBuaGCoyNnNip4pTkf8K6E72t7SJCuPFeQqPYI7dxCFlHfjU/nvw9NVgQR+YV7S2j1n148zEZ/FYlXDR085LVMwIbH/Tp3JHywb1mAnC1RXTwTyqvN2iHhIeWeufvwRs8ecUAQfTNmoVL4JR27mI1vFcS/D02Oo9AGcq9E9fLx/g8ry0587FnNWfyZjjb9ahuXcgMx0TEVazT4+mknWMkZ/GaDXDrcZa7evPcg3H65UDma5dIx7d+Nj7MK9h+GJjeOOFGhYXBl9cfx74bo9og1IDlvc6ZN2nmXCfVLBC3R23WKpHUWOebcB0JkeDdIh1aZvtbYJqZfD6ivnSFD8qNsARhnTA4g/zA0ibF/t3lT9wKlfXz+cdmz3mvQ8OwB2frMYq5zOgFmuicv0PyCwA4d47yzQCH+XSW5g9x6I9c9xEqkc8dgM5d/VyBlejyNUElH8g9Dk4Ku+zCoQOg07cf7vwsD1d4e+zW4AjVntZV4/2OO7VS/R/Tc+1UZ9COvUtQbQ0PGP3RkeMcc9Ib4TGCMxoE4p/Xr6WRnc1TiPw9NNn0sDAJfnZqTIB+WXIJr2awE3viebHTOhGyvc6CLOm0iMtfjNbdiAWVcXQhc8gzLm9zke3hh30xvuYtR039sUHdLN43s6T8PTe6liQBeYSzVH1/+bGIo1MAxhz/xv+uDBu3zDs8zkx2E3YxeN6Lb9jrwEIXL3oPDw166dXOsz5pxQrk4KsGN6GiAR3iMH7BZ/g9Dk201AoNNfu17Ux9nwDlu6JFSWJYdQ31b+auLF59oB0/OdEOblzEjVzPoByqa+zo7vSZfGIdHFNvbgrQmnEh8id3Q4MHoNYJMkYn/PDTJg+/yXGIFpvvH+7+GEZdEP11mTXtWNiqCU+Q8h5vZ22WZjTAsoCGr2A1BtMvYvrzn9oXkofaMS7gIn22knG2dwcbfjcNyi529T/dvQ5OtpJr8vDKJCggf93/W4SODw3AnJLRGkMu/QCHSezCeF1aEEaZZV6nYwm9lrSypiieqi0gnur/3YOdy/THO4troFYMjms2/D01SU5Ya3RATWbqP33+SWkId0GjEfJZ4srdI80ANNttZemlXH2yEd1ETwQwRHOF9gnlxDxdz4K3ssyFgq7Mffnkjoi1PGN0L1ZGq9rehSaJYlfeQbdbLERR/vP4H8ajMec/xgdH1n3zv/Cowb0CigRtd25OJXihgUA8RynHtq8KDdratZWa3AenPdu4nmk9BPUKA+x6Mg92CcOTvQ5NKIwq8qBAM1p6ej6f/cZXmNbENUtHD7he6gOuBd1Ym7YUpDNSpg9luQHBv743nsl3dzHszrHa2Ogv6DhjH+rWG3sNZkejNZiphV+/SX4cmJwpKazBupYmir0S4eOiP+38LlFwvSJPczMlEDOF1A85xD1qWXNqMRyvllbVYC3/sWqVUPnonETf5UYeBcRGbhLmOvrnJjO0CI0viUi7yL0OTuwdW1txnx1HXyKyo5enj8x9cC+IQ7GC4tz9k3NsXMXmzlOV1Tds2xrU4WlhdOMP4XnCFqndR6xZFvucNJgjvjIetMRZmchNSmgPBS2n78efQJBBHpBbOE9Pw1N2cnY/bxwHQlRgejK/waDMngcCuwviUt5MGx3u8HBQBsZoeHjs71n5GoPZL7jM30GuaFJbMdTwIcPa1ZMqO5eiIK0OofxmapAiZDI1S4Q+R9016ucaP5783GyluANKACKnmBPbUIGxFAw5HHRt5zWy9hzoSzJH/SY3e7ZJvH7FC7DxBXI6Mmlw2j2Tw6P1GpuBxH+DPocmFUYlb4rUxPGuo7t1Owz7e/5dTJXzrgs7Qle9zAVR1xmxlwfWSYppBfUG46+btFp7NtP4x4/0bMMBBex/JS/mTypgbFNO6vHRq0Qfyx9BkFkxJPXKeCREPolBSZ/P7x/NfTGK4UrOj6Q3FnusQbD+r4pCUnikhsNZbq4lGwuYIb9bnC3dpJgJrXpRDVih0QHD8VzLT97IO83to0niBSJdHUm6yBM2JjGURBENi+ngF1ImwgarpNkfBs6n3HZGsjVGF1mQyN1zM2KtknFORG8k9XLtGAqdmKrww6ZEdA9ujANwOT1ADkPrHNShyhFrfmRN4UZEQWhY+CKV+R6BBZR5OLfXj+f9qWfTcN5fSvm47+m4/07kiULeveNJ9Foe3lRoWEB0v4E7k9hgA3lc63YomtJfXvobZOngiDOqtpdGDEDuGxFLnFO2OlLkXDIGuY+SbhdGZ9bHx3BX9/P0XRWxtR8KnYT2PCxdoCPIWwqhCR1/mdYWz11luWuyrrUZZcyD0Vem1IhV6TRsmyzrL3UduuAHPde0u9URYiRqDyTVYbhQcmsGh9gKbO959ttSrJVhPP71+Mib53dgc7rgHRnJqaqIRGKIdhTiImwt5QcrG5BcqsVcQCRGhsxOJgKnSEEmQ0hGY9wSTOS+5p3WCYin1gVqzbBg66wxz4bwOuSA4sgg1wMBK9Zo+fv9ptIGcgZDQ85hJPJBrne0OwrYNiNmk416iU9d4mluL6Aey1nMOgK1HRBe44RbA4yiGACuJlyJFo7mzSG7WhkFfm+FcRrALWvm92Rkl0swbi5LE0j/e/zRgtQSsrHed1x5fe9k3oRwcErkQIvTdMKtZ7QbxrkCTZn2YpbbJ/+fFUEVqr23I2nY671HIHh2IvwTv0t5yTr6vW3fM9J164Cr2sYo1HAiLYz+iah+f/+UYlKyUZp03tbWXP0tf0RpQndEnLCBzWihvVA18kerDk1wtJerolJL7aISS7HmDwfjF88pcCWNLLxcJy6dZR9S72pD+ho0S0XomYyIMKscoLN/Rf9z/t3ntRZ9xKJp5B5hb9byyHHFg5WGgN1jEvN3gfhD/wf6kvlKupdAv5sl7aJJohfHMIqZn+MMaET13CJiO992g+9WXiIqEP/rT6f/MtpF1Ek4daHvcZxcP8/o/dHGqnoht7SzlonWiW/dZwvPab3T/BqEr9IAUIatoZtrnLjJd7N25P4cmlZx3QeFSiLS+RsPEvuu2vhFVZa2Cqwcl/Z1kz8tsAhuzafiBi9r+cf6XTXMm5zaZWJt3Fi0mzh4WWe2+hTMopa2ZRzmRrHtj14HM1qzHvw9N5t07o6Kt6Rx23vD6gG6BIpfOCAHtYrUduSkEvTyD177N3PGHZV/wMbYVHfyccOjo9+d996sxMfTdRiOR31lYg4FwFaRxFBpdl9xzjn8fmixbwiUqJhyhBrFAgx1EvGbzw9K5QYfZmWZzlAy9yyyog94+v/4zWc8c1JUXCDvnOiNoRUys151bAVJPZIvKEV5H6ZpBjcupZt9+WSH9y9DkReXqGPEIbhe3DvT8MK9+xeAvq0EO3fKBCpZL5W33ggGxED5e/91XWaJxhiK1ARITpeI8GAjRhkaKss7rKmMHub06Gnjbd4R8pM2ed62XJf1laFJnsOXY+gHm3OZkvznntPzMlarLw3aeM8B2DURnmY1o5z4+P//yM+mJaJ9ZRGuQZ0PjKAPKuRDCg6rUlY3011PJAbeGrNScfOgNETJRwfw5NKko8b0/T0cUlVEzNIUNZutjY7O2UG9wA1SAWWGDllcooz4fx/9ArXTjWDSIYPBMR6bZnnCVCIvJhONh7+OaxbBsHlykWzmCY/syNvPiVQ5/DE02Ziy6ivK8ywAnmxekEYUGnkPQ1vE0+Gk8RPduBLLvoSP4ePyX0LMNSHo1574PW6oKsl+pz8G36Bu0UXScwW2Jdk7LQ1/M8WCgh3jo0fzifg1NYggNcwAW1xRQRXi7hsfYhzviwPdjV8EXjCpuXAKY1j+Z/4/Xv3aDOk8I9bEzQGa+H4PC0lLPJsZl2/L18x0V78dtBZZbbdmcQweEh+o1Zhco/AxN1uTW2U5pA7+OWVjQeNCoE6Xm1T2nNAp5xEgYT5E85J4wfJqP538cEzP0pcwQCMxb//ZCCTp/ZDGRIlrZTyQrS3j3acySPe9zmOVKuP6A1GemiMgMBX7faVtSeieGGLyaB8ZHFZ4jr3aRl33aPqU/V35wH69zz6A/nv9rs95B99dLw3LFtcTFzmtAlknwfD5eePBzuD/9XNXwYCxEG+jk9cySAamMsI77Na8H6Z1XAxeP2/zJXqMT6PjndwuARNMZtU0HiOEW+FhmXzg8JXweABM4X+yZiXASUPMxhoXj7oRX/sBsbd+DmJOKZj80nv28uzq98syBD5Nfo9SUdiD7jx37TeA7a546cM3Wf7IfDuIcjV/W+eFzatiOcXddJEaHo30c/6IVu3mrDdfX+yxiGCfV6LBOh87+PdRvufbW9NQwLAr1qMf/urvifpbGTYseg8T7ClmVUrSJpTTiNishj5R9QH51h2qwY3SdQ9T64PVQLsVZKP14/9eOj6C913q1PzcSMMZXWEbco75vGwOMG723r4szeg6LgYqAMAh/sBauEMFjOKhSo+pHsaJnH5sw4PYTDAKmVJdV6xr48oS9uwSLnXetIi80s97Wj4/3v77uQ75RYFsFe0+zkwS6Y8hur12VA7YrlXvbe63nvN7VzgtOESGBM5WBPK7ex1btgux5eOksIUMK5plisi6g6ghsZtbX5cH4Jw6E0sFcINefzs/t4+tndSwQzry3uJp3LS8W9N8z26X5uvHtTrDt4lgom2MNg47T4m/1TRFE8JFzyhmiYbcj/CMwe2MNwcjA8CW1dURXQ0IBE6VagEHpzVo2uyzYj+f7eP0LKFolh7G12Od3gNHA4YpIYgZoVGIy+f48JPfGKmPAvOYIbmv3s5Rf99eQlfCr0Pe/I3tEK0IQPJkh4sf8Uy+8Z/8Dw49g+DmUrS5eB12fj8OfmcZD7cwrPpnsM++DK5UF/TXG612kBnGdh4TEcKZqJwpyrzm1vEZEyKwpfjoM4+gTup+XOUdt3OyTeDKSpfktP3MGlnJhRyJ5dlWzgXBhO1IPDwKr5+P498SDnBcgzEGfXCYX+rmTCv8/jSPEB+xuCdvtMNplZY29tJNkfm+SceW2ra8hACHHslBeSCk+vm+168iRLq7EvAiR1LY9SHm7GTe0U7QtTQK9CuE/3v/0OHmjY7bOEZnfp3EThHzcIwjeNSL5MtCRC4dstW0jl/1VidHKDrvs/WX8zqTOVobOyGIXTZAUg6TNmAX3akHMYzcGvlofCuRdPgs0vWdi9grEFf3x9XMJMldScxVLZwPtNt4I5ucNJ3M4cR8bevFUVFuUUptbd8QAzSlJi5c5+DV4pY7cV2r92g0jlCFuTit6UJLE2pQT4gnBSxBn4rLB3lRFjCwHwgHB+cfrP7Ole+leUn+oRN2lPbQEUqV1XnrDrmOvkqezzAelJkQOvASJJ2k3NPhTFctKvRzflI/tJkil5lWpG0fguxxbEfuC4WNyCMPNpoGKPPqSi6Ee179+Hv6JNH3ahRie7WiisM47r/zybHBBWvC0JZJY1FoWO3SuUT+EE7H39x0OnvN5me9rMSvGs3U2wh1bq6nM1uiGDOFE9ZljNL/GnNrz0N0qZISVQiMhfd7/ZT7Hc2FtaKG5/+pHM2Ne5x7mlzh1OfO8tZUb4riI34LPVel5h4dCO2YLIlmQaT3WRKcLPcriHILBNJHtiiahjpLe13y+Q/2T0jO7xPeaZ13Yfvz+m1dnagZoU0lYVQ6TkSIxQTVGHn9yNAbXEnv84dzrQeSX6Wxqn3e4VPDO4ZbddDY8He8vTsGgII1c+6T186tSpXTH+w6YYXwMxmmozM0+iVQumldvPj7/eIyVz6+8WbzmyHvnt7cAbSwHSrJ7Z2d9yXZ+KepdDxfR5nMhP3f46PdYm4mB5uiYHkeXRrClbCE3joZVnNZ8Q27hFmbvs4U6LkBtcSWuweiHlLF/3P/TUgYXdT8HLpaPOq/oYULrvNa6zMwPRSNHHINnJ3lYq0Tl/3WHU1e65JnHikQpjJgyMdfRtRmJVrWIYWdXrOBQjrOycY2956vPyJLPCwPNFnOUHz9/wraVQOVnIimq7arnqXNc1lTy4vR73gHqq2YzZ/eJbwLR/s8dXhB3Ol7rvCIAld17uRiqZCOzFRghz4Z04H2pLG7GeVdGS3YIj8KEWJQSNJaDfDz7jUIrBKDorsI4iGk9jy07tAizWAk1HGw9L3hs6vOOd5WW5fcdbrNd7CAKGeArU9vTvCx71Z4Ary/QlOJWAKH7uys8PA3YzAikrsBvIB6f4t7n6NSHZU5w+V5P//4WvNn5jk92C3FStiCjE3dIAUYz+92B3z1v/Y87/GB+a5JSzwN3Q9/P7bKUdcKm4xlroWpFmBN8+4lxz6mO1BQEgktWLM8L4M8qP97//nhr4dx9UZB4wVW56RMGnC9N2/zeA8TC4YE9nQuk1bBw/b7K5j3nipAIHs5eePpCFsuP9xfe2kt4q6fTQPBbkPLOSZm+1FlCXRZUqqbinpAHmY/n//rRS3EFyS4C4b2AUNbbdxv/vMPTQUdc9JpXws+LgdjiOfnjDs8yUx6zl+VBXOiTWVyc33k9x6jwR2r3vszpx/XVosJN7kAa4ox01IK2hHYDRH++/IMOes4rstnMQg7Euly3n6z8vMPVrIX32es2y9trmTZM/rjKptpS319y/W6dbHxVQc+vEDwRCqK5y3ymsiGCuDu6EsE4mV8x3Gfpc96N+cZDn4f/v+QgCz7qVkKJfuYstrmuGaDLmF//JmaZ5NVqcPEvV9nUjcp3YQD5TyC8mrBIDBIzydv7/r4BSWCYyPJ12PkVu/W4MerNpMn7twjIz/f/f+UrX/nKV77yla985Stf+cpXvvKVr3zlK1/5yle+8pWvfOUrX/nKV77yla985Stf+cpXvvKVr3zlK1/5yle+8pWvfOUrX/nKV77yla985Stf+cpXvvKVr3zlK1/5yle+8pWvfOUrX/nKV77yla985Stf+cpXvvKVr3zlK1/5yle+8pWvfOUrX/nKV77yla985Stf+cpXvvKVr3zlK1/5yle+8pWvfOUrX/nKV77yFYD/B92aGZl3Kab3AABXeG1rQlT6zsr+AH/YAwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAeJzsvfdbHFe2NvoX3ee5v97zPd85Z8a2AkESis5RAZRQQChZESEyEgKUc85CZOjcTc5BBBGECAKRY9Oput671t7VDUywsI/t8ZyZsrcamu7q6nr3WutdYa8N/Pv49/Hv49/Hv49/H/8+/n0s8lBV9Sf++Ne/KtqA6qWh8AnEOeg3Mf7W2fj1DhrT9MdJj4Jxlxujs268t3swMO1C38Q0hu2zcIvr4fN66E0uOqFLnH/+Sb38WdpT/Hke8eh7gQrxR9/F0FC8XjqvKl/H1+pV5Sm1seDF/2KHwI3uj5fuOd/DBfip84Z28N8ZRxffR8bHTb95PHB4vBhxedA960Lj6BTKB0ZQ1DsIc2cvdK978LKpG/caOnC5phXp5U1ILW5AsvkVog0diDa+xsmCcqSZy1A3NIpZ+kBFcUB1T8HrnqDhguqia3PTNXr5byrc9Oii67YrCuwq4/u38fPNuwl6xQRccNPr3Q4FXp5ePOhcqph1PDx/9X3/tx8+/FnmFO1OzN1Fn4TJR54d/BpCnWSK7qzHSU87xTm6xmdwu7gSyfoiROutOKwrw96CauwvrMX+/FqE51UjtLAaG3W12GRowFZDE7YZWxBK2IeZmrHD1ICI/FKcs9WiYcyOGfoMB4Hk9MzCRXPM61HE8NBc489WtLnKMu0kHTTlceCdfQSNIz0o6u9AQV8Lsnoa8by9Elmt5cisM6PyTT3h7xLYs9rir8DzaQ7/f13550eJLWPMWLPkeBYMVUgZPdLr4aFZwDJKz83SX809/TicpUOkvhjhxhKEG2oQoW8m/JtxSNeCQ4TzPstr7La2Ype5BXuMzdhjasJWGtvo93BzG/br23DkRTVum9oxYCdc6bwOj7hKMDb8n5Oua4KuoRfTqJ/uR8G7Rtyq0yPG+oTOdxPfFlzAqtwUBOnTEGRIQ2BOAtY/j8WX94/jYvVzzKh2cTpVm9b8vVVhHdxiRv2Lif8c/kIOVPisgLoAeykfvvskhYefI31KeAzTT3cbXmNvrg07LXUIK2rEVmMd9uobcIjk/HBBPQ4V1BC+NYg00bwwVCCysJx+L6e5UIXt1kbstHVgt6kbkXmdOJHRhHvl3WhzeDFI5+7zzqBlug8lg23I6KrEhcZCHC55gB8KL2BN7hkE5yZheR4N3VksN57DUmMqlprPYbnpDFYZk/CpLg6f5pxA8quHNHcmIOaShr/gA2Jue8T8V/CvpQX89t8rHxUyiqpPOHgmsK71ev7u+0ma0EM29HzpK+zLr8IeSwu2kUyHW9tIDzRjd0ED9uUQ7rlVND/KsTu/DHvyigjnIpoTNhwo0CPCWIqdRpoD5i7sMtIc0LXTe8pwtrYWl9urcLT6BcLMV/AlyfX6nGSszElEQH4ClumSEGA9h8CS81hWfB5LbGlYZklHsCkVq2kebDAk4Wt9PL4tjMKXeYdwquoChtRBoUXc9D15DvBQVUXDX872fyX5l5grcg4o9LOHJJztrFfaVx9/GnG40TEwhPrOtyhpa0dZRwfqenrR7XSiYdqBeH0tDubWCX0fqW/FYdL9J/RNSDK9xmXbG9ypeINHDV14TDzwZds7FHYNwdY7hOrBIZSMTiPR1kLzh+YQ8cFImjcRxiJsLXiCL7JIhxck4RPzGSyjEWA+iyBTClZYUrCSHlcaz5KMn0WwgeaBIRUrzek06FGXgLUFp/Fl4Uls1B/BxvwIHNAfRdtkM2mtWThUt3ATFMWrzXev//v+K8n/fPzpVhCnltqe5bpjeByG+lZcyzEi5uZTHLt0DwfTb2FP6lVEpF/D7rMXcElvg2nIjlMFdTiUW4+DeY04UvgKWW9G0DblQM+MB2NEEGY90p4zV3D6La2Ute4ZNy6Q3TiYW0m2oR4RRbXEC3PxWd4lrM1PwhpDCkJM58RYZUyRY97P4m+E/TrjRcL9HAL0ZAuMsVhljcYG8xF8bzlA59uFHVk7YO0yEP5O8hlc0if0qAsA/1ez/wvwp9+n6MtXdvbgDuEadfsptqVcxeaUm9h64SFCLzzG5vRH2H7xCXZeeIAd6bex+9pjnClqwjFDIw4WNpK9f4VI0t0Z7V0YpRvrEJ/Cd5T0LfFFD9lyRZ2i3yfp6Rkx1xpHxxFnLCaZL8P2oip8azMhRHcPQcY0BFsTsVaXjA15pM8LzmG9LhVrideF0N9WkJ0PIl0fZCEdQTK/XJ+CpfmJWJYfgxBzHNZbSe+XHMGXtj34vGgrfjBsxYO6e8QAxok9OsU8VOe7OH/D3/3ffki5lzEcOynE/Dri7OevY+uZi9h6/jbCrj7GD1ef4LtrGfj2eha+u5qFLRdfYMfl5zSeYvOlx9h4M5Nsdj32kg3fQ3ZgT0EJEgstaBsZE76ih31skjMv+27kM3qUWZpzNA/IZ6M/oeH9MKLzzNhHc2CT0Yj1Bc8QUniN9Hsqgs3xNM5ghTlN2PUVNFaaJP4rC8gO5BIfyE7Chvw0fFdwCafqM/Gorxwv3tlwPC8e+7IOYFfhLoTatiLUvB0ns06gceIV6Tc32QCvsHML8P97Aaz/Tce8Oc46X9F+bn0/hH2XCHOS6+3Xn2Lj5UfYTPiH3XiCLTwPCOvv0x9i67lr2J52jfTBPWy6/hJf38xF2MtK7DW3kl/XSDa8BsdeGvDQVo4e4gZ2tiuK5JJehTw4L+sBOw230A+Wt+/JZhQjzGYlXB+Rnb+AZUUky0Wp+MSajqW2dHxC9n4p8bvlJOtBhSlYk3UWmzLTcUL3AI+ailE6+BYtk6MYIS02TV9umKT8QcVDHHh8ABF5+7DNuBNbzeHYlhGOZDrX6+k2+mwnZokHuun7CzMgYhrEfz0e8bOq+UKSH2PhHPlnJgl/gb+P8za+e4/dJPOh5+8j9OpzhF17gW2XHmLz2SvYTjY/nGz/sbsv8LCoFJfyddh+/ia97hm+Il2w6YEJ+1kHEMffm1WCpMJS5NQ2o8fuElzCyX4Ex17IBnhVh7AMHvpvkvTOk6om7HmWhy9fPEVwRjoCsk8jMDeKfPd4BGYRn39JflxWIkKyk7E+OwVhxhtIrMtD3kAr3jimMOP7MtqDi847RbOgapTmYfZJhGWF4wfdVuIBpAOMu2mu7sGV2pvoU/pptjjhnaXrcqkiTuwkX8ejEv6CHUiPUKXfFVVjLP9L8efj1btBRJ6/h13nH2HnJcI//QH2XX6AC9l65Nc0ovJNHzonHSI292bajpj7z7A15Rp2XnmCMLIFh57pcdZcg+ftvWiacQlPm/nEjMJ6lmWIY0cuup8uEUfgKN6kW4G5uQN3yxtwrrgUKZV6pNZk4Hzdc1ysy8WFGjMu1+hwrbYAt1+ZkdVbhzrnMHrp/cP8fgJiVvNT4XaLoK7Xy7Z9mvjHKG7V3sHWrJ3YSPr/66JN2GLegS1kD3YWHkR6xVX6Pu0ihgkH6SWXIvSRQ+Dvgowqy6GIR2XB+Kc9/o78NxH+B4jn7Uoj/NOfkLw/xC1jOUa98H9b4Q/SvZ4mztjcP4gTZC92JpzHyZtP8Ly6BW12N8Yg2J3g+rNkX530WlXEmBQ5hL8tY01u+nmSbAO/Z4TGOH0CS7Sd/rUTBtPiPKwt3PMiUF4RG3ZrnFURMQy3iEeKnJFHzjMXvatkoBS7syLwnW4Lvi3ehM2WLdhi3IpNhu3YlLMDp4sSUTxSJuJCXvIJ2RAozFPoZ0X4iB5xveIRnnlz4p84UvB38G/uH8b+iw/Jtj/Ejgss27eRnqXHqEcRsgqy2ypxN4/bAYfbJe59Y+db5JdUoW1gROh5IT+EMePq8Li0OAvHFhT5YVruTebv6F6TLnDQ/Z71eAUPYdsrcn70WZwD9Ipr1QK2rHOdihwulnevdiJV4KOoTvl+lyq+FOvxIWUI54svYtPTUGzUh+Jr20Z8b92IbbZQbDVuQWjhVuKth3Gv/Tl6XD3SYxF4y3iI716pirwGngv4Z48U+b6TKrm5W8ul1vcOYM+F++TrPcK2Ky+wJe0ujlx7gK7JSfrG7L+RNHqmpL4UdlH9G3eAfQmXGKqqxYrhXWA3vT78VS2DI3BWZS6G8fPIvK9Cz7P/wH6aR/s7GRKJu5+0ycHSOSskU/tIj5wyrKnbJtpwveQaDuQewlemLfjS/D22mDZil3EzcdbtiLTsw/6CQ0gpTUPZWAXG1AmhbVykU0S+yUW4+9KDbp+/8E+KPR/z8Ffm6fbyjh7idHcQeukRQon7bSG+v/fSXVT3vZPZEZU0OvltIDnjG8K8yH8fVF9lgFv7uxP+nOo8/FX1L/BXZX6B7avgXapHkzO2wOSTiqHlnDF360UOynciTYdxVIFtjuJLDIocL89cN/1tEm3TrbjfcQ+RpoMI0+3EFuKEO3TbcYjwP0bPHSROcMQShVs199A21UGfO0v2i+wI2xM35BxQ5r7SP+0xH39VfiV+ylDbRL4d+f7E5zZfyUAo6YDt5AsWNDRBoslxIuHRC+x9mUIxVC16KvDjG8XvkK/13ax5cMk8kyonhCoQ4qicW3yGry6DZZrzfQ76eXbecIg8parlgL1ivngxf7ap/onGOWO250JXqezrjaPT3orH7ZmEexwiTMcRoTuAQ/r9hP1B7DNH4EDBAZy1nYWux4B3GCQ2Missv4djxZoOU73//PLPh0+l8n3LtJVh+5nLCCefbvOlF4R/BsLO3cbVHBMmFMm1hJ4W1kCZlxlkdaxq80jV/vVoKHn80V5/qEXYa8Vv0/mcTpFHJlljbug/sUfUmIjYEbvmbPp5DghdD+3sWtbOp0tYL4kZIn1MEW8QnIJVkip5g1cyuX7PMMpGa3G1+R4OWo5jB8eILdux27YLkdZ9OGI4IrhD2UAVRtVJTfRlhtSj/nH5vz+Mqco7v7Cex+sfXi3+5aDBcnVbb8F3aZew9dojbL30FDsuPUPYGfK1H2dh0K1oNV/M2RR/rtSfJVb/Mnfiy6Yof31d8wNtqi86rEiPUNQV+U6qyCIdj+q35zyH5lXraFkbn2GRc0AVjEHOEsUr+SorOlZLbp9Kcvkujf2VIVRNl+Nex03ElZ7AQetB7DLtw15DBA7qI3G88Efcf3UbjeN15J9MccSAKAjPU0UIj+r2ardUFTpNcERVMhdolWfzx9x9mRuqVkPno7u+W/BLzI28u6qIWfiiGKqfR/uEyyVsrYN4OWM/SU/FP83Ep5evYuP1++TTP8bui8QDk6/hlqlE+HNuzgMTJ2If7g95LJjo8+oWhPKAuIlMHT0+2iFewnPMKXSFg75ln6sblgEzzldeID6wn/hhOPYUbafHHThmOIwHtcSHZ7ql/8/6yUkz16n668m8PM9EYRFzIGKkqguK/z+P+FdWsvjiCFqthSAY0tcUtVhCztT/Mf4LZ908jsbSpsh6OP5b89t+7E+7ji1XHpDeJ/m//Bg7yBfcfe4WTA1tUloV5Y+P/7w5oGo6iim7W9MbDuYTzDdUaVNUOaXhIricLp8+s2NUaUfRgB7nay7gSEk09pgOYW/BQRzNOYyrxWdR21+EafKF3IQb+7pst2QcQvOpeagLq2j+uqJGw9anL8SQNXVzw1cD657/5T54G/4Sf5fQil4tbsVfmm2rR1zzuNONGxl52Jt4BREXXxD2z/DD1cfEAe4jkvyBxjf98Btw5Y+Kv8/+z/PZ4asPhOCQkjdyVGlSPDLb9Ij8J90jmiBup1cTQzfdnml6r5N8wWk0T79BZrsOSZY0HMo5hH3Z4ThdcAyNQ/V0lkkRaXSD+YFdVqix36rKMITIrSnuhcPrWTBU39zx6We+iPlzQHFq9Va/HH+3Fr2SHF0UPorP47OWdrzB3rSLiCCutz/1Jfl/z/HNzSf45sptHLxyH28HxjRzzrlCl+a3/9EOn15TFsQaJC2QfE1YQ45L0D3lHIRHME4ayjRcbsJPxDZmRRGE1676XV0+eB512rvxojULCdZknDWnomWsXfiVs8QKvOoEvXdS+Meq1y3ureTLiox5LxjOBcOjyjy5z2P21ar7sPPVZS/2EFqe5zX70DT/XCznWgxOZR+GfWJFxkreOhyIz8jEposXEU56P+JcJkIvZ+Dr24/xzdVbOH73MYanHOKk7Es7+bv9AeNeUtd7Nd8P2sIAr4gFw22X2DC+s15Z3OJURUyPOTDXtykK2WrGTuHCU3qNKECW33nWQ9yA5s20ylUDdgw5B9A/NUD6n++v9DFF7sHpkEbELQmc6vUxrYXDqTFU3xDZEJ4DHrd4dKle7W9aDSzkeRZ/LyT+HhGH9XFVyVO9xKWdHq84L+dw0goM2HT+Ejbdvku2/xH2XsxG2NXn+OHGfXx7/gLOvswU31MVNk1ky/6A6Evp91N6H9f1sGEneXYS9m6ST/eMxF8kJiQhUOieuMkndNFw8/2hOaEQr/O4nXSfpjHjJcbvHWJGQLhMSV2s0XYZV1CkUyGGU66HEDLuFtzPIzzbnx5ejnWL9Q50faSLVHWG5HNKckdVxsV/TrhB6B4tXyl0CJ/D4/X73zy1q98PI+45YX3+GjZfvoVNxPnDrj/Dzkuc832ETSmXcPj6TZR3dvjXzSiq1Ed/RPx98R+pJ1WNSxOOHpffBxZcAAv9VJZ9t4dw4Fgvc2GSm1mVrLo6RnZ9QkQleNZ7RCRK8cfKFJEfmKDzTIlYg4wyKvMGZ7ddWMj0/pIB+n72XZFXu0LiEe5x+iDOfjk0Drh4zuXVuK9XnbMb/CkTpKNeDQ7haWU19ly9iVDCfvvVBwi7cJ90/1OEc8z3wiOEn7+H1Ge5aO4ZkFcoaoDn2dU/6DE3L2U9LyM/QdfbNGRHac8YbL0TsPRPwtI7jrLuUVR3vMPojEPzx9yyLpikw0mYz9C7B0g/1nYOoL5nHBWdUyjrmkRp1xiK3gzhzcQkmYkZTHnsom6iomcQtu5xGjMo7plGaTe9vnsSFW8nUfV2auHoXjjKe6ZQ0kuPdH1lbwbQMvCedI5bzCnB0LwaZ/yA5Kk+3LXX8b8zNAfaht4jv7YOqc8zceDiNWw9d4E4/k1suXYfm688xI7LT7A3/Qm2nbmF7em38Ky0gXS+RhPdzF88Mt7pC+n8ERUAH37eL7P1bDcH6NYlPi/H+hNP8Gl8LtYkGbAmTo+vTmUhNPohzA09UgJF3buddCVzAGltK5ve4dujD/BZdD7Wx+jweYIOn8Vm4IuTd/C8uFVId++4BwfPF+LTE1n4/LQBX8Ta8EWcDV/HmmjosSHBjLVJFqxLNNMwYV2SCWsS5FibYMS6BLqeeD3WnqGfk+j6Tt3FsXsFeOOQtQhe7XstJt3E/oxb5KxJKxEPqejoQnqhDuF3buO7SyTv6fcQkf4I+9IekW//iPjdQ3x16zG+J59/W8ptnL2XicrWdtjVubWScn3UvPv7B62Pk3U6Mpnlq1nnS2WqF/uwEgE/5mJ1QhYCEnIREFOCVcdtWBn1AskF1SRr7Kuznh0j3e8giiB1bVFLP0KO52FpjA2BsTqsiDEikLAKOPESj8r6xG0YnnIjLN2Ej6MtWEmYh5zWIyjOghWEPY+AuGIsjytFUKwVwbEWBNLfAmh+8FgRY8aaaD1W0nmXxBfjYxofReUh8m4x3rMfKhwYt8B+Md6fV9QuKWJeFpCO35t+Cd+SHf/m2j18dZVsOvn1O84/w+70Zwi//Byb6bnvrt7B5vRruJBrRu+EfS5CJOy9Fiubu8l/SOz5ELE0Vcb5eO4y/iokj054VIOgo3qS/RwsJxlbFluOtaerERidjU2XskmXO6We9QwT9g5RF8rvLmodwOpTBnySUILgBD1WxZsRlGTFslN5eFQ+ID53lHyj0EtW/IlwXkWyvibegOBEK1aSbPNYkVCMEMJ6bZyRhg6r6e8r6XU81tHvX8TkYT3Nk2D6jIBEGqfyceSuDePsQzAX8E7JmNtiboIiNf974qWJWTnYevMBdj7Kw64nZmx/oMe2uwUIvZGFLTQPtlx4gC3nruMAzY3MilqMutwCd6e2rlbx5Ya9i9M9/+hjPv6MnkN7ln2r+Mc1CDymR0gSyXJSAcljFdZG15B8FmJ1LNmApkHJax0jcPF60wX467FkAf4WLD+VOw9/p8D/z7GkU+JtZFtMGuYW+p10Asn06nn4h5C+X0HY81gdr8P6uHysjTXS+UlH0PsC6dxH79gw6tYYK3EMGftZxKEtlX9LNjvWUoLdhUU4YGzEjwWvcbSgBYf0DYgsJO6XXYRd97ORlKFHfd97GTXh2nz67n5/w6v6xz/D8Zf4u7RnJf51WH6M5JGxJzu7PL4Gq05WkT6mn6MeI+lxJSaETzcj6tPdPxt/G/5MOn4l4beG7P+K+FKaVzbCnXR+fLnAlufGygQL/WwjHVSCZUmlJO82qSNojixLqMHyhEosjy7EgTvl6HP7KowUjc0u4nBKN6GLAIwprcZOM2FtfI0DeR34kdfU8ZpbcyN26SsRa6tH3aRLeBsc71Sc4/Q4LWyorHf2+nNS/wyHxF8msn320o//k3osP042OUmHZWdNJP/VWB1VjZWJRVgem4Mw0gstQw6xnp39fo8f//4P4z/tkPjHlhGOpANiSPfHlZFutyEkmueXgTAlThCVj8CoHCyjx0+II3x02oiPTxfS37LJnhRi6ekSLIkyYenRFzhwqxhvXZK7+GJGi9IAGv58ZeeqG7BTX4FduibsL+jEIWM7wkn+wy1N2G2sxXFTNXR9w6K+0i3qZmdEvwWZQ4XknNoc+Gc4/Pi75/KnAn+V8X+FZSeKEEzcf/lZ5nDVWHuK9H8icbMk4t3E3Y0t7+UaeI+s9eYbYNPwX/oB/LdctOFPMeUC/5WnaZ7FFGMd8/8zVkTeKsWx+0U4edeCU3dNOHHXih/vFePQ/WIcvm8jrm8ifV+Eo/eq8OOtIvx4rQC38sox7PRosV+tBn0xjrdL5rS4DiqvewCRWRbs09dib2ETwnUN2G15hR2GeuwjHRCZX4FYQwWKBkbE60VuV5H103NFLlquwB+b+OMWvgsf/q/wl3m5uCdNWHqiFIHkewWeLSScyrDhVAXxtCIsOVOEgGN5uG7pEPkakSr2/lz8i/DfxCmDSY+vIbu/knh9yMkcRNysQMeMV8gY+1QcVnbQYH9jUpVjhsY02dgJsvfTNGaIh7ncswTBLF3M9Lwxiw+Sb6+stZVxfQ/SzVU4mF9MNqAG28kW7LYS9oYG7Cuow2HTK+zNKyFeYEHF5IyYA+Jri1oZLXjtr0+QuP/8TMTvd0j8fY6SLwaiiN4gjP+SE+UISCb/KzkHIfFWfHaKME204M9nyRZHmbH3qhnDdo9WE/dh/B9r+I8Q/ptJ/iX+RWT3DeTXkx948gX2XDXivct3D7kewKHleFX/Vcs6EZf8G2t874QYqjIp4hFz+WB/NODvHoqoufWIGDbnPKsGxnEiz0w2vxTbiiuxw0TzQVePI6QPDuheIZzmRbi+GMkl1WiakL2XBP6Kol3j/OGF958Ff62XhU/+Ywn/Txh/kv+g5CzB0b+ILhL4/ymllPhgCT6Pe4nyVunTu70yyMX4h3wQf6eGP9l/4nZriNOvSzYSv3iGvdf06HG4RfRYRHO8vtyAzDmLmnKOOyn0Cq5T8k7Co0zARbaYI8q8rkmul55fRfX3D7dvXYpH3ocpGo/rWhCRW4jt1nLssjZgf149juW14sfCNkQYmrHXXIfIHCsuWGrRNeOUqxu8iiy90qaBT5/KlQ+yJk++QPWHsDXqLeKN09o1+4t9lflF3/DHGH7NKgL/mhytQNhX68LPxj9twkenion/mQQ+K0k+V8cVEV5FWHrGRnzAhJVRuUgvaBK5Ea9Wu2Vp6SOuaMYy4gkr4mXccBW9d/mpAjzU8B+c9mDTxVLib8T3E6xYk2AQPH85cbpDN6wYdMh1Tt55a0n8dV6AX6XL65cZX18MhyV+Vnv0iHvp1taiqf619A5/rM4juK6oh1O0Qkn6v8vuxMXKWuKC5PNZX+GAoQX7c1pwsLATe3WtiDA24ZChBocyzLhbXod+h92fHvP6SipE/aUi1mu6SB85OGtO94h1q0frx8Ufyb0D+LpnRT2hxlq8Mt/sT2Kpc7mYRfk0izxUH/5anYpnXkY48VkD/hxtId/bhA2nzcQDzOR7FQueHpxI2CcSPz9eiB03qvB21lccaIe5tRcfM5aE60qaI2vjCmn+GBFA2N6vkPgPTCvYdKEcQdFmwt5Cc8CIIPL1PiL7cuhaMcZnZZ6H10IoxK+8Wr3HT3+XeTUcvtoNVYvD8z1X5eq0WcLDzmtsxHMerdpaK2rimkSP9CEqxyZw0lSGPbpy7NbVIMLMvVnaiAu2YrehCRG6WhzSVeHIy0I8qa3BO9JJLAcuXyGTSyuQIv+IdZWdTjwN5jUe8TPrWDf5kAJnF33orEv0FJA5bK+YJ756tt8qe7gY/FcR1usF/mQHSPZXMf40J1YR/sFRRnxGOr6mf0I7oxuW1/34hOWf47lkM1j+Gf9Akv/7Ff0fwL/4V8Wf/Rhf6apcV8N5inGi7JNCt2gMAy7IOhdZpyXX9nDtpql3CEdyrdirL0N4cRPCbC3YbuL12q303CtEWpsQqSvD4ZcFeNrchvesY4TiV2QeXVHmfMN5BYmi0l/Umcicuah/cPJ6CY/8G89TtsOYq9lf8CV/pePn4C94QKKN8C8l/I0IIb9wFflsgSdy8Lj0teZrq7C2vceSOJOwAcFk+0MI+xB6DDyVj4cV7343/Fn3M/5cw8Z9D4X95bVY6rSYHWwf+h2KViuiyJWSzDOEvMrc/yThldX8FgeID263VBAfJJ/Q1Eyy30I+Yit2EhfYZW6in8kWZFuR3fFOrMl0aINt+iiNIfr84RkFHe9nUN0ziNzmJtwo1kPX2YAhUc3AKoDknfUAxw8VjU/49NhvxCAXj7+V8DcL/FfHlpBdN5L+J/yJvy05no/TD8wY0y6Q8V9GfD44nuSffAbmf6vIFgREcfy/73fDX6w2VRX/+lmvVn/HdrphYAbX9MTrLhdo8iZrD5jDMP6iLoVlkj5yhAz0reoGknMr+QTViNDX4wBxnn35LdjFc8DcgZ3Gduwh//BoXjledvbD3D+IjNZO3K5rxpX6FpypbERUEX0e+Za7rFaEWnLw6cvr+PblZZwuzoZ1rI/mgfRzRW08zQOv2yP4g1dd2GPp15wHi8V/XQzhl0z4M1eLLSZMCX/OycRVYjnpgC3Jz1H/bkSc09IygADO47H8x3FOp4jmCvFFwv9xec9vjj/XXAhbz7VcXFfkmhB1RSxjFX0TiMuqxzfndFh+/AUCj2dqlb2qtkZFi98osk6d18yyOe8jPK5U1OJglgmH8ytxKL9B9OzaQ1xwp7EDoYWvySfowH59Ew4TV4gkXRCZZyOuWIYd+gqEGqoQZnyFzeRLfFdejs8qdAgy3UdgwWWseHEO2w338WiwDT1i/aQi62S4dydfgxZP9C3P+zX5/2LxX0P4Lyf8gwn/dTE2kYMPPJ1Pf6vDkphybDj1GA+LGsVpStqHEBxL/kIsx+jZXywRMaOgUzl4Uv5W4j/zG+KvrQMQ1UJkW1XnDJxuBYamd/jhXCH+63gO/ut0EXHUCrJRJX7far6MiUPwOLeI8zOHeEM+wdWiWhzJKSLeV4tI4oB7CmkQH9xBemCvpR27Cf89eu7nU4+9plfYY2nGDksTdpDNOFDQjoP619hlq8SX5mys0N9EgC4dwbo0hOSnYV3OeSTXFeK1S3ZbtHMlC9eesk3Q1lT7/L9fiwIsHn8bliVzHsYidIH012gOxNZiWUI9Qk48xZGrOaJvRXHbEOGaT5xP5vQCE9lfKCb8s/GsvOs3xd9Xs+bW1tKzDpii2/fM2ozPT9whe5UnckgfJVZjSWIN+bDlC+ozfPWQQs54DnHNs3dW2A++ooYJO5KK6xBeWIrdlgbC/hXZgwZEmOoJ+zryEZqFb7DXyD5iG3HEFkTQ7/tonhzMa8cBthemEnxW8BgrCy/KfmymZIQYziCk8Aw+zUzB8ZIMmCd7MaxxP5XX2ri9/on5a3oCi8F/JeG/OraI8LcS/masiyW8OCdPfGDJqWp8kvAKq6IyERb/CL0TbpS0DSOY8F8dxznbEuINFcQbSgn/LML/jcT/J/y/w4T/xKyvJp2wF5xcC5Z84BB6k3mfIvMR03TPntcN4puEbKyOykBIbAHZJJOIOQbHWhESVzRnVNU5mu5bm+cRdSRO4RdwTpd9gsppBxJKCfv8UuED7ifcI03VhHkV9pkaaDQT7sQRSS8cMLUR5s3EHYgnml4jnPR/qEmH9TnXsUqXigBTEgKtyQjmOaA7g1UFKViVfQ6b8i7jcVcNzQEZt1CdbjEPpG+i4eRVFywT91VGyhuxuIniy5RI/D0a/rK+O+FZHeFvxopEC90nkt9Eo4jjcI5udRzrdhuWx9eSn18tcvKfnXoAU0sfLJ3jWE/3eU1MocA/UORyS4T8P9b0/3vCf/PFUiwjXrmGOCLHfoOIKyylz9t/qwwjnvnX+OHDZxdFJ2bPJOkMu4DU2NSLLzh/Ec11TDnEWTJp3hbS9dK8o8/eQJ/30/fHtxpKW18PyeubSQ+kWcgW5JLvZ6gR2O82VJMOoJ8NjfTYSM+xHmgRvuJu82tsI32xy1KK0Nyn+CrrPNbpz2G5JQUfW89hqTmN7EGq6Me5wnoBQXln8dnLFFx5ZcIbx7ioJeU+cLymfsbLcQbSi5x4kQt6RZiIq5BE/Y6KeUXdP334OIVcCzyvSp3mVsLTcnwUbRCcn/X3OsI0JMaANSTLISQ7gQmVWJJQhRCSXbYRwVFPkZBTTbx3mOZCBvkMhWLecF5/JclbYFQu7mn+3/C0W+R//hxTRv5kkYgtB8QSTjH5+P6yDU/qupHX2Inc2g7k13aKkVfzBjm1XcimkVnXBWN1J0qqulBQ049nVb0oah/AtGuGvhB5XKodQ2Q3D90wYelxg4hXrEh8iaBk4nyJBXQ9pVgbU4r1R7I+eH+8PgOhrZHifBTrgcbJWaSSPxCZYUakkeSe/EDuzR1ulD7iLlMrtpPejzB30ejEVksNtlhM2JBzC6vzuS/fWSwzncFy7s9nIPvPPMCQimVmng+kG2g+rH6RhOii52iZHRX4ij4+zG/F2guZcpJqQBUxDLeWbfiLrR8Wgb9H4O+LM7FuSZqHfyDJ6IY4rvsxCvzXkg1YmVCGpQmkw0+TTmVfIDYbm8/n4WrFW6yPekE8QS/wX5lYTnpD4n+/XOI/OuVG6AXGv5zex/kfs8grryReERxH8ywuB6tPvcDqEy+w9vhLrDuZhbUnsrHmRI7IEa6iseHYC3x99CU9X4CAHzMIawv6Z71+HZ79injoiVy6duIfZPM5b8EjiOuLoo1YdyoTqTm1i8BfO8Q0kP0M7PQz+/lN41O4YCPfMLsKe/NqZa0IzwEau0j2d5OPcEDfjv0FzQi3VOBLYyaWEuf/yJqKj2zJojfvSpL5dYWp+IzGat05LLOk4U9Fafiv4nR8TD+vzDqDI9bHsAx20Gd6ZHxRkXWGDqhanxctfinq6T2i84JnETNgrjTZs0D+5+O/gvDn2sy1cYQn4bghuRTfnSVeeFpPskSyHavJV3wh1sfnIOJ+nYgJriZ5DiZfMSiuVNgKrtF6oMn/2JQTYYT/R4T/KuLga0gHBMVzXMGMVUnENWPJtsQSbvEVdA4aMb5RSZyzCgFxXIdUJGpHA2neLKVzR942Y1CRdnCQhPTQnWIsiy5EIGG/TOQZG7Eipp7mbjE2RD3D/dJWvP9ANH1BvkU4GGQvXeRL0pjmeUBPtU07caOsHccybDiUbcO+3GLs5ZFdjMO5FTiRWYHYvBryC81Ym3EDS02X8J+lqfi/xYS/NQUhJOfrCs9hfeFZ+jkFywwp+BPZhP+uuIj/LDlPuiAdq14mI/RZOjI6azECzbdRIbut8ZoZxaMtdlE1/N3ausXF4Q8Nf1+c0TtP/zP+K8mXX0t8PoBw+iK1AlFPGrHhdKaQpRChW4kbJhJ2NAdWkQ5fz/FBruMibIMSZI4vkOz/gwoZ/xmbdGAr4f/x6XJ6XQnZE8I8pljME3GuZJo3NNjuBNNzwVz3S5/NtQKBNALIrwhibkE+XGBSNQJOFeA41/85pAarbHmHL08+F7GH5fFcO1xJeqqJdEot1h/PxsPiFkzRt59RJ/7Onfk7+Iv+OXy/XbLHu8gpyDhiRc8Q9F29yOnsRuabbuS86YWx+z1KewbRMDAOY9877Dc8w4q8FHxUfBb/15qIpTay96TzQ9juG88iyHBW9GldTn7BEkuqkP+lZB9CjBewPjsVX2ekIq3BhC6nXaZsOcbscIokkqr4uyJoObEP4+9zfXz4+9Ypcbwh8VkFPj5lINtuFfHbEMLwk7gyfHGuGE8rehGWnClqtdckWQkLwpd8fMZuBemD1ZwbjOc5USZ0BD8fJPDvFZ82zvift/nxX8P8kmQ9JJEwjeGaQ3p/sp7mjY5sB+mSRI4h6wlPfk5P56VHjinEV8lxPA/Rt4owOSO/TbbxFVYffknzplLkoFbzHDxVgdXHdYg4n41uu5305hS51dMflI85/e9L7inzanx8RFveN5HHg4z7+urQfFqYf7cOvsHGjHMIzovHUmMyAizpCLKcxzIj4y37tK+gubCKuCHbAtYNPD8C6fdg43kEMScgXhhvy0bHzBC4VwLsU8I/ZBfRz/9+RgGy6sNfrOPxdRlRkfysEp8Q/iEJhD9hGkgy+Gfi+uuTDKjsnqT7TXY/Opv0u5EwJhuRXCrqNLlGOySO8bcJ/ANITgX+xMEfVPr0/yzhbyX8ywRHWMuyHUvzgOR1Dc+jBNYdnD8iOxNnETWhsjZY1gALW064CruTTDY96iWO3zJi3Ckt2K38Wiw9loWPyc/nGuINpAPWxNA1HX2IS4XlIg/nWUR1oO9ezEmKbyGHNlRf8RPn+cgae3jPHYdYm6iq2qOoSXKKtaTjigO6d+QHFFzE+jzux34JSw3nxf4LS8kXWGZOET4AY899u9cVpIo5EEA6IIDmSYDlAlaQ37j+SQxiTVfRMloDzjBw707Oczj9gSyNr/5M/F1Q/Zw36bnEfzXdu3Uk50EJpfivxHqsT9Sh9f0UnlnrEBL9kuyxnnSsFQGklzney/48j1UJNhH7Y13tw/++hv/o9CzCLjL+JcKXWE/YhsSzHjBiNfHGoBOFCDimQ9CxQgQfJT/yWAFWHM1H8LE8+htxuhN5CD5O+j3qMZaffIolh+/g4PV8DLmlPmZe959ROvxncgP5q8RdYni9CPukz/GydUDmfmZVmBsHP3BvFC374uua5Z2P/tzrVK1+gGM1vnXNbpforyl7YiqCN7Dd4J6chvevsOllOpZnpCDIfA2Blssk4yn0mCp0P8v/GpoDK+mRsecezktJRwQXkp9gTMNa82l8kROBH/MPwtKVReccl73m/OuMfE3XFnmoc/LvsyESf66/NxOXJ45NPP4/EhuxLj4fbX0jaB+axueJOQigexvA/E7IKPnyJKPruJZLyKlN1GtzDCHwNPl/Gv7DM7Pk/5mJ/xUJ//8zti88B6Jz8H2qBSl57bhY2IbL+a9xOa9VjtxmXMxrxoX8JpzPf4UrOTW4lltDP7cgNa8FL8q6MKXIGo9zGdX475M6/Cn5FeFP/kUc5645H6VHTO5bXNN34PAlMz4nP/WnD7nmVHbM8vr5wHzN7++g4MVcfxxfHz3v3Fp0p8sF1+wU6elZ4vGzeNZdh42Gu1heeBnL9Rexmvj/KpP0/wJMciy1nMPHVu7nTTaA/ra+MB3r8uOxtvgwvizbg+90m3FEdwBtM03wLeLyCl/Qqa26XewhI58+/HnGJz2rwpIo8vc4VhJTSH5gOf5PgoZ/7yAm6EvvuUH4RueR/ieeR3qc9ffaOJPwFVYnmGTeJ0Hiz/J/r7Jf3LPBGa7/IvmPYWzM5FuSnSH9vCoqB3tvlKDfPdduyree39cTQNb3yCilKrgu8QmOf7A69nJfillcyjRhyckHWJLMviXZihgzlpMeCuBa46girDpE13ekkPwH/Qfuy5zeny/38+X/r/TBvF+EefDdXRGP1vo/emXeOWewFZ/pL2Mp6fQ1ZAdWF54T9p95wCemZDEXVpDOX6lPk/t4WJLpdUexxbQLP1i34RvLNmzX7UPRUKmoFpANxWT9iLJAQ/29Y/7CRN93VEU9WvLjBtK3FlH/zbE/XqMRQD7YBvLRG/smxHdKeUG+dNRtsv0VWBZXTfa5ROgA5n+rWN447k/488/B5KM91Pi/iP9fJG4QbZGxuHiDyBUvPWUhPV6MMaevWMIj6jTEPVuQAdXiHL4YsTZvmcPyfU7OqsbHJ7MQkFREnJI4Ka8Z5TnGeoa+x/oY9ltLsfq0bRH36Nc5tE4q4hFarST76bk99disv4pPdCmEOel/8v8CTGcQTGMF2YTVepoXujTyC85ieVEcQswHCfOt2GLcgm9M27Apfw/yewx0JofWl+vn7Mon7+nCmeLFlMC/kfiSFYHEw5efMWHdaSNWRZcI3662d1K88pG1HOujr5KNL8XyRJov8XLNTgjHWBL4vpfKmiGeC6dy8LjiQ/nfxdd/iSsXAuac9x1kPVdiJteu6kTceSXzT7qWDZy3oOsK5rVGhP+ypHJRv/D7Hb69IL0iVif6Qc3K4K2u9xVWEN/7/8gn+MTCfI/8wMJkrOWYEOn8VYY0BJE+WF4UgzXWw9hu2I7Npi341rwNG3PD8aQ1Q/RakJtzynWovyb+ywT+pM+jS0n+jajplviXv+3Ht4m3iQNaRS7gf47/4vN/4prFnopOf2xW5jCAsy8bsfx4vogthcRX03VVYW1spYgnLeN1xQkV+ORsOT6J/f3kX9b9ynpO0TmPa1M4v293ivqjrKFWfE1ccEluIlabSd5J9nlfplWFHBfmeHECAmxR2FBE+Jt2INSyFT+Q/t+SH46rtTfJm52QeTKvby3Goi4Ki8V/LeG/gvAX8q/h/87hxqFb5AOczCf+V+Vfs/d74C8vX8Pfv7GxIm7xuYx6BB7LIdvPa0pr6Ny1xDNqBO4cPwomrrE0QSfizb/bMW9ZiALZaVPUg3Jtilg/BRS9b0dY3iWsyknGUo4BWdMRYEwn/Z+KtbpYrLGcwJdFvC/XVrE3zw80Bzbn70BS0Vn0eXrpu7u09Yc/56IWhz/7zytOS/xreiT+HOe4ZqJ7evQZ+fuVhHeZ8Psl/rbfFH9Zsu6Fby9dr/YsvzMlsw4Bx7NI3xP3iCeeQXopJL5MxKRWncrGFyee4rNT97Ap7skvw/IXHv54khY64JwO770zxfzG4RbzuGykE9uJD/ypIAn/VXoBS0znsY70wBcFMfhSfwTfF0UilOz+FmsYNllDEVqwDSf10eiY7eROwMLX/M3x1+Sfba3lTS++jOVYYKnI9azgmq9Y82+OvxQnuWpZdq+VeQyOsyVn12PpyZdi3TjXqQWfIbt/Wkc8Mx/pulYUN3Wj/HU3OntGfxmQv+Dg653RhldbbM0lyRy3mWB94JX1/swRC4dbybZfxZ8LU7BUny5iAV/r4sjfO0R2fw9Cye7/YNqMzebNNFe241Dej6iZaBCd+RTfng+LmgM/H/91rP81+WeU2ibs2JGaj6AozgOUYyWv4Y377eVfutjyRrog1/woGv4JWTVYeuI5yX8B8X8dlpGuDyYfdk1sFgraRuZ91V+zmuanD756vka+PsVXsGGXQTte98H7/vGj0+XgyDRsE93YY7mPFdkpWGE8hzX6KGwyHcZW4y5p+80S/x3EBfZkRkDfZ4FcAeX9GUVii8N/6RmTzOcRb15HvmCd4P+KiBgO05tP3i3G8qMFCCb8OU/Aa3pW/Q7y750n/3Kln2DBSMtvROCJZ1gbly/6VSxPLiJuUozA6ExcLKyTJ+DYucf+y8D8JYcvXKyV7Yj9Q0TTFbJdvI6Ve8ry91C4r4BDeLelg28Qqr+BjwrisLL4NGF+EDsM4aT7t2FzURhCrYQ/cYGdL3ch43WO2J9R0eJAvxb+AfPxZ/lPNGj4u+D0OsR8vmFsQ/DxAuKA3M+jSPhZ7M//5vxf+NKyV52I5qsy633X1oZVx5/hU8J+RYwVSxKryEetwcdRedh3tRBjTt7H0E4md+oXw/mzj79RZyi4gMYL/fl8VSvs8Mi9levsnDe8iM+zD+EHWyTZ/234zhaKMLL9O8xbsM0Yiq0523Gn9p7os8n3yjuvVnSOdv7lKiIVi9f/RtGPJeh0OTbE6wn/cYhaA95ngH4qb3uPz+MysTyW13xWCR9gLfNAfg/hGyTqPwvxSMP//ZSC0PPlCCD8VyVK/FeRL7aE8ef4zyLxF9/I33tBFXOBn9M19uHTqEysOm0hv7QeH8dVIyS5guZvDtZGPUBG7Vu53vIP2qdB5hrmOtnX9FTicNZxfE2yvqEyFF+XhJIPuAW7jYS/KZR8gDBcrrpE+E+IvCSvKXR653pg+PPCvt4kvvu1CPyDkvQISDSI/EzgqSp8EadDfe+YeKWiyP4HozPT2HstFx+fMtH9rhN9uz7l/j2xvG7IgOVJ5QiMMhL+3eJ9Q5MKtqaXY9lpM4KSLaKGbDXXGEcV48CNYrFvti/2p3jn4T8/9QbZGV7GAaD5grPi2W67gr2X6VpOmLAk/hXNwSrSX3qsi8tFSPQLfHcuHwXtcu+tP96hwrdbiI/lvHP24rQuAd/qd+DzslD8ULyV7H4odpnCEGYOww+5YThfdUH01BZW0CNDgT632D8W4M+f9cvwbxD4q7K/pcshzpKmq8Mnx/NEnyiu5Vwv+jdZNPzLfnX85YxW5vSqmAMuMSeYYz+r6MKGk1mkA4pplJJ+4VhwschLrYrOwtfxz3G5oPo3xvKXHL5d/nzxbjfGlBGkl1zB9wXh+MoWhi0Wkn+S/e1m/pnsQd5WJJScwaC3X+7Hp71V9S1E96ew1b/gvL8U/1FxQkXUosk+a3mt/Vgbky/6BHK94NpYzgWR/Uhk/Et/A/x9i+jhX2/v9co1vcwFe+0eHLqQjXVHnmE9cYCg2EosjaslW1Qtcg7rYmhunHzwWwL5Cw8f/lpEw+sRvVVftGVhU/ZubLTsRJh+M41NQvY3Wbdjk24nDhQeR8vsa5H7k/t8eefum3deseivgH99r/SbFa9cI8NnaSE/cDPp1UCy6czleJ0g4x9E/ldgUonA/yHZf/6sXwV/ucje32dBWEquj6f56Nb6uRhqX+PbkzewhuR9aVw5/pzQhOWJr0gXEI+NM4n4wB/vWIg/r0XlWpWSwXLsKTiCMMMu7NSFCd632Uy2wLxV+IR78g7idv0D9JKtEP2zvU7t3rlEfzZV8cxxJf8n/X38kx41+PEPTNbwj67C57Fz+Hu1vS34LINkdI7dMiAoimsuZZ+AkBgzViYWih59QSeNeFA+H/8ywt9E5+e6QYNYY7TkZBH2Xy/S8Hd/AH8Fsr/vXGdoMQ9EPx/Z+ZN7Ktyx1ZAteoDlpPeXJDcggPjguvgqrKf5GRRd9Bvi+AsOjZf58RcUTXaz63S+xXFjHLbl7cZu3TaEGcOwkXyALaQDdhh24qDlKPZkHMSD+kcYVPuJ25A3qMqVrXJvDLfUAfPz0/Ny2/Mvgrkx47/qGOlvwj8o2SjwD2L85/E/H/5irT39fjO/GitOZmMZ+/7xnF/jeq0CoQ8CCf/72vpPxj+M8F9+WvaGYTnkGrAlJ2yIvLZY/OfyqD78hXvla8AByQX66X6mW2pJ/9yn+ZaHNYklNB9IN0XbiAdU/LZ4/txDlWRG9Um/NP+iT8SQdxQJ5lRszyT8C3dgM8n/D8QFtpH932cMxx7DXuyzHMH+3B/xuPEhhhTuUzcLu2qXmeefg78Kv/wHkP4OSNRjVVwxAk6x/Bdq+DP/U0XO0a05tuXtA1hLPtbyRF73WSni7ysT80UtX2CUSdR/82cNThD+aWVS/yeZBf5rYn8u/tBkxbdDlCLnhJZj494udq9LxFb7WA+UNOD7hLsIOfEAa07nE1exks4p/11gXfzxt/HnXgRjmMLtxscIz9yLcMJ/k2UrviP530n6/0fLLkSad2NnUST2WA/hcPZhvKjOxLBnUswB7j+j+PagWrT8NyL4iFXkyZaR/V8RW4xlp6rxGen/ur55+Ht9+M9iiHALvVSEP5P/t4zzQfS4Ij6POKH0xXz9P1j+Q9PKsZT888Ak7vfK9r8YH50owr6fgz9kxkfx7QQjerioYr9ZuTxKFfsku7yyn1TN214cf6DDqpgMLImmeR1t+k3R/NmHILK+OgH48VedithX1TZUgYjsQ9haQPJv3YHvSffvMm3DEesu7CdeuKd0L3YXRyKyMBIns6KQ81pHtmBK9OX3iP2QPJpf4AtFLahwh/xI7v/vReK9Cqw5nE2+0yOsOPUI605mIuR4Pr459QL13XIVgof3WFB83Rbt4n6fya7HsiOPyM8mXXsqE6tPP8XKqAysOfYcj0o7hZ5+N+bB9nPEFU5kISQ2H+tOZ2LDqSwEHcnEwcsGDNllVy6PKtc68Zob0fZLG3MxAIg7pfiqxNjOueTew4y/6AEm+rTO0HMT4pWD9PzT+gFEPqrED5ctvye6Hz5UWV+udaOR5oDxt3N/1Vn0qoNIKr6ILbnbscUQjp22COy27cYB204csm7DYdsO7LfuRYRtP+mBcOzXHUDmGyPGeTU52QHVMSvOx2rAwXsoyU19AG21kLSa5G+6XahuH4KxtgumV00w1DVBX/2afm+HpboL7yccYj8whQb3ueL1QlzPwGd7OzQKa2U9LPWvUdDQidyGN9A1dsJc14bOgVHRe2uU5Lu4pQ8FdC5DfR9MjW9hedUuzl/ZMoBJwlDsWcv7i3BNl9sLu9sr+j46hJ/nhW9vN991yz2MFBEDhL9WU8a45D6rHi2mBtFjY8rjQLPj1+ym9Ssc8/CXPYsgic0sYaXwbjrTeNyRg7DsneT/78UuWyT2Fkdgny2c8N9BgzCnObGn6AAiivcjQh+OOMMRmN9ksHYWHFDsu6nKDjiyelIyZ59OcKszmHFN++sWZdcs+F8pajAV1q/jrCm0Pd5lhbSTe62oc4tPffWavmo+rn9WnHZyGSfw1915Hf73ccxX7C3Bm4kpIwSpHS4X71TulPvLK3Q1qsikLgj/wL+HqGcuPqxV+ruh7b4rUkZO2F1j6P/1EfyfHX+JPz8nkgUca58l9B0oGa/G7px92KknXU/4R5TsQ0TRbsKd9QDJPnMA2yHiA8fxozkcsbbvcMG6HbXv88U+LaJnIu+X5O98p+13Kz6MbTrvy6blRcRa+jFMe6SFtZOcT5Nu5b2wPGLt1CTmetS55JoHwszjsdP1ylpMnj0uVX4jr4csBO8rprLemBC18qKFrpe5Ou8L6Zoz7cIW0nW63ou9yHgdvkcZl3Kv0PWJa1yY6JZ9AucV2kD6iDKKLjmiXB89ixm6B32/C6g/41ClDvPZf39s28P7rTlFfve1owvRxhhE6CKxr2g/dhH2u4v2EO6sBwh7em5P0UEcNB1CVNE2nK39HCkl63Gz9BAaBk0kQUP0MVOarCysSRESQ9jw3n4dnYPo7hsVOb5JsqHNb/oxMDEpV4q4vGKvLZU74IqlUHyiGVIvE1ofSIg6FN4XgNfi89zgNSrsxzhJrnkPILFKVZFbS9sV3mvegQE724X3MNZ3wFb1CoPDA/TV7RiZJf9nxkH2QO4z4FLlblELg79zIU55aH6g19c/Sa6Kk/hP0TnH8Lzh9e+D62IPjf+JH+HDXxUci7kWW91B7xhu1tzE4fyDiLTuR3hROHYV7yHMI4XdZ72/l+bDsaIwJFZsQnLVl0ir+gKp5m9wi3yDN2OlENpcUeclIL1aHFXu/jFDeCRfzUbKPZ3oRfNuehaJaXdQ9apZaAwn2RCuU1CIk3CewSWS2U6B9YyiCBzH3V65Tt1NtoSe5/0BhE1nf9E7Re+dItGU+4w7PXJf0cr2XkTGP8TJm3lIuvUSDe3twobo6ruQ+iQXI8RLuGSC6/0nFdnrQ/QHEX1CFbEPB8d83F5ocU+ad6w7VdlPUdgiMUGc6JsawbaUW/8IlH/imHNs5udsoMq4liI8HReM3UYcyz2CSBPxv9JdCC/ZQzpgH8n/AUSS/T9QvA0xVZ8J7M9VbkNK6UacL/kKlwybUN+XK86i+oyy6IuoyCnglVETzu4mPijFzlTy9Wa96CWeFJ/2GFVNbcLbmqV771Bkzp35GPfgdrkdQmu9Hp1CwsN81L0bl3rXyf04nII/sNfINS5u7zRxgGH6MLYfvFZuWtSvl7d2I+m2Gc1E9Ib4nGTzeG+Z12MOlJL+maB5xPI/psp+7czxuceTxz0Lh9st9n/RWmII/qA4SCc5FH/tDfu1M8KBcKF3Zgq7Ljz/feH94DHPscX8aIAqY+2KzAt1zHQgSR+PAwb293YQ/ruIB0YS94/EAcsOnCjbgoS6NYT/Opyr2I7U4q1IN3+LZ9VHMehqEP6SFA9Fi6Mrfr+Qa5OH6R4nP6vHxlQr7jb2oJeAPn0+C6XNXbI3KV1X/5gLD7L1uJmhQ9+0U/SM4X5L13Xl+PzkNZx5qsfbfrLdxAnGJkbwxFSCpCcG6Bu7hU7hXrhusccq1zy4Rd9m6+shRN2pQodHY4KeCWFjmt6NwlDzil7Pe+o60D85jfv5Jtx/kY3BoSFR98x7ivZNOehzynHjeS7Zrj6xLn50hDhzfi4uP3uMUtIvk14ZMeyxzyD8Qt4/BOW/dyxAX/NvfXvazvV18ZJ8juFW1TUc1O3CHpL13aXhpPf34aB1D45aQxFXuRHJdZ/ibA3hX05yXxKG+6VH0DZmJJkdEb6kr7ZC9fUsl8FTwfcn6DHlSRWO3q/F0adW1E+4cPpKIWwtPXK9+4wbF+4YcPVpHi69KMDVbCvxabJPhMOj8hZ8d+Y5rhjq0DfCeE1jdGwAuroW3Cp6hSM38kSuiH1FO/EaB3EJlkmWZ0vnJA7dqIe+147m7iG4p2j+kOTqat8i/tozzDrGhF5/bqgge5ANc2UthsfGBf6zdK5rGQYkPcxDZnEV3g2T3+BxYXRilvhELR6YjTh17SXaRuSq7Ld2B7afN/7eEP/k8bfw59i604+/Kvw3XjGg78rDYd1usvvbsLdsFyII+x8texBdshXJld/jTO23OEP4p1etxkXz1yh/+0yseXerch9nL++XCvdc9EfQKNY0M8TznWT7TbhteYu450Zk1L3B6ZtWGFt6hQ0tfd2DvdF30DrqRuOoE4cvPENnb7/wtyrez2DrxUJUDHvkOhf7oNABXDFWQ6+Nup6FirYuETHyclxmljg+8U3W0pWvRxAem4sdlww4fv4But62C68959UgYh/aMM77bdF9uJRVjuvGWn8dFffJe9M/hJirT1E/Yhf5f7Fq0+mgOQahb2reDyHi7ENYmgbEV+20O7Ez/Q8W/+HjL+KbUgdofaC5/z33giIUXo1W4pTxR+yz7sNu4oERloM4RjYgoWo7kmu+wNm6DUipXIs026d4XnMSI642aUu8Wn2JyjEh55yT4asbFzl0hWx4Nh7UdkPX3Imr+RU4fKcMuqZecc8Lq9uwP+UpeonQtU0rOHytAFVtA+I8VW/fISw1E+VDvBaTF3JO4t3YDK7lV+Oyrg7Hr+SjqnNA2CCvg5BxaH4D/V5H3P/spWI0viPfbGgYztl+8br8+iHE3jJjyi19i8beMfx4+QluFRTRnJB8uepVG1Luv0AP/TrGHINeqzic6BqfwU1dCS5mWbEv6SlsrSPCfnVOTuBgSv7vDO4Hjr8R35ZPq/6+lqpW89rr7ESSOR77DQew1xyJH0sPILo8HEk13xH+IUipXoX08i9xs+QA3s6UgbuGqVr+V/IKr8aR+ZwysqNoyXSOt5669wzXK9+g167g/Asrtl02wdQ+LK6nsKYDB9KeoXtaRTsR8kPXjKh5K2M6td0dxKtyUDpol/VmxNlSbhcg4XExOriv0IsaWFr7ZTRO9Ovi/LRdxI+qCf+L18rEsjg5JwdEXNnUOILk6yZMOqZFrIDxaxyZwqGLj6CvahXfp7K5DWfuP0cvXf+EKvdn4q9zm+bIlfwqvBpz49QVPYxNI0I/dEyO4HhKzu8I7iKOD+Lv36WYfKAJXCu7gcjcCBwu2o4oYfNJ51etRWp1CNIrNiCV+H71+3zSFjOCZ3Etga84WHP3xRxQtB2zVA1/t1NB4v0c3CruEvr+XmEpPj1xC8VvJP7cz2ZfygPUdL+HieT+8HUd3k56hH6p6+7Fxti7MHeNic9wkI6PvZSB64W1aCJn4fA1M0o7B+Unup2Co7nJPjCvLG/qQ8oVI4iySX9HHRUWqqDmPRJvmjHhcom+6WPE8/lKbugrcL+gTHD7vik7oq7eQf6r1+AKf+6lzPQ28W42Mqra0DLlwX7iJQbS/2yLOqencDjpD8b/P4Q/5NoOsW6EnstrN+LH7H04VboFsYx7XYiw9+fLPkOa6Tu8qDmLYaVP1IOK7Xk9voCy4g+byMi43HVgjnAS/7uXiQfWFvH5JQ1t+O7EeZQTf+a3jdDrrmebiJPdRdSNF3he3SlkjmdAF93XQ5de0PMZeD8xLfyCF7paHE5/gpSXFtIbL1FB+Avb7eaYEGMv10BWkH+RTvxwZFr2b+WYIM8Lfe0Aztw2YMIjfQ9daR1SHmQi5tYzmm/vxVximX5kLsaupDSkPHyGlp5+8Rn51S2IuvIUaY8NiIi9iaLX72SeYmoGx848/J2AXeSxCPxFeNMpNXbdaDPiDEcRX/YD0hrZ1wvEpfIvcN68BQ+Ko/HOUaf1OVJlWsSt5Ugwtz5UEZFgzxz+IqAzjbb379E2MSvW2I3NzJCsD2CEHrnfGPf5HXY4UNv6GrbXbzGocJ4V8m90rqahSRQ1v8EEvZ5rccg9RHlLN8o6e9E6ZMcg+Q8e0eeeUPfaSVanZGxragqdPUPkE8j8vUudJNl2on/CjfZ3E5hmf4Guh7mmrbYJDb2D4Ej2jOLCNOmRYY+C8s4uFDe30numRCxohPhyeesbVLR0oal7GAPkI9r5O5Euae4a+h3BXcTxE/j7dxLz8Lpht1j11ON+g8tVMUgq/RbnqtYgvXQtrpftwGX9j6jrk76eG6NiTyzV45kLi4szsWZ3axxadg0RB/cxcg+SjrSTjvWSHeVar1kt0j5L8joNu+LbXdOjxVtU2Svb6xTXNZfZccl8jNf/21xeQ9Qo8grICXpuEnInHhmU4vUw3MvDS897fdcFqb5cigO+XsCySlAROSsn+RC+rnc+Leeey/jNu5de0R/eO08G/jDHIvAXe9kQBi6MoXHShvMVB3Gm/Fukln2KK+UbkabfgbyWm6SP+0WOxqNyvJ/9cC3mqyWVvNqOU/JezcOf99HzkKx7J/CODI1bGRE+vIfjdJ4pqa/ZT+QckpBbdhk4rzwtYgocx2P/kj9LROO8cl8druGQK/Xc2iIovhaePZMiD+1meXfPijyC6L1PmCoiKsDXbZe5IhEHJZ3hpOshjuJWFJEX41iy4hWrKOHr5C/vlkfLAfiK4X37xanyefx0/7/f/ViM/IsaHgfGlU48rEtEcvEPOFPxBVIrvkKa9XuS/0i8cRvpTpD9U0h+CCMv97lTtQWnkLKr+HaWUX3rKN3yM1m2PROiP+LAvEvzcKxIIWtC9kHE0Dg365X7Xike7kE3qa3D80hcFZljFnFL3s+C8z+CtUyLmgHxcV63eM6h1TvMMh9wy5wi5xYcom6B+5pMCL3ErfA5B8T48yXzdGaewPLvVhjLuV4Q/hp6X68+MfflClzxEpEXGv6dgF3ksQj8FaH73Kh/p0O6ZSeSyz9HSs1nSK38BhdKN+FK2Vboe5Iw4eaeUE5tDwmIvLmUD7GzgNS0MsGgaUm3X3F6yc6WvRnEo4oO6Kx1KKtvJRvrFSJrrGtDUSv3cVTEfGIJ9Qj5nBX5nQlx153iz4yr2FLNzb6LR9h4Xp3BpcjcutLXwvrN2DQKy1ow7tRqity8fskluIRb5OwnRSyftxmbUYktzs7ifd8YRqdlH9ZZkT2S81lzbrWOdlig5eWuSg6Rd2Qf1/2Hx1/+IPaAUeVe3Sy7g7Mk+6VROGfbgLPk6yVXf46z5P+dK9uE1NIfkGrbRH7QBQzaW0WeVJR9sRmmL+52O8Sel9KWeIVeUH3ZEa1+jrGJv2/GtjM5uHS3AC8Ky8j3ktz7UlYp7htk7M1BWPC6ZYf4ALfou+/wsh2eFNVB7Q4n+mj+OYXdZo3jEPJuJy7i9nBOY1bk/rLMJTh57hZsNc0QLMHlELkBrl72CL01LeySm+sQSC+MjQ7jfOoNWMsaZF0CezBivzS5/xrn++xeYYmEvRF5M9E3n3syTop9ddxiP8DZfxDQiz20Xlfca5YBJHyY5xTUP8TZvK9wqSoYaTXB5PN/jcQK8v95DlSG4mzJTqRYw3CnPAJN75/RfRkSt1WU6zG/Yz0o9qPUasOF3uT+MXbxGZw/PXXXinR9p+xfJ5aUz4r7eSOvHC+MdUKHzJB9GaP7znI/PcvrmGkuzZI/Rn578/QsDt4xIP91j/C3HG6vyOWxvnhP3Ht8lvdaGoNrZhgN7d2ofT+Ouq4B4gCMzxRcTkWr2yAWyLU/vAeH206+7BRmaC509Q2if3RK5Krt2j5+s/SGcecsprnmkeYWzwOPy41xh6xpdfA6CPc4nXRG7g/2jwN2kcdC/AW/IplrH3qF51XxSDdvQFrZWrL/n+JM9Rc4W/sZkiu+wVnyAS6UfY0Llv9AflMIugbTSXY66FzjNBd4Dcaw5GUuzTyKj5H9Kjm+zHo5+r4V540d2nU4RCyO58m9HDNyTFUiD+chuRx1OlFoqcXlR1YY69+KvRW57sNQ24Mfjmch8W4+2rvkuq/WoXHcsTXiSq4Nlro3IkbfP+HC85J2pGaXIauqC0NOYqakH0btbmSUtOJJUTWuZxXgeXkHBklnMNaDxEGeWJrQ2D0qZJsr3LsnPXhOeurR8ydoelMnLM3QuB2FhmpceWzDy6JXoo6Ja0G5fsyjqovoAPuPPhbi7xW5G1kfNuZpR27jGaQaN5LO/wrnqtcipXYl6YB1SKkgHlD6OR5VfQRb13+guvs/0NobhhlnIZ2P12AMEs6SZ8kQsCr8A64NY61op887/chC8lsEQ3kjmjr6RE6AteXV3Eo8MjTI9hV0JVnVtbjwvABF70aw++pzFLePiHWhr7v7sO30Mzwxv8LkOHMzF0p7u/F11A2kPdahd9gu5O+J5TWiblhg6RzG4XOZMDT2Cp0zTPgfum5ESm4pil6/xZcJechuHBYcs2fGgdCkbLwo4+/ixgQRmeTnVbjw2Iw3b9sJ9x6hk/onZtBMn2nreIuI1CuoedMuOaCoN/hr3/CPd/wN/NmPEvuX2skHoO/W9RSXrHuQWsIcMBgp1SvJF/gUN4o/g7H1U1T1/Cfqe/8fVL/5f0m/rsPQzGU6YwPdg2Gx151oOyPCwm6xHyVzA/a8Y5/ZsC0tB+l3XqCgtEY8xyim5dbgnqVVxNve0fuinxpxh2Sx+N00tqa/xF0tZvhuhH5PNEPX4uux4yH83+PHy1l4PyljTYz/pYxykvNOgcXdjGI8JXll1mefmcaJuxbY3k1gnOR2y5Vq3C/hir1ZDE5PYtvFUjypYP7mRnP/CDaeLUTZW7YuzAKnMUHv4XrhPlJdhs5xHLqWg+KW/7+9a/1tqgzj/h1oYkiMCVGUEIFPRmOMie4f0BASjR+cGL+Y6Ae/ECeCZuAcBDaQ25grHdtYgcEcY+vajXWTsdG164Vdehm9jd7b08vanp/P+5x2VPCD32T6nuyXpl37nsvznuf8nsv7PJ7q9SxsrK5/trfq+gzh91e1bpBlrimd1+aBKth8HtY1Ey5avsUJ80doF/7f6QYYrB8Sh2/AnH8H5r3bMO/ZjlnvDsx438XK2ncole7S0AmWQ7nKD0vV5TOib1KT7jaOD7u0HF626+Ns250ZmECf0cpHFiFud7BjAAdO/o42/SQOnhvEsM3D1pwnnsUnv0yixxbReCuNO74UQnPXMHGFPO9M5JO29ZlhtGvrgq4NT0M/aGIrMp9J4JB+HJZADMl8Dp+dmsFli+gfFEc0nUDjiTvQz4i5RXrF5UFj+wTsceE3ynJuIvdmCKTw49kRNPfZ8HX7KMadQc0XynbnJpM/NPlXRH97waJEv66yVueBLC+4Exb0zx7GKeNenJt6HyNLb2I2uB320BY4A1uw4HmF5sAe3PPsxD36nzf4DVIZPfFms8jaIrP/IdlXSc4NyZC8f9AbcWLYXa1Vo3KtfMGkOwbMuGkSNXRURPNRHDrfibF5N3P6eJ64luiXp4bhTnuxr60fvYsBzedHx2vxhvBT1xD9rsBnJtaZtl4Zw7U5D8dkugbH0T1q4TNNko5v0k1izJ9EjCZlI93/l1j+eYTSOXx56g767on63SXcXfTj82NDsIaFXimQHsvweKf1A2i9dBUrtLOj14wYtbvAmQHiWQd108pf+EU5V7OslRvP8fomBfHiCobmWtA7tRdTgTdwP/QC5n3Pw+HZCpd3Oxy+nbCtvk7z4DXcd+6mz96BK9IA++p+OD1HEMtZBCMjvZlCE/G2o/02xGm6BdNk0ZWEPU7369UJdA/N8JGJPlTnjWYcuzzKffayNBmLZF+UKgF4ciF83KpD5x824uVl9gPNegP4/txVrObWWTcLPvHroAXNVyawQHy/6fx1DM66+N6NkG3f1DmOMV+C60HvP3YbunE36wm/UsT+n/thsCzy9QlkFHzV0oOeESvtq4hsSWG+33qmG7qbo3CJ2F97N+44HkCLfSn8/N+c8i+w707E6jn/ld/ntDUx9Kes+7EUvgir71PMLb9FttUuOB7sgXtlFxa8L8Hu2wr36qtwLW8jmb9IMnmZnosN8IaOkm05T+OFaC5l0D40hQMXzND3GtFzy4gQ2WlC/nqTDUPTLvZGCY2wkMjRPTaJth7i76Z5ss3DRCVIZ9N8OHvdicOnL2HJr637ta88RIdhDOF8mfN4BQNb8AXRcnkERwwmHO81IZhS2N8VS9LcIg5iXY3iEdmOJ3W3MDbjYC9PWMmj5cJ1TNqWuWq9uCNM95fQ3nUDv/UbYF12Moc0TTvQ2m5Ax00rmolL2ET8mmv157Xe6v+qbP/JVv/817oaCz/aulqL4gsLSlQNS5GdW9ZKIXOg14dC0YpItBPL/kYsLL4Hm5PgbqD58DbmXDvgcO/Gg6UP4PZ+gbVkJ+kSB8eJxHrLPOlwb1H0ucvDH1hDhOzs9aKCAumAqFKi57eIJdE+K2ukA3JkX5cwF0rCScpC5ONWimn295CaRiCyhoySY9s7W0gik6FX4UuikygXE6yvw+ki5xRwap7wT+STUOk7abLfCjSeyO1VUnQMiogni1zfAmKJDBIKzVRVrBXTrkk4SbZxMIxINok0cROR+xWKxuCJpRAkozZREH04hN2jxaWfffnXNnXj9ekMYa3Kk1rtE1wtKgfNAyrW8pA+LZrxKHUDq5Er8EV0xM27kMgakCtOEQ8UvlzOpq7mgoKvTV27+uquKlrPyY336+w7rF1FDh3UHVdtrNrGtYJq3904nb/p68k9u2trO+rPvTZu+S9j1+J99d9ic0ZVn/qMP9lo0vBf2ip1eNwNU+t5XuSYS4m7iYq8qwD9V+RACu6UrRtDfWKcesjt2d2elFtV/qoW9hTrICockxWx9LjIHGNLnjkkM7DHv328fu5/I//nJCQkJCQkJCQkJCQkJCQkJCQkJCQkJCQkJCQkJCQkJCQkNjX+BDaRRyZlUyJKAAAyGGlUWHRYTUw6Y29tLmFkb2JlLnhtcAAAAAAAPD94cGFja2V0IGJlZ2luPSLvu78iIGlkPSJXNU0wTXBDZWhpSHpyZVN6TlRjemtjOWQiPz4KPHg6eG1wbWV0YSB4bWxuczp4PSJhZG9iZTpuczptZXRhLyIgeDp4bXB0az0iQWRvYmUgWE1QIENvcmUgNS4zLWMwMTEgNjYuMTQ1NjYxLCAyMDEyLzAyLzA2LTE0OjU2OjI3ICAgICAgICAiPgogICA8cmRmOlJERiB4bWxuczpyZGY9Imh0dHA6Ly93d3cudzMub3JnLzE5OTkvMDIvMjItcmRmLXN5bnRheC1ucyMiPgogICAgICA8cmRmOkRlc2NyaXB0aW9uIHJkZjphYm91dD0iIgogICAgICAgICAgICB4bWxuczp4bXA9Imh0dHA6Ly9ucy5hZG9iZS5jb20veGFwLzEuMC8iPgogICAgICAgICA8eG1wOkNyZWF0b3JUb29sPkFkb2JlIEZpcmV3b3JrcyBDUzYgKFdpbmRvd3MpPC94bXA6Q3JlYXRvclRvb2w+CiAgICAgICAgIDx4bXA6Q3JlYXRlRGF0ZT4yMDE5LTA1LTI3VDIxOjIxOjQzWjwveG1wOkNyZWF0ZURhdGU+CiAgICAgICAgIDx4bXA6TW9kaWZ5RGF0ZT4yMDE5LTA1LTI3VDIxOjIyOjIxWjwveG1wOk1vZGlmeURhdGU+CiAgICAgIDwvcmRmOkRlc2NyaXB0aW9uPgogICAgICA8cmRmOkRlc2NyaXB0aW9uIHJkZjphYm91dD0iIgogICAgICAgICAgICB4bWxuczpkYz0iaHR0cDovL3B1cmwub3JnL2RjL2VsZW1lbnRzLzEuMS8iPgogICAgICAgICA8ZGM6Zm9ybWF0PmltYWdlL3BuZzwvZGM6Zm9ybWF0PgogICAgICA8L3JkZjpEZXNjcmlwdGlvbj4KICAgPC9yZGY6UkRGPgo8L3g6eG1wbWV0YT4KICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAKICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAogICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgCiAgICAgICAgICAgICAgICAgICAgICAgICAgICAKPD94cGFja2V0IGVuZD0idyI/Pv/EctQAACAASURBVHic7L35j2RXduf3Oefe92LJrfYqVrGKLNbCtUk2e180LTc1wgjSQB4NBBmGARswYNiA/x3/A4YljzGeGY+FkSyNpLZb3ZR6Fdcm2WRzq2LtS1ZmRkbEe/ee4x/ue5FZRXaT7CYpdqtvISozMjNevLj33LN8z/ecK+7u/Hr8enyAof/YN/Dr8cs3fi00vx4fePxaaH49PvCIP+8L3R0R+Sm/BOT2p9Z9H9y6nygOeHcNuf0lAGSgBZKD5YyZYRlaF9yMnBsGVWBtPCK6IRiYdReryhW7i5qXmxLZuR/FUaTcj3HbHWQMU0EQ1B1xYNfnFTF2xj+tvfdzCY27lwfeTaTsLHrvVu8SHKcsvrqjlhAzkMgcZWKZSTY2pnO2m4Y2ZVLT0CZnOzlbuWWSEm2bsZRpW2WahyCZ3K6zb+B89aEznD24lzon1Fq8E1HxCheHILiDSbnv5A4qVNKLrt627kVYlTkt4IwtQAshhvLxxNGQWYi7dy/+KXvoV2383JoGyhxZ9wjd87Ile4nxok0QFCG4Id4togQu3drmb3/0Itemc6YY214zs4ooCgYzN+YBkiiigYqAiJIlI5KJ9YiN2QR7+S00Drlv75ggEbEWcSNqER4zQ1RQVQRFgeyZWWq52ky4Md3mVtMwsZbGEu18RpUNn025a3Uvj514gBDrHUVzm3DoPxlh6ccvJDT9bDnWCYcj3BnBO4JQmSKWQRzXwAzhzc0NXr6xTjsaM9cIXlPJEAxCEJaCUgdI4rg5ag5izDBEFGVIiEOuXtvk6WcucPDzp9k7jrhFBpV3d1Y0xwxnkwk3tja5tHGdS1cvc2HjJlfzhBvNlPXckOpQFMdsytI8U89mfPX+R3nw3tMsUdMpqNuU6Ttn41d//GJC003ijj/it/+yG4Ij0v2xKgllApxf32QWhrTVEm0ISJOJngghIKnFLaMGVQCzhGZHFCwGkg5wqWi8woeB12/N+Jvn3+Jzj97N2lC5bttsbq9zc3ubK9u3uLh1k/Ob17m0tc56mtFgJAFigEqxSkEN9cxgpGhtpIGwPWhI0gKG+8ID6gwy2I6R+rXQvJ/hAOa4G6KKSACKOXAgaNyZSAG637fANDsbkxbVEZEBuTViHJBSwtpETBkRI+eMqSOeUCC4M8xzUrVEA2QN+CBCrHn62kWuvnSD8XLm/MY5rm5eY3N7m8Yzc4w2OBYUXa6QOCh+jhlqQm1GZVC5MfCMekPSOduzmzQ+x2RI9tBNWScixTvuvaJ/MuMXcoSl33YeSLn3GwTXQAusz1rW19eZbG8zyS2qwrAesPfQQW61ztakJVpE507UQJUTNc5yPWBlvMxoAPVQkKAMqsioqhhFGNcwjyOe+tF5Lk8mUA0htPgo8eMr57h1/jLr9ZxmoIQxKIp6ICqIAcmQ1KCuGEIMRV3mNEetxSRRa0u0hq31i6xvXmdtdQVTJQBuhkiJrPpNcUfA+Cs9fkGfBlyULCAaaICL19Z588Jl3jh/gStXbzCbz2lSYm5FaHLb8MAjj3D20SdochfS5kzE+PzpI9x/YImhRpY1MqxA4054XAHa7exzk5YlmxOtpSXjtbHVbHDLbtBWc4YxUntnNPtMiQksQm8huhClomkbWmnxkJGB01pLLS21JiaTm1y6cZF7Vu/DcLI44oJ4ETTlnb7Nr/r4hYUGhbnDy6+d46XX3+SNC5e5dHOdlkishxgVRqSuxqgnvKp46c2LbA/foI0BF5AgzGdb5LzJ/pW9jFGGOJCxnDAppkrFi1aTJTbmEzbyhHYYmNUtW77JrXyTdtAi0RnMM3UTQcFVMRUykHFMABVcnFmaY7lFaBkNlQqjqqHJDbPQMHJ4+9YlpkwJMsKAOnTecCctt5ngfwLj5xcaARVh25ynnnuJbzz192zOGxiM8aVVMkIrFS4BMZCUqEOAUDFJxguv/oR9x+4hR8WthWi8+vpbPLR3jeX9e0kZghcfSFxwMTIGHtAA3ibSvEUGMG+22W5vgswI4pgZ8yoglRYzWm4XdZDW0JwRc4ZxwFiGnLrrJGf2H6aWhmee/TsmaUI7MGYjICivnHuVR+59m/vWzuLuZIe4W0L+KdkmPojQ9DpYwHtsQuDclav89Xe+z5ZHwtoqs5RRoA5guSEl8GSEPMEVUhjig2UaIpvbDeO1FQCCDNncmvLDF19h+Pij7B8PiThRZIHGOgISSAI3Z5lZqNiqMtfaq0wHNyA2OIrZEipdxBUCahDmmTh3DnjF3aNDPHD0BCcOHGPPcIWDq2sMUGZsMHv7bZ554wYeK0JruAqX8w3+8zN/ze8+UXNi+QStBbxz8tUzah0epYJoZxINQFG5Y/5+BTzmnz+N0GnoNhspg0skmVKFgKY57dYmdRCGWrFnbZUH772HW1tbPPfa22AJT5m0vUUc16R2huXM6mjMyvIKaEFo3Qz33IXsIFIc18adK9euM9ncYHMyIck1NN5CNIMPwJZQawhaQMCKwP7xKqcOHeHhwye5f89RDg2XWWIHdGlIOIEzp87y0pUfcytdp4kJD1CvDnhl/U2++epT/M6nljkS9iFTg1DhUZirEwRUivcFIFIwIhctQv8rNH5hRFgQKgJOKHmhNGNcwX2nT3Ly6GH279nLvv37Obw65MrWNjdu/D+cu7rO3vEq7eZ1Qp25a/8+Thw7yv13HeLYUo06eDaCCCK6S/N38UoyDo4HPHH3MW6kCV7vQcMWQa14QzYm0BLEqKoBe9f2cPzgMfYP1hii1AgKmGU0G6gQJeMKJ/fdw33HTnL1/DVkCK20VB7wUeC5qy/T/DDxL+7/GvctH4emIaeI15HkJfLrUxjlpjOO47tAnBJ//XKPXxinKT5lKLCrZ2qER06f5Pe+9nnWtKQXMtBa5uBowO//5lf5t3/6F1xfv8pdBw/yyL3HeOSBUxwYVwSgAnBHccLCG+knusROo+h8+ux9PBqkS2FkAjMCBgwwagKGkAmLj+hkMwIlnVCiKAPNgKIWqBFEI2eOnObp888wnc3RMbg0SAxMPfH01We41azztQe+ysP7H2DFxwyTlo8feqCvD8YLqOm7bfuvgAP0C0dPIooLJBxRJTVTtiabYLloamtRd2IJWTh71yH+4Lf+GW9fvsZ9J+/l2JH9RaFbJgjknAmiBClOrCILf8a7/KiSqN3xpNRBO6S4AgxEuxC9EzYXaDMAlfRZbwcBEyGLoFkRCwgRlcTpg6c4s+80/3DxaVwCs0EiSmYkERfnre3X+PfP3uSN4xf4jROf5Vh9kOAVRsmZqXaOizmiXfbttmzuL/f4wELj3oN7ZQHanGjdsBCQqOSsXLpylY3tCWurY8xTEZpQEzXg7jx83z08ct89u66aQcrCxtDtUgE8LObZd91AECWEDsJfYDCAlh2fO1cluBT6Qx8i76JK4GAaaFFiVGJJixE8si/s57ce/jpDqfjx+k94O1ynkZbKEyOUUCtBGp597ftcu3aBL9z/ec7uOcuyjHEBzYaYoqKd81eStEjPCvjlHj+XphEpvBQBZvOWxjMWQtEsVc12arixucWx1RWChh2OS8elEQ9l8tw7iLbn2NBxdG5X4X7nPDsl8Vn0GxpAiAXZESF1r3cp6a6oXQTmtgvDLV9T91UFwuJ2nJNr93LkS4e5tHWR71/+AU+fe57NNGFKos6wUkNVO5c23+Y/PfcXvLzyCl86/QWOrRxFCARAXctHVOmEWn7ZLRPw85qnXTyZrc1NLLVoNSSZoFoxb2Zcu7GOHTsKUoNkVMoEuvR58KK2FTqp6DH+XQIjO+St8iPrZCvghSZVQF4U6TgtxRcy3EMHD5aHiKMiHYXDC7cHZdhdWtQXLkdJNQjLYYXTS2Puve8wX7jrM/zgwo95+sKLNDalaWYgRhwoM7/Fi1ef4+bkKg/f8ykeOv4Ia7pSSBgZgmhH/vJdQvvLOz6w0EinZc0gK0y2NtGcCKKkXDLZOcO5c1eYPfQAyyF0fkZZ4LLgO8NRVLxbr8wuMdn1piAd6UsQcCmiIYWUIZ10iEMkE9TAFZfiKOfiapC7d9HOx1A3tNNyLrlYEqEzKaGAim2gkhXuG65x4vQZvnrvl3hr4zzPX/4RP7n6Cut5HUIijiMX/G2uv3KdV869whP3fZYzh8+wFlbJGIpgbsRfpehpt89Q3BXZxcTbWUhzMBcS4C6sz+dMKmckiUggmJByZn2yxdyc5c5qZS9O8+2jJ1T0zD9lR3/fwYaT3rntIhQRQkeo0tuIUNJdp3MhOlLeDs+uEMIWhAbvNZzQEx2s4+/gAVRoPVAZxCTcFQ5w1741zu47xmvHT/Py5Rc5f/VN1tsZ05zITDk3fY0rz53ntetn+dSxR7l7z32MWOqghIx0Tj2hy1xJT1XrJL+I9R0z9U4N5QvGYPHZTHbT3+jm5sMft2ka7/4ZnQPp0qUHbYeR50ryLpOd4NL6LaZ1IEhmrELIjrlx8OB+hlXALBGKPnknp/gd8/DOjyi3fbdjtgR2du3uqPyOnbxIIbzb+0h/MUUW4IATtDOcJj2bg9RdWRxolb26yqeXH+Xh5Qe4fnydn9x4nRfOv8i5m2/Q1DPmcZsfXPseL19+mQf2PcIXz3yZE0vHkFwE0gjdWnf+4YLxaBiCLzZYz97pRYHuuVG2rpSgpNPA5SN9tCbwXc1Tf3tZ+vXYcU7djNB94DcuXOT6pWusDZaQrCQvglfHyIn9B1iGLhv8CQ81F6Tx0C2bFFPacVhzJ0wuRZMKAbdASiAy5HC9yuEjB3jk4DFevPomz158hYuzG0x8wlYyXrzwPJPty3zm5Gc5ffBRBvUQOrZjoERY1gGkRfO8i1bhtkxOIbt3plVw8F3bpY8cREB6/s+HN36mT2P0fkRnGqz7qsrmvOU7Tz9DmmVW4pBtNeaaCW6MonJgeRl1in1w+4RGDX3kpsVMdSqs060Lh12ZAwmXSA5VwXS8GEE3J7QKUrGHI3zhyHEeOvwFLk2u8uqln/DKhZe5vnWBl2++zpWtm/zLT69w38F7MRIDIhBBAnjAOoJXsNxVbewadwiSi5CpurXpzNriNf5OiOFDHD9TaHq1vhPhCK6CifDS+fM8f/5NpB4TWsVqJ0UheSJoZGU07LZH4aDoJxKf2PEn+q3cFS+g7pgUR1k8ggdcHJOEaYJcnPYQCopMGuBpCZkLe+KAvcvLnDl9koePnuXZc8/y6pVXqKwixjEZiCjBHfXU+ZFa0GPpDdGd2vl2IcpUpO5vlUgBEHdMWOfVfQw+jXVIqdkCRCtRi3SLXzK5F2Yz/vb559mIMA4DmBa/wDUh4gyGkaWlUVHt5iQRKvnkBZteRGKX6wxYqZ8Sb9CQio1ul8AVCY5EUHVcDLRFsEK/cFAXCJBDpkktEpRDo338zv1fZ+Pez5IaWBkdojYhmqFuBTlHEY2IFmwpacAl3HGvtwuRUGrIcs4QOrPa+2js+GAfudAAtxXBaUnT4iK0AEG5sLXNnz3197xy4SIsLzObQ6wV0USVE7nZZs/BvQxHhb3vCmj4ROITJTslO75AH7tbAk90uHL3O0o8YIKZYy44dYniVDDNeN2SpSVpwmgJEqi9os6Bg/EIRMieUBHECwJeuBNW6KoUYtg7KzreaWWCOeoQvXCDXIWcDdUBTqSPNT9S8+RetEyQQO5u2gCJJZxNCC9fvsZfPfUd3rh0GYlDPCkaIq21aG7RySZHVkZ86ZGHGMaeAPXJzevKrkfxCTIeSppT4xChY/tVPZ2800hWNIRoARVNoI0NLXNUlAEDlFHnX0dyCCUN54bYpERGVWE02m2rWgQmLvTDu0Lh5Vstd14UUouQUcuoNgVCMAUCyIc/+9K3GrHO4fUuklCKipu0LedvrvPSW+d46pnn2G4ysR6TW6eONWhg1jQMPXH68F6e/NynOXP8SJlUihAuQINP4NhZhkJjaFGmprx9fZuN2ZwkigWBbAzMqNoZ9x7Zx56lGjowMpMwlERgcytx6coGWg2ZtwFTx8lkTxzdN+DoSqAx4c0rm0yzMPcaqFDxLiIqGkTvFJg7nmYpj4Dh7ZS1kXDs0D7GWuAS6cuMNbzzxb/giLttZZ8o3HbnwrUrvPb2JV55/S3evnKVjaaB4QgfjGhMGIRIbJxZs0FVwz974tP89mc/xZKAtxkJnWrvY8VPKCOgRwNKpl4xlGmGP//W83z3ubfQ0RJtGEByxu2UJZnwX/3LL/OVTx1HsqFaNkdtkUGoePGta/wv/8c3mQ/2kjUQI3ieoM0m//rJz3Hsy/dzayPxJ//xWV6/OkerMaJ10fKegMw8RLJKqUbtM/ILmk4RLHNHKkVshk1v8MjJg/y3f/Akdw0DNQu87yOZ8phIXYwf2GxaXjp/ge+99io/vnyRjW1jkCqWWWZJYWYwUcdqJTUJSy1nDu3lK595kIfOnqKW3swp6G5E+ZM5StpCEFMsBDJQA6sVpEbZapcYjjMzm4PtIacBGyHxw4tXeeLh44w0IT6nlRGtKCNgrsIt3cO2LhFlRkiBHJZxF9qwTAUMg7PuFdfigCU11Oa0oSqhM5Cswk0J3hYBkUWWjmiZyhJJlSkDjAHuwtSXGYfAAEM841Qk2anS+jBHDFZC6CTK3z33PH/53e9zPYEvL2NhQJTIPJU3VxUGtLTtnNg0PHLmFL/35c9xbG1cEA/fKcy9zZLuAnM/SaPHYcR3ZLvAbEKQgGqN6LwoSgnEesDUK1584yLXNufcuxZK6K3shLsiSKyxGFCk1FaFSA4tSFjgKh4DOQZES2mPqCySrhEIlghSNI+JkjvfpKalJtFK1fGBAJFefBBa8KYg5lJ9NJpGXRFVrqfEc5cuMV1aZXW0B9URKSU8Z9q2oWkbyHNkNuXw0oAvf+4JvvLYw6zVFY0VUQmivTbd0Y2fQGF5t7Hb9RRYJC+tM1kqhdAVQs31mzd46+1bHF87SEhCiH7HLrkzc3RnRNRlvrrEKF7oImq+A+bufrXsCHUWaFWwDoxUt5L48R7J2Qm0P6qpj+SS0Zu5kFb3MhisMYhrxLZGMVJoSdaSmim2sc7x8UF+67OP8OCxw2ie4SkRwwDQzgZ3H/oTCeb97HFnfmohMFqBKCkbHiLTVvnBC2/x+P2HWKuGBNd3y82/xxCQLsdkseBAXuisrURMjeBFwxlasBuE5IHKW9wHtAxKfCeRhpopQiIWCKBrovKLF7a9c0Q69NlV8XpAdmisBgvEqLTq5CiYGkfWjvPkow9w/2pNTC2WZ4RQbss7CPuXT1j6XX8HUi8CUng7LsUpVRE81sASr567xsUbM9b2Rtx37+r34cTt8r7dheylajMIpJRI1oI6bqlEXgRyiB3BIuHe4J4KOp/nSDsBWyI5NOwkcj86TdONYRCW6gomM8wTrhELTmMJQkA1MkuJq5sbnFo9gDpUsSp1zbtoD+72kWdZP/TRraHe9rygst6R2VVKcWBCoBpxbWvCxeu3uP/AISTnOy/1ngtWaLPSfe+4ZZDEyjhyZl/FqMoEyyhGJtBKwASEiugVbhVojSWDNObMociSJ2pCh3P3d/HhYx2x73ywBJw5cJDzF36Mj4rnPcsZrZWUEnWIbM+m/ODl1xkF4dEj+8GESn0nISl0tvvdgr1PIlDzbktb7r/z0op5oi0lMSiOk7VmYnPeuLJFe/9hokTsAydlpfNVnCrQuQDbHDpykP/hX3+Gw0uKuhO8zGjLTvI6UAQt556ukagkUYUWsdmu9wigPTfxwxsdo9oYAg8eOsA9K0vEtI3HOblqQTJDBOaZajDmapP4y2df4KWNCTONmFSLxOS7Ob+7U/qfzNHvyR1ntb9fRzufoyXQoJRoJoliccQLr5xnY5oQfX/Ktf+TXiz7Z+6JKjrQYGmL5cpZJjOWhoHMGErDijirAqtiLNGwrC1rcc5yNWUpblOHBrwt9ysVpRhoJ4H5YQ7NYogYITtHBpEv3H+Kobegc7wyUm6J5gylIidIgyG3QuRbL7zMuVtT8m6u0G15cdn58S/D2OWX9FPtAF0DSPXcVVAWWoIMai5ev8Vr5y4X8G1XEPDen3lHfEQcUSvJ0G4tGjPmxZta3EjRLI5nAVM8l96ByVLxZTwyD0tsy4ipDJjrgKxD3lvD//S7/Wm/UZOAi6AOgwRn9+/hwbsOo9ubSDZCqLEEmgPRayofEuMSl25O+OYzL/P2ZE4blVYgmZBzce7chdzBVQnDcwMpF95nAhJ47lIV7mwBcygayxyy9dzSBXOhJ4l/eMNLnqZD2hcdSEVKLXhIRGCQhiSFaQTxQG0JZc6kqfj+m7fYBoJkoMHcmFWxCIMLwRPRSklff/1MwIkMrC2RiChNDkxlhYHWDCgNBsQDJrFkvEVKKU4Q0IiEAao1qmNCWEJ1iBZ63GLB3R2sxT2R3ZkDU2DmToLiu1pD8pbs3vlZZR4anDktM2uZtw3ZSuMDA9R7rSBlkVYifO7MSU4fPIg2LaBIXTMzLx/WFLGKOFzm3M1bfPuFl7g2m5E00PZqOgPZkZwRy7hn5gGmITNXI2nh2BgFHq9ECFag8Swd+as3d4sp+PBNnez+ZmdTF30pGZdEMIipIqkwC4JYpM6JqJmcIy9dmHJtmrpC/4yL02rJYhc2shG8sKCte8NSr6VUXZ26I2RXGpbBArUXDqFQ6CreVYPuJFfLdZSAEhEiQQIVUOPU+IKD2PfMKO9iYC2WW9xzR0ErkZZKd/3O1RAyTovQEMh4andT1qQQD7U8PMOh8YDPnDrJgRDR+YS5TclLge2YaZQuLBdYWublS1f49ksvczMnTCB16lwsobnsssrAXMkSacVpJJPVMG+pLFM3idG8pTYjAa1CE0oVQe5ANoGe5/axjh1grU8osjBlEiLXrq1zY31CSUBUiIRCVbBu5y6Atvcj8h+uMTeUViNZAoFM7VOGPmHgpYRZJJI1olIhhIV3oSJURCIDKh0QqxEx6KLWLRZ5LAx81QwiVC6c3bvG1un7+JvnXmK7dtqqpTElpKI2XSpSXZNY5em3riKD1/nqA6fZo112TQGJBVYXZVy4RqDFlJlbV+6SiC6gilqphrQu37LbFIXdc/qPENGX5P9O9lVECHHAxvY6r755mUfuWqMidg0LOi0hBWTr+2Xpx+jh9akRcwro2iU/RSMaBsypuDnLXLq5yfqtGe28ITepKyXWYgnciDkxFHj49AkO7I87gGHfNlXEwRqiVCw5PHH0IFub23z7zTeYV4rGpVJAnwWRyKw1tFrBl2p++NolhvUSXz51FA8BCCQK2JTNkblxa2vGrWbC5a1rXL55kbuPHOKx+x5glQpJmWBOZV5cGil5z36Z+gLFf5yh9B6Pui9cLZFA64FX37jI1ufPsre7QXUjaqSv5aCrS9+NmH/UwzuqRdXjiBoRqZkCr16a8L0XXuLHr13k0o0JWxbIEtFsRUOipXFTgMpaBtbwP/3Xhzm4f4zhxJ3p6FljIFZs+arUfOnUcW5MN3jhxjrJA5oj0SLZFY2KEZlrTa6U775ynizC2iiwvrHFxmzOXIStJrE1d7ZSw1y3mfkm6+uXGV57je9deouvPvg4D+w9xopBMEPMCMWgd6WsuhAc+PgRn0WrkC7Hpt2tuQTCYIU3L17m3KXr7D26H89dMV6fvNUI/bz+HMmGD3yvZqWK1UFyi/gcj2NaqXj27Vt84x/e5EevX+HKjS2UQFUt0dTLtBIJlXXuXXHUkzs5beM+I1c1TuH5xC7tBZ0XL6HPfDmkzJ4q8OQjD9I88zyvXV5Hq+VuMgR1wQyaZFSDZeap4ruvXaKdb0EQcqxoRGlFERmSY007yMxkzpYN2Wy2uHHlNS7MNviNRz7Llw7dy2GUEBTJZTurFCeOrlryH0PZ7C4WVjdEYNq2VHVFNmN9O/Hi6xf51NH9VDEUJ9YNNGJStqWI7QjNR/khuq6jqoJnwT3SZOXbL13gT/76BV690UK9RrW0RtWlKSIVuKOSus/bNUvx0oK3kpbd2bVYkmI70JZJR/bCQDJqxsG64smHH0SaF3nz1oRcR1wLLSA6XfWH0wCtVDBcQ0LAtQhjZcJSUyFmTGVOm+dobkja4svK2+0N/s/v/xVvHzvN7z74eQ7Xa1QxU2dBkiFBF6Rrdi3gxzcWXkr3/k6satrkaBzSNMoLL73F1pcfKc5vzsQq0nY+TXd0yEfu0ziOipKseIMeKrZkwH/+uxf5d9/4AduDA4xW9tF6XWgbUhh+wTKBhMoME8MYQCc0FXMq3yZKXsxAhBJtixQ/ItH5sCp4V+tcmXL3eMDnHznLrRde4a3JFI0BQVFvGAQnt06INTlr8cZdoc0MxJFcbs6DY6klN9uIzKirguKgQlL47lsvsrG9zW8+/BkeXj1GDMVc9Sqm7xjycQqMQ3dSjFA2UjEBIVZM54aHCteaaze2uLXRsqiF7HJw3vkztwEGP1V2ZCGeu79/PwyTYj07oe4qSaYof/XCFf7v77zGTFcQlCrNqCSDGVG04y7HnehpkULR/hOXQ0l2bZvbhH937W9piqglGnAjmHPP2ph/9uj93L2yhEwnqLVddiahmhBPxD56cqMKgeilZ+90aEzrhoYJOW0h0tLQ0gZIXceG2QCevvEWf/zUn/ONN55mg4xFxS3jOePWoaB0tdaJRSOJlvIU6Ktr38foPZT+Rd0sOHjfGIDSSCB25cVIIWynHAi1EpmjgxHrjfHqxSu0ITIKUs6BgLJhut7FeRfPRcRIXf8aRcCdKA0pBlJVUUjhFRKqUlf1Mwjiqbt7lQR5k0CDiPK9l87z7/76R1xrFIYVpnOq2FKRqA3qlNDZFjLZZL69TSORpqpou/UwUZLUpFCTujwZbruI7+xgIf2TUgphEIonvoLwyPKQpQdP8TfP/JjLkzk2qJl5KekwK+UZJdJxWvdCuVChlTmVT2B6i4HNcHHmGmmQrhWH49GRUcXFyTb/s8XPKAAAIABJREFU4dm/5dbkFk+eepzj9QpqTrJM25nCYYqEXObWKmil7I3g9P2R7izrfsfoDYZL7pY0LGw5PkfIGDUeYJRakkesinhysg7JZJbYwDSy5RXff+0yZ06dIKQp6BjrDgARN5JrMd2waO3WSM3QE8Ez5pmoc67OA9944S2WQ8JTv99LRtxkx4VYzsbQlU0dsGWZw2uRx06ssKwJNHK1SfzVd1/l2qZRL41IsoEFI5kX/EXAp9e4e2/k+KE9zAfLfP/ydW7MpywpaDvFbdBBgtqxMjPu7c/GynYKcsu2FS+PY2tjvvb4/fy///Ai59Y3CKv70BBKhsABLTs4tZlhPaYgkxOmzFj3CW1ltKGEdxWRymDgQhKYWouPArcq+PNXfsiV9Zv8wRNf48Rob0E8zQrTPgjWkdRcvCsGKTVaVNJl3N/v8H6fLJ7tjtDMcqlV6v6ixBaZhNC2LRIjWg155c0r7D24v0DyHVWklLnkxfxBwVGly9UVAFCIsULcuHpzmz/5i+eRtoFcGiOJaknNdKiyA4PcMHBlOwzZbqc8fmov9/3RV1mql8jAd1+5ynNvTYnjfQW0dd3pH9VOEd/iN754nCe/cJbj+8dcmsIr/+u32dwYdIFIhpgwm5NJhFgVfFvl/QCsuyyqFzZZdOXY6oivP3aGbz7/Bq/farAQCIMBSJ9ocyqEmBKeW6phYiNvsh7npFHZgVUW6uzUuWi4bA5RaQJYJTTVgO/efJPZ9/+a37r/CT516B6WXKlQskLThbLBjZqyEi2QBCrC7Q2if8an2y0670boMHcyioeaSmE8hJvbW8R6idBFSK4161stL726ThiuMM+hNETIXad12cmEy66UQAEDI2alQizEmmkLEitirbuLyssrpQQE2WfMaEmxJs8yKTihLnn4m3PjqX94hTZGQnDaVql0H5KNgWwR7Bq//1sP8/UvnmKZOQNusX7lFu3GOkscIZgiMidpIueWuhJGg77yK/xsyOMdwLeA5ExoW6ps3LtnhScfP8uDB9ZYnm9RbV8nTNeJ03XC9g3GaYvR9k322ozlZpvZxnWonbaCpkOHtXQRInd5G1Jx0qQKNJUyW6l57uZ5/vdv/QXffO15NoOQuq6eSjmpTvteMgt79MGyVLs1TP91N6JSfJnA3CBWgfuO7WPANmINGsrpM641DRWvvnmpCFiXZNxpmbZr9fsu6r7jwKbsQMDcqWol1Bm0sA3QOaINhGbx3IOSwhLIkEBgLIHYFofirdcv8dbrlxnUYyw3pQtZUmI2dHaTf/X1h/i9L55h2SdI2gYGvHVpnel8jtDSdR8qNCl39o6H7F3qheZ9aZpdwyHEcqFKypE99ywPWH7sJOePrrGR58zNuiIuZRQqRiIsVTXX8jbp5eu8ODtPqp0mW+nCIGWtc0cvGGhEspGnLX0jRlkZcWM78e+f+xbnJ+v87tnPc2wwJqaMJgOt8IUgBQaLFkbvT1h2fbwuXUDpK+hdeyGh5M08grc8eM9dXDgH06ZFq5rWBJeIaOHeJO+Sk1pIW72hv80M7kKHVZSoFUETTTsj1qVxpXcUU1XFzTrmXp+LG2JWEoGSjMqEmEti9PLFm2zPAzYYUMsWQTOpnUC6xYlD8KXHT1AzIXpAwh5+dMH55jPX2ZJAPZyS5y3KAPEBIcH9R/dzYFjhXbDwnl0jbp9SQHa1bpeCHd41VI4cP0jLDn1Bu4v3VKBt9hCrT3P9797m8sacOIiEELAoNDlhwYkuaDYGDpoKMz8LNN6SxpFty/zN68+yfWvCH3z685waL0OTIBSmYab4RmL6vpoiyh1PFppGiie3yPpappFA1oq2nXDP4VXu3j/g/PkZc1E8VIiGggaH0DVS6B3YPrupXeS1E8Iu8lh4SfCKMaxqWrPCJrjtTsvfFaxKcGsRKU0GLDS0NIWfDlxvWiZRyUHZk53AHAlGaq5z5vRJ9o2HpfeyVly8Af/mz37EC28runcPM7YYDwxJFZZgSQNfeOg+lsS7NnDhvYVmwTDrdelui+YUPN0SQjlaJ3Z/0jfv7N3KkVV8av9d/NHnfpP/9PxTXJjPaYaRqWUkBmQR5BZHsergGQKkIIXsFSJpnPj+peew713i9x99ggf23YNZS5bBwlHfubkPhujsNmqLUhIvG6NkiyO4sTIQHjh5mO+ff5PGDTMvqQ/3AjloHzrc5pDcdu1S4mTgGRUnqoI1RaM01vk4vjiwtbQjcVwLjqI+RUOicSXPp8zzgFYL9LCRYRqHoBWSAzm3JDJxVHPkxAkiytWp8OOfXOGb3z3Hc29Oicv7yDKhjg3MpuAZzzPuP3WE++/eA0zBK5D3ZBrs8D365P7u7g8F8yokLjFfgITkDuMIPYdEwTKrQfnq0QfQoPyb7/x/nJ/PqPYsF7XXJqiUpE5wSFrOrmyDkKNAm6iTMoiCHXSem7zE1vd+wj+//8t8/t6vEqgJvf7WXte995B+NXvVf8dvtUC8mCgtBTPS1PDoA6cYffdt5m1n6T2Xakb37lwEv+0NdtcumZQmaS6GavGZWm+xNGXv6jKPnT7KIHRndvZmzLtOpl0H9Co3qMBcR2SHu/cOGXbC6q2VCI2CKZkaWSvcAz96bc618z/htZ+c5/Wr60ziAF0dEG0DaQPaDokWwZxps8ljn3qA1dogTUDXukj1Z05o2XvFMSzh9+5J7ZOd1pmshUXogCiHDhQq0JY0c8Ig8unD97H+eOLPX32et5ttUGNkihnMpHBpYIdPI+7UIowQvJnAygTZb7y9eZ2/evXb3HXwPs4srYCXgvuEEfgA3SoWiC+L+8aLT1MWu2shuVAVmYN7ljmyf5X1C1tINUayo+rQkc5E+04R5dKLEBu6miRdIMdGLhROg73LFX/45GkOVrfrqS47uIAca0p3nRmRuRc2z8intBkGukHNNWBE9kzrQtaIUfH3PziPTGdoMPLSMvOBMbAthjqgSUtUNkTTFPcJX/z0vTx06iDJJrd15nqP7VgiknIscd9J83YWcO+7qFLau/VBTCxCtKA4VwEGQ6JU7LWa3z3xGP/qkc+yR8G8RUJA2xJ+I0ZLQhzGHhk3Qo3TDOZYtcX+ZsKgmWN1xU0yV7Y3Sl88dzRDfwbde49+WcoNR4pJmDtIrhmkQBMy8yoySA1raYpKxVwGLFdwzx6jsquIRhJDsiuZgHUFbr1g9LhM8K57KBGnprYMUjZWDoGpLFO7M7RExKhJVN5Se6IiU2MMMUbs9EMdecuqOAMp4TtaM5FVjOWSF4yCRGPZZgxo0MqpV5bISysEGzCcVqR2hTljNDhV2MDm53j05JD/7l88xPFRQL1CwgqqFYq+l3na2YE/zTt4x893/WBxFEH3xCRiOMGdAc5/cegUcnbO//Xj7/G6TaBSopWzu4cIkryr5oOM0YSWobdUbQOeSRKZ58zWbLt4RG4gYeHEvvfocjX0jWLLsx5FUReSOKaKNi2191WOpRHSkf1DBtqwlTMShmRrCNJr5N5x6SMm38kUFxi6i8w60M5LdaS4I1Z0SqmH2pnT3S11izbUciCsdC6ElB1rPkR8SDDtSGCFByTCIlhpKmXYls2lGkpw096knV3n0bMH+S9/+zMcHRUWokrVme9yIx8bNaXs5TKBjZak32hq/M7RT/GH93+RkQlb3pJ6skbr1KZgjmkRGrByWIWWQzxEwC2zub0JSNnScFs4+2GMnWXvkpHd2t974jjjQY3ktmuD9uG80/sZShGEXllKZ7sUiG5EzwQD9QHuYzJjWkal5DcGcoAJLfPoqM5h+xo6vcnjZ47y3/z+1zhzeLU7wKQTxl25r4+Pcps7foYWJ3cuziAqMm/46t0PMBtE/u2Pvs2lyU2G4yFZM23Hdiv7PncJUUAF1XL+QFC4NV1nyoxlWerC5A+/MeTuILm/8t2HD3D04BpX39xGB+Mdx+NjGAsHHnrghh43UO9KbnoimGhpqC2p5L3SDCUxDMpsPqVptjl7eA9f+NQTfPnx09y9HEhtg2rRQobcVrb8MfK0d2xVBBoRJpVDcKrk/M6B+9n7QOCP/+FvuDiZMBtHPARigmE2BpZxNaqQSd4fC1RaZd+arLORNhmFUdeN98NXoLsP9ei/Xx1WnDpxF8/85BxxuJ+ek/SzDfqHM4wO+umddaEjrFHCcjFQw2lKdYcIwRuk2WApz7A8Z7mqWTm4yoNnHubLj5/ixJ4BlYOnGbWUagozOvbhzif6+IQm7KorcmFIaQo6VcXFGcxbvnLwFPFzyv/29Dd4obmFrVaQC05SmyNtog4dT8VLTkdFmMwmzNoCbonbB4mbfr7R7fAaOH3PXewdX2LDEhK1dCN3f88M+4dxCy6lRqsHVGuMFiWrkNVwaXBvCFUkTRvqmPn6F07z+NERMcKB0TLjPWusrPR9c6AilQIDN9ASg/ZJ0n58bEKTgb7KeOSgCUYiaAzMxZnWxsjhif0n2XisZeuFb/HW5gTRiAFBleCZ2KYSceRyqFgMkVk7ZaOZkEcl1luExh/BZu/TDP3l79q3j71LNevrMzSOi0stHz0bePci2q4HQPYMXsy5qjJPDZU4WMvpew7w5TP7uxcWvdh6CeODGyqZnTrjosp2H1oPHzNHuw/Te6K2tM6wcWqHqQpTBWvmfPHAaf77x/85jw8OMpgl2gATaYhRiCWLthNRBGHWzrixdRPrmHUftl/R7+rFfQt08Rx7V8cc3LtCbpuCZiulq9WHewvvGL1mgJ15FYqCG1UVkcKBysmRMIK4xCw7r79xvvtQU7Ap2WZonlEzJ0gq1F+pMKqCoXR41e6TCj6+6Mlh2D1coI3gddF7gwS1C3MBD4HxvOUra8f5wwe+yNHhKpN2ShoFTApU7yKEGCgU5EzyxNZkC/8IJMbf8aT/ScnGjwWOHz1IVLCcS/sQ99tquz+KsWBZdhFTOZSsmMw9S8U3ia7gQ7INyYyYW8VP3rrCzXnLDGfmmSaEEhh5S+E9KYlIku54xUUXdL/tvT+2UbLGO9rGI1AV5vyI4ueIKqEqdVCfO3SS//FLv81n4xpLN7cgZCaDRCN9jZRgGCkmNrfXqSiNmK1Dkntbn7vpuH0Z39+iLhIoEnFKQV9fnKpemjM+dPcqK6N5V681xCgn8gbru0wUNHZhNYv/X+rN+uCgKynfnTh9r1E2SURdqNzpT+47vGfMMFTMbEAb1rAsDEJiFIzXL17nmy9eIMkYictU5pAMOkBUcmESaocRWc6Q2/LoeLQfn9D0+lTK5NTd0x5BDgJDhIGE0uEpllNwHxsf4o/OfIaTXtO2W0wGmRwgZCd2wFcKmWneAtrSeKibh91Hjjl0Z2/6nRvnZ9+2g+ZyAotbIHofI0UURXLL6aNL3HUg0qY5yWOhVDqFxqmJLBH3uHjTrgK6lDHrTpK2/1lf8+39vPVjd9xPJmOl4sPpmiVkjMzZ+45w7PAK87Y0RBqqI80GwyBkHfIf//Ylnnr1OlmEKBHXmrlHshsiGaHFySQy2bot5wnzjJM+9rqz9zH8Hf8fPnSEpeESaoGQofKC+Rb8QchWOlO0lLJiNboW8F2Kgx2qw874+b2OHjkuRJvM2tIyJ08cRdIMvDjqpfdz/x4fvqnq/Zcdp19L8hhh/zjw5cfvZVW2GKdbxLbFGJLCGtR7ubnZ8sf/4Zv88V/+kB9dnbARIm2IZB2RdYlGhrQSyRqwqqaNAyzsxEwfdz39+x6ycO0yozhibWkPunme0JbDKNydpIJ1wNWkmbFtc8aSiaKdmvdFohC4Pfv3C40eeZbSWg44dfwQa4NLbFuDBzArHnPBUT4K/2ang+hOPVjpFBoEPv/w3fzgBy/wyoVLyPgg24xoc6QKRl3BNG/yZ9/5Md9+8RyfOnWcQ2sDBqHwoU20EOSyEQxqy3zhkZMcPzgC8idXaHp7ZmaMw5ijB47w9I0foVah7azwkLVomhgD17ducWO+yZ7RPqqubUZfe7SzZh+OYu3TCn0fVgPuPbLGviWYbjZI6NuudQ2RduW4PjTx8Z0vC3PmilsiiHF4HHnyi2e48KdPsWlFW7RaozhmDUEdGY250gjf+MEVhpZREo4VU6wR3ImWGWKcPHEPJw72hvkTPsQLV+zw2iFWqmWmaZPKAzk4LY6ZMQiRZj7ne6/8kOX7xxwZHCzYFFp4KOaohNLg4I6k308zUr67vW3PAZHb01qL88OBfUs1d61VXLjV4GGJ7IWiGYIXwrzfmRLrnBOnO7S+0F13/ua9xKvczO4mCaqCWDkGRBG+9OgZLmxN+NOnXkZ1hRhGSHIqrRBz2sawMCQMA2Yt1ptWUdBSqkuakawtBLTuM3+yfJo7HVSH/jSmw2uHWa2W0UYW/StNSxI0uDEYVzz9+rN86+WnuOE3aLUlieEqpSRDdl188R7vJjKyaGu7c77ArsSAvPN1hrMnRk4e3oN6Q+6L8KUTPrd35K12rtudYalFCN5/pN6bb7/tJ4p2ebeWSo0nv/I4X/viA+jsAjp7m5FOEG+wnInUVB5xyaTYkqpMiuVR5m9O0jkWm8Ie7MYnTNPsRpF0oXvNjZVqhSUdc60FgnbVC0IUZSjCPE0Ie8c8/fZzBHV+88EnGYVA9sxQqt144Pu6DaBrJ1YI9N61GNlZ1T6ELwtXAw+eOkr9w0u0XTmuUk6jk06IRAKLS/gdLv8HtlsFrfW+BQqUyo6uGN+AxjNjVX7/q4+xWgW+8e1nuTlZh2ovouNSZeEzTFpcGxZnCkvs1Gsm+JRSQbvD0fhkaZqfsqpKIGrF4f2HOy0DHkrVX3BnEIQYjHmY0y4bz7z5HN9+5u+Ypbac++B2B1v3/dyHFNzFC2vRuq8la/xu9zzj5N37ObB/jXkyWoPUdcTKZiXx1+sW6f2bHS5N6VH4AX0eKcxqoe26AZUa5dLLMCJaMUiZgyT+8EsP8j//4dd47OwBsszYsDlT28Z9G/FCZMcCZgEzJSfFsuBtSfns9uU/WZpmET7evsCanUGMnDx8L8+++TTb3izalKlLiTbJxFB4Nm0Nz114hnp5xGfPfAGRAWpWzE6HSBfzsKMr+mEUH8TTlNo2CO0EMxjYiGB1aSafjVISaOAR/f/LO9PmuK4zv/+ec869vWJfCZKguIiLRFEKbcvW5kXy2PFkqdiVqrzMm3wQf4F8grxMTVU8ldjjmdgjl62xFsvSSJRkbRR3UCBBEiCxNrr7LmfJi3MbAGU7siszCVV5qrqIRgPdxD3PPedZ/s//T2Soa9cNJ/YPcf3mBRr1YVSId7C4HOM92vUpgdIFjN8mKXskKsH4AuW7NGzAuBbeD8gc45YUgroPgLV3umsXdFt9J7gKeBVhZYYAZQFiOXNoH/vnD/Dah3d468JNVjd7qG5Gv9encK7CLUcaXI+gvCNxkeCBspqUD7IrEvZAWFXRdBVFhwkgFkKZ4xqeO3T46zd+wqXNj6CmqaUJGkcNhwoOEYUNKU4MPmQkeYNnjn6H5w5/laEAKhdEN/AKCskxylWU8INBW/CUdMvAwqebbG53kaQX1QmdQSmF9oYTR2cZGyli6d4OgYJcPF40d++usfjpTUJaJxODQ0gkkDjHwZkJ5mbG6OWWC9dX2O6VGJOglEVJiSthqN7m+JFJksQgocSIx9skjq+Z2L9PdxqLhkoCPoJLQ5xuQJmKbCDSZ5dBoSqqEIUB6+lQcNMawr0e2dYmfVdgQ1UsRKKelEiktBPNsQNTzIw0gPDgOk1AxWF+C9gcmzq2tOelq6/y6wu/QDcTTKLRyqN8SRJiad9JQikmjsL2M6ZkmK8e/hJPHn6ahh8lOA1GsJITpf9i+S8EXY27dinKQCNtV7tRAaTkwKCm611AqU2MCOKGkaptYb2POJQKdlkQ94BBgRFXEKwlqBKTNIml+4Fl1fM4chJ3ihwhw7sGFoljui5BkYPyIA32st6oUDVNRBEGCro44sh+rORqb8Dm9OixmY4x7KH1mSClHLwfe4YHApXc4edihP8f26D1oDUBT4rhwMQsdanhfIXkrYLOmGQqnCgICmVTUpMR9E0+ubnOSLPOozPPxoTRO4xOYY+GZPyoQAgljaSCcYVA4bsUQWOMpvQBbwOJovq03aKhpkSJJ/goPRhEgzIRJhFCdOLgKgC+EGwPoY1HE1RBUCUhKIxolE52VOVCGelmE6Nwrl/NR9k9l2gQKQ2OK13lVVUU52PnfWfGU+JrQScMuBaxjiBu99iWmLH64HGeuBuGeLyL/Lljuf/sFjORvad0XE2FqlgzJ+rjTDbGWXfriAilL6t6SSVCWhXddCioJZZ6K6fod3l/4VW01Dg+/ShpqCMhUk58Vl9JiaL0wo1PV0hqhpl9TXzwLCysMDbeYnJkGFf4eDfrmDZHgdeS4CyYBkZSXHA4V6AlRJIAH4nKfJVaa6PAxSzHhijM3u0L1xaXyYttkjLj+KEJxseH2cwTfOEYatTwld6BloF77FRpYhthJ0v0VUqmdm6L3RqyJSssb125xJfmDzHcNoiqrrgLKB1XIL57wOUlKI3WcWd8sLInYFA+uq8EV2UbGsVoOsL+0X3UnI7sWvgdMa+AVLNXOWmyTiMt8E6h04ROvsR7F3/JrfWriBjwMaWPe1S8YCFAkKij9Le/fpu/eeVdMlVnO7P8/OcvsXRzKf6sgHMJPpgY2HpifKES+l5zp1fSsRJ1orzHe4uTBKuTanl9BEiFHB0sOpTU0dy8tcxP/+5lfvPeZd76+CrLG9t41eS9y0v86O9/TddpLIoeCV2nqx5lnLPywVH4QB4Cpd+tD3nrccFXZFBRJog0JbOel379JrdX1kDrKsVWRO48HXmfPYhKkCRF6RjTwYOWPf2BwlmcOoi7SIIwrFrMT8yzcOcqpeujkpgOD+ScxVuUyqnXNmKqHkZwNidJc7L+XTq9ddxYHE+JUJEYCw1aylY0pTb41gTX721zve+ZMAmeGoiJOZMShFpslqoKWWADJqmxtNbjb3/5W/7iua9yem6UUEaCAiuKDKirqFAXbIYOAXSKUj72rJ1nZnaW7/3g60ymMKIynM+YPzhLe6iGURYTubcQrbABpGJDtRgyFLVEduIuyhKhHnn42CGSxyAElZKkQwymDFxQ1dFUQRFU9KMBveTe3eXBcpo9trPxVo1HgkI7EK2Zn5hnOB0i9704OiKgxMS0OuQ0EosxRYU7EJRPCaVlcnQfs1MH4rsLeOtQidz3oQGFDR6VNulR8tHVJb5x4iBWNaJuJILSirX1gld++xq5DXz7hefY10qxHl5/9xPeu7SEMe8w+vRpDs2OsL61zUvvvcvivT6PnzzGl0/Pk0pK8FHm0KKxGHJp0JM2aU0YN6BtESlF+iW9jTWa83WSoFjdtrz8xjnod3nhmSeZmhjDo+l2c371+gdsr6/y/JNnODA7w8ZGn5deeY2N7jaPnXmKR44cYKAuE2gQSKop2TgvNmhrDKrie6ElA3ugjqew99yt/pc7ni4KnEI5YaI1zuToBOJdbAjKgFrQkkpJXTs0SYXs2ySVwFjtII8d/iZj6VxsZKqSoH3sDA9Yq/Ak2JjD+JK5iSEuXbzOWq+ApIaVOG261i356c9+QzcryYPnxVfeIistHk9reJja0BjtsUlMmkKwBF8yOjbG5L4ZXjl3ntubPYKklEFR2oD1MSAPpkbfJly/0+PS4l3KfoZguLXS4Z33LmJLCJLw5rlPWO10mTuwH2VinOF84Bf/8FsWl9eYmJnG1OpxFzWayX37GJqY5KVX32V5vUDQeDQuRBnJeDBF+RMVbDX+MhBj9HtXBXjAnOYPWWR62/PMQ4MG+yfmdu4MVeFadICaUSR4JNQJgNZdQtHl6L4nmB/7MoQ2MaSuIAx757gDCCVJKKHocGz/GC1lWbi+BEmdsnLgT5fucGXxFs9+6wWe/vo3WLhxlzsrq9SU5vChgzQabR4/8yhTE8OErMf46ChPPn6Sx04dIw2WzsoKDRx11ydxPZp0aeJo2pLu8hI//fmb/PXPXmJprYOlRpE08K1pchWzrbu9QGtiP89++QmGx0ZxQbhzd5WVe+t8+9tf5/mnv8TU5DjeeeqtBmfPPMGJk6fZ6PS5vbxGZPwTVNBU9BWoYBFfxlckMoHgbeVElvt4hP/vLf/nm8B9+2AEM0pVew2VmH2c1J4dnqShWxTeYAuFDgptHGmqQOWIWMQGQpYyPXyMo/seI6EdHUMFfMgiaykQ6S4CAY34OqlAobskw8LZqUN8uniPrk5xPlZSOtsZpt2g1TD0nYe0zXpfOEJAZZuEMiOEEpxB0jq3NhwvvvUuTmucS1C6jieyoWoxeG8RbUm85fDYCC/86zOMJRmT7TK2CJxA7mImJvD0Ew/zo79/ib8qu/zbbz7FaKpZW9ug2dSMjTUpQiC1JRKEle0ur5z7gCyziDMoncQ6jM1o2X5FxRkAG3kCB4xiwm7j9oHeaf5AmXGAUIOI/UXF3GqkNU5DDaPKKE1cTwOpyVGqC/Sq0n2dtn6Is8e/w0g6V80lx4qMSD1WRyvWSsTFixe3H3KX07eOk4cOUfQzNvp9TFqvnEwhWmI4pRSBBJVGgJKWPjUTadCMMgQx/Pf/+TprWxnPP3+GoclpumWIsYQyYBKCJARSHFA3mqOTbfZPjVOrRxBaTSlSFwiuwPmChw+M8R9+8F0uLizxzoeXY+yn4uJHHHbcPVWtxmtv/Y7SpTz7zNcYGR6lrDS2ApYajrK0RAGTUHXmq8fg2Ba1GxxX9mA5zefaoGNkaKcTjNanCLmlbnrUzD0atU2U70Qkvqvhtxs8duSbzLROI75Z/bqr7hyFoAniGXDJDC5GsIG61NGFMNnUjLQSVm8vklZNn9l9EzhXsLq2ws2lZUQc42MtPAahxvbmOnkvR0TIbaDf7zMx2iQvYG1tizSJIC0vkeTR6wh/st6S+x69Apz3FU9EjaK0eBUzHiuGXhmYnRg+Q8IRAAAOu0lEQVTi4WOHWVndIAP2HdjPdq/LxxcuVSwUCaWHlbsbTE0Oo43Q2d4iRFAsolJKmyPiKyhsdIxYwOP+DuVn7IE6nj7XBMRHzv96MszcxCEW7p2nrkuMxGkEhSBlHd+vc2DsUeYnT6N8iwo+zIBkWnzlASrGTTv4lgCJFpLgSF1GHTg8O0GDLsZleGBuZpRTR2f51a9+Ra5afOnxM4wOGTyekfERpsdavPbyq5z8/gtMDTc5ceQQ5y5dodPfwvU3d9hYYgpsK37ggEiJMTng8CJIla3FAmHsKSGKd955n/PXF+kVJd/75jNoYHSoyfFjR3jxF7/k4kcf8Z2nn+Lhg/s4feoob7/7ATev3cDlW9SMxwA6KIwqos5BVQ/fhVft6Rzf92/17MHqPX3m+U58Ws0RCSinEBsoa8L5tU/4xe/+G9Jaotnawvd71MIort9mLJnn62f/FRP1IxjfRmzUAsAM6LriBXJEZtEEh4RaZBcNfS6vd6E+zLHhGhu9PtdXO8xPDDHcSMkkIc8zbn66yLbUOH50nuEgaFWSKeHG3R7r91Y5PT/NUCOlVyacX1gkpIrRoXHGmgnjDYMKOUEqQLyqsdXJ2d7ImJuZJE0clh5OamxsKrrdHrPTQxgNt5aWuXVvnZHJSQ4fmEJcSUCRBeHa4g1snnN4bo7RoTY9F7h67VMkCK1mm/GxNsPtlLy03Lm1ycT4KKNDBiMlu8CuWLfa21nfsxxfHKfZeclGBvAyCSyXS7z4wY/olBdJkg66FBqyD7s9wpMnn+eR/WcAwYQ6uDRWgoWdwXhBV+4SU20hBZsRwhadpE1BnZFygyRp4Gkg9LHWUUqDho7BYR8TZ82tJSgfpQhJq1ZkURWbUlBR+2ow2CbeAxlBlRX0qY6u7nZfCqLja1BHkcY/PYD3GalKQDRxmR0hZBHSqus77Mm7eir3NxgDHhci4ZQaYJNC4A+pgyq5/yDaabX8OWv6IJhocJIDXTb7S1i/FZuANiFVo/S24eD+Yzw0dxIJpmILzxFVMmhJRDeMoKX7QzxiL0E8pS8pgquGkRzeZWAtYCJxkcsIvh8zPJdByEHiMuiQgasC7KDAxVYCFGjKSFo0mFaocsQQFGVZgu+jqrQ3Rl4OXA9sBDtoAVf0sbkD5wiuQOEx4jAVB3DAYwaPYGMB1EeUnpBFFtXggU2Uj1kWv38l+CzR5MC+cE4TQhz677l1Pl74R7JyBaQElZDnnma7wYmj86RV/KNCnRDinRkhaK7audIIHwiDTblq8aoUaJCqIZQkJHoCVJuYhqZkISEfBI0M4JvRAZ0YLGYHrGCpRDRC7CfHKk9eIUCiFlNJiqVetSgUpXOgdPwajQsCvgRKrIOyem+TaJTSoNIYVIcKdhXi5CcMOtuyW16vJiQDQggKT4nHxZ6bVzsqx7uqMX/YvliBMFRD+JrF5Wusbi5CvY8yAZxBJxrHNtfuvMf47AyNZBxfapQ2eO8RnUMFsgikhFCBl/ZyPHhNkCHOL9zj03sdxrNthkbqnH70YWoq4dxHl0nrDZ45sQ9CFGpNJGo0l0EoRJFIlOZwpDsklkGoeHjjQkb4c4Ij4c76Nlcu3eQrTxwjSergqh6YqNjN1gWucDgTJwXEw73b6yQjbdKGRusUo5NYZ6riESdR3jqR3UnWQVN3hzC0up67+Om9XfM/bg/4TjOAO8aOLRUnzUr/Bp8svolTyyjTx1XQglIgCzmffHqBNy+9ykrvOiEJeA84RbAptox3frx8HogFtKgKHisYPiheffMTXn39ItcWl7m9vBElxQUu31hlcekeDk1W3atWUlAG7S0138OTs6UdN7OSe9ZSGIXzgsLj0eRYgoQI2rY9Pv7gQ9586y0+On85Mn2FDBXiPLiECMPQWmEiDSS9fpcf/+SnfPzxhQhxRfBB44Om8J5SPIWPx5RQ4nBRKQeJ1Py4OPpMC0h2mFnjQyIMpboRBrb34HqwdprfA5YPbokYH2hR5C7jd5ff5s7GJRpTPUqB0htsAKUDhgQfUi6ufcDd7lXOHnqKE9PPof0U3muUKlGUUd4nsgJVd2ckABKTRgk/r3jksZP8xxeOEDwkqk9JjdQoGhJDTedzpCrgbWeBpikR26WsJyx1C/7r37zBN558mOeOH0T5CEi3qk7PF9ScZyTJkNxxaP9+Dpw8hfSzSHOvhWATjI4czVuFo21ScDkqONKhFt/7/l9SazRwrozUJqIpHOQ2x6QWwaBDDVfCtleYuoAVasEjkuFpIjSiYI3sXYDdzPKP2YPlNJ9jgYBWCUf2naZbLnJ7+x2oO1AFWjtEeWyZolRCmnbZzt7nxupVmnKH/ePfJTETuNABaYDUwJldzplBsTzExY3F0EANQGUQNtEyRur7pKLjrqIUeWH5zT9+yPU7HY6dnOerj+zDOMftK/dYudrjIznP0TRw7KF5Lt7NePviFbLOBsfn9vPU4w+x2i25cneDpYsXeWh2hrl90zTEUzjPa29cofRdOuv3GJ0+yjNnj9AWRxfh3NV7nHxolunxJjnCnS3LO//4DuX2DU4/8TDHDp9mYyPjd+9e4NPVHtNzYzz/1ZMkPokAMPaAtXac5U+zB/x4ut9ChJtzeOoU33z8+xye+BqhN4pxSeT/pwfSQ1SGCZbxVoNWc5m17K+4duc/083fRg/gjvQi3wdUs9YOjwVlscEhOnBj6Q7/8NZHnL+6imWKPjX60mLbp5SqTiENfvvxJ1xdXeGRZx/h795+l99d76BVyoFxRT0tOHTgANOjI0DBer7FL18+R76dcWT/DAHh9fev8/HFW5w5dZQ3f/shH16+RWIi+9dbF25xa6vg+PET/PjVy7x9YZVUNHlR8tK5Ba7c7kbguBf+x0vvs7yR8ZWzTzA1No4LGiuBA8cnOXn2IK+99waXbyygU0A5dhR8g+L+mZzPty+U0wAQAs5a2nqOp079gCcO/0vScgrJE5T1aFWg6GB8YKo9RUMbjOrQLd/gyu3/wt3ui3iWkYqPLmY/AiFyyPggiBKUUWxtbnLh0hVu3l2hlAgxz9BYk1IAG17zwcI67YkDCDXyXLNw+y5aadqtEUI6wejMPoZHR4iXusb8zCT//rvPcWCiCcDa+gaPnTjA00cmOTU/wfrKCpqSZsippZqzj5/i0SMHaI1Os9XJMWTUQoFuTWBVA4Bby2ucX1zjXzx5lsOHjjI+OkbhHMPDLYYn5ylkhLQ5Rz83IA18qLhogPuJ1/40+0IcTwOgMxLwwZIoCCGlqQ5y9qFphltTvH/1F3T6CyTNHB86jLWHaKYdNFuIsyQCVi6zeG+d7d5tDo79JUYdQ6SGc+B9gqpUTJyHIs85eeIo/+nbJ/ChxLCJMETd96h7TQPoOkvo9riycoPt25vMNVJmxup4Sgol9E3Kho28LoLB5oGRVp1WEsD5yHrhckaGYyN0uGXoFdvoCteSmBj8ii3AB4xYIEMHwTmPq9SIN7c6mHqT9nCb4HuEEEiMZunWFj9+8Rx6dJqybOCp4Xy8loPmAfi9Qc2fZF8IpwF2jlyRinjH11Be0FLn4amvUE9Szi+8zMrmR9QbfYZaS6T1DRJZRXvwxRiEJiVrrG/9CmW7jA2dpdaaw5gZgmtR+jaJTkEMWg3qsyAYxCdoJSR4GioOjmi3ifLrfOvZJ/nKqSPkNiAGbFijMBm2tozUD+FFo33AmCikkYvQNAoXAoV4OmVBB+jYAlNLcdTIBazX5E7jTB1RUtVsG5QEEgOJRG1jozVSdHFFgYghigTAy6+9RqPp+Df/7nl+8rOXKd0WWk0SfAyUdzAEu2j0P8m+OE6zxzyRsl1VJQXvDYdGzzD16Axvn6/Tyc/RatxFyTq+iHDPKK5aIsoR2GRj82Wy4hz0GtjiENoeYXrmGermEBJaOJuTbRd0epA5S6uRIkrRc4pOZvEI9fow+x46xAcXljh76jipeBKKmOGYGrro019fo3QziAg1PEWe0Q+KegAjQrNR4+LCEkdPHeTqnQ2+8vjDFAh5iLrnhEAeBNVfJ9g2gTqlLnDdFXQxDUwyNztBw21x6eOLPDx5Eh8USkF/u8vU3BRF17Jya4Xasf3AQJN0sNfs7jl/qukf/vCHP/wnXtN/QtuLyNrtvEb8ia4U4Aq0cmhfp6nG2Te5n3bNRCBUDsrWUa6NEo2XTSAj1QmGjCAr9O0m2z3NePsI48MnUdICqXH5TofVe122Fhe4efcG++ZGSNMmN5e3GGs3OLp/nIJAe3SWa5fvcf7SLdY2NpgdMdSTGlpP0V1NuH3lA+ZnxpgYHWVtfYveVo/jxw5RM4q6WBppwsKNO1xaWKKd1PjWl08xVjMUfc+dm0scOTDBaLvOvevXODI7xNzcJGVpubVwnRMPTTM9PUQtTRlu1FlcWODqwkWSesL02CTOKq5dvMXqpiU4w6OH55kebUKIqn6I7ExX/DmO82A1LH/PdkdLYr3fRylnTNVwK4EuoHBFCxU0ypSgb5MXG2x2PmC79zpZfi3Ol6mEoLo4t0FNUoyeJJjDjI1+jYn2lxB1CB8iDmXZJ/T6Ge1uh1q9zlhbRynlQlETaKc9rOTkqk2ZJVzf6FKvJRxta3QosLpJXmg6nbsMt9uYVOFcRijrSJpgRDBhE500WN4WVro95sZHmVAZweaghtjuZaQtHWvW/YzECLqhKayi1y1RaYJp6B0NmbWtnE5vg+HhOo20hRbD1uYamRhq7SEaoWBE54govGoSRA0SyD9rs3nAnWZgu1vpAHgoO9+Pvd7gddUAdMRZXgNs48MyWblCL+uQZTmeDKMDzXqLWjJLovZjzAhQI4QEkUht4mVXqih+lCdUmVV8HhugEcUfe1CeXZThjhhFZc47dFXPj68Bwca/ZK9Qe3CE4KOA++8dH5H2JCIP76+ysOffQec6ykKz5+dCbOAK/J9EJl8Qp/k885/5OlY14zisJVDgyIgONkDtKRQtoFX93v+u5/LFq0z8c9oXMhC+3/7IQlcEPw6FaIMKaXVHy84jinjtOtzg/pE/MwX9/83+F488zlKyhE+GAAAAAElFTkSuQmCC";
        }
    }
}