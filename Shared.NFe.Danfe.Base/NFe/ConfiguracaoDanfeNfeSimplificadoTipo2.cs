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

using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using NFe.Danfe.Base.Fontes;
#if Standard
using NFe.Danfe.Base.Standard.Properties;
#else
using NFe.Danfe.Base.Properties;
#endif

namespace NFe.Danfe.Base.NFe
{
    /// <summary>
    /// Configuração do DANFE Simplificado Tipo 2 (tpImp = 6) conforme NT 2026.003.
    /// </summary>
    public class ConfiguracaoDanfeNfeSimplificadoTipo2 : ConfiguracaoDanfe
    {
        public ConfiguracaoDanfeNfeSimplificadoTipo2(
            byte[] logomarca = null,
            float margemEsquerda = 2F,
            float margemDireita = 2F,
            bool documentoCancelado = false,
            DanfeSimplificadoTipo2LayoutQrCode layoutQrCode = DanfeSimplificadoTipo2LayoutQrCode.Lateral,
            bool segundaViaContingencia = true)
        {
            Logomarca = logomarca;
            MargemEsquerda = margemEsquerda;
            MargemDireita = margemDireita;
            DocumentoCancelado = documentoCancelado;
            LayoutQrCode = layoutQrCode;
            SegundaViaContingencia = segundaViaContingencia;
            CarregarFontePadrao();
        }

        /// <summary>
        /// Construtor sem parâmetros para serialização
        /// </summary>
        public ConfiguracaoDanfeNfeSimplificadoTipo2()
        {
            DocumentoCancelado = false;
            LayoutQrCode = DanfeSimplificadoTipo2LayoutQrCode.Lateral;
            MargemEsquerda = 2F;
            MargemDireita = 2F;
            SegundaViaContingencia = true;
        }

        /// <summary>
        /// Margem esquerda de impressão em milímetros (mínimo 2mm conforme NT 2026.003)
        /// </summary>
        public float MargemEsquerda { get; set; }

        /// <summary>
        /// Margem direita de impressão em milímetros (mínimo 2mm conforme NT 2026.003)
        /// </summary>
        public float MargemDireita { get; set; }

        /// <summary>
        /// Posição do QR Code: centralizado ou à esquerda das divisões VI/VII
        /// </summary>
        public DanfeSimplificadoTipo2LayoutQrCode LayoutQrCode { get; set; }

        /// <summary>
        /// Em contingência, a NT exige segunda via do DANFE Simplificado Tipo 2
        /// </summary>
        public bool SegundaViaContingencia { get; set; }

        /// <summary>
        /// Imprime telefone do emitente no cabeçalho (opcional)
        /// </summary>
        public bool ImprimeFoneEmitente { get; set; }

        /// <summary>
        /// Imprime valor total de tributos (Lei 12.741/2012) na divisão IX, quando informado
        /// </summary>
        public bool ExibirTotalTributos { get; set; } = true;

        public string FontPadrao { get; set; }

        public FontFamily CarregarFontePadrao(string font = null)
        {
            if (font != null)
                FontPadrao = font;

            if (!string.IsNullOrEmpty(FontPadrao))
                return new FontFamily(FontPadrao);

            // Os modelos da NT usam fonte sem serifa com estilos normal e negrito
            var arial = FontFamily.Families.FirstOrDefault(f => f.Name == "Arial");
            if (arial != null)
                return arial;

            PrivateFontCollection colecaoDeFontes;
            return Fonte.CarregarDeByteArray(Resources.OpenSans_CondBold, out colecaoDeFontes);
        }
    }
}
