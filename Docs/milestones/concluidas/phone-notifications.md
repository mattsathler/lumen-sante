# Phone Notifications

**Encerrada por solicitação do usuário em 18/12/2026** na branch `feat/phone-notifications`. Os testes ingame sem confirmação individual permanecem em aberto.

## Objetivo

Adicionar ao celular próprio uma experiência modular de notificações push. Ao receber um aviso com o celular fechado, o aparelho aparece no canto inferior da tela e sobe até pouco menos da metade, mostrando a notificação. O aviso é acompanhado por um som curto semelhante à vibração de um telefone. A entrada do celular usa slide-in no estilo nativo do GTA V, substituindo o fade-in atual. O jogador pode abrir a notificação inteira, consultar o centro de notificações, excluir itens pelo botão de cada cartão e tocar em um item para abrir o app que o enviou.

## Escopo

- O celular oferece prévia parcial, acesso ao centro ao puxar do topo da Home, exclusão individual pela lixeira e navegação para o app remetente.
- Animação de entrada do aparelho em slide-in a partir da borda inferior, no estilo da apresentação nativa do celular no GTA V.
- Contrato interno para apps publicarem notificações com ID, remetente, título, mensagem, horário, categoria, prioridade e referência de destino opcional. O shell valida os metadados e administra fila, apresentação e ciclo de vida.
- Som de alerta curto no recebimento, sem depender de arquivos instalados externamente. A escolha do recurso de áudio será validada contra as APIs disponíveis no Enhanced durante a implementação.
- Integração inicial com avisos de aula e falta da ULSA, e estrutura para comunicados da ULSA, hospital, agenda e futuros plantões.
- Testes sem GTA para contrato, fila, exclusão, navegação, isolamento de sessão, expiração e cleanup.

## Dependências

- [Milestone 4 — player-cellphone](player-cellphone.md) fornece o shell 2D, a entrada por mouse e o registro de apps.
- [Medical Specialization — ULSA](medical-specialization.md) fornece os avisos acadêmicos e horários de aula.
- [Decisão de celular próprio](../../decisoes/veiculo-e-celular-do-jogador.md) e [arquitetura operacional](../../arquitetura/celular-proprio-operacao.md).

## Fora do escopo

- Provedores de plantões ainda não implementados, geração de escala ou novas regras de carreira. A milestone deixa o ponto de integração preparado, sem inventar compromissos.
- Novos apps completos de hospital ou agenda. Um comunicado pode abrir o app remetente existente e opcionalmente uma rota que ele reconheça.
- Mensagens de NPC, chamadas telefônicas, resposta por texto, sincronização online ou dependência de serviços externos.
- Vibração física de controle, até que seja demonstrada como opção compatível e configurável. O requisito recebido é um som perceptível de vibração.

## Comportamento observável e critérios de aceite

1. Ao chegar uma notificação com o celular fechado, o próprio aparelho aparece no canto inferior da tela e sobe até pouco menos da metade, exibindo a notificação; depois se recolhe sem bloquear o jogo.
2. O recebimento toca um som curto de vibração uma vez por notificação aceita; falha de áudio não impede que o aviso entre na fila.
3. Com o aparelho parcialmente visível, o controle de abrir o celular expande o aparelho com a animação slide-in e mostra a notificação completa e sua lista.
4. Na Home, puxar do topo para baixo abre o centro. A lixeira remove somente o aviso escolhido. Clicar no restante do cartão abre o remetente e seu destino reconhecido.
5. Apps publicam notificações por um contrato comum sem acessar diretamente o shell, a persistência ou natives do GTA. Um ID repetido não cria cópias simultâneas.
6. Avisos acadêmicos existentes da ULSA chegam pelo mesmo serviço. O período da manhã e o da tarde continuam sendo reprises da mesma aula e não geram lembretes de duas aulas distintas para a mesma data.
7. Um aviso pode ser descartado sem alterar matrícula, presença, agenda ou estado do app de origem.
8. Troca de médico, encerramento do telefone, morte/interrupção do jogo e unload limpam animações, foco, gestos e callbacks temporários; nenhuma ação pendente pode ser aplicada ao médico anterior.
9. Notificações sem app registrado ou destino válido continuam legíveis e dispensáveis, com fallback que não trava a navegação.

## Checklist de implementação

