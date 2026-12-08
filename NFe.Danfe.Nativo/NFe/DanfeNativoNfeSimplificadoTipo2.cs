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
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Text;
using DFe.Classes.Flags;
using DFe.Utils;
using GraphicsPrinter;
using NFe.Classes;
using NFe.Classes.Informacoes;
using NFe.Classes.Informacoes.Destinatario;
using NFe.Classes.Informacoes.Identificacao.Tipos;
using NFe.Classes.Informacoes.Pagamento;
using NFe.Classes.Servicos.Download;
using NFe.Danfe.Base;
using NFe.Danfe.Base.NFe;
using NFe.Utils;
using NFe.Utils.NFe;
using NFeZeus = NFe.Classes.NFe;
using ZXing.QrCode.Internal;

namespace NFe.Danfe.Nativo.NFe
{
    /// <summary>
    /// Geração do DANFE Simplificado Tipo 2 (tpImp = 6) conforme NT 2026.003 v1.00.
    /// As unidades de desenho são pixels a 96 DPI (300px ≈ 79mm de largura).
    /// </summary>
    public class DanfeNativoNfeSimplificadoTipo2
    {
        private const float LarguraPagina = 300f;
        private const float Margem = 8f; // ≈ 2,1mm (mínimo de 2mm por lateral, item 3.3)
        private const float LarguraConteudo = LarguraPagina - 2 * Margem;
        private const float LadoQrCode = 96f; // ≈ 25,4mm (item 3.4)
        private const float ConteudoQrCode = 84f; // ≈ 22mm, restante é a quiet zone
        private const float EspacoQrCodeTexto = 6f;

        private const float FonteNormal = 6.5f;
        private const float FonteItens = 6f;

        private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

        private readonly Dictionary<string, Font> _fontes = new Dictionary<string, Font>();
        private NFeZeus _nfe;
        private nfeProc _proc;
        private Image _logo;
        private FontFamily _familia;
        private float _y;
        private ConfiguracaoDanfeNfeSimplificadoTipo2 _configuracao;

        public DanfeNativoNfeSimplificadoTipo2(
            string xml,
            ConfiguracaoDanfeNfeSimplificadoTipo2 configuracao,
            string font = null,
            bool viaEstabelecimento = false)
        {
            ViaEstabelecimento = viaEstabelecimento;
            _configuracao = configuracao ?? new ConfiguracaoDanfeNfeSimplificadoTipo2();
            _familia = _configuracao.CarregarFontePadrao(font);
            _logo = _configuracao.ObterLogo();
            CarregarXml(xml);
        }

        /// <summary>
        /// Identifica a 2ª via em contingência com o texto "Via do Estabelecimento" (item 3.1.9)
        /// </summary>
        public bool ViaEstabelecimento { get; set; }

        /// <summary>
        /// Em contingência ainda não autorizada a NT exige a 2ª via, que fica no estabelecimento
        /// </summary>
        public bool PossuiSegundaVia
        {
            get { return EhContingenciaPendente() && _configuracao.SegundaViaContingencia; }
        }

        public void Imprimir(string nomeImpressora = null, string salvarArquivoPdfEm = null)
        {
            var printCupom = new PrintDocument();
            printCupom.PrinterSettings.PrinterName = !string.IsNullOrEmpty(nomeImpressora)
                ? nomeImpressora
                : printCupom.PrinterSettings.PrinterName;

            if (!string.IsNullOrEmpty(salvarArquivoPdfEm))
            {
                printCupom.DefaultPageSettings.PrinterSettings.PrintToFile = true;
                printCupom.DefaultPageSettings.PrinterSettings.PrintFileName = salvarArquivoPdfEm;
                printCupom.PrintController = new StandardPrintController();
            }

            printCupom.PrintPage += (_, e) =>
            {
                var larguraImprimivel = e.PageSettings.PrintableArea.Width;
                if (larguraImprimivel > 0)
                {
                    var escala = larguraImprimivel / LarguraPagina;
                    e.Graphics.ScaleTransform(escala, escala);
                }

                GerarDanfe(e.Graphics);
            };

            var viaOriginal = ViaEstabelecimento;
            printCupom.Print();

            if (PossuiSegundaVia && !viaOriginal)
            {
                ViaEstabelecimento = true;
                printCupom.Print();
                ViaEstabelecimento = viaOriginal;
            }
        }

