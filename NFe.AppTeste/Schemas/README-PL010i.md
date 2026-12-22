# Schemas NF-e PL_010i v1.02

Pacote do Portal da NF-e (NT 2025.002-RTC v1.60). As pastas `NFe/` e `Evento/` do
ZIP `PL_010i_v1.02.zip` foram reunidas nesta pasta para resolver os includes
utilizados pela biblioteca. Desta versão foram trocados:

- `DFeTiposBasicos_v1.00.xsd`
- `leiauteNFe_v4.00.xsd`
- `tiposBasico_v1.03.xsd`

`nfe_v4.00.xsd`, `tiposBasico_v4.00.xsd` e `xmldsig-core-schema_v1.01.xsd` do ZIP
são idênticos aos já existentes. `e110001_v1.00.xsd` difere do ZIP só em
comentários/documentação e foi mantido. Os 19 XSDs de evento novos do ZIP
não foram incorporados.

O SHA-256 do ZIP é `47816c411efac8b585e98d2f7526e9ccf30c96aa4824599f3684270adaf5f25b`.

## Compatibilidade com os eventos existentes

O `tiposBasico_v1.03.xsd` declara o tipo simples `TCOrgaoIBGE` no namespace da
NF-e. Cinco leiautes legados (`leiauteConfRecebto_v1.00.xsd`, `leiauteEPEC_v1.00.xsd`,
`leiauteRemIndus_v1.00.xsd`, `leiauteSuframaInternaliza_v1.00.xsd`,
`leiauteSuframaVistoria_v1.00.xsd`) declaram o mesmo nome. O teste
`SchemaTesteAuxiliar.CompilarRaiz` isola essa colisão em memória; os arquivos
distribuídos permanecem íntegros.
