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
using NFe.Classes;
using NFe.Danfe.Base.NFe;
using NFe.Utils.NFe;

namespace NFe.Danfe.Fast.NFe
{
    /// <summary>
    /// DANFE Simplificado Tipo 2 (tpImp = 6) em FastReport, conforme NT 2026.003 v1.00.
    /// Em contingência ainda não autorizada o relatório traz uma página por via
    /// (Via Consumidor e Via do Estabelecimento).
    /// </summary>
    public class DanfeFrNfeSimplificadoTipo2 : DanfeBase
    {
        public DanfeFrNfeSimplificadoTipo2(
            nfeProc proc,
            ConfiguracaoDanfeNfeSimplificadoTipo2 configuracao = null,
            bool viaEstabelecimento = false)
        {
            Relatorio = new RelatorioDanfeSimplificadoTipo2(proc, configuracao).Criar(viaEstabelecimento);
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
            : this(CarregarXml(xml), configuracao, viaEstabelecimento)
        {
        }

        private static nfeProc CarregarXml(string xml)
        {
            try
            {
                return new nfeProc().CarregarDeXmlString(xml);
            }
            catch (Exception)
            {
                try
                {
                    return new nfeProc { NFe = new Classes.NFe().CarregarDeXmlString(xml) };
                }
                catch (Exception)
                {
                    throw new ArgumentException(
                        "Não foi possível carregar o XML da NF-e. Verifique se o arquivo está correto.");
                }
            }
        }
    }
}
