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

using System.Collections.Generic;
using System.Xml.Serialization;
using DFe.Classes;

namespace CTe.Classes.Informacoes.Valores
{
    public class vPrest
    {
        [XmlElement("vTPrest", Order = 0)]
        public decimal vTPrest
        {
            get { return _vTPrest.Arredondar(2); }
            set { _vTPrest = value.Arredondar(2); }
        }

        private decimal? _vTPrestLiq;
        [XmlElement("vTPrestLiq", Order = 1)]
        public decimal? vTPrestLiq
        {
            get => _vTPrestLiq.Arredondar(2);
            set => _vTPrestLiq = value;
        }
        public bool ShouldSerializevTPrestLiq() => _vTPrestLiq.HasValue;

        [XmlElement("vRec", Order = 2)]
        public decimal vRec
        {
            get { return _vRec.Arredondar(2); }
            set { _vRec = value.Arredondar(2); }
        }

        [XmlElement("Comp", Order = 3)]
        public List<Comp> Comp { get; set; }

        private decimal _vTPrest;
        private decimal _vRec;
    }
}
