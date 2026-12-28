# astra-os

**Status:** planejada.

## Objetivo

Permitir que o médico use os computadores do Eclipse Hospital ao sentar-se em uma cadeira vinculada a um monitor. O AstraOS abre como uma interface desktop sobre a cena do GTA V, dentro de uma moldura de monitor, e oferece LSHP, X-ray e MRI.

## Escopo

- Identificar e registrar as estações de computador suportadas no Eclipse Hospital: mesas clínicas com monitor, console de Raio X e console de MRI. A associação entre cadeira, monitor e sala deve ser explícita; uma cadeira comum não abre o AstraOS.
- Abrir o AstraOS quando o jogador termina de sentar em uma cadeira de estação disponível. O shell deve aparecer sobre a cena do jogo, com a moldura física do monitor em volta da área da tela, como a moldura usada pelo celular.
- Implementar um desktop navegável com ícones e janelas retangulares, abrir/minimizar/fechar apps e devolver o foco ao jogo ao encerrar a sessão.
- Usar a referência visual [AstraOS desktop](../references/astra-os-reference.jpeg): fundo verde acinzentado claro com textura discreta, ícones pixelados alinhados na lateral, rótulos pequenos em maiúsculas e janelas cinza retangulares com título monoespaçado, ícone compacto e botões quadrados de janela. As bordas podem usar o relevo simples pressionado/alto de interfaces antigas. Não usar cantos arredondados, sombras modernas, blur, transparência, gradientes ou animações decorativas.
- Manter os textos das interfaces em inglês, seguindo a decisão de `ui-rework`.
- Disponibilizar LSHP nas estações suportadas. Disponibilizar X-ray somente na estação de Raio X e MRI somente na estação de MRI; na mesa clínica esses dois apps não aparecem. A lista não inclui outros apps nesta milestone.
- Implementar LSHP desktop com todos os recursos atuais da versão mobile:
  - **Current Shift:** cargo, pontos, tempo restante ou hora extra e progresso de cada tarefa publicada no quadro.
  - **Settings:** limite de pacientes simultâneos, frequência de callouts e acesso ao editor dos uniformes de enfermeiro, médico e cirurgião nos modelos masculino e feminino.
  - Reutilizar os mesmos contratos, validações, arquivos, dados por médico e fluxos de edição do LSHP mobile. Alterar um valor em um formato deve refletir no outro sem uma cópia independente dos dados.
- Adicionar ao LSHP mobile e desktop a configuração **World simulation while using a computer**, que define se a simulação do mundo continua ou pausa enquanto uma sessão do AstraOS está aberta. A configuração vale somente durante o uso de um computador. Proposta inicial, ainda sem confirmação do usuário: manter a simulação ativa por padrão, preservando o comportamento atual do jogo ao usar o celular.
- Integrar os apps X-ray e MRI ao fluxo físico já existente: eles exibem o procedimento correspondente e permitem iniciar ou cancelar quando as condições da sala e do paciente estiverem satisfeitas. Não criam uma segunda implementação de sessão clínica.
- Capturar somente os controles necessários durante a sessão desktop. Fechar o AstraOS, levantar-se, trocar de médico ou encerrar/descarregar o plugin deve restaurar foco, controles e estado do jogador, sem prender o usuário à cadeira.
- Tratar monitor, cadeira ou recurso indisponível com uma saída legível e segura; falha de renderização ou carregamento de um app não pode deixar o jogador sentado sem controle.

## Dependências

- [ui-rework](../concluidas/ui-rework.md): LemonUI fora do celular, idioma inglês e o plantão no LSHP.
- [Los Santos Health Program (LSHP)](../concluidas/lshp.md): preferências, uniformes, editor e informações do plantão que o app desktop deve expor.
- [xray-mri](../em-andamento/xray-mri.md): salas, cadeiras, paciente posicionado, ordem, persistência, cancelamento e sessão de exame existentes.
- [Hospital Anchors](../concluidas/hospital-anchors.md) e dados do MLO Eclipse 1.6: localização e disponibilidade de cadeiras, monitores e áreas de interação.
- [player-cellphone](../concluidas/player-cellphone.md): ciclo do LSHP mobile usado como referência para a paridade de recursos e persistência.
- ScriptHookVDotNet Enhanced API v3, LemonUI e renderização 2D do telefone já usada pelo plugin.

## Fora do escopo

