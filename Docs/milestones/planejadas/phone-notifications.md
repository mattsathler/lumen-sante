# Phone Notifications

## Objetivo

Adicionar ao celular próprio uma experiência modular de notificações push. Ao receber um aviso com o celular fechado, o aparelho aparece no canto inferior da tela e sobe até pouco menos da metade, mostrando a notificação. O aviso é acompanhado por um som curto semelhante à vibração de um telefone. A entrada do celular usa slide-in no estilo nativo do GTA V, substituindo o fade-in atual. O jogador pode abrir a notificação inteira, consultar o centro de notificações, dispensar itens com gesto lateral e tocar em um item para abrir o app que o enviou.

## Escopo

- Shell do celular: aparelho parcialmente visível fora do modo de uso, centro de notificações, entrada por arraste do topo do aparelho para baixo, dispensar por arraste lateral, seleção e navegação para o app remetente.
- Animação de entrada do aparelho em slide-in a partir da borda inferior, no estilo da apresentação nativa do celular no GTA V.
- Contrato interno para apps publicarem notificações com ID, remetente, título, mensagem, horário, categoria, prioridade e referência de destino opcional. O shell valida os metadados e administra fila, apresentação e ciclo de vida.
- Som de alerta curto no recebimento, sem depender de arquivos instalados externamente. A escolha do recurso de áudio será validada contra as APIs disponíveis no Enhanced durante a implementação.
- Integração inicial com avisos de aula e falta da ULSA, e estrutura para comunicados da ULSA, hospital, agenda e futuros plantões.
- Testes sem GTA para contrato, fila, exclusão, navegação, isolamento de sessão, expiração e cleanup.

## Dependências

- [Milestone 4 — player-cellphone](../concluidas/player-cellphone.md): shell 2D, entrada por mouse, registro e contrato modular de apps.
- [Medical Specialization — ULSA](../concluidas/medical-specialization.md): fonte de avisos acadêmicos e horários de aula.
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
4. No celular aberto, arrastar a partir do topo para baixo abre o centro; arrastar um cartão para um dos lados o dispensa; tocar em um cartão abre o app remetente e, se houver, seu destino reconhecido.
5. Apps publicam notificações por um contrato comum sem acessar diretamente o shell, a persistência ou natives do GTA. Um ID repetido não cria cópias simultâneas.
6. Avisos acadêmicos existentes da ULSA chegam pelo mesmo serviço. O período da manhã e o da tarde continuam sendo reprises da mesma aula e não geram lembretes de duas aulas distintas para a mesma data.
7. Um aviso pode ser descartado sem alterar matrícula, presença, agenda ou estado do app de origem.
8. Troca de médico, encerramento do telefone, morte/interrupção do jogo e unload limpam animações, foco, gestos e callbacks temporários; nenhuma ação pendente pode ser aplicada ao médico anterior.
9. Notificações sem app registrado ou destino válido continuam legíveis e dispensáveis, com fallback que não trava a navegação.

## Checklist de implementação

- [ ] Definir `PhoneNotification` imutável e o contrato de publicação com IDs estáveis, remetente, conteúdo, timestamp, categoria, prioridade e destino opcional.
- [ ] Implementar serviço central de notificações com fila ordenada e deduplicação por ID.
- [ ] Definir limites de tamanho de fila e conteúdo e rejeitar dados inválidos sem interromper o app remetente.
- [ ] Implementar estados de não lida, apresentada e dispensada conforme a decisão de retenção aprovada.
- [ ] Apresentar o próprio aparelho no canto inferior quando chegar notificação, elevando-o até pouco menos da metade da tela e mostrando o aviso.
- [ ] Substituir o fade-in de entrada do aparelho por slide-in a partir da borda inferior, inspirado na apresentação nativa do GTA V.
- [ ] Recolher o aparelho parcialmente exibido após a prévia sem bloquear controles ou movimento do jogo.
- [ ] Usar slide-in também ao abrir o aparelho pelo controle de celular, sem reutilizar transições de páginas do Maze Bank.
- [ ] Tocar um som curto por aviso aceito e tratar falha/ausência de áudio como não fatal.
- [ ] Fazer o controle de abrir celular direcionar à notificação pendente conforme a regra de foco aprovada.
- [ ] Implementar centro de notificações e gesto de arraste para baixo a partir da região superior.
- [ ] Implementar gesto lateral de dispensar com limiar, cancelamento e retorno visual quando o arraste não atingir o limiar.
- [ ] Implementar clique/toque que abre o app remetente e encaminha destino opcional somente se app e destino forem reconhecidos.
- [ ] Fornecer visual e interação acessíveis para notificações sem remetente disponível ou destino desconhecido.
- [ ] Adaptar o contrato do app sem remover compatibilidade com Maze Bank e ULSA.
- [ ] Ligar os avisos de aula e falta da ULSA ao publicador central, mantendo deduplicação por médico, curso, tipo e data.
- [ ] Permitir comunicados estáticos editáveis de ULSA, hospital e jogo sem strings espalhadas pelo shell.
- [ ] Preparar ponto de extensão para o futuro produtor de plantões, sem criar escala ou horário fictício.
- [ ] Limpar capturas de mouse, gestos, áudio em andamento e apresentação transitória em fechar, interrupção, troca de perfil e unload.
- [ ] Documentar contrato, controles, configuração dos comunicados e limitações no guia operacional do celular.

