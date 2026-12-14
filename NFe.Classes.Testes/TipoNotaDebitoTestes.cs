using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Classes.Informacoes.Identificacao.Tipos;

namespace NFe.Classes.Testes;

[TestClass]
public class TipoNotaDebitoTestes
{
    [TestMethod]
    public void RecusaParcialDoDestinatarioPreservaCodigo09NoXml()
    {
        var xml = SchemaTesteAuxiliar.Serializar(TpNotaDebito.RetornoRecusaParcial);
        Assert.AreEqual("09", XElement.Parse(xml).Value);
        Assert.AreEqual(TpNotaDebito.RetornoRecusaParcial, SchemaTesteAuxiliar.Desserializar<TpNotaDebito>(xml));
    }
}