- Substituir ou redesenhar o shell, a moldura ou os outros apps do celular.
- Disponibilizar ULSA, Maze Bank, Ride4U, Agenda, Developer Settings ou qualquer outro app no AstraOS nesta milestone.
- Alterar as regras clínicas de encaminhamento, exames, recompensas, pontuação ou persistência de Raio X/MRI.
- Acrescentar capacidades ao LSHP além da configuração de simulação enquanto o computador está aberto; as capacidades atuais do mobile precisam estar presentes no desktop.
- Abrir o AstraOS em qualquer cadeira sem estação de computador cadastrada ou fora dos postos suportados do Eclipse Hospital.
- Criar resultados diagnósticos, achados ou interpretação clínica para os exames.
- Declarar compatibilidade de coordenadas, animações ou natives no Enhanced apenas por inspeção do código ou pelo simulador.

## Comportamento observável e critérios de aceite

1. Em uma cadeira cadastrada junto a um computador livre, o jogador pode sentar-se e o AstraOS abre após a transição de sentar; uma cadeira comum ou ocupada não abre uma sessão.
2. O AstraOS é desenhado sobre o jogo e dentro da moldura de monitor. A moldura e a área ativa da tela não cobrem uma à outra, e a interface permanece legível na resolução suportada.
3. O desktop segue a referência visual: fundo verde acinzentado discreto, ícones pixelados em coluna, janelas cinza quadradas com títulos e controles compactos, contornos/bevel clássicos e sem efeitos modernos ou cantos arredondados.
4. O desktop abre e fecha apps, volta ao desktop e encerra a sessão sem perder o estado atual do jogo ou deixar entrada/foco presos.
5. Nas mesas clínicas, o LSHP aparece; nos consoles de imagem, LSHP e o app correspondente aparecem. O app do outro tipo de exame não pode iniciar procedimento naquela estação.
6. A aba **Current Shift** exibe o mesmo cargo, pontuação, tempo/hora extra e tarefas que o LSHP mobile para o médico ativo. Abrir ou consultar a aba não conclui tarefa nem altera pontuação.
7. As configurações de limite e frequência usam as validações e persistência atuais do LSHP. Alterações feitas no desktop são visíveis no app mobile, e vice-versa, sem redefinir outras preferências.
8. O acesso a cada função/modelo de uniforme abre o editor de uniforme já existente, preserva as regras de rascunho, salvar, cancelar e restauração do visual do médico ativo.
9. **World simulation while using a computer** oferece estados ativos e pausados. O estado escolhido afeta a simulação do mundo apenas enquanto AstraOS está aberto, vale tanto para estações clínicas quanto de imagem e é respeitado após a sessão terminar. O valor inicial deve ser registrado após confirmação do usuário.
10. Na sala de Raio X, o app X-ray só inicia com paciente válido deitado na mesa daquela sala e o operador sentado no console correto. Na sala de MRI, a mesma regra é aplicada exclusivamente ao app MRI e à mesa de MRI.
11. Iniciar, concluir ou cancelar um exame pelo app desktop atualiza uma única vez a sessão e a ordem de plantão correspondentes, obedecendo aos estados, resultados e gravação de `xray-mri`.
12. Fechar o app ou o sistema durante um exame em andamento segue o cancelamento seguro da sessão existente e devolve controles e paciente a um estado válido, sem concluir exame incompleto.
13. Fechar o AstraOS, sair da cadeira, trocar de médico, terminar o plantão ou descarregar o plugin libera input, foco, sessão desktop e eventuais recursos temporários. A configuração de pausa também é revertida ao estado normal do jogo.
14. Em caso de cadeira ocupada, monitor ausente, app indisponível, erro de configuração ou falha de gravação, o jogador recebe um estado legível; outros apps e o controle do personagem continuam recuperáveis.

## Checklist de implementação

