# Hospital Anchors

**Status:** encerrada por aceite do usuário em 20/12/2026 após a calibração das poses nas camas. A varredura manual foi retirada do plugin. O checklist abaixo preserva as evidências e os cenários sem confirmação individual no encerramento.

## Objetivo

Definir e implementar um catálogo de posições utilizáveis no hospital para pacientes e acompanhantes, com cenas de espera e convivência que deixem o interior ocupado e ativo. Corrigir também o posicionamento das cadeiras das salas de consultório para ficarem junto às mesas, com orientação e acesso semelhantes aos da recepção.

## Escopo

- Inventariar as salas, móveis e áreas do hospital que servem às cenas de pacientes e acompanhantes.
- Criar anchors identificados e versionados para cadeiras de espera, cadeiras das salas de consultório, camas e leitos, quartos, recepção e locais de idle.
- Definir para cada anchor os dados necessários ao uso seguro: posição, orientação, área, papel permitido, capacidade, ponto de aproximação e saída, animação/cena e requisitos de modelo ou objeto.
- Colocar pacientes e acompanhantes simultaneamente em diferentes zonas, com cenas variadas de espera sentada, repouso deitado, conversa e alimentação, além de idles apropriados ao local.
- Distribuir os NPCs por anchors sem sobreposição, com aproximação e saída caminháveis e espaço para o jogador circular e interagir.
- Reposicionar e orientar as cadeiras dos consultórios rente às mesas, seguindo o resultado visual e o acesso livre das cadeiras da recepção.
- Ajustar a navmesh se a geometria alterada ou o acesso aos anchors exigir isso; se não exigir, registrar a inspeção e a razão para mantê-la.
- Manter fontes e catálogo de anchors regeneráveis e coerentes com os recursos de hospital e navegação usados no runtime escolhido.
- Adicionar uma varredura manual reproduzível para iniciar NPCs na recepção, visitar cada anchor e registrar os resultados por ID.

## Premissas e pontos a definir

- O alvo atual é o Eclipse 1.6 no Legacy. A portabilidade do interior para Enhanced continua futura.
- Esta milestone cobre ambientação e posições de cena para pacientes e acompanhantes. Regras de casos clínicos, triagem, atendimento e desfecho continuam fora do escopo.
- A quantidade simultânea de pacientes e acompanhantes precisa ser definida e calibrada com desempenho no runtime escolhido. A configuração de máximo de pacientes da [LSHP](../planejadas/lshp.md) ainda precisa distinguir capacidade clínica de população visual; acompanhantes não devem ser contados como pacientes sem uma decisão explícita.
- A quantidade e proporção de acompanhantes, e a lista de cenas por zona, serão registradas após o inventário do interior e dos recursos de animação disponíveis.
- Os dados de anchor acompanham os recursos do plugin/hospital e são versionados com eles; edição desses pontos pelo jogador não faz parte do escopo.

## Dependências

- Um interior de hospital e recursos de colisão/navegação identificados para a edição alvo. A [Eclipse Hospital Navigation](../concluidas/eclipse-hospital-navigation.md) oferece referência e fontes Legacy, mas não comprova compatibilidade com Enhanced.
- Inspeção das APIs Enhanced de peds, tarefas, animações, objetos e navegação antes de selecionar cenas e modelos.
- Definição do significado da configuração de capacidade da [LSHP](../planejadas/lshp.md), caso essa capacidade controle também os pacientes visíveis nesta milestone.

## Fora do escopo

- Implementar fila clínica, triagem, casos, diagnóstico, exames, tratamento, alta ou internação prolongada.
- Gerar pacientes por callout ou implementar a chegada e o despacho de casos.
- Implementar agendas ou rotinas completas de funcionários, enfermeiros ou médicos.
- Fazer NPCs usarem elevadores ou ligar por script a rede da cobertura; a navegação vertical por elevador permanece uma pendência própria.
- Reformar ou substituir o hospital inteiro, exceto alterações necessárias às cadeiras de consultório e à navegação dos anchors incluídos.
- Declarar que recursos Legacy funcionam no Enhanced sem inspeção e validação no jogo dessa edição.

## Comportamento observável e critérios de aceite

