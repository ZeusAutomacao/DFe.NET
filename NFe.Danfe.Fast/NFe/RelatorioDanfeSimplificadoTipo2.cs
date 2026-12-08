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

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DFe.Classes.Flags;
using DFe.Utils;
using FastReport;
using FastReport.Barcode;
using FastReport.Utils;
using NFe.Classes;
using NFe.Classes.Informacoes;
using NFe.Classes.Informacoes.Destinatario;
using NFe.Classes.Informacoes.Identificacao.Tipos;
using NFe.Classes.Informacoes.Pagamento;
using NFe.Danfe.Base;
using NFe.Danfe.Base.NFe;
using NFe.Utils;

namespace NFe.Danfe.Fast.NFe
{
    /// <summary>
    /// Monta o DANFE Simplificado Tipo 2 (NT 2026.003 v1.00) com objetos nativos do FastReport,
    /// mantendo texto e QR Code vetoriais na visualização, impressão e PDF.
    /// </summary>
    internal class RelatorioDanfeSimplificadoTipo2
    {
        private const float LarguraPapelMm = 80f;
        private const float MargemMinimaMm = 2f; // item 3.3
        private const float LadoQrCodeMm = 25f; // item 3.4: 22mm de conteúdo + 3mm de margem segura
        private const float ConteudoQrCodeMm = 22f;

        private const float FonteNormal = 6.5f;
        private const float FonteMenor = 6f;
        private const float FonteDestaque = 9f;

        private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

        private readonly nfeProc _proc;
        private readonly Classes.NFe _nfe;
        private readonly ConfiguracaoDanfeNfeSimplificadoTipo2 _configuracao;
        private readonly string _familiaFonte;
        private readonly float _mm;
        private readonly float _largura;

        private int _contadorNomes;
        private BandBase _ultimaBanda;
        private ReportPage _pagina;
        private bool _viaEstabelecimento;

        public RelatorioDanfeSimplificadoTipo2(nfeProc proc, ConfiguracaoDanfeNfeSimplificadoTipo2 configuracao)
        {
            _proc = proc;
            _nfe = proc.NFe;
            _configuracao = configuracao ?? new ConfiguracaoDanfeNfeSimplificadoTipo2();
            _familiaFonte = !string.IsNullOrEmpty(_configuracao.FontPadrao) ? _configuracao.FontPadrao : "Arial";
            _mm = Units.Millimeters > 0 ? Units.Millimeters : 96f / 25.4f;
            _largura = (LarguraPapelMm - MargemEsquerdaMm - MargemDireitaMm) * _mm;
        }

        private float MargemEsquerdaMm
        {
            get { return Math.Max(_configuracao.MargemEsquerda, MargemMinimaMm); }
        }

        private float MargemDireitaMm
        {
            get { return Math.Max(_configuracao.MargemDireita, MargemMinimaMm); }
        }

        /// <summary>
        /// Em contingência ainda não autorizada a NT exige a 2ª via, que fica no estabelecimento
        /// </summary>
        public bool PossuiSegundaVia
        {
            get { return EhContingenciaPendente() && _configuracao.SegundaViaContingencia; }
        }

        public Report Criar(bool viaEstabelecimento)
        {
            var relatorio = new Report();
            relatorio.ReportInfo.Name = "DANFE Simplificado Tipo 2";

            AdicionarPagina(relatorio, viaEstabelecimento);

            if (PossuiSegundaVia && !viaEstabelecimento)
                AdicionarPagina(relatorio, true);

            return relatorio;
        }

