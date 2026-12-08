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
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using FastReport;
using FastReport.Utils;
using NFe.Classes;
using NFe.Danfe.Base.NFe;
using NFe.Danfe.Nativo.NFe;
using NFe.Utils.NFe;

namespace NFe.Danfe.Fast.NFe
{
    /// <summary>
    /// DANFE Simplificado Tipo 2 (tpImp = 6) para visualização/exportação via FastReport.
    /// Renderiza o layout nativo (NT 2026.003) e embute uma imagem por via em cada página do Report.
    /// </summary>
    public class DanfeFrNfeSimplificadoTipo2 : DanfeBase
    {
        private const float EscalaImagem = 3f; // 288 DPI

        private readonly List<PaginaImagem> _paginas = new List<PaginaImagem>();

        public DanfeFrNfeSimplificadoTipo2(
            nfeProc proc,
            ConfiguracaoDanfeNfeSimplificadoTipo2 configuracao = null,
            bool viaEstabelecimento = false)
            : this(proc.ObterXmlString(), configuracao, viaEstabelecimento)
        {
        }

        public DanfeFrNfeSimplificadoTipo2(
            Classes.NFe nfe,
            ConfiguracaoDanfeNfeSimplificadoTipo2 configuracao = null,
            bool viaEstabelecimento = false)
            : this(new nfeProc { NFe = nfe }, configuracao, viaEstabelecimento)
        {
        }

        public DanfeFrNfeSimplificadoTipo2(
            string xml,
            ConfiguracaoDanfeNfeSimplificadoTipo2 configuracao = null,
            bool viaEstabelecimento = false)
        {
            var config = configuracao ?? new ConfiguracaoDanfeNfeSimplificadoTipo2();
            var nativo = new DanfeNativoNfeSimplificadoTipo2(xml, config, viaEstabelecimento: viaEstabelecimento);

            _paginas.Add(GerarPagina(nativo));

            if (nativo.PossuiSegundaVia && !viaEstabelecimento)
            {
                nativo.ViaEstabelecimento = true;
                _paginas.Add(GerarPagina(nativo));
            }

            Relatorio = CriarRelatorio(_paginas);
        }

        public override void ExportarPdf(string arquivo, bool progress = true)
        {
            using (var fs = new FileStream(arquivo, FileMode.Create, FileAccess.Write))
                EscreverPdf(_paginas, fs);
        }

        public override void ExportarPdf(Stream outputStream, bool progress = true)
        {
            using (var ms = new MemoryStream())
            {
                EscreverPdf(_paginas, ms);
                ms.Position = 0;
                ms.CopyTo(outputStream);
            }

            if (outputStream.CanSeek)
                outputStream.Position = 0;
        }

        private static PaginaImagem GerarPagina(DanfeNativoNfeSimplificadoTipo2 nativo)
        {
            using (var imagem = nativo.GerarBitmap(EscalaImagem))
            {
                var caminho = Path.Combine(Path.GetTempPath(), "danfe_simp_tipo2_" + Guid.NewGuid().ToString("N") + ".jpg");
                var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                using (var parametros = new EncoderParameters(1))
                {
                    parametros.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 95L);
                    imagem.Save(caminho, codec, parametros);
                }

                return new PaginaImagem
                {
                    CaminhoJpeg = caminho,
                    LarguraPx = imagem.Width,
                    AlturaPx = imagem.Height,
                    Largura96 = imagem.Width / EscalaImagem,
                    Altura96 = imagem.Height / EscalaImagem
                };
            }
        }

        private static Report CriarRelatorio(IList<PaginaImagem> paginas)
        {
            var mm = Units.Millimeters;
            if (mm <= 0) mm = 96f / 25.4f;

            var relatorio = new Report();
            relatorio.RegisterData(new[] { new DanfeTipo2Row() }, "DanfeTipo2");
            relatorio.GetDataSource("DanfeTipo2").Enabled = true;

            for (var i = 0; i < paginas.Count; i++)
            {
                var pagina = paginas[i];

                // 1 unidade FR = 1 pixel a 96 DPI; papel em mm = pixels / Units.Millimeters
                var reportPage = new ReportPage
                {
                    Name = "PgDanfeSimplificadoTipo2_" + i,
                    PaperWidth = pagina.Largura96 / mm,
                    PaperHeight = pagina.Altura96 / mm,
                    LeftMargin = 0,
                    RightMargin = 0,
                    TopMargin = 0,
                    BottomMargin = 0
                };

                var band = new DataBand
                {
                    Name = "bandDanfe_" + i,
                    Height = pagina.Altura96,
                    DataSource = relatorio.GetDataSource("DanfeTipo2")
                };

                band.Objects.Add(new PictureObject
                {
                    Name = "picDanfe_" + i,
                    Bounds = new RectangleF(0, 0, pagina.Largura96, pagina.Altura96),
                    ImageLocation = pagina.CaminhoJpeg,
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    ShouldDisposeImage = false
                });

                reportPage.Bands.Add(band);
                relatorio.Pages.Add(reportPage);
            }

            return relatorio;
        }