1. O catálogo do hospital contém anchors identificáveis para cadeiras de espera, cadeiras dos consultórios, camas/leitos, quartos, recepção e locais de idle para cenas sociais ou alimentação.
2. Cada anchor usado tem ID único, zona, posição, heading, capacidade, papel permitido, cena/animação e pontos caminháveis de aproximação e saída registrados.
3. Há pacientes e acompanhantes simultaneamente em várias zonas, com cenas distintas de espera sentada, repouso em cama/leito, conversa e alimentação. O alvo de ocupação por zona e o limite simultâneo são documentados e atendidos no runtime validado.
4. NPCs ocupam anchors disponíveis sem dois atores usando o mesmo espaço, sem atravessar móveis e sem aparecer sobrepostos, no ar ou presos em uma animação incompatível com o anchor.
5. Em cada sala de consultório incluída, as cadeiras ficam junto às mesas e orientadas para o uso delas, de modo semelhante à disposição da recepção, com espaço para o NPC sentar, levantar e sair.
6. O jogador consegue circular pelas áreas povoadas, alcançar cada grupo e entrar/sair das salas sem as cenas bloquearem passagens, portas ou interações.
7. Os NPCs conseguem chegar aos anchors e sair deles pela navegação pedestre do runtime. Quando uma correção de navmesh é necessária, a fonte regenerável inclui essa correção; quando não é, a inspeção confirma acesso livre sem alteração.
8. Falha de animação, modelo, anchor indisponível ou navmesh não alcançável resulta em fallback seguro ou ausência daquele NPC, sem interromper as demais cenas nem prender controles.
9. Ao sair da área, descarregar o plugin ou reiniciar o runtime, cenas e reservas são liberadas sem peds duplicados, congelados ou referências de anchor ocupadas indevidamente.
10. As fontes e os recursos compilados de anchors e navmesh podem ser inspecionados e regenerados, e a lista instalada corresponde à versão documentada para a edição alvo.

## Checklist de implementação

- [x] Confirmar a edição do jogo e o interior hospitalar disponíveis para o runtime do plugin; documentar a portabilidade necessária caso o hospital atual só esteja disponível no Legacy.
- [x] Inventariar salas, cadeiras, mesas, camas, leitos, recepção, colisões, entradas e espaços livres do interior alvo.
- [x] Definir zonas, tipos de anchor, identificadores estáveis e convenções de posição/orientação.
- [x] Levantar em cada zona os anchors de assento, repouso em cama/leito, espera, conversa e alimentação previstos.
- [x] Escolher cenas, animações, modelos e objetos compatíveis com a API v3 no Legacy, incluindo fallback para recursos indisponíveis.
- [ ] Definir contagem-alvo de pacientes e acompanhantes por zona e contagem simultânea total após medir custo de peds e animações.
- [ ] Resolver e documentar se o limite de pacientes configurado na LSHP controla a população visual de pacientes, a capacidade clínica ou apenas uma delas.
- [x] Editar a posição e o heading das cadeiras de todas as salas de consultório incluídas para aproximá-las das mesas e manter folga de circulação.
- [ ] Conferir colisão e área de sentar/levantar de cada cadeira editada com os modelos e poses selecionados.
- [x] Verificar rotas de aproximação e saída para cada anchor contra a navmesh do alvo.
- [x] Corrigir a navmesh somente onde as cadeiras ou os anchors necessários criarem bloqueio ou falta de acesso; manter as fontes de edição e a regeneração reproduzíveis.
- [x] Implementar leitura do catálogo e reserva/liberação atômica de anchors para evitar ocupação duplicada.
- [x] Implementar distribuição e limpeza de pacientes e acompanhantes por zonas, com variação de cenas e limite simultâneo documentado.
- [x] Implementar fallback para falha de spawn, tarefa, animação, objeto ou navegação, registrando diagnóstico sem interromper o restante do hospital.
- [x] Garantir limpeza de NPCs, tarefas e reservas ao descarregar o plugin, sair da área ou cancelar cenas.
- [x] Adicionar validação estática do catálogo e integrar os recursos ao build/pacote do runtime suportado.
- [x] Atualizar instruções técnicas com versão do interior, catálogo, fontes, pipeline, limites e evidências de navegação.

## Validação pelo agente, sem GTA