        private void AdicionarPagina(Report relatorio, bool viaEstabelecimento)
        {
            _viaEstabelecimento = viaEstabelecimento;
            _ultimaBanda = null;
            _pagina = new ReportPage
            {
                Name = NovoNome("Pagina"),
                PaperWidth = LarguraPapelMm,
                PaperHeight = 297f,
                UnlimitedHeight = true,
                LeftMargin = MargemEsquerdaMm,
                RightMargin = MargemDireitaMm,
                TopMargin = 2f,
                BottomMargin = 2f
            };
            relatorio.Pages.Add(_pagina);

            // Divisão I - Cabeçalho
            DesenharCabecalho();

            // Divisão VIII - contingência abaixo do cabeçalho, entre bloco de linhas
            if (EhContingenciaPendente())
                DesenharFaixa("EMITIDA EM CONTINGÊNCIA", "Pendente de autorização");

            if (_configuracao.DocumentoCancelado)
                DesenharFaixa("DOCUMENTO CANCELADO", null);

            // Divisão II - Produtos/serviços
            DesenharItens();

            // Divisões III e III-A - Totais e IBS/CBS/IS
            DesenharTotais();

            // Divisão IV - Consulta pela chave
            DesenharConsultaChave();

            // Divisões V, VI e VII - QR Code, consumidor e identificação da NF-e
            DesenharQrCodeConsumidorIdentificacao();

            // Divisão VIII - Mensagem fiscal
            DesenharMensagemFiscal();

            // Divisão IX - Mensagem de interesse do contribuinte
            DesenharMensagemContribuinte();
        }

        #region Divisão I

        private void DesenharCabecalho()
        {
            var banda = NovaBanda();
            var x = 0f;
            var largura = _largura;
            var alinhamento = HorzAlign.Center;
            var logo = _configuracao.ObterLogo();

            if (logo != null)
            {
                var larguraLogo = 13f * _mm;
                var alturaMaximaLogo = 10f * _mm;
                var proporcao = Math.Min(larguraLogo / logo.Width, alturaMaximaLogo / logo.Height);
                var imagem = new PictureObject
                {
                    Name = NovoNome("Logo"),
                    Bounds = new RectangleF(0, 0, logo.Width * proporcao, logo.Height * proporcao),
                    Image = logo,
                    SizeMode = PictureBoxSizeMode.Zoom
                };
                banda.Objects.Add(imagem);
                banda.Height = Math.Max(banda.Height, imagem.Height);

                x = larguraLogo + 1f * _mm;
                largura -= x;
                alinhamento = HorzAlign.Left;
            }

            var emitente = _nfe.infNFe.emit;
            var documento = !string.IsNullOrEmpty(emitente.CNPJ)
                ? "CNPJ: " + FormatarCnpj(emitente.CNPJ)
                : "CPF: " + FormatarCpf(emitente.CPF);

            var y = 0f;
            y += Texto(banda, Html(documento) + " <b>" + Html(emitente.xNome) + "</b>", x, y, largura, FonteNormal, false, alinhamento, true).Height;
            y += Texto(banda, EnderecoEmitente(), x, y, largura, FonteNormal, false, alinhamento).Height;
            Texto(banda, "DANFE Simplificado Tipo 2", x, y, largura, FonteNormal, true, alinhamento);

            Espaco(1.2f);
        }

        private string EnderecoEmitente()
        {
            var ender = _nfe.infNFe.emit.enderEmit;
            var endereco = JuntarPartes(new[]
            {
                ender.xLgr,
                string.IsNullOrEmpty(ender.nro) ? "S/N" : ender.nro,
                ender.xCpl,
                ender.xBairro,
                ender.xMun,
                ender.UF.ToString()
            });

            if (!string.IsNullOrEmpty(ender.CEP))
                endereco += ", " + FormatarCep(ender.CEP);

            if (_configuracao.ImprimeFoneEmitente && ender.fone != null)
                endereco += " - Fone: " + ender.fone;

            return endereco;
        }

        #endregion

        #region Divisão II

