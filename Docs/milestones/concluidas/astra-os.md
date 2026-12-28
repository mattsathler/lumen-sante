# astra-os

**Status:** entregue por aceite do usuário em 2026-12-28. Trabalho na branch `milestone/astra-os`, a partir de `main` em `373b866eae41a42d23137bb5aeb66914684f3bc9`.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-28.

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-28.

## Decisões confirmadas no refino

- AstraOS terá renderizador próprio, como o celular. É uma exceção específica à decisão geral de usar LemonUI fora do celular; outros menus do plugin continuam no padrão LemonUI.
- LSHP aparece em todas as estações registradas. X-ray aparece somente na sala de Raio X; MRI aparece somente na sala de MRI.
- Por decisão do usuário, o mundo e os exames continuam ativos. A opção de pausa global foi adiada.

## Objetivo

Permitir que o médico use os computadores do Eclipse Hospital ao sentar-se em uma cadeira vinculada a um monitor. O AstraOS abre como uma interface desktop sobre a cena do GTA V, dentro de uma moldura de monitor, e oferece LSHP, X-ray e MRI.

## Escopo

- Identificar e registrar as estações de computador suportadas no Eclipse Hospital: mesas clínicas com monitor, console de Raio X e console de MRI. A associação entre cadeira, monitor e sala deve ser explícita; uma cadeira comum não abre o AstraOS.
- Abrir o AstraOS sob comando do jogador já sentado. O shell deve aparecer sobre a cena do jogo, com a moldura física do monitor em volta da área da tela, como a moldura usada pelo celular.
- Implementar um desktop navegável com ícones e janelas retangulares, abrir e fechar apps e devolver o foco ao jogo ao encerrar a sessão.
- Usar a referência visual [AstraOS desktop](../references/astra-os-reference.jpeg): fundo verde acinzentado claro com linhas horizontais discretas, ícones pixelados alinhados na lateral e rótulos pequenos em maiúsculas. Apps abrem em janelas cinza retangulares com título monoespaçado, ícone compacto, um botão quadrado para fechar e bordas de relevo clássico. Não usar cantos arredondados, blur, transparência, gradientes, sombras modernas ou animações decorativas.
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

### Primeira abertura por estação

Após Use computer, AstraBoot controla três segundos de inicialização por ID de estação usando GameTime. AstraOsRenderer exibe a marca AstraOS dentro da moldura e acende 20 pontos quadrados separados, um a cada 150 ms, sem bloquear a simulação. Esc interrompe o boot e preserva a cadeira. A próxima abertura após o boot completo vai direto ao desktop até recarregar o plugin. Efeitos nativos de interface acompanham o início do boot e os cliques em alvos ativos. Falhas de áudio não interrompem a interação.

- [x] Implementar boot por estação, retorno ao desktop e sons de interface.
- [x] Verificar duração, interrupção, reabertura, isolamento entre estações e ausência de controles de apps durante o boot.

### Revisão das cadeiras e da apresentação

HospitalPopulation filtra reservas de visitas, atores e jogador nos dois sentidos. A seleção usa a distância e o lado da mesa. AstraOsRuntime mantém a reserva desde o início da animação até levantar. AstraOsRenderer compõe os ícones separadamente em pixels físicos sobre a moldura preta.

- [x] Separar assento e desktop e compartilhar os assentos das zonas Doctor, Office, Clinic e ClinicDesk.
- [x] Substituir a reserva fixa pelo limite de três médicos NPCs.
- [x] Retirar Esc Exit, escurecer o monitor e rasterizar os quatro ícones na resolução de saída.
- [x] Validar seleção, limite, arte e controles sem GTA.

### Estações e ciclo de uso