        public Bitmap GerarBitmap()
        {
            return GerarBitmap(1f);
        }

        /// <param name="escala">Fator de resolução (1 = 96 DPI, 3 = 288 DPI)</param>
        public Bitmap GerarBitmap(float escala)
        {
            if (escala <= 0) escala = 1f;

            using (var medida = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(medida))
            {
                ConfigurarGraphics(g);
                GerarDanfe(g);
            }

            var altura = (int)Math.Ceiling(_y + Margem);
            var bmp = new Bitmap((int)Math.Ceiling(LarguraPagina * escala), (int)Math.Ceiling(altura * escala));
            using (var g = Graphics.FromImage(bmp))
            {
                ConfigurarGraphics(g);
                g.Clear(Color.White);
                g.ScaleTransform(escala, escala);
                GerarDanfe(g);
            }

            bmp.SetResolution(96f * escala, 96f * escala);
            return bmp;
        }

        public void GerarImagem(string filename, ImageFormat format)
        {
            using (var bmpFinal = GerarBitmap(3f))
            {
                bmpFinal.Save(filename, format);
            }
        }

        public void GerarJPEG(string filename)
        {
            GerarImagem(filename, ImageFormat.Jpeg);
        }

        public void GerarPNG(string filename)
        {
            GerarImagem(filename, ImageFormat.Png);
        }

        private static void ConfigurarGraphics(Graphics g)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = SmoothingMode.None;
        }

        private void GerarDanfe(Graphics g)
        {
            _y = Margem;

            // Divisão I - Cabeçalho
            DesenharCabecalho(g);

            // Divisão VIII - contingência abaixo do cabeçalho, entre bloco de linhas
            if (EhContingenciaPendente())
                DesenharFaixaContingencia(g);

            if (_configuracao.DocumentoCancelado)
                DesenharFaixa(g, "DOCUMENTO CANCELADO", null);

            // Divisão II - Produtos/serviços
            DesenharItens(g);

            // Divisões III e III-A - Totais e IBS/CBS/IS
            DesenharTotais(g);

            // Divisão IV - Consulta pela chave
            DesenharConsultaChave(g);

            // Divisões V, VI e VII - QR Code, consumidor e identificação da NF-e
            DesenharQrCodeConsumidorIdentificacao(g);

            // Divisão VIII - Mensagem fiscal
            DesenharMensagemFiscal(g);

            // Divisão IX - Mensagem de interesse do contribuinte
            DesenharMensagemContribuinte(g);
        }

        #region Divisão I

        private void DesenharCabecalho(Graphics g)
        {
            var x = Margem;
            var largura = LarguraConteudo;
            var alinhamento = StringAlignment.Center;
            var yInicio = _y;
            RectangleF areaLogo = RectangleF.Empty;

            if (_logo != null)
            {
                const float larguraLogo = 50f;
                const float alturaMaximaLogo = 36f;
                var proporcao = Math.Min(larguraLogo / _logo.Width, alturaMaximaLogo / _logo.Height);
                areaLogo = new RectangleF(x, _y, _logo.Width * proporcao, _logo.Height * proporcao);
                x += larguraLogo + 4;
                largura -= larguraLogo + 4;
                alinhamento = StringAlignment.Near;
            }

            var emitente = _nfe.infNFe.emit;
            var documento = !string.IsNullOrEmpty(emitente.CNPJ)
                ? "CNPJ: " + FormatarCnpj(emitente.CNPJ)
                : "CPF: " + FormatarCpf(emitente.CPF);

            TextoComposto(g, FonteNormal, x, largura, alinhamento,
                Trecho(documento + " ", false),
                Trecho(emitente.xNome, true));
            Texto(g, EnderecoEmitente(), FonteNormal, false, x, largura, alinhamento);
            Texto(g, "DANFE Simplificado Tipo 2", FonteNormal, true, x, largura, alinhamento);

            if (_logo != null)
            {
                g.DrawImage(_logo, areaLogo);
                _y = Math.Max(_y, yInicio + areaLogo.Height);
            }

            _y += 4;
        }

