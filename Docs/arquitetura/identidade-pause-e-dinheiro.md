# Identidade no pause e dinheiro pessoal

**Estado:** investigação em 13/12/2026; a [decisão posterior](../decisoes/dinheiro-do-michael.md) determina usar o dinheiro do Michael. As etapas de carteira separada descritas abaixo são histórico do protótipo, removido do código vigente.

`CharacterProfile.Cash` guarda dólares inteiros por ID; perfis existentes recebem zero por padrão. `DoctorWallet` grava créditos/débitos no perfil com limite inferior zero e rejeição de overflow. O editor busca o saldo atual antes de salvar um rascunho de aparência, para não reverter dinheiro alterado durante a edição. Os testes cobrem isolamento, débito recusado e persistência. Nenhum crédito/débito do GTA foi conectado ainda, nem o saldo é apresentado como dinheiro utilizável. Isso evita declarar compras nativas antes de medir o caminho real.

O diagnóstico Ctrl+F9 agora registra ID/saldo do médico, `Game.Player.Money`, `GET_PLAYER_NAME`, estado do pause e stats SP0/SP1/SP2 somente por leitura. Comparar esses valores antes/depois de uma compra real será parte da prova; a leitura isolada não confirma que a loja ou máquina usa o saldo do médico. Não há escrita nas stats dos protagonistas.

## Menu de pausa

O nome do perfil salvo não é automaticamente o nome do pause. A API v3 usada no projeto não expõe um setter direto de nome/retrato para o cabeçalho do Story Mode. A [implementação pública de FreemodeIdentity](https://github.com/KernelPryanic/FreemodeIdentity/blob/main/Spoof.cs) identifica a combinação de hash de arquétipo do modelo freemode e índice do personagem ativo como responsável por tratar o ped como protagonista e dirigir nome/retrato do pause; o próprio código alerta que o arquétipo é compartilhado e o índice é persistido pelo save. Isso fornece um caminho de investigação, mas não implementa um nome/foto arbitrário do médico nem autoriza reutilizar offsets sem verificar a build Enhanced em execução.

O [projeto FreemodeIdentity](https://github.com/KernelPryanic/FreemodeIdentity/blob/main/README.md) usa também um shim nativo para redirecionar dinheiro. Portanto, atribuir `Game.Player.Money` ou `SPx_TOTAL_CASH` sem essa proteção pode atingir um protagonista. O Lumen Santé ainda não usa esse mod nem escreve essas stats. A entrega do nome e retrato precisará de um método específico para o cabeçalho, com reversão no reload, e comprovação de que os protagonistas e demais peds freemode não são alterados.

## Próxima prova no Enhanced

Com um médico selecionado, Ctrl+F9 gera o JSON de linha de base em `scripts/LumenSante/diagnostics`. Registrar visualmente o cabeçalho do pause e testar uma máquina de refrigerante com o saldo atual do GTA, depois Ctrl+F9 novamente, permite identificar quais leituras mudam. Esse teste não deve ser interpretado como compra com saldo do Lumen Santé até existir a ponte nativa e um crédito controlado no perfil. Cada categoria de compra terá sua própria validação.

## Diagnóstico recebido e protótipo do cabeçalho

O usuário confirmou ingame que a **foto já muda** com o ped freemode, mas o nome e o saldo exibidos continuam como Michael. O relatório de 13/12/2026 04:57:20 UTC, Enhanced `2.0.1158.16`, registra o perfil `b8fe110c1c1a4f7fb19de39fcf2dec98`, saldo Lumen `0`, modelo `0x9C9EFFD8`, `Game.Player.Money = 0`, `GET_PLAYER_NAME = SirSathler` e stats SP0/SP1/SP2 `696750/3437035/514720`. `GET_PLAYER_NAME` é o nome da conta e não o rótulo Michael observado no pause. Os saldos SP são leituras apenas; não foram modificados. O teste indica que retrato, texto e dinheiro do cabeçalho seguem caminhos diferentes.

O código vigente tenta preencher `SET_HEADING_DETAILS` do cabeçalho do pause com nome do médico, hora do jogo e uma leitura de `SP0_TOTAL_CASH`, somente enquanto o perfil está ativo e o pause aberto. Essa chamada foi [documentada em pesquisas da comunidade sobre o Scaleform do pause](https://forum.cfx.re/t/a-way-to-customize-info-displayed-in-the-top-right-corner-of-the-pause-menu-map/1706450); a persistência visual no Enhanced ainda requer teste. Nenhum valor financeiro nativo é escrito.