- Criar um catálogo de estações em `src/LumenSante/Runtime` com ID estável, tipo de sala, posição/heading da cadeira, área de uso do monitor e IDs dos apps instalados. Registrar somente cadeiras comprovadamente associadas a um computador.
- Usar os anchors `Doctor-*` existentes como candidatos para as mesas clínicas; verificar no MLO quais têm monitor antes de registrar uma estação. Reaproveitar as posições documentadas de `ImagingSession` para os consoles de Raio X e MRI e centralizar sua associação no catálogo, sem duplicar coordenadas em dois fluxos.
- `AstraOsRuntime` é o único dono da sessão de estação e da cadeira do jogador em mesas clínicas e consoles de imagem: estação selecionada, estado de sentar, foco, app ativo e saída. Após confirmar a pose, aguarda uma nova ação para usar o monitor ou levantar. `X` fecha o app para o desktop e `Esc` fecha a sessão AstraOS. Ao levantar, restaura cenário, posição/heading salvos e controles.
- Sessões de exame continuam pertencendo a `ClinicalRuntime`/`ImagingSession`. `ImagingSession` usa um contrato da sessão de computador para seat e comandos de UI; AstraOS não assume reserva do paciente, avanço do exame, persistência ou pontuação. Isso evita dois owners para a cadeira e para o cancelamento.

### Apresentação e apps

- Implementar `AstraOsRenderer` em `src/LumenSante/Interface/AstraOs`, usando a abordagem local de `PlayerPhoneRenderer`: canvas virtual escalável, arte composta no lado C#, textura `CustomSprite` e hit testing no mesmo sistema de coordenadas. Não usar WebView, navegador, CEF nem nova dependência.
- Manter um renderer desktop independente do renderer mobile. O desktop inclui wallpaper, coluna de ícones, barra/título quadrado, área interna das janelas e moldura de monitor; layouts do LSHP mobile não devem ser esticados para preencher a tela desktop.
- Criar `AstraOsAppRegistry` com LSHP em todas as estações e apps X-ray/MRI filtrados pelo tipo da estação. O app de imagem pode abrir sem paciente e mostra estado vazio; Start fica desabilitado até `ImagingSession` publicar condições válidas. O app delega ao estado atual e não cria uma segunda sessão.
- Extrair ações e leitura de estado do LSHP para um controlador sem coordenadas de tela. O adapter mobile e o adapter desktop convertem seus alvos de clique em ações sem duplicar validação, dados de turno ou mutações de preferências. `LshpShift` continua sendo um snapshot de leitura das tarefas publicadas.
- Preservar no desktop as quatro funções que o código mobile atual mostra em **Staff uniforms**: Nurses, Doctors, Surgeons e Reception, cada uma com Male/Female.
- O editor de uniformes continua sendo o editor compartilhado já aberto pelo LSHP mobile. Abrir o editor termina a sessão visual do telefone/computador antes de iniciar a cena de prévia, e o fluxo de salvar/cancelar restaura o controle do jogo conforme o contrato atual.

### Simulação

O plugin mantém a taxa de tempo vigente e atualiza a sessão clínica durante o uso do computador. Ao salvar, fecha a estação e retoma a escolta. A pausa configurável fica fora do escopo.

### Falhas, integração e validação

- A posse dos controls e o app ativo são exclusivos: celular, editor de uniforme, menu F6 e AstraOS não podem disputar input ou apresentar duas telas ao mesmo tempo.
- Falha do renderer ou app deve encerrar a sessão visual e liberar o jogador.
- `ClinicalRuntime` persiste a conclusão dos exames e publica pontos como hoje. A janela X-ray/MRI só envia Start/Cancel; fechar durante a varredura segue o cancelamento seguro existente e nunca grava conclusão parcial.
- Os projetos Legacy e Enhanced usam o mesmo código e assets necessários, sem distribuir a DLL de referência do ScriptHookVDotNet.
- As regressões sem GTA devem cobrir o catálogo de estação, filtragem de apps, controlador LSHP, persistência por médico e liberação de recursos. Resolução, alinhamento da moldura, cena de cadeira e comportamento visual dos exames continuam no checklist ingame.

## Fora do escopo