        private string EnderecoEmitente()
        {
            var ender = _nfe.infNFe.emit.enderEmit;
            var partes = new List<string>
            {
                ender.xLgr,
                string.IsNullOrEmpty(ender.nro) ? "S/N" : ender.nro,
                ender.xCpl,
                ender.xBairro,
                ender.xMun,
                ender.UF.ToString()
            };

            var endereco = JuntarPartes(partes);

            if (!string.IsNullOrEmpty(ender.CEP))
                endereco += ", " + FormatarCep(ender.CEP);

            if (_configuracao.ImprimeFoneEmitente && ender.fone != null)
                endereco += " - Fone: " + ender.fone;

            return endereco;
        }

        #endregion

        #region Divisão II

        private void DesenharItens(Graphics g)
        {
            // Colunas (relativas à margem): Código | Descrição | Qtde UN | Vl Unit | Vl Total
            var xCodigo = Margem;
            const float larguraCodigo = 40f;
            var xDescricao = xCodigo + larguraCodigo + 2;
            var fimQuantidade = Margem + 196f;
            var fimValorUnitario = Margem + 240f;
            var fimTotal = Margem + LarguraConteudo;
            var larguraDescricao = Margem + 148f - xDescricao;
            var inicioQuantidade = Margem + 150f;

            var y = _y;
            var alturaCabecalho = new[]
            {
                TextoEm(g, "Código", FonteItens, true, xCodigo, y, larguraCodigo, StringAlignment.Near),
                TextoEm(g, "Descrição", FonteItens, true, xDescricao, y, larguraDescricao, StringAlignment.Near),
                TextoEm(g, "Qtde UN", FonteItens, true, inicioQuantidade, y, fimQuantidade - inicioQuantidade, StringAlignment.Far),
                TextoEm(g, "Vl Unit", FonteItens, true, fimQuantidade, y, fimValorUnitario - fimQuantidade, StringAlignment.Far),
                TextoEm(g, "Vl Total", FonteItens, true, fimValorUnitario, y, fimTotal - fimValorUnitario, StringAlignment.Far)
            }.Max();
            _y += alturaCabecalho;

            foreach (var det in _nfe.infNFe.det)
            {
                var prod = det.prod;
                var quantidadeUnidade = prod.qCom.ToString("#,##0.####", PtBr) + " " + prod.uCom;

                y = _y;
                var altura = new[]
                {
                    TextoEm(g, prod.cProd, FonteItens, false, xCodigo, y, larguraCodigo, StringAlignment.Near),
                    TextoEm(g, prod.xProd, FonteItens, false, xDescricao, y, larguraDescricao, StringAlignment.Near),
                    TextoEm(g, quantidadeUnidade, FonteItens, false, inicioQuantidade, y, fimQuantidade - inicioQuantidade, StringAlignment.Far),
                    TextoEm(g, prod.vUnCom.ToString("#,##0.00##", PtBr), FonteItens, false, fimQuantidade, y, fimValorUnitario - fimQuantidade, StringAlignment.Far),
                    TextoEm(g, prod.vProd.ToString("N2", PtBr), FonteItens, false, fimValorUnitario, y, fimTotal - fimValorUnitario, StringAlignment.Far)
                }.Max();
                _y += altura;
            }

            _y += 4;
        }

        #endregion

        #region Divisões III e III-A

