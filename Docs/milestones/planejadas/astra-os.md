# astra-os

**Status:** planejada.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-27.

## Decisões confirmadas no refino

- AstraOS terá renderizador próprio, como o celular. É uma exceção específica à decisão geral de usar LemonUI fora do celular; outros menus do plugin continuam no padrão LemonUI.
- LSHP aparece em todas as estações registradas. X-ray aparece somente na sala de Raio X; MRI aparece somente na sala de MRI.
- Por decisão do usuário, o mundo e os exames continuam ativos. A opção de pausa global foi adiada.

## Objetivo

Permitir que o médico use os computadores do Eclipse Hospital ao sentar-se em uma cadeira vinculada a um monitor. O AstraOS abre como uma interface desktop sobre a cena do GTA V, dentro de uma moldura de monitor, e oferece LSHP, X-ray e MRI.

## Escopo

- Identificar e registrar as estações de computador suportadas no Eclipse Hospital: mesas clínicas com monitor, console de Raio X e console de MRI. A associação entre cadeira, monitor e sala deve ser explícita; uma cadeira comum não abre o AstraOS.
- Abrir o AstraOS quando o jogador termina de sentar em uma cadeira de estação disponível. O shell deve aparecer sobre a cena do jogo, com a moldura física do monitor em volta da área da tela, como a moldura usada pelo celular.
- Implementar um desktop navegável com ícones e janelas retangulares, abrir/minimizar/fechar apps e devolver o foco ao jogo ao encerrar a sessão.
- Usar a referência visual [AstraOS desktop](../references/astra-os-reference.jpeg): fundo verde acinzentado claro com linhas horizontais discretas, ícones pixelados alinhados na lateral e rótulos pequenos em maiúsculas. Apps abrem em janelas cinza retangulares com título monoespaçado, ícone compacto, botões quadrados de minimizar/fechar e bordas de relevo clássico. Não usar cantos arredondados, blur, transparência, gradientes, sombras modernas ou animações decorativas.
- Manter os textos das interfaces em inglês, seguindo a decisão de `ui-rework`.
- Disponibilizar LSHP nas estações suportadas. Disponibilizar X-ray somente na estação de Raio X e MRI somente na estação de MRI; na mesa clínica esses dois apps não aparecem. A lista não inclui outros apps nesta milestone.
- Implementar LSHP desktop com todos os recursos atuais da versão mobile:
  - **Current Shift:** cargo, pontos, tempo restante ou hora extra e progresso de cada tarefa publicada no quadro.
  - **Settings:** limite de pacientes simultâneos de 0 a 40, frequência de callouts (`None`, `Low`, `Medium`, `High`) e acesso ao editor de uniformes de Nurses, Doctors, Surgeons e Reception em `Male`/`Female`. O renderer mobile atual inclui as quatro funções.
  - Reutilizar os mesmos contratos, validações, arquivos, dados por médico e fluxos de edição do LSHP mobile. Alterar um valor em um formato deve refletir no outro sem uma cópia independente dos dados.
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

## Plano arquitetural para implementação

### Estações e ciclo de uso

- Criar um catálogo de estações em `src/LumenSante/Runtime` com ID estável, tipo de sala, posição/heading da cadeira, área de uso do monitor e IDs dos apps instalados. Registrar somente cadeiras comprovadamente associadas a um computador.
- Usar os anchors `Doctor-*` existentes como candidatos para as mesas clínicas; verificar no MLO quais têm monitor antes de registrar uma estação. Reaproveitar as posições documentadas de `ImagingSession` para os consoles de Raio X e MRI e centralizar sua associação no catálogo, sem duplicar coordenadas em dois fluxos.
- `AstraOsRuntime` é o único dono da sessão de estação e da cadeira do jogador em mesas clínicas e consoles de imagem: estação selecionada, estado de sentar, foco, app ativo e saída. Só abre após confirmar a transição da cadeira e sua disponibilidade. A caixa `−` minimiza um app para o desktop, `X` fecha o app para o desktop e `Esc` fecha a sessão AstraOS. Ao sair, restaura cenário, posição/heading salvos e controles.
- Sessões de exame continuam pertencendo a `ClinicalRuntime`/`ImagingSession`. `ImagingSession` usa um contrato da sessão de computador para seat e comandos de UI; AstraOS não assume reserva do paciente, avanço do exame, persistência ou pontuação. Isso evita dois owners para a cadeira e para o cancelamento.

### Apresentação e apps