        private void DesenharItens()
        {
            // Colunas: Código | Descrição | Qtde UN | Vl Unit | Vl Total
            var xCodigo = 0f;
            var larguraCodigo = _largura * 0.14f;
            var xDescricao = larguraCodigo + 0.5f * _mm;
            var larguraDescricao = _largura * 0.52f - xDescricao;
            var xQuantidade = _largura * 0.52f;
            var xValorUnitario = _largura * 0.69f;
            var xTotal = _largura * 0.84f;

            var cabecalho = NovaBanda();
            Texto(cabecalho, "Código", xCodigo, 0, larguraCodigo, FonteMenor, true, HorzAlign.Left);
            Texto(cabecalho, "Descrição", xDescricao, 0, larguraDescricao, FonteMenor, true, HorzAlign.Left);
            Texto(cabecalho, "Qtde UN", xQuantidade, 0, xValorUnitario - xQuantidade, FonteMenor, true, HorzAlign.Right);
            Texto(cabecalho, "Vl Unit", xValorUnitario, 0, xTotal - xValorUnitario, FonteMenor, true, HorzAlign.Right);
            Texto(cabecalho, "Vl Total", xTotal, 0, _largura - xTotal, FonteMenor, true, HorzAlign.Right);

            foreach (var det in _nfe.infNFe.det)
            {
                var prod = det.prod;
                var linha = NovaBanda();
                Texto(linha, prod.cProd, xCodigo, 0, larguraCodigo, FonteMenor, false, HorzAlign.Left);
                Texto(linha, prod.xProd, xDescricao, 0, larguraDescricao, FonteMenor, false, HorzAlign.Left);
                Texto(linha, prod.qCom.ToString("#,##0.####", PtBr) + " " + prod.uCom, xQuantidade, 0, xValorUnitario - xQuantidade, FonteMenor, false, HorzAlign.Right);
                Texto(linha, prod.vUnCom.ToString("#,##0.00##", PtBr), xValorUnitario, 0, xTotal - xValorUnitario, FonteMenor, false, HorzAlign.Right);
                Texto(linha, prod.vProd.ToString("N2", PtBr), xTotal, 0, _largura - xTotal, FonteMenor, false, HorzAlign.Right);
            }

            Espaco(1.2f);
        }

        #endregion

        #region Divisões III e III-A

        private void DesenharTotais()
        {
            var det = _nfe.infNFe.det;
            var total = _nfe.infNFe.total;
            var icmsTot = total != null ? total.ICMSTot : null;

            LinhaValor("Qtde. total de itens", det.Count.ToString(CultureInfo.InvariantCulture), false);

            var valorTotal = det.Sum(p => p.prod.vProd);
            LinhaValor("Valor total R$", valorTotal.ToString("N2", PtBr), false);

            var vDesc = icmsTot != null ? icmsTot.vDesc : 0m;
            var vFrete = icmsTot != null ? icmsTot.vFrete : 0m;
            var vSeg = icmsTot != null ? icmsTot.vSeg : 0m;
            var vOutro = icmsTot != null ? icmsTot.vOutro : 0m;

            if (vDesc > 0) LinhaValor("Desconto R$", vDesc.ToString("N2", PtBr), false);
            if (vFrete > 0) LinhaValor("Frete R$", vFrete.ToString("N2", PtBr), false);
            if (vSeg > 0) LinhaValor("Seguro R$", vSeg.ToString("N2", PtBr), false);
            if (vOutro > 0) LinhaValor("Outras despesas R$", vOutro.ToString("N2", PtBr), false);

            var possuiNovosTributos = DesenharIbsCbsIs();
            var possuiAcrescimoDesconto = vDesc > 0 || vFrete > 0 || vSeg > 0 || vOutro > 0;

            if (possuiAcrescimoDesconto || possuiNovosTributos)
            {
                var valorAPagar = icmsTot != null ? icmsTot.vNF : valorTotal + vFrete + vSeg + vOutro - vDesc;
                if (possuiNovosTributos && total.vNFTot.HasValue)
                    valorAPagar = total.vNFTot.Value;

                LinhaValor("Valor a Pagar R$", valorAPagar.ToString("N2", PtBr), true);
            }

            Espaco(0.8f);
            LinhaValor("FORMA PAGAMENTO", "VALOR PAGO R$", false);

            var vTroco = 0m;
            if (_nfe.infNFe.pag != null)
            {
                foreach (var pag in _nfe.infNFe.pag)
                {
                    if (pag.detPag != null)
                    {
                        foreach (var detPag in pag.detPag)
                            LinhaValor(DescricaoPagamento(detPag.tPag, detPag.xPag), detPag.vPag.ToString("N2", PtBr), false);
                    }
                    else if (pag.tPag.HasValue)
                    {
                        LinhaValor(DescricaoPagamento(pag.tPag.Value, null), (pag.vPag ?? 0m).ToString("N2", PtBr), false);
                    }

                    if (pag.vTroco.HasValue)
                        vTroco += pag.vTroco.Value;
                }
            }

            Espaco(0.8f);
            LinhaValor("Troco R$", vTroco.ToString("N2", PtBr), false);
            Espaco(1.6f);
        }