- [x] Definir `PhoneNotification` imutável e o contrato de publicação com IDs estáveis, remetente, conteúdo, timestamp, categoria, prioridade e destino opcional.
- [x] Implementar serviço central de notificações com fila ordenada e deduplicação por ID.
- [x] Definir limites de tamanho de fila e conteúdo e rejeitar dados inválidos sem interromper o app remetente.
- [x] Implementar estados de não lida, apresentada e dispensada conforme a decisão de retenção aprovada.
- [x] Apresentar o próprio aparelho no canto inferior quando chegar notificação, elevando-o até pouco menos da metade da tela e mostrando o aviso.
- [x] Substituir o fade-in de entrada do aparelho por slide-in a partir da borda inferior, inspirado na apresentação nativa do GTA V.
- [x] Recolher o aparelho parcialmente exibido após a prévia sem bloquear controles ou movimento do jogo.
- [x] Usar slide-in também ao abrir o aparelho pelo controle de celular, sem reutilizar transições de páginas do Maze Bank.
- [x] Tocar um som curto por aviso aceito e tratar falha/ausência de áudio como não fatal.
- [x] Fazer o controle de abrir celular direcionar à notificação pendente conforme a regra de foco aprovada.
- [x] Abrir o centro ao puxar do topo da Home para baixo.
- [x] Exibir os cartões diretamente abaixo da barra de status, sem cabeçalho, e escurecer o papel de parede enquanto o centro estiver aberto.
- [x] Exibir a lixeira nos cartões expandidos e compactos do centro com área de clique separada da abertura do app.
- [x] Implementar clique/toque que abre o app remetente e encaminha destino opcional somente se app e destino forem reconhecidos.
- [x] Fornecer visual e interação acessíveis para notificações sem remetente disponível ou destino desconhecido.
- [x] Adaptar o contrato do app sem remover compatibilidade com Maze Bank e ULSA.
- [x] Ligar os avisos de aula e falta da ULSA ao publicador central, mantendo deduplicação por médico, curso, tipo e data.
- [x] Permitir comunicados estáticos editáveis de ULSA, hospital e jogo sem strings espalhadas pelo shell.
- [x] Preparar ponto de extensão para o futuro produtor de plantões, sem criar escala ou horário fictício.
- [x] Limpar capturas de mouse, áudio em andamento e apresentação transitória em fechar, interrupção, troca de perfil e unload.
- [x] Documentar contrato, controles, configuração dos comunicados e limitações no guia operacional do celular.

## Validação pelo agente, sem GTA

- [x] Checks verificam que IDs iguais atualizam ou deduplicam a entrada sem multiplicar avisos ativos.
- [x] Checks verificam ordenação por prioridade/horário conforme regra aprovada e limites de fila.
- [x] Checks sem GTA cobrem publicação, estados, limites e dispensa e limites de clique dos botões.
- [x] O catálogo valida destinos desconhecidos; a navegação com remetente não registrado foi revisada para permanecer legível no centro.
- [x] Checks verificam que cada produtor ULSA emite no máximo um aviso por evento e médico, inclusive ao recalcular o relógio.
- [x] Checks verificam que descartar notificação não muda o estado acadêmico persistido.
- [x] Checks verificam isolamento entre médicos, revogação de sessão e limpeza após unload.
- [x] Checks verificam falhas no som e conteúdo inválido sem perda da fila nem crash do shell.
- [x] Build Enhanced passa com a referência local da ScriptHookVDotNet Enhanced.
- [x] Pacote contém apenas recursos permitidos e não exige instalar arquivos adicionais no GTA.

## Validação ingame, dependente do GTA do usuário

- [ ] Conferir que o centro mostra os avisos sem cabeçalho, com o fundo escurecido, e que a Home recupera o brilho ao sair.

