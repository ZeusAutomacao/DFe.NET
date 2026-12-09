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

namespace NFe.Classes.Informacoes.Detalhe.Tributacao.Compartilhado.InformacoesIbsCbs
{
    /// <summary>
    ///     UB84 - Grupo de Informações do IBS e CBS em operações com imposto monofásico.
    /// </summary>
    public class gIBSCBSMono
    {
        private decimal _vTotIbsMonoItem;
        private decimal _vTotCbsMonoItem;
        private gIBSMonoAdRem _ibsAdRem;
        private gIBSMonoAdValorem _ibsAdValorem;
        private gCBSMonoAdRem _cbsAdRem;
        private gCBSMonoAdValorem _cbsAdValorem;
        
        /// <summary>
        ///     UB84a - Grupo de informações da Tributação Monofásica Padrão
        /// </summary>
        public gMonoPadrao gMonoPadrao { get; set; }
        
        /// <summary>
        ///     UB90 - Grupo de informações da Tributação Monofásica Sujeita à Retenção
        /// </summary>
        public gMonoReten gMonoReten { get; set; }
        
        /// <summary>
        ///     UB94 - Grupo de informações da Tributação Monofásica Retida Anteriormente
        /// </summary>
        public gMonoRet gMonoRet { get; set; }
        
        /// <summary>
        ///     UB99 - Grupo de informações do Diferimento da Tributação Monofásica
        /// </summary>
        public gMonoDif gMonoDif { get; set; }

        /// <summary>
        ///     UB85a - Grupo de informações da Tributação Monofásica Ad Rem do IBS.
        /// </summary>
        /// <remarks>
        ///     Grupo do leiaute da NT 2025.002, a partir da versão 1.50.
        ///     O grupo legado <see cref="gMonoRet"/> permanece disponível para documentos anteriores.
        /// </remarks>
        public gIBSMonoAdRem gIBSMonoAdRem
        {
            get => _ibsAdRem;
            set => _ibsAdRem = ValidarEscolha(value, _ibsAdValorem, "IBS");
        }

        /// <summary>Grupo de tributação monofásica ad valorem do IBS.</summary>
        public gIBSMonoAdValorem gIBSMonoAdValorem
        {
            get => _ibsAdValorem;
            set => _ibsAdValorem = ValidarEscolha(value, _ibsAdRem, "IBS");
        }

        /// <summary>
        ///     UB95a - Grupo de informações da Tributação Monofásica Ad Rem da CBS.
        /// </summary>
        /// <remarks>
        ///     Grupo do leiaute da NT 2025.002, a partir da versão 1.50.
        ///     O grupo legado <see cref="gMonoRet"/> permanece disponível para documentos anteriores.
        /// </remarks>
        public gCBSMonoAdRem gCBSMonoAdRem
        {
            get => _cbsAdRem;
            set => _cbsAdRem = ValidarEscolha(value, _cbsAdValorem, "CBS");
        }

        /// <summary>Grupo de tributação monofásica ad valorem da CBS.</summary>
        public gCBSMonoAdValorem gCBSMonoAdValorem
        {
            get => _cbsAdValorem;
            set => _cbsAdValorem = ValidarEscolha(value, _cbsAdRem, "CBS");
        }
        
        // TMonofasia permite uma modalidade por tributo. Preserva o grupo já informado em caso de conflito.
        private static T ValidarEscolha<T>(T valor, object outraModalidade, string tributo) where T : class
        {
            if (valor != null && outraModalidade != null)
                throw new InvalidOperationException($"Informe apenas uma modalidade monofásica para {tributo}: ad rem ou ad valorem.");
            return valor;
        }

        /// <summary>
        ///     UB104 - Total de IBS Monofásico
        /// </summary>
        public decimal vTotIBSMonoItem
        {
            get => _vTotIbsMonoItem.Arredondar(2);
            set => _vTotIbsMonoItem = value.Arredondar(2);
        }
        
        /// <summary>
        ///     UB105 - Total da CBS Monofásica
        /// </summary>
        public decimal vTotCBSMonoItem
        {
            get => _vTotCbsMonoItem.Arredondar(2);
            set => _vTotCbsMonoItem = value.Arredondar(2);
        }
    }
}