        private bool DesenharIbsCbsIs()
        {
            var total = _nfe.infNFe.total;
            if (total == null)
                return false;

            var vCbs = total.IBSCBSTot != null && total.IBSCBSTot.gCBS != null ? total.IBSCBSTot.gCBS.vCBS : 0m;
            var vIbs = total.IBSCBSTot != null && total.IBSCBSTot.gIBS != null ? total.IBSCBSTot.gIBS.vIBS : 0m;
            var vIs = total.ISTot != null ? total.ISTot.vIS : 0m;

            if (vCbs <= 0 && vIbs <= 0 && vIs <= 0)
                return false;

            Linha(LineStyle.Dot);
            var recuo = _largura * 0.25f;
            LinhaValor("(+) CBS R$", vCbs.ToString("N2", PtBr), true, recuo);
            LinhaValor("(+) IBS R$", vIbs.ToString("N2", PtBr), true, recuo);
            if (vIs > 0)
                LinhaValor("(+) IS R$", vIs.ToString("N2", PtBr), true, recuo);
            Linha(LineStyle.Dot);
            return true;
        }

        #endregion

        #region Divisão IV

        private void DesenharConsultaChave()
        {
            TextoLinha("Consulte pela Chave de Acesso em", FonteNormal, true, HorzAlign.Center);

            var urlChave = _nfe.infNFeSupl != null ? _nfe.infNFeSupl.urlChave : null;
            if (!string.IsNullOrEmpty(urlChave))
                TextoLinha(urlChave, FonteNormal, false, HorzAlign.Center);

            TextoLinha(GeraChaveAcesso(), FonteMenor, false, HorzAlign.Center);
            Espaco(1.6f);
        }

        #endregion

        #region Divisões V, VI e VII

        private void DesenharQrCodeConsumidorIdentificacao()
        {
            var urlQrCode = _nfe.infNFeSupl != null ? _nfe.infNFeSupl.qrCode : null;
            if (string.IsNullOrEmpty(urlQrCode))
                throw new InvalidOperationException(
                    "A URL do QR Code (infNFeSupl.qrCode) é obrigatória para o DANFE Simplificado Tipo 2 (NT 2026.003).");

            var lado = LadoQrCodeMm * _mm;

            if (_configuracao.LayoutQrCode == DanfeSimplificadoTipo2LayoutQrCode.Centralizado)
            {
                var bandaTexto = NovaBanda();
                DesenharConsumidorEIdentificacao(bandaTexto, 0, _largura, HorzAlign.Center);

                var bandaQrCode = NovaBanda();
                bandaQrCode.Height = lado;
                AdicionarQrCode(bandaQrCode, urlQrCode, (_largura - lado) / 2);
                Espaco(1f);
                return;
            }

            var banda = NovaBanda();
            banda.Height = lado;
            AdicionarQrCode(banda, urlQrCode, 0);

            var xTexto = lado + 1f * _mm;
            DesenharConsumidorEIdentificacao(banda, xTexto, _largura - xTexto, HorzAlign.Left);
            Espaco(1f);
        }

        private void AdicionarQrCode(BandBase banda, string urlQrCode, float x)
        {
            var margemSegura = (LadoQrCodeMm - ConteudoQrCodeMm) / 2 * _mm;
            var conteudo = ConteudoQrCodeMm * _mm;

            banda.Objects.Add(new BarcodeObject
            {
                Name = NovoNome("QrCode"),
                Bounds = new RectangleF(x + margemSegura, margemSegura, conteudo, conteudo),
                Barcode = new BarcodeQR
                {
                    ErrorCorrection = QRCodeErrorCorrection.M,
                    Encoding = QRCodeEncoding.UTF8,
                    QuietZone = false
                },
                AllowExpressions = false,
                AutoSize = false,
                ShowText = false,
                Text = urlQrCode
            });
        }