        private void DesenharTotais(Graphics g)
        {
            var det = _nfe.infNFe.det;
            var total = _nfe.infNFe.total;
            var icmsTot = total != null ? total.ICMSTot : null;

            LinhaValor(g, "Qtde. total de itens", det.Count.ToString(CultureInfo.InvariantCulture), false);

            var valorTotal = det.Sum(p => p.prod.vProd);
            LinhaValor(g, "Valor total R$", valorTotal.ToString("N2", PtBr), false);

            var vDesc = icmsTot != null ? icmsTot.vDesc : 0m;
            var vFrete = icmsTot != null ? icmsTot.vFrete : 0m;
            var vSeg = icmsTot != null ? icmsTot.vSeg : 0m;
            var vOutro = icmsTot != null ? icmsTot.vOutro : 0m;

            if (vDesc > 0) LinhaValor(g, "Desconto R$", vDesc.ToString("N2", PtBr), false);
            if (vFrete > 0) LinhaValor(g, "Frete R$", vFrete.ToString("N2", PtBr), false);
            if (vSeg > 0) LinhaValor(g, "Seguro R$", vSeg.ToString("N2", PtBr), false);
            if (vOutro > 0) LinhaValor(g, "Outras despesas R$", vOutro.ToString("N2", PtBr), false);

            var possuiNovosTributos = DesenharIbsCbsIs(g);
            var possuiAcrescimoDesconto = vDesc > 0 || vFrete > 0 || vSeg > 0 || vOutro > 0;

            if (possuiAcrescimoDesconto || possuiNovosTributos)
            {
                var valorAPagar = icmsTot != null ? icmsTot.vNF : valorTotal + vFrete + vSeg + vOutro - vDesc;
                if (possuiNovosTributos && total.vNFTot.HasValue)
                    valorAPagar = total.vNFTot.Value;

                LinhaValor(g, "Valor a Pagar R$", valorAPagar.ToString("N2", PtBr), true);
            }

            _y += 3;
            LinhaValor(g, "FORMA PAGAMENTO", "VALOR PAGO R$", false);

            var vTroco = 0m;
            if (_nfe.infNFe.pag != null)
            {
                foreach (var pag in _nfe.infNFe.pag)
                {
                    if (pag.detPag != null)
                    {
                        foreach (var detPag in pag.detPag)
                            LinhaValor(g, DescricaoPagamento(detPag.tPag, detPag.xPag), detPag.vPag.ToString("N2", PtBr), false);
                    }
                    else if (pag.tPag.HasValue)
                    {
                        LinhaValor(g, DescricaoPagamento(pag.tPag.Value, null), (pag.vPag ?? 0m).ToString("N2", PtBr), false);
                    }

                    if (pag.vTroco.HasValue)
                        vTroco += pag.vTroco.Value;
                }
            }

            _y += 3;
            LinhaValor(g, "Troco R$", vTroco.ToString("N2", PtBr), false);
            _y += 6;
        }

        private bool DesenharIbsCbsIs(Graphics g)
        {
            var total = _nfe.infNFe.total;
            if (total == null)
                return false;

            var vCbs = total.IBSCBSTot != null && total.IBSCBSTot.gCBS != null ? total.IBSCBSTot.gCBS.vCBS : 0m;
            var vIbs = total.IBSCBSTot != null && total.IBSCBSTot.gIBS != null ? total.IBSCBSTot.gIBS.vIBS : 0m;
            var vIs = total.ISTot != null ? total.ISTot.vIS : 0m;

            if (vCbs <= 0 && vIbs <= 0 && vIs <= 0)
                return false;

            _y += 2;
            LinhaPontilhada(g);
            _y += 2;

            const float recuo = 60f;
            LinhaValor(g, "(+) CBS R$", vCbs.ToString("N2", PtBr), true, recuo);
            LinhaValor(g, "(+) IBS R$", vIbs.ToString("N2", PtBr), true, recuo);
            if (vIs > 0)
                LinhaValor(g, "(+) IS R$", vIs.ToString("N2", PtBr), true, recuo);

            _y += 2;
            LinhaPontilhada(g);
            _y += 2;
            return true;
        }

        #endregion

        #region Divisão IV