- Substituir ou redesenhar o shell, a moldura ou os outros apps do celular.
- Disponibilizar ULSA, Maze Bank, Ride4U, Agenda, Developer Settings ou qualquer outro app no AstraOS nesta milestone.
- Alterar as regras clínicas de encaminhamento, exames, recompensas, pontuação ou persistência de Raio X/MRI.
- Abrir o AstraOS em qualquer cadeira sem estação de computador cadastrada ou fora dos postos suportados do Eclipse Hospital.
- Criar resultados diagnósticos, achados ou interpretação clínica para os exames.
- Declarar compatibilidade de coordenadas, animações ou natives no Enhanced apenas por inspeção do código ou pelo simulador.

## Comportamento observável e critérios de aceite

1. Qualquer cadeira livre da clínica permite sentar e levantar. Somente as estações oferecem uso do computador após sentar.
2. O AstraOS é desenhado sobre o jogo dentro de uma moldura de monitor. Moldura e área ativa ficam alinhadas e a interface permanece legível na resolução suportada.
3. O desktop segue a referência: fundo verde acinzentado com linhas discretas, coluna de ícones pixelados, janelas cinza quadradas com título monoespaçado, botões quadrados e relevo clássico, sem efeitos modernos nem cantos arredondados.
4. `X` fecha a janela do app e `Esc` retorna à cadeira. `Backspace` ou o botão direito levanta o jogador. Durante uma varredura, Esc cancela o exame com segurança.
5. Nas mesas clínicas, o ícone LSHP aparece. No console de Raio X, aparecem LSHP e X-ray; no console de MRI, LSHP e MRI. Os apps de imagem não aparecem nas outras salas; sem paciente pronto, o app correspondente mostra estado vazio e não oferece Start.
6. A aba **Current Shift** exibe o mesmo cargo, pontuação, tempo/hora extra e tarefas que o LSHP mobile para o médico ativo. Abrir ou consultar a aba não conclui tarefa nem altera pontuação.
7. O limite permanece entre 0 e 40 e a frequência oferece `None`, `Low`, `Medium` e `High`, com as validações/persistência atuais do LSHP. Alterações feitas no desktop são visíveis no app mobile, e vice-versa, sem redefinir outras preferências.
8. O acesso a cada função/modelo de uniforme abre o editor de uniforme já existente, preserva as regras de rascunho, salvar, cancelar e restauração do visual do médico ativo.
9. O mundo continua ativo durante a sessão.
10. A área útil mede 1280 × 720. A janela central de 694 × 508 ocupa cerca de 38% da área útil e tem apenas o botão de fechar.
11. Textos e logs são em inglês. Corrigir inclusive os erros compartilhados do LSHP em português.
12. Na sala de Raio X, X-ray só inicia com paciente válido deitado na mesa daquela sala e o operador sentado no console correto. MRI exige as mesmas condições na mesa e console de MRI.
13. Start, conclusão e cancelamento pelos apps desktop atualizam uma única vez a sessão e a ordem correspondentes, seguindo estados, resultado e gravação de `xray-mri`.
14. Fechar o app ou AstraOS durante exame segue o cancelamento seguro existente, sem gravar conclusão parcial nem prender paciente, cadeira, input ou pontuação.
15. Falha de cadeira, monitor, renderer, app, leitura ou gravação produz erro legível, libera a sessão e preserva o estado seguro do mundo e do jogador.
16. Na primeira abertura de cada computador durante uma sessão do plugin, uma splashscreen AstraOS dura três segundos e acende 20 pontos quadrados separados. Reaberturas vão direto ao desktop. Esc interrompe o boot sem prender o jogador, e a tentativa seguinte reinicia. Sons de boot e cliques não bloqueiam ações se falharem.

## Checklist de implementação

- [x] Manter textos e diagnósticos em inglês.