## Validação pelo agente, sem GTA

- [ ] Checks verificam que IDs iguais atualizam ou deduplicam a entrada sem multiplicar avisos ativos.
- [ ] Checks verificam ordenação por prioridade/horário conforme regra aprovada e limites de fila.
- [ ] Checks percorrem publicar, apresentar, abrir centro, dispensar, abrir app remetente e fechar.
- [ ] Checks verificam fallback para remetente removido e destino desconhecido.
- [ ] Checks verificam que cada produtor ULSA emite no máximo um aviso por evento e médico, inclusive ao recalcular o relógio.
- [ ] Checks verificam que descartar notificação não muda o estado acadêmico persistido.
- [ ] Checks verificam isolamento entre médicos, revogação de sessão e limpeza após unload.
- [ ] Checks verificam falhas no som e conteúdo inválido sem perda da fila nem crash do shell.
- [ ] Build Enhanced passa com a referência local da ScriptHookVDotNet Enhanced.
- [ ] Pacote contém apenas recursos permitidos e não exige instalar arquivos adicionais no GTA.

## Validação ingame, dependente do GTA do usuário

- [ ] Com o médico no mundo e telefone fechado, disparar um aviso de teste; conferir o aparelho subindo do canto inferior até pouco menos da metade, leitura, recolhimento e som curto de vibração.
- [ ] Abrir o celular pelo controle e conferir slide-in desde a borda inferior, no estilo da animação nativa do GTA V.
- [ ] Receber dois avisos em sequência e confirmar ordem, ausência de sobreposição incorreta e acesso pelo controle de abrir telefone.
- [ ] Abrir o centro arrastando do topo para baixo e conferir retorno ao gesto inválido sem deixar a interface presa.
- [ ] Arrastar um aviso para cada lado e conferir exclusão apenas após ultrapassar o limiar; cancelar outro arraste e confirmar que ele permanece.
- [ ] Tocar um aviso ULSA e conferir abertura do app e da tela de destino, se aplicável.
- [ ] Receber aviso sem app disponível e conferir conteúdo legível, dispensa e fallback.
- [ ] Repetir o recebimento dentro do carro, em movimento, com telefone aberto e fechado.
- [ ] Interromper com morte, pausa, troca de médico e unload; confirmar foco e controles normais após retornar.

## Decisões propostas para confirmar durante a implementação

As propostas abaixo ainda não são requisitos confirmados. A implementação deve resolver cada uma com o usuário antes de fixar o comportamento correspondente.

| Tema | Proposta inicial | Questão em aberto |
|---|---|---|
| Tempo da prévia | Recolher após 5 segundos, ou ao abrir o celular | Quanto deve durar e deve sumir ao abrir? |
| Ação do controle do telefone | Abrir o centro com a notificação mais recente destacada | Se houver prévia, abre o centro ou uma tela de detalhe? |
| Retenção | Manter avisos recentes na sessão até dispensar, sem persistência após sair do jogo | O histórico deve sobreviver a reload/crash? |
| Lembretes de aula | Um aviso 15 minutos antes e outro no início da janela; uma única aula lógica por data, mesmo com reprises | Quais antecedências e quais avisos de falta são desejados? |
| Duplicatas já dispensadas | Não reaparecem para o mesmo ID durante a sessão | Duplicatas podem voltar após reiniciar o plugin/jogo? |
| Comunicados | Dados estáticos versionados no plugin, distribuídos por categoria remetente | Os comunicados iniciais devem incluir quais mensagens específicas? |

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem estar marcados com evidência registrada. O build Enhanced deve passar. Os itens ingame permanecem pendentes até o usuário confirmar os resultados na instalação GTA V Enhanced.

## Evidências

- Planejamento: extensão sobre `PhoneAppContracts` e `PhoneAppRegistry`; contrato e comportamento detalhado acima.
- Build e checks: pendentes de implementação.
- Validação ingame: pendente de confirmação do usuário.