        private void DesenharConsultaChave(Graphics g)
        {
            Texto(g, "Consulte pela Chave de Acesso em", FonteNormal, true, Margem, LarguraConteudo, StringAlignment.Center);

            var urlChave = _nfe.infNFeSupl != null ? _nfe.infNFeSupl.urlChave : null;
            if (!string.IsNullOrEmpty(urlChave))
                Texto(g, urlChave, FonteNormal, false, Margem, LarguraConteudo, StringAlignment.Center);

            Texto(g, GeraChaveAcesso(_nfe), FonteItens, false, Margem, LarguraConteudo, StringAlignment.Center);
            _y += 6;
        }

        #endregion

        #region Divisões V, VI e VII

        private void DesenharQrCodeConsumidorIdentificacao(Graphics g)
        {
            var urlQrCode = _nfe.infNFeSupl != null ? _nfe.infNFeSupl.qrCode : null;
            if (string.IsNullOrEmpty(urlQrCode))
                throw new InvalidOperationException(
                    "A URL do QR Code (infNFeSupl.qrCode) é obrigatória para o DANFE Simplificado Tipo 2 (NT 2026.003).");

            using (var qrCode = QrCode.Gerar(urlQrCode, 400, ErrorCorrectionLevel.M))
            {
                if (_configuracao.LayoutQrCode == DanfeSimplificadoTipo2LayoutQrCode.Centralizado)
                {
                    DesenharConsumidorEIdentificacao(g, Margem, LarguraConteudo, StringAlignment.Center);
                    _y += 4;
                    DesenharQrCode(g, qrCode, Margem + (LarguraConteudo - LadoQrCode) / 2, _y);
                    _y += LadoQrCode + 4;
                    return;
                }

                var yInicio = _y;
                DesenharQrCode(g, qrCode, Margem, _y);

                var xTexto = Margem + LadoQrCode + EspacoQrCodeTexto;
                var larguraTexto = LarguraConteudo - LadoQrCode - EspacoQrCodeTexto;
                _y += 4;
                DesenharConsumidorEIdentificacao(g, xTexto, larguraTexto, StringAlignment.Near);
                _y = Math.Max(_y, yInicio + LadoQrCode) + 4;
            }
        }

        private static void DesenharQrCode(Graphics g, Image qrCode, float x, float y)
        {
            var margemSegura = (LadoQrCode - ConteudoQrCode) / 2;
            var interpolacao = g.InterpolationMode;
            var pixelOffset = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.FillRectangle(Brushes.White, x, y, LadoQrCode, LadoQrCode);
            g.DrawImage(qrCode, x + margemSegura, y + margemSegura, ConteudoQrCode, ConteudoQrCode);
            g.InterpolationMode = interpolacao;
            g.PixelOffsetMode = pixelOffset;
        }

        private void DesenharConsumidorEIdentificacao(Graphics g, float x, float largura, StringAlignment alinhamento)
        {
            // Divisão VI - Consumidor
            DesenharConsumidor(g, x, largura, alinhamento);
            _y += 4;

            // Divisão VII - Identificação da NF-e e protocolo
            var ide = _nfe.infNFe.ide;
            var identificacao = string.Format("NF-e nº {0} Série {1} {2}",
                ide.nNF.ToString("D9"),
                ide.serie.ToString("D3"),
                ide.dhEmi.DateTime.ToString("dd/MM/yyyy HH:mm:ss"));

            if (EhContingenciaPendente())
                identificacao += ViaEstabelecimento ? " - Via do Estabelecimento" : " - Via Consumidor";

            Texto(g, identificacao, FonteNormal, true, x, largura, alinhamento);

            if (EhContingenciaPendente())
            {
                // Divisão VIII - contingência abaixo da identificação, protocolo suprimido
                _y += 3;
                Texto(g, "EMITIDA EM CONTINGÊNCIA", 9f, true, x, largura, alinhamento);
                Texto(g, "Pendente de autorização", FonteNormal + 0.5f, false, x, largura, alinhamento);
                return;
            }

            var infProt = _proc != null && _proc.protNFe != null ? _proc.protNFe.infProt : null;
            if (infProt == null)
                return;

            _y += 2;
            TextoComposto(g, FonteNormal, x, largura, alinhamento,
                Trecho("Protocolo de autorização: ", true),
                Trecho(infProt.nProt, false));
            _y += 2;
            TextoComposto(g, FonteNormal, x, largura, alinhamento,
                Trecho("Data de autorização ", true),
                Trecho(infProt.dhRecbto.DateTime.ToString("dd/MM/yyyy HH:mm:ss"), false));
        }

