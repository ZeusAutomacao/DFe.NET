using DFe.Classes;

namespace CTe.Classes.Informacoes.Impostos.IBSCBS
{
    public class gTribSN
    {
        public gIBSSN gIBSSN { get; set; }
        public gCBSSN gCBSSN { get; set; }
    }

    public class gIBSSN
    {
        private decimal aliquota;
        private decimal valor;

        public decimal pIBSSN
        {
            get => aliquota.Arredondar(4);
            set => aliquota = value;
        }

        public decimal vIBSSN
        {
            get => valor.Arredondar(2);
            set => valor = value;
        }
    }

    public class gCBSSN
    {
        private decimal aliquota;
        private decimal valor;

        public decimal pCBSSN
        {
            get => aliquota.Arredondar(4);
            set => aliquota = value;
        }

        public decimal vCBSSN
        {
            get => valor.Arredondar(2);
            set => valor = value;
        }
    }
}
