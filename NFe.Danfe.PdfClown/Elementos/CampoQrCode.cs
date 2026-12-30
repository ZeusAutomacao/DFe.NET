using NFe.Danfe.PdfClown.Graphics;
using QRCoder;

namespace NFe.Danfe.PdfClown.Elementos
{
    internal class CampoQrCode : Campo
    {
        public CampoQrCode(string conteudo, Estilo estilo) : base("QR Code", conteudo, estilo)
        {
            BordaTracejada = true;
        }

        protected override void DesenharConteudo(Gfx gfx)
        {
            using var codigo = QRCodeGenerator.GenerateQrCode(Conteudo, QRCodeGenerator.ECCLevel.M);
            var matriz = codigo.ModuleMatrix; // Inclui a margem livre de quatro módulos.
            var area = RetanguloDesenhvael;
            var cabecalho = Estilo.FonteCampoCabecalho.AlturaLinha;
            var lado = Math.Min(24F, Math.Min(area.Width, area.Height - cabecalho));
            var modulo = lado / matriz.Count;
            var x = area.X + (area.Width - lado) / 2;
            var y = area.Y + cabecalho + (area.Height - cabecalho - lado) / 2;

            for (int linha = 0; linha < matriz.Count; linha++)
            {
                for (int coluna = 0; coluna < matriz.Count; coluna++)
                {
                    if (matriz[linha][coluna])
                        gfx.DrawRectangle(x + coluna * modulo, y + linha * modulo, modulo, modulo);
                }
            }
            gfx.Fill();
        }
    }
}