        private void DesenharConsumidorEIdentificacao(BandBase banda, float x, float largura, HorzAlign alinhamento)
        {
            var y = 0.8f * _mm;

            // Divisão VI - Consumidor
            foreach (var linha in LinhasConsumidor())
                y += Texto(banda, linha.Key, x, y, largura, FonteNormal, linha.Value, alinhamento).Height;

            y += 1f * _mm;

            // Divisão VII - Identificação da NF-e e protocolo
            var ide = _nfe.infNFe.ide;
            var identificacao = string.Format("NF-e nº {0} Série {1} {2}",
                ide.nNF.ToString("D9"),
                ide.serie.ToString("D3"),
                ide.dhEmi.DateTime.ToString("dd/MM/yyyy HH:mm:ss"));

            if (EhContingenciaPendente())
                identificacao += _viaEstabelecimento ? " - Via do Estabelecimento" : " - Via Consumidor";

            y += Texto(banda, identificacao, x, y, largura, FonteNormal, true, alinhamento).Height;

            if (EhContingenciaPendente())
            {
                // Divisão VIII - contingência abaixo da identificação, protocolo suprimido
                y += 0.8f * _mm;
                y += Texto(banda, "EMITIDA EM CONTINGÊNCIA", x, y, largura, FonteDestaque, true, alinhamento).Height;
                Texto(banda, "Pendente de autorização", x, y, largura, FonteNormal + 0.5f, false, alinhamento);
                return;
            }

            var infProt = _proc.protNFe != null ? _proc.protNFe.infProt : null;
            if (infProt == null)
                return;

            y += 0.5f * _mm;
            y += Texto(banda, "<b>Protocolo de autorização:</b> " + Html(infProt.nProt), x, y, largura, FonteNormal, false, alinhamento, true).Height;
            Texto(banda, "<b>Data de autorização</b> " + infProt.dhRecbto.DateTime.ToString("dd/MM/yyyy HH:mm:ss"), x, y, largura, FonteNormal, false, alinhamento, true);
        }

        private IEnumerable<KeyValuePair<string, bool>> LinhasConsumidor()
        {
            var dest = _nfe.infNFe.dest;

            if (dest == null || (string.IsNullOrEmpty(dest.CPF) && string.IsNullOrEmpty(dest.CNPJ) && string.IsNullOrEmpty(dest.idEstrangeiro)))
            {
                yield return new KeyValuePair<string, bool>("CONSUMIDOR NÃO IDENTIFICADO", true);
                yield break;
            }

            if (!string.IsNullOrEmpty(dest.CNPJ))
                yield return new KeyValuePair<string, bool>("CONSUMIDOR CNPJ: " + FormatarCnpj(dest.CNPJ), true);
            else if (!string.IsNullOrEmpty(dest.CPF))
                yield return new KeyValuePair<string, bool>("CONSUMIDOR CPF: " + FormatarCpf(dest.CPF), true);
            else
                yield return new KeyValuePair<string, bool>("CONSUMIDOR ID ESTRANGEIRO: " + dest.idEstrangeiro, true);

            if (!string.IsNullOrEmpty(dest.xNome))
                yield return new KeyValuePair<string, bool>(dest.xNome, false);

            string cep;
            var endereco = EnderecoConsumidor(dest, _nfe.infNFe.entrega, out cep);
            if (!string.IsNullOrEmpty(endereco))
                yield return new KeyValuePair<string, bool>(endereco, false);

            // Em linha própria: a quebra automática do FastReport separa o CEP no hífen
            if (!string.IsNullOrEmpty(cep))
                yield return new KeyValuePair<string, bool>(cep, false);
        }

        private static string EnderecoConsumidor(dest dest, entrega entrega, out string cep)
        {
            cep = null;

            if (entrega != null && !string.IsNullOrEmpty(entrega.xLgr))
            {
                if (entrega.CEP > 0)
                    cep = FormatarCep(entrega.CEP.ToString("D8"));

                return JuntarPartes(new[]
                {
                    entrega.xLgr,
                    string.IsNullOrEmpty(entrega.nro) ? "S/N" : entrega.nro,
                    entrega.xCpl,
                    entrega.xBairro,
                    entrega.xMun + " - " + entrega.UF
                });
            }

            if (dest.enderDest == null || string.IsNullOrEmpty(dest.enderDest.xLgr))
                return null;

            var ender = dest.enderDest;
            if (!string.IsNullOrEmpty(ender.CEP))
                cep = FormatarCep(ender.CEP);

            return JuntarPartes(new[]
            {
                ender.xLgr,
                string.IsNullOrEmpty(ender.nro) ? "S/N" : ender.nro,
                ender.xCpl,
                ender.xBairro,
                ender.xMun + " - " + ender.UF
            });
        }