- [x] Inventariar monitores/cadeiras clínicas do Eclipse MLO e registrar somente pares estação/monitor confirmados.
- [x] Unificar os anchors existentes de Raio X e MRI com o catálogo de estações sem duplicar coordenadas de operação.
- [x] Implementar `AstraOsRuntime` para detectar estação livre, concluir o sentar, oferecer o computador separadamente e restaurar jogador/controles ao levantar.
- [x] Distinguir o fechamento do app da saída do AstraOS.
- [x] Implementar o renderer desktop próprio com canvas escalável, cursor/hit testing, janela, ícones e moldura de monitor.
- [x] Implementar a composição visual da referência sem efeitos modernos, mantendo texto legível nas resoluções suportadas.
- [x] Implementar registro e filtragem de apps por estação clínica, Raio X ou MRI.
- [x] Extrair ações do LSHP para controlador independente de coordenadas de tela e manter adapters mobile/desktop.
- [x] Expor no LSHP desktop todas as ações e estados atuais do LSHP mobile.
- [x] Substituir o painel LemonUI de exame pela janela desktop sem deslocar a propriedade da sessão de `ImagingSession`.
- [x] Preservar guards de sala/paciente, salvamento idempotente, pontuação e cancelamento de X-ray/MRI.
- [x] Tratar cadeira ocupada, monitor ausente, app indisponível, arquivo inválido, erro de gravação, troca de médico e unload.
- [x] Atualizar catálogo, decisão de exceção de UI, operação, persistência e evidências.

## Validação pelo agente, sem GTA

- [x] Verificar IDs únicos e associações estação/cadeira/monitor/sala/app no catálogo.
- [x] Verificar que a lista de apps é LSHP em clínicas, LSHP+X-ray no Raio X e LSHP+MRI na ressonância.
- [x] Verificar que X-ray/MRI abrem em estado vazio sem sessão pronta e mantêm Start indisponível.
- [x] Verificar que fechar um app e sair do AstraOS fazem transições distintas e idempotentes.
- [x] Verificar paridade de ações LSHP mobile/desktop para Current Shift, limite 0–40, quatro frequências e quatro funções de uniforme, cada uma com dois modelos.
- [x] Verificar encerramento idempotente da sessão de computador em todos os caminhos de saída.
- [x] Verificar que o app de exame apenas envia ações ao `ImagingSession` e não duplica persistência, ordem ou recompensa.
- [x] Verificar builds Legacy e Enhanced com renderer/assets e sem a DLL de referência ScriptHookVDotNet.
- [x] Executar `scripts/Validate-Startup.ps1` e regressões de persistência/estado após implementação.

## Operação no Eclipse 1.6

Aproxime-se da cadeira pelo lado do operador e pressione **E** para sentar. Pressione **E** novamente para usar o computador ou use **Backspace** ou o botão direito do mouse para levantar. Na primeira abertura de cada computador por sessão do plugin, o boot dura três segundos. Reaberturas abrem direto no desktop. Clique no ícone para abrir o app. **X** fecha a janela e **Esc** volta à cadeira fora de uma varredura. O botão físico do monitor também encerra a sessão. Fechar a janela do exame enquanto ele ocorre cancela o procedimento. Aguarde a gravação para retomar a escolta. A edição de uniformes exige encerrar o encaminhamento antes de entrar na prévia 3D.

| Estação | Cadeira | Monitor | Apps |
|---|---|---|---|
| Consultório compartilhado | 605 | 1369 | LSHP |
| Consultórios quando livres | 82, 88, 94 | 1400, 1379, 1389 respectivamente | LSHP |
| Raio X | 957 | 954 | LSHP, X-ray |
| Ressonância | 959 | 961 | LSHP, MRI |

A escala pode usar qualquer uma das quatro mesas, com até três médicos NPCs. A reserva de 957 já existia. A cadeira 959 fica fora do catálogo de população.

## Validação ingame, aceita pelo usuário em 28/12/2026

O pedido direto de encerramento em 28/12/2026 conta como aceite destes critérios, conforme [close-milestone](../../../Skills/close-milestone/SKILL.md). A edição, versão e resolução do GTA usadas pelo usuário não foram informadas.