- [x] Validar que todos os IDs são únicos e que posições, headings, capacidades, zonas e tipos obrigatórios estão presentes.
- [x] Validar que cada zona e tipo de cena aprovado aparece no catálogo e que ocupações compartilhadas são explicitamente marcadas.
- [x] Detectar anchors duplicados, sobrepostos ou sem espaço de aproximação/saída conforme as regras geométricas adotadas.
- [x] Verificar referências de modelos, animações, objetos e fallbacks contra o inventário de recursos da edição alvo.
- [x] Conferir no recurso de navegação compilado que os anchors e os pontos de acesso previstos estão cobertos; não inferir pathfinding real de inspeção estática.
- [x] Simular a reserva, liberação, falha de spawn e cancelamento para confirmar que um anchor pode ser usado novamente após a limpeza.
- [x] Verificar que a distribuição respeita os limites documentados e libera todos os atores/reservas nos caminhos de encerramento.
- [x] Confirmar que cada uma das 14 camas físicas do terceiro andar corresponde a exatamente uma anchor. O gerador agrupa os objetos de cama e cabeceira sobrepostos e falha se faltar ou duplicar uma posição.
- [x] Regenerar catálogo e recursos editáveis, comparar os artefatos instalados e confirmar que a versão documentada corresponde ao pacote.
- [x] Executar build do plugin e verificações locais pertinentes após a implementação.
- [x] Não marcar navegação, poses, posicionamento visual ou compatibilidade de mapa como confirmados somente com build ou simulador.

## Revisão da ambientação

- [x] Limpar os NPCs do interior do Eclipse antes do primeiro spawn de cada ciclo, preservando o jogador. A limpeza também identifica ocupantes sem interior associado junto aos anchors.
- [x] Preparar a população independentemente do perfil e permitir ocupação direta apenas durante a tela preta inicial.
- [x] Escolher entre seis acessos exteriores fora do campo da câmera e aguardar quando não houver ponto livre.
- [x] Encaminhar os NPCs da rua até a porta e liberá-los ao GTA ao cruzar o limiar.
- [x] Preservar o contato dos bancos com o piso e ajustar a altura da pose.
- [x] Implementar Ctrl+F9 para verificar as anchors em três rodadas com até 40 NPCs cada, saindo de pontos distintos da recepção e mantendo cada NPC no destino até o início da rodada seguinte. A rodada final inclui 15 anchors. Ctrl+Shift+F9 mantém a captura de diagnóstico do personagem.

A população começa a preparar modelos e reservas quando o Eclipse está carregado a até 245 m. A abertura perto do hospital (até 160 m) permite preencher os lugares com a tela preta por até 4,5 s. Os lugares restantes recebem chegadas pela rua, espaçadas em pelo menos 1,5 s. O GTA assume os pedestres ao cruzarem a porta, no descarregamento ou após falhas irrecuperáveis. O descarregamento encaminha os peds ainda dentro do hospital à porta antes de liberá-los. O hospital não mantém NPCs simulados à distância fora da área carregada.

Os bancos F850C65C têm o pivô próximo do assento e recebem ajuste de 3,5 cm na pose. A cadeira individual shmann_ehos_chair04 tem o pivô nos pés. A captura das 11h05 mostrou pacientes abaixo do assento e sobrepostos. A superfície central medida no YDR fica 48,7 cm acima do pivô. O catálogo usa essa altura nas quatro cadeiras dos consultórios e nas seis cadeiras iguais dos quartos. A aproximação continua no piso. O plugin verifica a ocupação física antes da criação inicial e ao chegar a pé. O OIV permanece na versão 1.6.

## Validação ingame, dependente do GTA V do usuário

- [ ] Recarregar com NPCs nos consultórios e conferir em startup.log que Eclipse population cleanup registra remaining=0 antes da nova ocupação. Confirmar que os ocupantes antigos saíram e que a reposição de uma vaga preserva os demais NPCs.
- [x] Confirmar que os dois NPCs conversando em pé na recepção deixaram de flutuar. Confirmação do usuário em 20/12/2026.
- [ ] Conferir a altura do paciente nas quatro cadeiras de consultório e dos acompanhantes nos quartos após o ajuste de 48,7 cm.
- [ ] Recarregar o plugin e observar se cada cadeira continua com apenas um ocupante, inclusive após a próxima chegada pela rua.

