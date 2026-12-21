# Character Selection — investigação inicial

**Início:** 13/12/2026. Teste ingame do frontend realizado pelo usuário; criador completo ainda sem validação. Não foi utilizado código ou modelo de dados do projeto antigo.

## Criador original

A [pesquisa sobre o criador](https://github.com/Goodvibes74/gta5-under-the-hood/blob/main/docs/gameplay/player/online-character-creator.md) situa a lógica no `maintransition`, vinculada a uma sessão Online e persistência do servidor. O estudo refere-se ao Legacy; não comprova isolamento desse fluxo no Enhanced. O projeto dispõe de primitivas de aparência e frontend, mas ainda não tem uma entrada validada para o criador completo no Story Mode.

A exigência original foi superada pela [autorização do criador próprio](../decisoes/criador-proprio.md). A pesquisa abaixo preserva o histórico; a implementação vigente está em [criador próprio](criador-proprio.md).

### Inspeção direta do Enhanced

Foi inspecionado o [maintransition decompilado do Enhanced](https://github.com/acidlabsdev/gtav-enhanced-scripts/blob/main/scripts/maintransition.c), blob `6f83ebf171deeae7654b20df2e825f0d59ba4a17`. O fluxo prepara recursos, ativa o frontend e popula os menus em funções separadas. Portanto, a native de abertura do layout não executa sozinha a lógica de criação. Não foram copiados scripts ou globals desse material para o plugin. A revisão estática não prova que uma adaptação estável seja impossível.

### Referência oficial do LSPDFR

Consulta solicitada pelo usuário em 13/12/2026:

- O [guia Characters](https://www.lcpdfr.com/wiki/lspdfr/04/features/characters/) confirma um criador funcional com o sistema de personalização do GTA Online.
- O [anúncio oficial de 0.4](https://www.lcpdfr.com/news/stories/records/lspdfr/lspdfr-04-announcement-preview-r77/) descreve a implementação como criador próprio do LSPDFR. Isso não documenta uma chamada independente que abra o fluxo completo no ScriptHookVDotNet.
- As páginas comprovam a experiência funcional no singleplayer. Não detalham suficientemente a camada de controle dos menus, sua reutilização externa ou a portabilidade para Enhanced/SHVDN. Não concluir impossibilidade a partir dessas lacunas.

A referência do LSPDFR orienta a experiência funcional. Posteriormente o usuário autorizou o criador próprio.

## Identidade, dinheiro e telefone

[FreemodeIdentity](https://github.com/KernelPryanic/FreemodeIdentity) usa uma camada nativa de redirecionamento de transações e adaptação de identidade para permitir gastos no Story Mode. Isso oferece uma direção de investigação; não demonstra que apenas atribuir `Game.Player.Money` resolva todos os serviços. Não foram copiados offsets ou código de hooks, e não foi adicionada dependência desse mod.

[iFruitJailbreak](https://github.com/sruckstar/iFruitJailbreak) mantém tabelas específicas por edição/versão para contatos e outros dados do telefone, além da interface Scaleform. É candidato a estudo; não há integração no Lumen Santé nem garantia de cobertura na instalação do usuário.

## Diagnóstico preparado

No build de investigação, **Ctrl+Shift+F9** gera `scripts/LumenSante/diagnostics/character-probe-<data>.json`. A ferramenta apenas lê versão do executável/API, modelo atual, estado de sessão, frontend, presença do `maintransition`, retorno da API de dinheiro e stats SP0/SP1/SP2. Cada consulta registra falha isoladamente.

A ferramenta não troca personagem, inicia scripts Online, abre frontend, realiza compras ou escreve saldo/stats. Portanto, o relatório não constitui prova de criação ou compras funcionando. Não usa índices globais ou patches de memória.

### Teste da tela original

O diagnóstico histórico **Ctrl+F8**, retirado após a decisão do criador próprio, solicitava exclusivamente `FE_MENU_VERSION_MP_CHARACTER_CREATION` pela native de frontend. A ferramenta não desenha um editor próprio, popula menus, inicia `maintransition`, conecta ao Online nem altera stats/globals. Fora de menus, missões e transições, testa se o layout original é reconhecido. Nova pressão no atalho encerra o teste; há fechamento automático em 15 segundos. Esc/voltar do jogo também pode encerrar o frontend. O resultado é registrado em `scripts/LumenSante/diagnostics/original-frontend-<data>.log`.

Ver o layout, inclusive uma tela vazia, não confirma o criador completo. A etapa seguinte depende de observar o resultado no Enhanced; criação, edição e salvamento continuam sem validação. Falhas permanentes de fechamento são registradas após três tentativas, com recuperação pelo controle de voltar do jogo se necessário.

**Resultado relatado em 13/12/2026:** o usuário observou uma janela sem botões. O log `original-frontend-20261213-041602...` registra abertura às 04:16:02 UTC, reconhecimento do hash do frontend e encerramento pelo limite de 15 segundos às 04:16:17 UTC, em jogo `2.0.1158.16`/API `3.9.0.0`. O teste confirma a abertura do layout; não houve criação de personagem. Repetir a mesma native isolada não resolve a ausência da lógica dos menus.

## Próximos passos condicionados

1. Validar a sala, a aparência e os controles do criador próprio pelo roteiro preparado; F6 gerencia médicos.
2. Investigar a ponte de identidade e transações com proteção dos protagonistas; mapear a versão Enhanced antes de qualquer escrita.
3. Só escolher a arquitetura financeira definitiva após testes de compras reais preparados pelo Codex e observados pelo usuário.
4. Perfis e provider foram implementados; validar no jogo retorno, cancelamento, exclusão e restauração por ID.

## Git

O commit do encerramento de Plugin Start foi tentado com a mensagem `feat: complete plugin startup milestone and audit fixes`. `git add` e `git commit` falharam por bloqueio de escrita em `.git/index.lock`. Em leitura posterior do histórico, foi identificado o commit `28f2ad3` (`Add core character management and startup flow for LumenSante`), que contém Plugin Start e seu registro de encerramento. O autor dessa tentativa não conseguiu escrever no Git; não atribuir a ele a criação desse commit. As mudanças posteriores de investigação de Character Selection permanecem no workspace.