- Implementar `AstraOsRenderer` em `src/LumenSante/Interface/AstraOs`, usando a abordagem local de `PlayerPhoneRenderer`: canvas virtual escalável, arte composta no lado C#, textura `CustomSprite` e hit testing no mesmo sistema de coordenadas. Não usar WebView, navegador, CEF nem nova dependência.
- Manter um renderer desktop independente do renderer mobile. O desktop inclui wallpaper, coluna de ícones, barra/título quadrado, área interna das janelas e moldura de monitor; layouts do LSHP mobile não devem ser esticados para preencher a tela desktop.
- Criar `AstraOsAppRegistry` com LSHP em todas as estações e apps X-ray/MRI filtrados pelo tipo da estação. O app de imagem pode abrir sem paciente e mostra estado vazio; Start fica desabilitado até `ImagingSession` publicar condições válidas. O app delega ao estado atual e não cria uma segunda sessão.
- Extrair ações e leitura de estado do LSHP para um controlador sem coordenadas de tela. O adapter mobile e o adapter desktop convertem seus alvos de clique em ações sem duplicar validação, dados de turno ou mutações de preferências. `LshpShift` continua sendo um snapshot de leitura das tarefas publicadas.
- Preservar no desktop as quatro funções que o código mobile atual mostra em **Staff uniforms**: Nurses, Doctors, Surgeons e Reception, cada uma com Male/Female.
- O editor de uniformes continua sendo o editor compartilhado já aberto pelo LSHP mobile. Abrir o editor termina a sessão visual do telefone/computador antes de iniciar a cena de prévia, e o fluxo de salvar/cancelar restaura o controle do jogo conforme o contrato atual.

### Simulação

O plugin mantém a taxa de tempo vigente e atualiza a sessão clínica inclusive com o app minimizado. Ao salvar, fecha a estação e retoma a escolta. A pausa configurável fica fora do escopo.

### Falhas, integração e validação

- A posse dos controls e o app ativo são exclusivos: celular, editor de uniforme, menu F6 e AstraOS não podem disputar input ou apresentar duas telas ao mesmo tempo.
- Falha do renderer ou app deve encerrar a sessão visual e liberar o jogador.
- `ClinicalRuntime` persiste a conclusão dos exames e publica pontos como hoje. A janela X-ray/MRI só envia Start/Cancel; fechar durante a varredura segue o cancelamento seguro existente e nunca grava conclusão parcial.
- Os projetos Legacy e Enhanced usam o mesmo código e assets necessários, sem distribuir a DLL de referência do ScriptHookVDotNet.
- As regressões sem GTA devem cobrir o catálogo de estação, filtragem de apps, controlador LSHP, persistência global e cleanup. Resolução, alinhamento da moldura, cena de cadeira, pausa completa e comportamento visual dos exames continuam no checklist ingame.

## Fora do escopo

- Substituir ou redesenhar o shell, a moldura ou os outros apps do celular.
- Disponibilizar ULSA, Maze Bank, Ride4U, Agenda, Developer Settings ou qualquer outro app no AstraOS nesta milestone.
- Alterar as regras clínicas de encaminhamento, exames, recompensas, pontuação ou persistência de Raio X/MRI.
- Abrir o AstraOS em qualquer cadeira sem estação de computador cadastrada ou fora dos postos suportados do Eclipse Hospital.
- Criar resultados diagnósticos, achados ou interpretação clínica para os exames.
- Declarar compatibilidade de coordenadas, animações ou natives no Enhanced apenas por inspeção do código ou pelo simulador.

## Comportamento observável e critérios de aceite

1. Em uma cadeira de estação cadastrada e livre, o jogador pode sentar-se e o AstraOS abre após a transição; cadeira comum ou ocupada não inicia uma sessão.
2. O AstraOS é desenhado sobre o jogo dentro de uma moldura de monitor. Moldura e área ativa ficam alinhadas e a interface permanece legível na resolução suportada.
3. O desktop segue a referência: fundo verde acinzentado com linhas discretas, coluna de ícones pixelados, janelas cinza quadradas com título monoespaçado, botões quadrados e relevo clássico, sem efeitos modernos nem cantos arredondados.
4. `−` minimiza e `X` fecha a janela do app; `Esc` encerra a sessão AstraOS. Cada caminho devolve ao estado certo sem perder estado, deixar controles presos ou sobrepor outra interface do plugin.
5. Nas mesas clínicas, o ícone LSHP aparece. No console de Raio X, aparecem LSHP e X-ray; no console de MRI, LSHP e MRI. Os apps de imagem não aparecem nas outras salas; sem paciente pronto, o app correspondente mostra estado vazio e não oferece Start.
6. A aba **Current Shift** exibe o mesmo cargo, pontuação, tempo/hora extra e tarefas que o LSHP mobile para o médico ativo. Abrir ou consultar a aba não conclui tarefa nem altera pontuação.
7. O limite permanece entre 0 e 40 e a frequência oferece `None`, `Low`, `Medium` e `High`, com as validações/persistência atuais do LSHP. Alterações feitas no desktop são visíveis no app mobile, e vice-versa, sem redefinir outras preferências.
8. O acesso a cada função/modelo de uniforme abre o editor de uniforme já existente, preserva as regras de rascunho, salvar, cancelar e restauração do visual do médico ativo.
9. O mundo continua ativo durante a sessão.
10. Restaurar pelo ícone recupera a janela minimizada.
11. Textos e logs são em inglês. Corrigir inclusive os erros compartilhados do LSHP em português.
12. Na sala de Raio X, X-ray só inicia com paciente válido deitado na mesa daquela sala e o operador sentado no console correto. MRI exige as mesmas condições na mesa e console de MRI.
13. Start, conclusão e cancelamento pelos apps desktop atualizam uma única vez a sessão e a ordem correspondentes, seguindo estados, resultado e gravação de `xray-mri`.
14. Fechar o app ou AstraOS durante exame segue o cancelamento seguro existente, sem gravar conclusão parcial nem prender paciente, cadeira, input ou pontuação.
15. Falha de cadeira, monitor, renderer, app, leitura ou gravação produz erro legível, libera a sessão e preserva o estado seguro do mundo e do jogador.