- [ ] Com um médico ativo e telefone fechado, pressionar `Ctrl+Shift+F12`; conferir o aparelho subindo do canto inferior, leitura, recolhimento em 5 s e um som curto. Confirmar `Test phone notification accepted=True` em `LumenSante/startup.log`.
- [ ] Abrir o celular pelo controle e conferir slide-in desde a borda inferior, no estilo da animação nativa do GTA V.
- [ ] Pressionar `Ctrl+Shift+F12` duas vezes e confirmar que os avisos se apresentam em sequência, sem sobreposição; abrir o telefone e confirmar foco na notificação de horário mais recente.
- [ ] Na Home, puxar do topo para baixo e soltar. Percorrer a lista com a roda do mouse. Voltar com Escape e conferir que gestos curtos ou laterais não abrem o centro.
- [ ] Clicar na lixeira de um cartão compacto e depois do expandido. Conferir que cada clique remove somente um aviso, mantém o centro aberto e que a lista vazia indica que não há notificações.
- [ ] Tocar o aviso de teste ULSA e conferir abertura do app e da rota de horário reconhecida.
- [ ] Receber aviso sem app disponível e conferir conteúdo legível, dispensa e fallback.
- [ ] Na Home e no Maze Bank, pressionar `F12` duas vezes. Conferir os avisos em sequência no topo, o retorno ao mesmo conteúdo após cinco segundos e a abertura da ULSA ao clicar no segundo aviso.
- [ ] Repetir o recebimento dentro do carro, em movimento, com telefone aberto e fechado.
- [ ] Interromper com morte, pausa, troca de médico e unload; confirmar foco e controles normais após retornar.

## Decisões confirmadas

- A prévia se recolhe após 5 segundos; abrir o telefone encerra a prévia e leva ao centro, com a notificação de horário mais recente destacada.
- A fila e o conjunto de IDs vistos existem somente na memória da sessão do plugin/médico. Reiniciar a sessão limpa histórico e deduplicação.
- Na entrega original desta milestone, a ULSA publicava lembretes às 7h15 e 7h30 somente para a janela da manhã. A regra vigente foi atualizada pela [milestone ULSA Rating](../em-andamento/ulsa-rating.md): aulas/reforços recebem push às 7h50/12h50 e provas às 7h30/12h30; a falta continua avisada após 13h30.
- Comunicados estáticos serão dados editáveis, mas nenhum texto será incluído nesta milestone. ID aceito ou dispensado não reaparece durante a sessão.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem estar marcados com evidência registrada. O build Enhanced deve passar. Os itens ingame permanecem pendentes até o usuário confirmar os resultados na instalação GTA V Enhanced.

## Evidências

- Centro sem cabeçalho com camada preta de 65% limitada ao visor. A prévia em `artifacts/notifications-preview.png` mostra o aviso comum à esquerda e o centro à direita. `Validate-Startup.ps1` passou com 375 verificações, incluindo posição dos cartões e transparência dos cantos. Build Release Enhanced sem avisos nem erros.

- O gesto vertical da Home foi restaurado a pedido do usuário. A exclusão lateral continua removida. A prévia local mostra o ícone de lixeira nos dois tamanhos de cartão. `Validate-Startup.ps1` passou com 374 verificações, incluindo direção do gesto e área da lixeira em três escalas. Build Release Enhanced sem avisos ou erros.

- O atalho `F12` com o celular aberto usa a mesma fila dos avisos reais. O cartão compacto aparece sobre a Home ou o app e abaixo do cursor. `Validate-Startup.ps1` passou com 381 verificações, incluindo sequência, histórico sem repetição e limites do clique. Build Release Enhanced sem avisos ou erros. Validação visual pendente.

- A captura do usuário mostrou o fundo do telefone cobrindo o cartão e texto fora da moldura. A prévia e o centro agora usam cartões rasterizados em RGBA sobre o wallpaper via `CustomSprite`. A prévia deixa aproximadamente 44% da tela do aparelho à vista. A abertura continua dessa posição.
- Após a correção, `scripts/Validate-Startup.ps1` passou com 356 verificações. A composição local em `artifacts/notifications-preview.png` mostra os dois aparelhos inteiros para inspecionar as margens. O build Release Enhanced passou sem avisos nem erros. Repetir `Ctrl+Shift+F12` no Enhanced para confirmar a sobreposição e o movimento.

- Implementação: `Apps/PhoneNotifications.cs`, `Runtime/UlsaNotificationProducer.cs`, `Interface/Phone/Core/PlayerPhoneScreen.cs` e `Interface/Phone/Core/PlayerPhoneRenderer.cs`; comunicados em `Assets/phone/notifications.json`.
- Evidências locais: `scripts/Build-Plugin.ps1 -Edition Enhanced` passou (0 erros; um aviso ProjectData ao escrever cache fora do workspace). `scripts/Validate-Startup.ps1` passou com 331 checks; o build das fixtures registrou o mesmo aviso ProjectData externo. `git diff --check` passou. O pacote Enhanced contém o JSON de configuração e os assets permitidos; não inclui a DLL externa SHVDNE.
- Validação ingame: pendente de confirmação do usuário; build e checks não comprovam som, animação, leitura, clique ou foco visual no Enhanced.
