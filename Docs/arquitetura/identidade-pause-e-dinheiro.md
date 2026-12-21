# Nome no pause e dinheiro do Michael

**Decisão atual:** [carteira e interfaces próprias](../decisoes/carteira-e-interfaces-proprias.md). As seções sobre dinheiro de Michael preservam a investigação e a tentativa anterior, que falhou no teste do navegador. `CharacterProfile` guarda nome e aparência; a carteira atual fica em arquivo independente por ID. Perfis gravados pelo protótipo antigo com a propriedade extra `Cash` continuam legíveis; a próxima gravação retira esse campo.

## Evidência ingame

O usuário confirmou que a **foto do pause muda** para o médico freemode, enquanto nome e saldo ainda apareciam como Michael. O diagnóstico de 13/12/2026 04:57:20 UTC, Enhanced `2.0.1158.16`, registrou modelo `0x9C9EFFD8`, `Game.Player.Money = 0`, `GET_PLAYER_NAME = SirSathler` e stats SP0/SP1/SP2 `696750/3437035/514720`. A leitura de `GET_PLAYER_NAME` não corresponde ao rótulo Michael observado no pause. Nenhuma stat foi escrita. O relatório não prova qual conta uma compra com freemode debita.

## Cabeçalho do pause

`PauseIdentityHeader` tenta aplicar o nome do perfil ativo via método Scaleform `SET_HEADING_DETAILS`, enquanto o pause está aberto. O método e a necessidade de atualização frequente foram [documentados em pesquisa sobre o cabeçalho do pause](https://forum.cfx.re/t/a-way-to-customize-info-displayed-in-the-top-right-corner-of-the-pause-menu-map/1706450). Os outros campos usam hora nativa e leitura de `SP0_TOTAL_CASH`, sem escrita. A estabilidade visual do nome, da foto e do valor precisa de teste no GTA V Enhanced; o método pode ser reescrito pelo próprio jogo.

O [exemplo `ps-pause/client.lua` indicado pelo usuário](https://github.com/Project-Sloth/ps-pause/blob/main/client.lua) confirma a sequência `BEGIN_SCALEFORM_MOVIE_METHOD_ON_FRONTEND_HEADER("SET_HEADING_DETAILS")`, três strings, um booleano e `END_SCALEFORM_MOVIE_METHOD` durante o pause. A native antiga `PushScaleformMovieFunctionParameterString` usada no exemplo é alias de `SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING`, já empregada no plugin. O exemplo é de FiveM e usa `false` para a opção de multiplayer; no Story Mode a chamada do Lumen Santé mantém `true`. O exemplo também muda título, cores e fundo do pause, recursos fora da alteração de nome solicitada. Essa comparação não comprova o resultado no Enhanced; a verificação visual continua pendente.

O protótipo anterior `LUMEN $0` foi retirado. O terceiro campo do Scaleform exibe a leitura do dinheiro do Michael. Isso é apresentação; compras continuam inteiramente no código do GTA. O plugin não usa memória compartilhada, índice do protagonista, shim financeiro ou o projeto externo [FreemodeIdentity](https://github.com/KernelPryanic/FreemodeIdentity/blob/main/Spoof.cs).

## Roteiro histórico da tentativa com Michael

- Abrir o pause com um médico ativo e verificar se o nome do perfil substitui Michael sem piscar; fechar, abrir novamente, trocar de médico e executar `Reload()`.
- A confirmação do saldo de Michael no cabeçalho foi superada pela decisão de carteira própria.
- A compra no navegador foi testada pelo usuário e acusou fundos insuficientes apesar do valor exibido. Outras compras nativas não são requisito desta milestone.

Ctrl+Shift+F9 é somente leitura e grava o relatório em `scripts/LumenSante/diagnostics`.

## Teste do nome após o relato de Michael

O usuário testou a primeira implementação e o nome permaneceu Michael. A causa identificada na [discussão do ScriptHookVDotNet](https://github.com/scripthookvdotnet/scripthookvdotnet/discussions/1315) é que `Tick` deixa de ser chamado durante o pause vanilla, embora `KeyDown` e `KeyUp` continuem disponíveis. A primeira implementação atualizava o cabeçalho apenas em `Tick`, depois de verificar que o pause estava aberto, portanto podia nunca enviar a chamada.

Agora o plugin também tenta `SET_HEADING_DETAILS` nos eventos de teclado durante o pause, inclusive ao soltar Escape, e registra uma vez por abertura em `characters.log` se o frontend aceitou a chamada ou a recusou. Aceitação da chamada nativa não prova que o texto permanece visível: a [pesquisa do cabeçalho](https://forum.cfx.re/t/a-way-to-customize-info-displayed-in-the-top-right-corner-of-the-pause-menu-map/1706450) relata que o jogo pode sobrescrevê-lo a cada quadro. A validação visual no Enhanced permanece aberta. Se Michael continuar, o log distingue ausência de execução de sobrescrita pelo frontend; a atualização por teclado não deve ser declarada solução estável sem esse teste.

## Observações posteriores no jogo

O usuário confirmou que, mesmo mostrando o saldo de Michael, o navegador informa fundos insuficientes para compras com a médica freemode. Isso reprova a premissa de que apenas ler/exibir `SP0_TOTAL_CASH` permite gastar a conta de Michael. O teste não comprova qual caminho de compra falha, mas comprova que a compra relatada não está integrada. Depois do teste, o usuário aprovou carteira própria e interfaces de compras em milestone futura.

Também foram observados no mapa missões do Michael e o marcador do carro pessoal dele. Ambos são consistentes com scripts do modo história ainda ativos após `SET_PLAYER_MODEL`, mas a origem de cada marcador precisa ser identificada antes de ocultá-lo. Não remover blips indiscriminadamente nem alterar progresso ou saves das missões.

O [projeto FreemodeIdentity](https://github.com/KernelPryanic/FreemodeIdentity) documenta que lojas do Story Mode resolvem gastos pela identidade do modelo e descreve uma ponte nativa para transações de um ped freemode. É referência de arquitetura e não prova de que sua carteira própria possa ser trocada pela conta real de Michael no Enhanced instalado. A próxima prova deve isolar: (1) qual transação o navegador tenta fazer, (2) se um redirecionamento pode debitar a conta real exatamente uma vez, (3) quais blips pertencem ao enredo/carro do Michael sem atingir marcadores do Lumen Santé.

O diagnóstico somente leitura de Ctrl+Shift+F9 agora inclui `VisibleBlips` (handle, sprite, cor e coordenadas) obtidos pela API v3. O levantamento não identifica por si só o script proprietário de cada marcador e não oculta nem remove blips. Um retrato com a médica ativa, junto à posição/ícone observado no mapa, permite selecionar candidatos para teste posterior; comparar com Michael ativo é necessário antes de alterar a visibilidade.

A carteira atual fica em `doctor-wallets.json`, separada do cadastro. Um ID novo recebe R$ 1.000. Escritas usam arquivo temporário, substituição atômica e backup; arquivo futuro ou irrecuperavelmente corrompido bloqueia alterações. A HUD mostra somente o saldo dessa carteira. A tentativa anterior de cabeçalho foi alterada para não ler mais `SP0_TOTAL_CASH`; sua capacidade de substituir Michael continua não comprovada no Enhanced. Compras ainda não usam a carteira porque o usuário as retirou do escopo desta milestone.