## Checklist de implementação

- [ ] Manter textos e diagnósticos em inglês.

- [ ] Inventariar monitores/cadeiras clínicas do Eclipse MLO e registrar somente pares estação/monitor confirmados.
- [ ] Unificar os anchors existentes de Raio X e MRI com o catálogo de estações sem duplicar coordenadas de operação.
- [ ] Implementar `AstraOsRuntime` para detectar estação livre, concluir o sentar, abrir a sessão e restaurar jogador/controles ao sair.
- [ ] Implementar minimizar, restaurar, fechar app e sair do AstraOS, distinguindo os quatro estados.
- [ ] Implementar o renderer desktop próprio com canvas escalável, cursor/hit testing, janela, ícones e moldura de monitor.
- [ ] Implementar a composição visual da referência sem efeitos modernos, mantendo texto legível nas resoluções suportadas.
- [ ] Implementar registro e filtragem de apps por estação clínica, Raio X ou MRI.
- [ ] Extrair ações do LSHP para controlador independente de coordenadas de tela e manter adapters mobile/desktop.
- [ ] Expor no LSHP desktop todas as ações e estados atuais do LSHP mobile.
- [ ] Substituir o painel LemonUI de exame pela janela desktop sem deslocar a propriedade da sessão de `ImagingSession`.
- [ ] Preservar guards de sala/paciente, salvamento idempotente, pontuação e cancelamento de X-ray/MRI.
- [ ] Tratar cadeira ocupada, monitor ausente, app indisponível, arquivo inválido, erro de gravação, troca de médico e unload.
- [ ] Atualizar catálogo, decisão de exceção de UI, operação, persistência e evidências.

## Validação pelo agente, sem GTA

- [ ] Verificar IDs únicos e associações estação/cadeira/monitor/sala/app no catálogo.
- [ ] Verificar que a lista de apps é LSHP em clínicas, LSHP+X-ray no Raio X e LSHP+MRI na ressonância.
- [ ] Verificar que X-ray/MRI abrem em estado vazio sem sessão pronta e mantêm Start indisponível.
- [ ] Verificar que minimizar/restaurar/fechar um app e sair do AstraOS fazem transições distintas e idempotentes.
- [ ] Verificar paridade de ações LSHP mobile/desktop para Current Shift, limite 0–40, quatro frequências e quatro funções de uniforme, cada uma com dois modelos.
- [ ] Verificar encerramento idempotente da sessão de computador em todos os caminhos de saída.
- [ ] Verificar que o app de exame apenas envia ações ao `ImagingSession` e não duplica persistência, ordem ou recompensa.
- [ ] Verificar builds Legacy e Enhanced com renderer/assets e sem a DLL de referência ScriptHookVDotNet.
- [ ] Executar `scripts/Validate-Startup.ps1` e regressões de persistência/estado após implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] No GTA V Enhanced e Eclipse Hospital suportado, aproximar-se de cada mesa clínica com computador, sentar-se e conferir a abertura do AstraOS dentro da moldura do monitor.
- [ ] Repetir no console de Raio X e no console de MRI; conferir app correto e rejeição de cadeira comum/ocupada.
- [ ] Conferir o fundo, a coluna de ícones, as janelas cinza, o relevo clássico, as fontes/rótulos e a moldura contra a [imagem de referência](../references/astra-os-reference.jpeg).
- [ ] Abrir/voltar/fechar apps com mouse e teclado e confirmar que o personagem e a sessão se recuperam ao sair do computador.
- [ ] Comparar LSHP desktop e mobile em dois médicos; conferir Current Shift, limite, frequência, uniformes e estado global da nova preferência.
- [ ] Confirmar que o mundo prossegue ao abrir LSHP no computador e que usar o telefone não altera a simulação.
- [ ] Tentar iniciar X-ray sem paciente posicionado, com paciente válido na sala correta e na sala errada; confirmar guardas e resultado correspondentes.
- [ ] Repetir os três cenários de início, conclusão e cancelamento para MRI.
- [ ] Fechar a janela durante exame e conferir que o paciente, o plantão e os controles não ficam presos nem registram conclusão indevida.
- [ ] Trocar de médico e encerrar o plantão com AstraOS aberto; confirmar salvamento das configurações, limpeza da sessão.

## Critério de conclusão

Exigir evidências locais, builds Legacy e Enhanced e confirmação do usuário em jogo.

## Evidências

Em 27/12/2026 o usuário adiou a pausa. O refino foi liberado para simulação contínua. Ver [decisão](../../decisoes/astra-os.md). O script Validate-Docs.ps1 estava ausente na revisão.
