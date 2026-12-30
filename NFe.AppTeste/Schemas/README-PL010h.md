# Schemas NF-e PL_010h v1.03

O pacote incremental publicado em 13/11/2026 no Portal da NF-e contém nove XSDs.
As pastas `NFe/` e `Evento/` do ZIP foram reunidas nesta pasta para resolver os
includes utilizados pela biblioteca.

- `DFeTiposBasicos_v1.00.xsd`
- `leiauteNFe_v4.00.xsd`
- `nfe_v4.00.xsd`
- `tiposBasico_v4.00.xsd`
- `xmldsig-core-schema_v1.01.xsd`
- `e110001_v1.00.xsd`
- `e110300_v1.00.xsd`
- `e412140_v1.00.xsd`
- `tiposBasico_v1.03.xsd`

[Download do pacote oficial](https://www.nfe.fazenda.gov.br/portal/exibirArquivo.aspx?conteudo=YhWikFoTxUo%3D).
O SHA-256 do ZIP é `bcbf6b277f79a6983d69016dfe0430f09b8a191997a4706a24938acddc18dc81`.
As nove entradas conferem com o conteúdo oficial. No checkout da revisão,
`DFeTiposBasicos_v1.00.xsd`, `leiauteNFe_v4.00.xsd` e `tiposBasico_v4.00.xsd`
diferiam do ZIP apenas pelos finais de linha. Os outros seis coincidiam byte a byte.

## Compatibilidade com os eventos existentes

O novo `tiposBasico_v1.03.xsd` declara o tipo simples `TCOrgaoIBGE` no
namespace da NF-e. Cinco leiautes legados já declaram o mesmo nome e incluem
esse arquivo de tipos. Os arquivos abaixo coincidem byte a byte com os blobs
da base upstream `4551ef540215b707364abff27f03bf1eec62e6e3`.

- `leiauteConfRecebto_v1.00.xsd`
- `leiauteEPEC_v1.00.xsd`
- `leiauteRemIndus_v1.00.xsd`
- `leiauteSuframaInternaliza_v1.00.xsd`
- `leiauteSuframaVistoria_v1.00.xsd`

A compilação direta dessas combinações no .NET acusa a declaração duplicada.
O teste tenta primeiro a compilação com todos os arquivos distribuídos. Somente
para o diagnóstico único associado ao tipo no namespace e a um desses cinco
leiautes, o teste verifica as duas declarações e recompila. Nessa segunda
compilação, o resolvedor fornece uma cópia em memória do leiaute com um alias
para a declaração local e seus usos. Assim o compilador examina os dois tipos,
inclusive quando os conjuntos de valores permitidos diferem. Os arquivos
distribuídos permanecem íntegros e o resolvedor se aplica apenas ao teste.

## Validação

Os testes de `NFe.Classes.Testes` validam o total zero, os pagamentos
vinculados e as quatro combinações de IBS e CBS ad rem e ad valorem. Cada
combinação exercita os grupos padrão, sujeito a retenção, retido anteriormente
e de diferença de biocombustível. Atribuir as duas modalidades ao mesmo tributo
gera uma exceção e preserva a primeira escolha. Para substituir a modalidade,
limpe primeiro a propriedade anterior. Os testes também exercitam a leitura
dos documentos com os grupos legados.

As 25 raízes de serviços e eventos são compiladas individualmente. Cada caso
exige um conjunto compilado, sem avisos ou erros na compilação final, e verifica
se os elementos globais declarados pelo próprio arquivo estão presentes no
conjunto.