        /// <summary>
        /// PDF com uma página por via, cada uma com a imagem JPEG embutida (DCTDecode)
        /// </summary>
        private static void EscreverPdf(IList<PaginaImagem> paginas, Stream destino)
        {
            var objetos = new List<byte[]>();
            var idsPaginas = new List<int>();

            // 1 = Catalog, 2 = Pages; cada página usa 3 objetos (Page, Contents, Image)
            for (var i = 0; i < paginas.Count; i++)
                idsPaginas.Add(3 + i * 3);

            objetos.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
            objetos.Add(Ascii(string.Format("<< /Type /Pages /Kids [{0}] /Count {1} >>",
                string.Join(" ", idsPaginas.Select(id => id + " 0 R")), paginas.Count)));

            for (var i = 0; i < paginas.Count; i++)
            {
                var pagina = paginas[i];
                var idPagina = idsPaginas[i];
                var larguraPt = pagina.Largura96 * 72.0 / 96.0;
                var alturaPt = pagina.Altura96 * 72.0 / 96.0;

                objetos.Add(Ascii(string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0.###} {1:0.###}] /Contents {2} 0 R /Resources << /XObject << /Im0 {3} 0 R >> >> >>",
                    larguraPt, alturaPt, idPagina + 1, idPagina + 2)));

                var conteudo = Ascii(string.Format(CultureInfo.InvariantCulture,
                    "q {0:0.###} 0 0 {1:0.###} 0 0 cm /Im0 Do Q", larguraPt, alturaPt));
                objetos.Add(Stream(string.Format("<< /Length {0} >>", conteudo.Length), conteudo));

                var jpeg = File.ReadAllBytes(pagina.CaminhoJpeg);
                objetos.Add(Stream(string.Format(
                    "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>",
                    pagina.LarguraPx, pagina.AlturaPx, jpeg.Length), jpeg));
            }

            var offsets = new List<long>();
            var posicao = 0L;
            Action<byte[]> escrever = bytes =>
            {
                destino.Write(bytes, 0, bytes.Length);
                posicao += bytes.Length;
            };

            escrever(Ascii("%PDF-1.4\n"));
            for (var i = 0; i < objetos.Count; i++)
            {
                offsets.Add(posicao);
                escrever(Ascii((i + 1) + " 0 obj\n"));
                escrever(objetos[i]);
                escrever(Ascii("\nendobj\n"));
            }

            var xref = posicao;
            var sb = new StringBuilder();
            sb.Append("xref\n0 ").Append(objetos.Count + 1).Append("\n0000000000 65535 f \n");
            foreach (var offset in offsets)
                sb.Append(offset.ToString("D10")).Append(" 00000 n \n");
            sb.Append("trailer << /Size ").Append(objetos.Count + 1).Append(" /Root 1 0 R >>\n");
            sb.Append("startxref\n").Append(xref.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF\n");
            escrever(Ascii(sb.ToString()));
        }

        private static byte[] Ascii(string texto)
        {
            return Encoding.ASCII.GetBytes(texto);
        }

        private static byte[] Stream(string dicionario, byte[] dados)
        {
            using (var ms = new MemoryStream())
            {
                var cabecalho = Ascii(dicionario + "\nstream\n");
                var rodape = Ascii("\nendstream");
                ms.Write(cabecalho, 0, cabecalho.Length);
                ms.Write(dados, 0, dados.Length);
                ms.Write(rodape, 0, rodape.Length);
                return ms.ToArray();
            }
        }

        private class PaginaImagem
        {
            public string CaminhoJpeg;
            public int LarguraPx;
            public int AlturaPx;
            public float Largura96;
            public float Altura96;
        }

        private class DanfeTipo2Row
        {
            public int Id { get { return 1; } }
        }
    }
}