- [x] Ouvir o boot e conferir a passagem automática ao desktop após três segundos. Interromper em outra mesa com Esc, repetir e reabrir após concluir. Conferir o som dos cliques e o silêncio em áreas vazias.
- [x] Em turnos diferentes, conferir a variação da mesa livre e a ausência de disputas com NPCs.
- [x] Sentar e levantar nas cadeiras comuns e nas mesas. Conferir [Backspace] Stand up e testar as duas entradas. Testar fechar e reabrir o computador sentado com Esc e E.
- [x] Conferir moldura preta e nitidez dos atalhos, títulos e X em 720p, 1080p e 1440p.

- [x] No Legacy com Eclipse 1.6, aproximar-se de cada mesa clínica com computador, sentar-se, escolher usar o computador e conferir a abertura do AstraOS dentro da moldura do monitor.
- [x] Repetir no console de Raio X e no console de MRI; conferir app correto e bloqueio de cadeira ocupada.
- [x] Conferir o fundo, a coluna de ícones, as janelas cinza, o relevo clássico, as fontes/rótulos e a moldura contra a [imagem de referência](../references/astra-os-reference.jpeg).
- [x] Conferir o formato 16:9, fechar o app pelo X antes de abrir outro, sair com Esc e confirmar que o personagem e a sessão se recuperam ao sair do computador.
- [x] Comparar LSHP desktop e mobile em dois médicos; conferir Current Shift, limite, frequência, uniformes e persistência após recarga.
- [x] Confirmar que o mundo prossegue ao abrir LSHP no computador e que usar o telefone não altera a simulação.
- [x] Tentar iniciar X-ray sem paciente posicionado, com paciente válido na sala correta e na sala errada; confirmar guardas e resultado correspondentes.
- [x] Repetir os três cenários de início, conclusão e cancelamento para MRI.
- [x] Fechar a janela durante exame e conferir que o paciente, o plantão e os controles não ficam presos nem registram conclusão indevida.
- [x] Com AstraOS aberto, confirmar que F6 e celular não roubam o foco. Sair, trocar de médico e conferir o isolamento dos ajustes.
- [x] Repetir a abertura, o alinhamento e os exames no Enhanced quando disponível.

## Critério de conclusão

Os checklists de implementação, validação do Codex e aceite ingame estão concluídos. Conforme a [skill de encerramento](../../../Skills/close-milestone/SKILL.md), o pedido direto do usuário para encerrar a milestone conta como aceite ingame. O usuário não especificou a edição, versão ou resolução do GTA.

## Evidências

Em 27/12/2026 o usuário adiou a pausa. O refino foi liberado para simulação contínua. Ver [decisão](../../decisoes/astra-os.md). O script Validate-Docs.ps1 estava ausente na revisão.

### Implementação em 27/12/2026

- Inspeção dos pares acima em `artifacts/shmann_ehos_props.ytyp.xml` e dos assentos em `Eclipse.tsv`. A guarda de monitor verifica disponibilidade do modelo e interior. A presença física de cada peça do MLO requer confirmação em jogo.
- Revisão estática de abertura, fechamento, perda de operador e descarregamento. `Close` invalida a estação antes de restaurar o jogador. `ClinicalRuntime` salva antes de chamar `ResumeEscort`. O clique precisa ser solto entre Start e Cancel. O relógio e a barra usam sprites separados da arte estática.
- Prévias locais em `artifacts/astra-LSHP.png`, `astra-MRI.png` e `astra-X-ray.png` geradas pela DLL. Os alvos incluem quatro frequências e oito uniformes. Nos dois consoles sem paciente, Start não consta nos alvos. Com paciente ilustrativo, o Raio X oferece Start. A clínica oferece apenas LSHP.
- `scripts/Validate-Startup.ps1` passou com 820 verificações, incluindo persistência do LSHP, perfis e repetição de exames. Houve avisos de TLS na auditoria NuGet e de permissão no cache ProjectData. A suíte não opera a interface em jogo.
- `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` passaram. Os manifestos, `debug/LumenSante.dll` e a DLL instalada no Legacy coincidem em SHA-256 `A5400B141ACA26E1F8592518EB59750E1DA81E69920C11C1B6BACE3F841E6120`. Ambos os pacotes incluem LemonUI e cursor sem a DLL de referência. Backup local em `artifacts/pre-astra-482538B5.dll`.