        private void DesenharConsumidor(Graphics g, float x, float largura, StringAlignment alinhamento)
        {
            var dest = _nfe.infNFe.dest;

            if (dest == null || (string.IsNullOrEmpty(dest.CPF) && string.IsNullOrEmpty(dest.CNPJ) && string.IsNullOrEmpty(dest.idEstrangeiro)))
            {
                Texto(g, "CONSUMIDOR NÃO IDENTIFICADO", FonteNormal, true, x, largura, alinhamento);
                return;
            }

            string documento;
            if (!string.IsNullOrEmpty(dest.CNPJ))
                documento = "CONSUMIDOR CNPJ: " + FormatarCnpj(dest.CNPJ);
            else if (!string.IsNullOrEmpty(dest.CPF))
                documento = "CONSUMIDOR CPF: " + FormatarCpf(dest.CPF);
            else
                documento = "CONSUMIDOR ID ESTRANGEIRO: " + dest.idEstrangeiro;

            Texto(g, documento, FonteNormal, true, x, largura, alinhamento);

            if (!string.IsNullOrEmpty(dest.xNome))
                Texto(g, dest.xNome, FonteNormal, false, x, largura, alinhamento);

            var endereco = EnderecoConsumidor(dest, _nfe.infNFe.entrega);
            if (!string.IsNullOrEmpty(endereco))
                Texto(g, endereco, FonteNormal, false, x, largura, alinhamento);
        }

        private static string EnderecoConsumidor(dest dest, entrega entrega)
        {
            if (entrega != null && !string.IsNullOrEmpty(entrega.xLgr))
            {
                var enderecoEntrega = JuntarPartes(new List<string>
                {
                    entrega.xLgr,
                    string.IsNullOrEmpty(entrega.nro) ? "S/N" : entrega.nro,
                    entrega.xCpl,
                    entrega.xBairro,
                    entrega.xMun + " - " + entrega.UF
                });

                return entrega.CEP > 0
                    ? enderecoEntrega + ", " + FormatarCep(entrega.CEP.ToString("D8"))
                    : enderecoEntrega;
            }

            if (dest.enderDest == null || string.IsNullOrEmpty(dest.enderDest.xLgr))
                return null;

            var ender = dest.enderDest;
            var endereco = JuntarPartes(new List<string>
            {
                ender.xLgr,
                string.IsNullOrEmpty(ender.nro) ? "S/N" : ender.nro,
                ender.xCpl,
                ender.xBairro,
                ender.xMun + " - " + ender.UF
            });

            return !string.IsNullOrEmpty(ender.CEP)
                ? endereco + ", " + FormatarCep(ender.CEP)
                : endereco;
        }

        #endregion

        #region Divisões VIII e IX

        private void DesenharMensagemFiscal(Graphics g)
        {
            if (EhHomologacao())
            {
                _y += 2;
                Texto(g, "EMITIDA EM AMBIENTE DE HOMOLOGAÇÃO - SEM VALOR FISCAL", FonteNormal + 0.5f, true,
                    Margem, LarguraConteudo, StringAlignment.Center);
                _y += 2;
            }

            var infAdFisco = _nfe.infNFe.infAdic != null ? _nfe.infNFe.infAdic.infAdFisco : null;
            if (!string.IsNullOrEmpty(infAdFisco))
            {
                Texto(g, infAdFisco, FonteItens, false, Margem, LarguraConteudo, StringAlignment.Near);
                _y += 2;
            }
        }