- [ ] Carregar dentro do Eclipse e conferir ocupação antes da imagem voltar.
- [ ] Observar entradas pela rua e seguir uma saída até o NPC continuar como pedestre.
- [ ] Trocar de médico perto da recepção e conferir continuidade da população.
- [ ] Conferir pés e contato com o assento na recepção e na espera superior.
- [ ] Confirmar edição, build do jogo e interior de hospital usados no teste; registrar se correspondem ao recurso documentado.
- [ ] Conferir no térreo os atendentes voltados para os balcões, os médicos nas mesas e os pacientes sentados na borda das quatro macas, com as pernas para o lado livre.
- [ ] No segundo andar, conferir os postos de atendimento, a cadeira de exame e o alinhamento dos corpos nas camas retas e inclinadas.
- [ ] No terceiro andar, conferir pacientes deitados nos quartos e na enfermaria, a posição da cabeça e a saída dos leitos fora de vista.
- [ ] Repetir o probe das camas do terceiro andar após elevar a pose em 40 cm e conferir que os corpos repousam sobre os colchões.
- [ ] Percorrer recepção, consultórios, quartos, leitos e locais de idle e conferir o posicionamento de cada anchor cadastrado.
- [ ] Conferir em cada sala de consultório que a cadeira está junto à mesa, orientada para ela e não colada na parede.
- [ ] Acompanhar NPCs chegando a cada tipo de anchor, sentando, levantando, deitando ou saindo conforme a cena declarada.
- [ ] Observar pacientes e acompanhantes simultaneamente em zonas diferentes, incluindo conversa e alimentação, e anotar a população atingida.
- [ ] Verificar que personagens não atravessam móveis, não se sobrepõem, não ficam suspensos ou presos e não bloqueiam o jogador.
- [ ] Testar aproximação e saída de todos os anchors que usam navmesh, nos dois sentidos quando o fluxo permitir.
- [ ] No Eclipse com a interface fechada, usar Ctrl+F9 para iniciar cada rodada, aguardar a mensagem de conclusão, observar até 40 NPCs usando seus anchors e pressionar Ctrl+F9 para iniciar a rodada seguinte. Conferir no startup.log o resultado dos 95 IDs e os três resumos.
- [ ] Repetir os acessos às cadeiras dos consultórios após qualquer mudança de navmesh e confirmar que a rota não atravessa mesa, cadeira ou parede.
- [ ] Deixar o jogador circular, usar portas e interagir com o hospital enquanto a população está no limite documentado.
- [ ] Sair da área, descarregar/recarregar o plugin e reiniciar o jogo; confirmar liberação das reservas e ausência de NPCs duplicados ou presos.
- [ ] Induzir ou reproduzir falha de animação/anchor quando houver ferramenta de teste e confirmar fallback sem travar os demais NPCs.

## Critério de conclusão

Todos os itens de implementação e validação executáveis no repositório devem ter evidência. Os anchors, as cenas e a ocupação documentada precisam funcionar no interior e na edição escolhidos, e as cadeiras dos consultórios devem ficar junto às mesas com acesso caminhável. A milestone só será concluída após confirmação ingame do usuário para posicionamento, variedade de NPCs, navegação, circulação e limpeza.

## Evidências a registrar no encerramento

- Build e verificações locais: comando, resultado e versão do runtime/pacote.
- Catálogo e recursos: versão do interior, quantidade de anchors por zona e resultado da validação/regeneração.
- Testes ingame: edição/build do jogo, população simultânea observada, cenas verificadas, rotas de cadeira/leito e resultado de limpeza.


## Implementação de 20/12/2026

O catálogo embutido tem 95 posições individuais nos três andares.

| Andar | Posições | Distribuição |
| --- | ---: | --- |
| Térreo | 47 | 24 na espera da recepção, 7 de recepcionistas, 4 de médicos, 4 cadeiras e 4 macas para pacientes nos consultórios, 2 no café e 2 no hall |
| Segundo | 28 | 12 na espera, 2 de recepcionistas, 1 de médico na sala de exames, 5 camas de enfermaria e 8 de recuperação |
| Terceiro | 20 | 11 camas de internação, 6 cadeiras de acompanhantes e 3 camas de enfermaria |

Cada linha de Eclipse.tsv registra ID, zona, cena, papel, XYZ da pose, heading, XY de aproximação, XY de referência para circulação local e Z do piso. O ponto de aproximação serve ao acesso local da cena. O retorno segue à porta principal. A reserva é temporária por sessão.

Os tetos provisórios são 20 pacientes, 12 acompanhantes, 5 médicos e 5 recepcionistas. A distribuição pondera cada zona por papel. Durante a tela preta, a reserva exige poses exclusivas e permite acessos compartilhados. Na entrada pela rua, a reserva também evita conflitos nos acessos. A configuração de uniformes e do limite de pacientes pertence à LSHP.

