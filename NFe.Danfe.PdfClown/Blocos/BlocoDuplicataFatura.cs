using NFe.Danfe.PdfClown.Elementos;
using NFe.Danfe.PdfClown.Enumeracoes;
using NFe.Danfe.PdfClown.Modelo;
using NFe.Danfe.PdfClown.Tools;

namespace NFe.Danfe.PdfClown.Blocos
{
    internal class BlocoDuplicataFatura : BlocoBase
    {

        public BlocoDuplicataFatura(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            if (viewModel.ExibirTributosRtc)
            {
                var porLinha = viewModel.Orientacao == Orientacao.Paisagem ? 3 : 2;
                for (int inicio = 0; inicio < viewModel.Duplicatas.Count; inicio += porLinha)
                {
                    var linha = new FlexibleLine(Width, 5.5F);
                    foreach (var dup in viewModel.Duplicatas.Skip(inicio).Take(porLinha))
                    {
                        string texto = $"Nº {dup.Numero}   Venc. {dup.Vecimento.Formatar()}   Valor {dup.Valor.Formatar()}";
                        linha.ComElemento(new TextoSimples(estilo, texto)
                        {
                            BordaTracejada = true,
                            TamanhoFonte = 8,
                            AlinhamentoVertical = AlinhamentoVertical.Centro
                        });
                    }
                    MainVerticalStack.Add(linha.ComLargurasIguais());
                }
                return;
            }

            var de = viewModel.Duplicatas.Select(x => new Duplicata(estilo, x)).ToList();
            var eh = de.First().Height;

            int numeroElementosLinha = ViewModel.Orientacao == Orientacao.Paisagem ? 7 : 6;

            int i = 0;

            while (i < de.Count)
            {
                FlexibleLine fl = new FlexibleLine(Width, eh);

                int i2;
                for (i2 = 0; i2 < numeroElementosLinha && i < de.Count; i2++, i++)
                {
                    fl.ComElemento(de[i]);
                }

                for (; i2 < numeroElementosLinha; i2++)
                    fl.ComElemento(new ElementoVazio());


                fl.ComLargurasIguais();
                MainVerticalStack.Add(fl);
            }

        }

        public override string Cabecalho => "Fatura / Duplicata";
        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
    }
}