        private void DesenharMensagemContribuinte(Graphics g)
        {
            if (_configuracao.ExibirTotalTributos)
            {
                var icmsTot = _nfe.infNFe.total != null ? _nfe.infNFe.total.ICMSTot : null;
                var vTotTrib = icmsTot != null ? icmsTot.vTotTrib : 0m;

                if (vTotTrib > 0)
                {
                    Texto(g, "Tributos Totais Incidentes (Lei Federal 12.741/2012): R$" + vTotTrib.ToString("N2", PtBr),
                        FonteItens, false, Margem, LarguraConteudo, StringAlignment.Center);
                    _y += 2;
                }
            }

            var infCpl = _nfe.infNFe.infAdic != null ? _nfe.infNFe.infAdic.infCpl : null;
            if (!string.IsNullOrEmpty(infCpl))
                Texto(g, infCpl, FonteItens, false, Margem, LarguraConteudo, StringAlignment.Center);
        }

        private void DesenharFaixaContingencia(Graphics g)
        {
            DesenharFaixa(g, "EMITIDA EM CONTINGÊNCIA", "Pendente de autorização");
        }

        private void DesenharFaixa(Graphics g, string titulo, string subtitulo)
        {
            LinhaSolida(g);
            _y += 2;
            Texto(g, titulo, 9f, true, Margem, LarguraConteudo, StringAlignment.Center);
            if (!string.IsNullOrEmpty(subtitulo))
                Texto(g, subtitulo, FonteNormal, false, Margem, LarguraConteudo, StringAlignment.Center);
            _y += 2;
            LinhaSolida(g);
            _y += 4;
        }

        #endregion

        #region Helpers de desenho

        private struct TrechoTexto
        {
            public string Texto;
            public bool Negrito;
        }

        private static TrechoTexto Trecho(string texto, bool negrito)
        {
            return new TrechoTexto { Texto = texto ?? string.Empty, Negrito = negrito };
        }

        private Font Fonte(float tamanho, bool negrito)
        {
            var chave = tamanho.ToString(CultureInfo.InvariantCulture) + (negrito ? "b" : "r");
            Font fonte;
            if (_fontes.TryGetValue(chave, out fonte))
                return fonte;

            var estilo = negrito && _familia.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular;
            if (!_familia.IsStyleAvailable(estilo))
                estilo = Enum.GetValues(typeof(FontStyle)).Cast<FontStyle>().First(s => _familia.IsStyleAvailable(s));

            fonte = new Font(_familia, tamanho, estilo, GraphicsUnit.Point);
            _fontes[chave] = fonte;
            return fonte;
        }

        /// <summary>
        /// Desenha um parágrafo com quebra automática na posição atual e avança o cursor vertical
        /// </summary>
        private void Texto(Graphics g, string texto, float tamanho, bool negrito, float x, float largura, StringAlignment alinhamento)
        {
            _y += TextoEm(g, texto, tamanho, negrito, x, _y, largura, alinhamento);
        }

        private float TextoEm(Graphics g, string texto, float tamanho, bool negrito, float x, float y, float largura, StringAlignment alinhamento)
        {
            if (string.IsNullOrEmpty(texto))
                return 0;

            var fonte = Fonte(tamanho, negrito);
            using (var formato = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                formato.Alignment = alinhamento;
                var altura = g.MeasureString(texto, fonte, new SizeF(largura, 100000f), formato).Height;
                g.DrawString(texto, fonte, Brushes.Black, new RectangleF(x, y, largura, altura + 1), formato);
                return altura;
            }
        }