O gerador reaproveita a malha compilada. As cadeiras 958 e 959 da sala de exames ficam fora do catálogo porque as aproximações mais próximas ficam a 3,09 m e 1,76 m, além do limite de 1,60 m. O leito 113 usa o acesso pelos pés. Alturas, orientação e adequação da animação aos encostos inclinados aguardam validação no Legacy.

O ciclo alterna aproximação por navmesh, pose de 65 a 155 segundos e retorno. No leito o plugin alinha diretamente o corpo à cama. Ao sair do leito fora de vista, o ped volta ao acesso livre e usa o caminho até a porta principal. O GTA recebe o ped ao cruzar o limiar. A conversa usa animações em loop de pedestres em pé, com a posição redefinida no piso do anchor.

O probe Ctrl+F9 divide os 95 IDs em lotes de 40, 40 e 15. Os 40 pontos de partida distintos ficam em uma área de 8 m da recepção, com cobertura pela navmesh compilada. Os NPCs saem em intervalos de 250 ms, caminham até o acesso e ficam no anchor depois que a cena é confirmada. A próxima rodada limpa os NPCs de teste anteriores. O `startup.log` registra o início, o resultado por ID e o total de cada rodada. Ctrl+Shift+F9 preserva a captura de diagnóstico geral.

O primeiro probe por lotes registrou 91 sucessos e 4 falhas. `WardDesk-808-0` e `Room-360-0` excederam o tempo de aproximação. `Cafe-1` e `Cafe1` falharam ao iniciar a cena de alimentação. Os dois anchors do café agora usam cadeiras existentes e a cena `PROP_HUMAN_SEAT_CHAIR_FOOD`. O acesso ao posto `WardDesk-808-0` foi deslocado para o corredor livre, e o acesso a `Room-360-0` foi deslocado para os pés da cama. As poses das camas do terceiro andar subiram 40 cm para corrigir os corpos abaixo dos colchões. Essas correções aguardam novo probe ingame.

- Build.ps1 do Eclipse com CodeWalker 30 dev46, Python 3.13, NumPy 2.3.4 e Shapely 2.1.2 gerou os OIVs e releu 5.678 polígonos. A matriz preservou 66 pontos e 563 rotas. A menor distância estática entre malha e móveis no térreo foi 0,226 m.
- O inventário do Legacy contém os 12 modelos civis, o modelo médico s_m_m_doctor_01 e os dicionários de animação de conversa e repouso. O DLC contém os modelos de cadeira e cama. Cenários nativos de assento e alimentação aguardam uso no jogo.
- scripts/Build-Plugin.ps1 passou para Legacy e Enhanced. Houve aviso de acesso ao cache de metadados do VS Code. scripts/Validate-Startup.ps1 passou nas 466 verificações. Na expansão, a simulação local do método de reserva com o catálogo regenerado completou 100 ciclos de ocupação inicial com 42 IDs distintos, respeitando os quatro limites e incluindo pacientes nas macas, enfermarias, recuperação e quartos. A simulação não executa natives.
- Após a ferramenta de probe, `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` compilaram com sucesso. O Legacy emitiu o aviso de acesso negado ao cache de metadados do VS Code. O pacote contém o catálogo de anchors e 40 pontos de partida do probe. A execução ingame das três rodadas permanece pendente.
- A inspeção do YTYP confirmou 14 camas físicas no terceiro andar, contando uma vez cada par de estrutura e colchão. O gerador confirma uma anchor por cama. As falhas de rota e alimentação do probe de 20/12 foram corrigidas no catálogo e no runtime e ainda precisam ser reproduzidas no jogo.
- Para validar, seguir o [guia do Eclipse](../../../tools/Eclipse/README.md).
- A altura da pose sentada nos cinco leitos inclinados da recuperação foi reduzida em 4 cm no gerador e no catálogo. Os builds Legacy e Enhanced passaram. A altura sobre o colchão aguarda conferência visual no Legacy.
- No ajuste seguinte, os cinco pacientes sentados nas camas desceram mais 2 cm e as 22 poses deitadas desceram 4 cm. A comparação do catálogo confirmou as reduções. Os builds Legacy e Enhanced passaram. O alinhamento visual aguarda confirmação no Legacy.
- Após retirar a varredura, os builds Legacy e Enhanced passaram e Validate-Startup.ps1 aprovou as 466 verificações.
