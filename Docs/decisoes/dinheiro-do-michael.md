# Dinheiro do Michael para os médicos

**Data:** 13/12/2026. **Status:** decisão histórica, substituída por [carteira e interfaces próprias](carteira-e-interfaces-proprias.md) após o teste ingame de fundos insuficientes.

Os médicos do Lumen Santé compartilham o dinheiro do Michael, protagonista do modo história. O plugin não mantém carteira por perfil nem redireciona transações nativas. A compra, o crédito, o débito e a persistência do dinheiro continuam sob controle do GTA.

A foto do médico já aparece no pause conforme teste do usuário. O nome mostrado ali deve ser o nome do perfil ativo. A apresentação do cabeçalho pode ler `SP0_TOTAL_CASH` para refletir o saldo de Michael; não deve modificar essa stat. É necessário validar no Enhanced que o texto permanece estável no pause e que compras acessíveis com o ped freemode usam o dinheiro de Michael conforme a escolha do usuário. Eventuais compras que não funcionem continuam como limitação observada, sem introduzir carteira paralela automaticamente.

O campo experimental `Cash` do perfil e `DoctorWallet` foram removidos. Arquivos `characters.json` escritos pelo protótipo podem conter `Cash`; o leitor ignora o campo extra e preserva os demais dados do médico na próxima gravação.
