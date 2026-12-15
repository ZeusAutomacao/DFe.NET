using Shared.NFe.Utils.Enderecos.NovasUrlsCeara;

namespace NFe.Utils.Enderecos
{
    public class FactoryUrl
    {
        public FactoryUrl(IZeusEnderecosUrls ceara)
        {
            Ceara = ceara;
        }

        public IZeusEnderecosUrls Ceara { get; }

        /// <summary>
        /// Cria a fábrica de endereços padrão, usada por <see cref="ConfiguracaoUrls"/>.
        /// <para>
        /// Desde 10/01/2022 a NF-e (modelo 55) do Ceará é autorizada pela SVRS, por isso o padrão é <see cref="CearaSVRS"/>.
        /// Para usar os endereços antigos da SEFAZ-CE, atribua <c>new FactoryUrl(new CearaUrl())</c> a <see cref="ConfiguracaoUrls.FactoryUrl"/>.
        /// </para>
        /// </summary>
        public static FactoryUrl CriaFactoryUrl()
        {
            return new FactoryUrl(new CearaSVRS());
        }
    }
}