        /// <summary>
        /// Trechos com estilos diferentes na mesma linha; se não couberem, cada trecho vira um parágrafo
        /// </summary>
        private void TextoComposto(Graphics g, float tamanho, float x, float largura, StringAlignment alinhamento, params TrechoTexto[] trechos)
        {
            using (var formato = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                formato.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                var larguras = trechos.Select(t => g.MeasureString(t.Texto, Fonte(tamanho, t.Negrito), PointF.Empty, formato).Width).ToArray();
                var larguraTotal = larguras.Sum();

                if (larguraTotal > largura)
                {
                    foreach (var trecho in trechos)
                        Texto(g, trecho.Texto.Trim(), tamanho, trecho.Negrito, x, largura, alinhamento);
                    return;
                }

                var posicaoX = alinhamento == StringAlignment.Center
                    ? x + (largura - larguraTotal) / 2
                    : alinhamento == StringAlignment.Far ? x + largura - larguraTotal : x;

                var altura = 0f;
                for (var i = 0; i < trechos.Length; i++)
                {
                    var fonte = Fonte(tamanho, trechos[i].Negrito);
                    g.DrawString(trechos[i].Texto, fonte, Brushes.Black, posicaoX, _y, formato);
                    posicaoX += larguras[i];
                    altura = Math.Max(altura, fonte.GetHeight(g));
                }

                _y += altura;
            }
        }

        private void LinhaValor(Graphics g, string rotulo, string valor, bool negrito, float recuo = 0f)
        {
            var fonte = Fonte(FonteNormal, negrito);
            var larguraValor = g.MeasureString(valor, fonte).Width;
            var y = _y;
            var alturaRotulo = TextoEm(g, rotulo, FonteNormal, negrito, Margem + recuo, y, LarguraConteudo - recuo - larguraValor - 4, StringAlignment.Near);
            var alturaValor = TextoEm(g, valor, FonteNormal, negrito, Margem, y, LarguraConteudo, StringAlignment.Far);
            _y += Math.Max(alturaRotulo, alturaValor);
        }

        private void LinhaSolida(Graphics g)
        {
            using (var caneta = new Pen(Color.Black, 0.75f))
                g.DrawLine(caneta, Margem, _y, Margem + LarguraConteudo, _y);
        }

        private void LinhaPontilhada(Graphics g)
        {
            using (var caneta = new Pen(Color.Black, 1f) { DashStyle = DashStyle.Dot })
                g.DrawLine(caneta, Margem, _y, Margem + LarguraConteudo, _y);
        }

        #endregion

        #region Helpers de dados

        private bool EhContingenciaPendente()
        {
            if (_nfe.infNFe.ide.tpEmis == TipoEmissao.teNormal)
                return false;

            var infProt = _proc != null && _proc.protNFe != null ? _proc.protNFe.infProt : null;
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

        private static string JuntarPartes(IEnumerable<string> partes)
        {
            return string.Join(", ", partes.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));
        }

        private static string GeraChaveAcesso(NFeZeus nfe)
        {
            var chaveAcesso = nfe.infNFe.Id.Substring(3);
            var blocos = Enumerable.Range(0, (chaveAcesso.Length + 3) / 4)
                .Select(i => chaveAcesso.Substring(i * 4, Math.Min(4, chaveAcesso.Length - i * 4)));
            return string.Join(" ", blocos);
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
            // Espaço e hífen não separáveis mantêm "CEP: 00000-000" na mesma linha
            var digitos = SomenteDigitos(cep);
            return "CEP:\u00A0" + (digitos.Length == 8 ? digitos.Substring(0, 5) + "\u2011" + digitos.Substring(5) : cep);
        }

        private static string SomenteDigitos(string valor)
        {
            return string.IsNullOrEmpty(valor) ? string.Empty : new string(valor.Where(char.IsDigit).ToArray());
        }

        private void CarregarXml(string xml)
        {
            try
            {
                _proc = new procNFe().nfeProc.CarregarDeXmlString(xml);
                _nfe = _proc.NFe;
            }
            catch (Exception)
            {
                try
                {
                    _nfe = new NFeZeus().CarregarDeXmlString(xml);
                }
                catch (Exception)
                {
                    throw new ArgumentException(
                        "Não foi possível carregar o XML da NF-e. Verifique se o arquivo está correto.");
                }
            }
        }

        #endregion
    }
}