        #endregion

        #region Divisões VIII e IX

        private void DesenharMensagemFiscal()
        {
            if (EhHomologacao())
            {
                Espaco(0.5f);
                TextoLinha("EMITIDA EM AMBIENTE DE HOMOLOGAÇÃO - SEM VALOR FISCAL", FonteNormal + 0.5f, true, HorzAlign.Center);
                Espaco(0.5f);
            }

            var infAdFisco = _nfe.infNFe.infAdic != null ? _nfe.infNFe.infAdic.infAdFisco : null;
            if (!string.IsNullOrEmpty(infAdFisco))
            {
                TextoLinha(infAdFisco, FonteMenor, false, HorzAlign.Left);
                Espaco(0.5f);
            }
        }

        private void DesenharMensagemContribuinte()
        {
            if (_configuracao.ExibirTotalTributos)
            {
                var icmsTot = _nfe.infNFe.total != null ? _nfe.infNFe.total.ICMSTot : null;
                var vTotTrib = icmsTot != null ? icmsTot.vTotTrib : 0m;

                if (vTotTrib > 0)
                {
                    TextoLinha("Tributos Totais Incidentes (Lei Federal 12.741/2012): R$" + vTotTrib.ToString("N2", PtBr),
                        FonteMenor, false, HorzAlign.Center);
                    Espaco(0.5f);
                }
            }

            var infCpl = _nfe.infNFe.infAdic != null ? _nfe.infNFe.infAdic.infCpl : null;
            if (!string.IsNullOrEmpty(infCpl))
                TextoLinha(infCpl, FonteMenor, false, HorzAlign.Center);
        }

        private void DesenharFaixa(string titulo, string subtitulo)
        {
            Linha(LineStyle.Solid);
            TextoLinha(titulo, FonteDestaque, true, HorzAlign.Center);
            if (!string.IsNullOrEmpty(subtitulo))
                TextoLinha(subtitulo, FonteNormal, false, HorzAlign.Center);
            Linha(LineStyle.Solid);
            Espaco(1f);
        }

        #endregion

        #region Helpers de layout

        /// <summary>
        /// Cada linha lógica do DANFE é uma banda encadeada (ReportTitle + ChildBand) que cresce conforme o texto
        /// </summary>
        private BandBase NovaBanda()
        {
            BandBase banda;
            if (_ultimaBanda == null)
            {
                var titulo = new ReportTitleBand { Name = NovoNome("Titulo") };
                _pagina.ReportTitle = titulo;
                banda = titulo;
            }
            else
            {
                var filha = new ChildBand { Name = NovoNome("Linha") };
                _ultimaBanda.Child = filha;
                banda = filha;
            }

            banda.Height = 0;
            banda.CanGrow = true;
            banda.CanShrink = false;
            _ultimaBanda = banda;
            return banda;
        }

        private void Espaco(float alturaMm)
        {
            NovaBanda().Height = alturaMm * _mm;
        }

        private void Linha(LineStyle estilo)
        {
            var banda = NovaBanda();
            banda.Height = 1.2f * _mm;
            var linha = new LineObject
            {
                Name = NovoNome("Separador"),
                Bounds = new RectangleF(0, 0.6f * _mm, _largura, 0)
            };
            linha.Border.Style = estilo;
            linha.Border.Width = estilo == LineStyle.Dot ? 1f : 0.75f;
            banda.Objects.Add(linha);
        }

        private void TextoLinha(string texto, float tamanho, bool negrito, HorzAlign alinhamento)
        {
            Texto(NovaBanda(), texto, 0, 0, _largura, tamanho, negrito, alinhamento);
        }