- [ ] Inventariar as cadeiras e computadores do Eclipse Hospital e registrar estações clínicas, X-ray e MRI com seus respectivos monitores, sala e apps disponíveis.
- [ ] Confirmar no interior instalado as posições de interação das mesas clínicas e os consoles de X-ray/MRI; complementar os anchors que estiverem ausentes.
- [ ] Definir e implementar a entrada e saída da sessão de computador, incluindo cadeira ocupada, transição de sentar, fechamento e recuperação por perda de foco.
- [ ] Implementar o shell AstraOS com área de desktop, ícones, janelas, foco e navegação por mouse/teclado.
- [ ] Implementar o enquadramento do AstraOS dentro da moldura de monitor e adaptar layout à resolução de jogo suportada.
- [ ] Aplicar o estilo da referência e conferir contraste e legibilidade de rótulos e conteúdo em fundo verde acinzentado.
- [ ] Registrar o catálogo desktop e restringir a disponibilidade de X-ray/MRI à estação correspondente.
- [ ] Expor no LSHP desktop todos os estados e ações de Current Shift e Settings disponíveis no mobile.
- [ ] Compartilhar dados e regras do LSHP entre os renderers desktop e mobile sem duplicar validação ou armazenamento.
- [ ] Integrar no LSHP a configuração de simulação ativa/pausada durante AstraOS; registrar valor padrão e persistir por médico após confirmação do usuário.
- [ ] Garantir que a configuração de simulação só se aplique enquanto uma sessão de AstraOS está ativa e restaurar o mundo em todo caminho de saída.
- [ ] Integrar X-ray e MRI às sessões clínicas existentes, preservando guardas, cancelamento, persistência e pontuação.
- [ ] Tratar troca de perfil, fim de plantão, falha de escrita, encerramento de app e descarregamento do plugin sem recursos presos.
- [ ] Atualizar documentação de uso, catálogo de estações, formato da nova configuração e evidências.

## Validação pelo agente, sem GTA

- [ ] Verificar que cada estação cadastrada associa cadeira, monitor, sala e conjunto de apps sem colisão de IDs.
- [ ] Verificar que cadeiras não cadastradas e estações ocupadas não iniciam o AstraOS.
- [ ] Verificar que a lista e as permissões de apps são corretas para as mesas clínicas, Raio X e MRI.
- [ ] Comparar contratos e ações mobile/desktop do LSHP para cobrir todas as funções mobile no desktop.
- [ ] Verificar limites e enumerações das configurações de LSHP, isolamento por médico e leitura cruzada entre os renderers.
- [ ] Verificar migração, padrão, corrupção, versão futura e falha de gravação do estado World simulation.
- [ ] Verificar que o modo de pausa é restaurado em fechamento, cancelamento, troca de perfil, fim de plantão, exceção e descarregamento.
- [ ] Verificar que X-ray e MRI delegam ao procedimento existente e não duplicam gravação nem recompensa.
- [ ] Verificar que fechamento/cancelamento desktop durante exame não publica uma sessão incompleta.
- [ ] Inspecionar todos os caminhos de foco, captura de input e cleanup após falha de app ou de renderização.
- [ ] Executar `scripts/Validate-Startup.ps1` e builds Legacy e Enhanced após implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] No GTA V Enhanced e Eclipse Hospital suportado, aproximar-se de cada mesa clínica com computador, sentar-se e conferir a abertura do AstraOS dentro da moldura do monitor.
- [ ] Repetir no console de Raio X e no console de MRI; conferir que o computador correto abre e que uma cadeira ocupada não inicia outra sessão.
- [ ] Conferir o fundo, a coluna de ícones, as janelas cinza, o relevo clássico, as fontes/rótulos e a moldura contra a [imagem de referência](../references/astra-os-reference.jpeg).
- [ ] Abrir/voltar/fechar apps com mouse e teclado e confirmar que o personagem e a sessão se recuperam ao sair do computador.
- [ ] Comparar o LSHP desktop com o mobile em dois médicos, conferindo Current Shift, configurações, uniformes e alterações compartilhadas.
- [ ] Alterar cada modo de World simulation pelo LSHP e confirmar no desktop se o tempo e o mundo prosseguem ou param conforme a escolha; fechar AstraOS em cada modo e conferir que a simulação normal retorna.
- [ ] Tentar iniciar X-ray sem paciente posicionado, com paciente válido na sala correta e na sala errada; confirmar guardas e resultado correspondentes.
- [ ] Repetir os três cenários de início, conclusão e cancelamento para MRI.
- [ ] Fechar a janela durante exame e conferir que o paciente, o plantão e os controles não ficam presos nem registram conclusão indevida.
- [ ] Trocar de médico e encerrar o plantão com AstraOS aberto; confirmar salvamento das configurações, restauração da simulação e limpeza da sessão.
- [ ] Recarregar o plugin e confirmar persistência das configurações de LSHP e do modo de simulação.

## Critério de conclusão

Todos os itens de implementação e validação local devem ter evidência e os builds Legacy e Enhanced devem passar. A milestone só pode ser marcada como concluída depois da confirmação do usuário dos cenários no GTA V Enhanced; compilação e simulador não comprovam o funcionamento visual ou das interações no jogo.

## Evidências

Milestone criada a partir do pedido do usuário. A referência fornecida foi preservada em `Docs/milestones/references/astra-os-reference.jpeg`. A integração dos apps e estações ainda não foi implementada. O padrão inicial da configuração de simulação permanece como proposta até confirmação do usuário.