### Revisão visual de 28/12/2026

O monitor mede 1344 × 820 com a moldura. Os atalhos ficam disponíveis no desktop ao fechar a janela atual. Os ícones medical-house, camera, disc e times da [Pixel Icon Library](https://pixeliconlibrary.com/) estão incorporados à DLL, com [créditos e licença](../../../Assets/astra-os/PIXEL-ICONS.txt) nos dois pacotes.

Builds Release Legacy e Enhanced aprovados. As prévias locais mostram a janela centralizada e o botão X. A DLL de desenvolvimento e a instalada no Legacy usam a versão `D972068F`. A cópia anterior está em `artifacts/astra-previous-A5400B14.dll`. A escala e a interação no jogo aguardam confirmação.

### Cadeiras compartilhadas e ícones em 28/12/2026

A revisão substitui a abertura automática e a reserva permanente. A reserva do jogador começa na ação de sentar e termina ao levantar. A inspeção do fluxo confirmou que a sessão de imagem continua responsável por interromper varreduras.

- O script Validate-Docs.ps1 continua ausente. Conferência local de links e do plano de implementação.
- scripts/Validate-Startup.ps1 passou com 840 verificações. As novas cobrem 18 assentos, quatro mesas, o botão físico, o alvo de fechar e a grade de pixels nas escalas 1, 2, 3 e 5.
- scripts/Build-Plugin.ps1 gerou Release Legacy e Enhanced com avisos e zero erros. Os dois pacotes e debug/LumenSante.dll coincidem em DA09C08F. Nenhum pacote inclui ScriptHookVDotNet3.dll. A instalação do jogo não foi alterada.
- Naquela revisão, a aparência após composição pelo GTA e as interações no Eclipse aguardavam validação ingame. O aceite ingame foi registrado nesta página em 28/12/2026.
Ajuste da HUD de 28/12/2026. A indicação de levantar mostra Backspace. O runtime aceita também o clique direito. Esc fecha o desktop. As 840 verificações passaram e os builds Release Legacy, Enhanced e a DLL de debug coincidem em 39F56CB9. Validação dos controles pendente no GTA.

### Inicialização de 28/12/2026

A prévia em artifacts/astra-boot.png mostra 11 dos 20 pontos acesos. O teste de perfil de aparência incompleta falhou na primeira execução. Duas execuções seguintes passaram sem alteração, incluindo scripts/Validate-Startup.ps1 com 844 verificações. Os novos testes cobrem os pontos separados, a duração, o cancelamento e o isolamento das estações. Builds Release Legacy e Enhanced com avisos e zero erros, hash EB662B52 na DLL de debug naquela revisão.

### Entrega em 28/12/2026

- Build final: `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release`. O build concluiu com zero erros. Avisos NU1900 indicaram que a auditoria de vulnerabilidades do NuGet não acessou api.nuget.org. Também houve avisos de permissão no cache ProjectData do VS Code.
- Artefatos: `release/LumenSante.dll` e `release/LumenSante.zip`. A DLL tem SHA-256 `341B734842549AF45E1F2AC00C26351A0E6229FD46F38E19F14BECE60C6087EE` e coincide com `debug/LumenSante.dll` e `artifacts/Enhanced/LumenSante.dll`. O ZIP contém 61 entradas, incluindo o plugin, dependências de runtime e assets. A DLL externa `ScriptHookVDotNet3.dll` não está incluída.
- Validação local: `scripts/Validate-Startup.ps1` passou com 844 verificações antes do pacote final. A validação de conteúdo do pacote confirmou DLL, cursor, assets LSHP e ausência da API externa. O repositório não fornece `scripts/Validate-Docs.ps1`; os links Markdown locais da milestone foram verificados.
- Aceite ingame: confirmado pelo pedido direto de encerramento em 28/12/2026, conforme a skill. A edição e a versão do GTA usadas não foram informadas.