        private void LinhaValor(string rotulo, string valor, bool negrito, float recuo = 0f)
        {
            var banda = NovaBanda();
            var larguraValor = _largura * 0.35f;
            Texto(banda, rotulo, recuo, 0, _largura - recuo - larguraValor, FonteNormal, negrito, HorzAlign.Left);
            Texto(banda, valor, _largura - larguraValor, 0, larguraValor, FonteNormal, negrito, HorzAlign.Right);
        }

        private TextObject Texto(BandBase banda, string texto, float x, float y, float largura, float tamanho, bool negrito,
            HorzAlign alinhamento, bool html = false)
        {
            var objeto = new TextObject
            {
                Name = NovoNome("Texto"),
                Bounds = new RectangleF(x, y, largura, AlturaLinha(tamanho)),
                Text = texto ?? string.Empty,
                Font = new Font(_familiaFonte, tamanho, negrito ? FontStyle.Bold : FontStyle.Regular),
                HorzAlign = alinhamento,
                VertAlign = VertAlign.Top,
                WordWrap = true,
                CanGrow = true,
                AllowExpressions = false,
                Padding = new Padding(0),
                TextRenderType = html ? TextRenderType.HtmlTags : TextRenderType.Default
            };

            banda.Objects.Add(objeto);
            banda.Height = Math.Max(banda.Height, objeto.Bottom);
            return objeto;
        }

        private static float AlturaLinha(float tamanhoPontos)
        {
            return tamanhoPontos * 96f / 72f * 1.2f;
        }

        private string NovoNome(string prefixo)
        {
            return prefixo + (++_contadorNomes);
        }

        private static string Html(string texto)
        {
            return string.IsNullOrEmpty(texto)
                ? string.Empty
                : texto.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        #endregion

        #region Helpers de dados

        private bool EhContingenciaPendente()
        {
            if (_nfe.infNFe.ide.tpEmis == TipoEmissao.teNormal)
                return false;

            var infProt = _proc.protNFe != null ? _proc.protNFe.infProt : null;
            return infProt == null || !NfeSituacao.Autorizada(infProt.cStat);
        }

        private bool EhHomologacao()
        {
            return _nfe.infNFe.ide.tpAmb == TipoAmbiente.Homologacao;
        }

        private static string DescricaoPagamento(FormaPagamento formaPagamento, string xPag)
        {
            if (formaPagamento == FormaPagamento.fpOutro && !string.IsNullOrWhiteSpace(xPag))
                return xPag;

            return Enum.IsDefined(typeof(FormaPagamento), formaPagamento)
                ? formaPagamento.Descricao()
                : ((int)formaPagamento).ToString("D2");
        }

        private string GeraChaveAcesso()
        {
            var chave = _nfe.infNFe.Id.Substring(3);
            var blocos = Enumerable.Range(0, (chave.Length + 3) / 4)
                .Select(i => chave.Substring(i * 4, Math.Min(4, chave.Length - i * 4)));
            return string.Join(" ", blocos);
        }

        private static string JuntarPartes(IEnumerable<string> partes)
        {
            return string.Join(", ", partes.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));
        }

        private static string FormatarCnpj(string cnpj)
        {
            var digitos = SomenteDigitos(cnpj);
            if (digitos.Length != 14)
                return cnpj;

            return string.Format("{0}.{1}.{2}/{3}-{4}",
                digitos.Substring(0, 2), digitos.Substring(2, 3), digitos.Substring(5, 3),
                digitos.Substring(8, 4), digitos.Substring(12, 2));
        }

        private static string FormatarCpf(string cpf)
        {
            var digitos = SomenteDigitos(cpf);
            if (digitos.Length != 11)
                return cpf;

            return string.Format("{0}.{1}.{2}-{3}",
                digitos.Substring(0, 3), digitos.Substring(3, 3), digitos.Substring(6, 3), digitos.Substring(9, 2));
        }

        private static string FormatarCep(string cep)
        {
            var digitos = SomenteDigitos(cep);
            return "CEP:\u00A0" + (digitos.Length == 8 ? digitos.Substring(0, 5) + "-" + digitos.Substring(5) : cep);
        }

        private static string SomenteDigitos(string valor)
        {
            return string.IsNullOrEmpty(valor) ? string.Empty : new string(valor.Where(char.IsDigit).ToArray());
        }

        #endregion
    }
}
