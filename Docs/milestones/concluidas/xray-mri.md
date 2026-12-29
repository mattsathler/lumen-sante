# xray-mri

**Status:** entregue por aceite do usuário em 2026-12-29. As ordens seguem a pontuação de “Colher Sangue” e não produzem achados clínicos.

**Branch:** `milestone/xray-mri`. **Base main:** `bd208f74c8dff5d49840cfd46e01e6714380c756`. **Implementação original:** `4e51de7`.

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-29.

## Objetivo

Implementar os exames de Raio X e MRI nas respectivas salas do Eclipse Hospital. O jogador encaminha um paciente, conduz o NPC até uma das salas, posiciona-o na mesa e inicia o exame no computador da sala.

## Escopo

- Disponibilizar **Encaminhar paciente** ao lado de um paciente clínico elegível.
- Fazer o paciente levantar da pose atual e seguir o médico apenas caminhando, inclusive na volta ao leito.
- Durante o trajeto, exibir o nome completo da visita no texto de acompanhamento (por exemplo, “Maria Silva is following you”), sem indicar destino.
- Após salvar cada exame, manter a visita reservada e retomar o acompanhamento até o jogador acomodar o paciente ou cancelar.
- Durante a varredura, aguardar o término sem porcentagem ou barra de progresso.
- Ao chegar com o paciente a uma sala de Raio X ou MRI, mostrar automaticamente **Deitar paciente**.
- Posicionar e deitar o paciente na mesa da sala escolhida; preservar a associação com a visita clínica durante o procedimento.
- Com o paciente deitado, oferecer **Sentar** no computador da sala. Abrir o painel com **Iniciar** quando o médico estiver sentado.
- Adicionar ordens próprias de Raio X e MRI ao quadro de plantão, seguindo o ciclo de conclusão e a pontuação de “Colher Sangue”.
- Persistir a conclusão de cada tipo por visita e atualizar a respectiva ordem do plantão uma única vez.
- Pesquisar e implementar movimento visual independente para o cabeçote/gantry do Raio X e para a mesa que entra no MRI, com fallback seguro se o recurso visual não estiver disponível.
- Limpar tarefas, poses, reservas, objetos, modelos e estado de interação ao concluir, cancelar, falhar, trocar de perfil, terminar o plantão ou descarregar o plugin.
- Confirmar execução no GTA V Enhanced; compilar os pacotes Legacy e Enhanced a partir das fontes compartilhadas.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): perfil, plantão, quadro, pontuação e persistência atuais. Hoje o quadro contém somente “Colher Sangue”.
- [blood-driver](../concluidas/blood-driver.md): referência para sessões clínicas exclusivas, reserva de paciente, animações, cancelamento e limpeza de recursos.
- [Hospital Anchors](../concluidas/hospital-anchors.md) e [Eclipse Hospital Navigation](../concluidas/eclipse-hospital-navigation.md): população, poses e navegação do interior.
- ScriptHookVDotNet Enhanced API v3 e projeto de recursos em `src/LumenSante/Runtime`.
- Identificação, no interior instalado, dos anchors de mesa e computador de cada sala. O catálogo atual `Eclipse.tsv` não contém anchors de paciente nem de console para essas salas.

## Decisões de produto confirmadas

1. **Ordens e pontuação:** Raio X e MRI são ordens próprias no quadro e seguem o mesmo ciclo de “Colher Sangue”: conclusão pelo procedimento físico e a mesma regra de pontuação. A ordem de um exame não conclui a outra.
2. **Achados clínicos:** a sessão confirma que o procedimento físico terminou, mas não cria achado, pista diagnóstica, diagnóstico ou doença.
3. O jogador pode repetir Raio X e MRI quantas vezes desejar na mesma visita. O histórico mantém um registro por tipo e visita e nunca bloqueia **Encaminhar paciente**. Cada ordem concede pontos uma vez por plantão.

## Fora do escopo

- Definir ou sortear doenças, achados, imagens diagnósticas, pistas, resultados laboratoriais ou tratamentos.
- Implementar interpretação clínica, diagnóstico ou a cadeia completa de atendimento.
- Implementar um elevador ou teleporte para transportar paciente entre andares.
- Refazer o interior inteiro, a malha hospitalar geral ou os anchors não usados por esses dois exames.
- Inferir animações, colisão ou compatibilidade de natives no Enhanced a partir de simulador ou apenas de compilação.

## Comportamento observável e critérios de aceite

1. Durante um plantão ativo e perto de um paciente clínico elegível, o prompt/menu oferece **Encaminhar paciente**; paciente ausente, morto, ocupado ou já reservado por outra sessão não pode iniciar outro encaminhamento.
2. Após a seleção, o paciente levanta da pose inicial com transição compatível e segue o jogador. O jogador pode conduzi-lo até uma sala configurada sem o NPC se perder, atravessar objetos importantes ou ser reposicionado por teleporte.
3. A opção **Deitar paciente** aparece automaticamente quando o jogador e o paciente que o segue chegam à área de posicionamento de uma sala de Raio X ou MRI. Não aparece em outra sala nem quando o paciente fica para trás.
4. Ao selecionar **Deitar paciente**, o paciente se alinha e fica deitado na mesa correta, sem atravessar a mesa, parede ou equipamento. A sala escolhida fica associada à sessão até seu encerramento.
5. Com o paciente deitado, E permite sentar apenas no console da mesma sala. O painel abre após o médico se sentar. Somente um clique em **Iniciar** começa o exame da sala.
6. O Raio X executa uma sequência visual de posicionamento e varredura. O MRI executa uma sequência em que a mesa com o paciente avança para dentro do aparelho e retorna. Os movimentos respeitam folga e direção dos equipamentos e não deslocam o paciente em relação à mesa.
7. Se um prop, animação ou modelo de movimento falhar, o fluxo não deixa o jogador ou paciente preso: o exame usa o fallback visual aprovado ou cancela e restaura a cena com mensagem e log claros.
8. O jogador consegue cancelar o encaminhamento enquanto o paciente segue; isso para a sessão e devolve o paciente ao controlador da população sem removê-lo.
9. Só uma sessão pode controlar o paciente por vez. Interrupção, morte/remoção do paciente, perda da rota, afastamento, cancelamento, falha do console, fim do plantão, troca de perfil e unload liberam a reserva e restauram o controle normal da população.
10. Durante o plantão, o quadro mostra **Raio X [0/1]** e **MRI [0/1]** como ordens independentes, além da ordem de sangue existente.
11. Ao concluir Raio X, apenas a ordem de Raio X avança; ao concluir MRI, apenas a ordem de MRI avança. Cada uma concede a mesma pontuação de “Colher Sangue” uma única vez e persiste ligada ao tipo e visita.
12. Falha antes da conclusão ou falha ao salvar mantém o quadro e os pontos anteriores. O jogador pode tentar novamente.
13. Os dois fluxos e seus recursos visuais estão presentes no pacote; os builds Enhanced e Legacy compilam. O resultado de build não conta como validação de animação, colisão ou movimento no Enhanced.

## Estudo dos equipamentos e estratégia de movimento

O runtime já usa `World.CreatePropNoOffset` para uma peça de seringa, e o GTA oferece tarefa de ped para seguir outra entidade. Isso torna viável prototipar o acompanhamento do paciente e mover props que sejam entidades controláveis. A documentação de criação de props e o native `TASK_FOLLOW_TO_OFFSET_OF_ENTITY` servem como referências de API; não comprovam que os objetos específicos do Eclipse sejam móveis nem que a navegação funcione no Enhanced.

- **Raio X:** primeiro identificar se a coluna/cabeçote ou o braço de varredura do mapa é uma entidade independente. Se for geometria estática do YMAP, não tentar mover a peça estática diretamente. Preferir um conjunto de props dinâmicos separados, alinhado ao aparelho, animando o cabeçote sobre o paciente enquanto a mesa fica fixa.
- **MRI:** preferir uma plataforma própria que desliza no eixo do túnel. Durante o movimento, aplicar a mesma transformação incremental ao paciente deitado para mantê-lo alinhado à plataforma. Não mover o corpo do aparelho, a mesa estática do mapa ou o paciente separadamente.
- **Distribuição dos modelos:** primeiro usar um modelo nativo se houver peça adequada. Se precisar de geometria própria, incluí-la e registrá-la pelo DLC/OIV do Eclipse; a pasta genérica de imagens do plugin não registra um modelo de GTA. O pacote atual do plugin e o pipeline do Eclipse são separados.
- **Fallback:** se não houver modelo nativo adequado ou o alinhamento/collision não puder ser garantido, manter o equipamento do mapa fixo e usar uma curta sequência visual no console e na mesa. O jogador ainda deve conseguir terminar ou cancelar sem bloquear a sessão.
- Antes de escolher modelos/transformações, registrar modelo, coordenadas, heading, eixo de movimento, limites, colisão e distância a paredes para cada sala. Testar no Enhanced instalado; o simulador não estabelece comportamento dos natives.

## Checklist de implementação

- [x] Adicionar duas ordens independentes ao quadro de plantão, uma de Raio X e outra de MRI, usando a pontuação aprovada para “Colher Sangue”.
- [x] Inspecionar a geometria/modelos das duas salas e registrar anchors de aproximação, posicionamento do paciente, mesa, console e limites de movimento.
- [x] Conferir na malha decodificada a conectividade das aproximações dos pacientes e das duas salas, inclusive por escadas.
- [x] Definir estados explícitos da sessão: paciente selecionado, seguindo, aguardando para deitar, posicionado, aguardando console, examinando, concluído e cancelado.
- [x] Reservar o paciente desde o encaminhamento até a acomodação no leito ou cancelamento e impedir que `HospitalPopulation` sobrescreva a tarefa durante a sessão.
- [x] Retomar o acompanhamento após a gravação, liberar a sala e revalidar a disponibilidade do leito ao chegar.
- [x] Remover indicações de destino durante o acompanhamento e indicadores de progresso do exame.
- [x] Implementar levantamento do paciente a partir das poses sentada e deitada, com retorno seguro se a transição ou a rota falhar.
- [x] Adicionar a ação **Encaminhar paciente** ao menu/contexto do paciente clínico elegível.
- [x] Adicionar anchors separados para o paciente e o computador em cada sala de imagem.
- [x] Mostrar **Deitar paciente** somente quando paciente e jogador chegarem juntos à área configurada.
- [x] Implementar alinhamento, animação de deitar e restauração do paciente na mesa de Raio X e na mesa de MRI.
- [x] Validar sala, reserva, sessão e posição sentada antes de aceitar o clique em **Iniciar**.
- [x] Avaliar props nativos e peças do mapa; registrar por sala se as partes existentes são entidades controláveis ou geometria estática.
- Sem modelo próprio nesta revisão. A sequência visual usa os aparelhos já presentes no Eclipse.
- [x] Implementar movimento do cabeçote/gantry de Raio X ou o fallback visual documentado.
- [x] Implementar avanço e retorno da mesa de MRI com o paciente acompanhado pela mesma transformação, ou o fallback visual documentado.
- [x] Sincronizar a sequência, os tempos, os limites espaciais e as transições de props com estados canceláveis e recursos carregados sob demanda.
- [x] Integrar conclusão, repetição, persistência e pontuação por tipo de exame e visita; só conceder progresso depois de salvar com sucesso.
- [x] Liberar NPC, reserva, console, props, modelos, controles, foco e tarefas em todo caminho de saída.
- [x] Registrar falhas de rota, streaming, animação, alinhamento, interação e persistência em `startup.log`.
- [x] Atualizar documentação de operação e registrar evidências sem declarar validação ingame antes do aceite do usuário.

## Validação pelo agente, sem GTA

- [x] Verificar que cada estado e transição tem guardas para paciente ausente, inválido, morto, ocupado e sessão concorrente.
- [x] Verificar que as duas salas usam somente os próprios anchors, consoles e configurações de movimento.
- [x] Verificar que toda saída libera reserva e entidades e restaura tarefas/controles sem concluir sessão incompleta.
- [x] Conferir que o paciente fica alinhado à mesa fixa e que só o campo visual percorre o eixo do MRI.
- [x] Verificar que Raio X e MRI concluem somente suas próprias ordens e recebem a pontuação de sangue uma vez.
- [x] Verificar persistência por tipo/visita, recarga do plugin, troca de perfil e falha de gravação sem crédito parcial ou duplicado.
- [x] Verificar que exame concluído não cria achado, pista diagnóstica, diagnóstico ou doença.
- [x] Verificar os modelos/arquivos novos nos pacotes Legacy e Enhanced e a ausência da DLL de referência ScriptHookVDotNet no pacote.
- [x] Executar build Enhanced e Legacy e as regressões sem GTA aplicáveis após a implementação.

## Validação ingame, dependente do GTA do usuário

- [x] No GTA V Enhanced com o Eclipse suportado, iniciar um plantão e, ao lado de um paciente elegível, selecionar **Encaminhar paciente**; conferir que só esse paciente acompanha o jogador.
- [x] Conferir que o quadro mostra **Raio X [0/1]** e **MRI [0/1]**, além da tarefa de sangue, e que nenhuma ordem altera o progresso das outras.
- [x] Durante o acompanhamento, cancelar antes da chegada e conferir que o paciente retoma o fluxo normal sem NPC duplicado ou reserva presa.
- [x] Observar o nome completo do paciente no aviso de acompanhamento antes e depois de cada exame, sem instrução de destino ou marcador de sala.
- [x] Aguardar a varredura sem barra ou porcentagem e conferir que o mesmo paciente se levanta e segue o jogador.
- [x] Em ambos os exames, conferir o cursor e o destaque dos botões. Manter o clique em **Iniciar exame** durante a transição, observar a varredura sobre o tórax no Raio X e o sinal na MRI e testar **Cancelar exame** com um novo clique.
- [x] Levar o paciente ao leito de origem ou a um leito livre, selecionar **Deitar paciente** e conferir a pose e a liberação da reserva.
- [x] Conferir que um leito ocupado permanece indisponível e que cancelar após o exame preserva a pontuação.
- [x] Conduzir o paciente até a sala de Raio X; conferir que ele segue a rota sem teleporte e que **Deitar paciente** aparece somente com ambos no local.
- [x] Correr alguns metros à frente do paciente antes e depois do exame. Confirmar que ele continua caminhando, inclusive ao chegar à mesa e ao leito.
- [x] Deitar o paciente e conferir que **Sentar** aparece apenas no console correto. Repetir em Raio X e MRI.
- [x] Pressionar E e conferir o alinhamento na cadeira, a abertura do painel e o cursor. Aguardar e clicar fora do botão para verificar que o exame só começa ao clicar em **Iniciar**.
- [x] Verificar se o médico permanece sentado durante a varredura e volta à posição anterior com os controles livres ao concluir. Repetir com Backspace no painel e durante a varredura.
- [x] No Raio X, confirmar a varredura luminosa, o alinhamento com a mesa e a folga do cabeçote fixo.
- [x] No MRI, confirmar que o campo luminoso avança e retorna com o paciente deitado na plataforma fixa.
- [x] Conferir animações em pacientes sentados e deitados antes do encaminhamento e na mesa dos exames.
- [x] Testar rota a partir do mesmo andar e de outro andar; confirmar que falha de navegação cancela com segurança e não teleporta o paciente.
- [x] Cancelar antes de deitar, depois de deitar, durante a sequência do equipamento e ao afastar-se; conferir restauração de paciente, equipamento e controles.
- [x] Remover ou interromper o paciente durante uma sessão; conferir liberação da reserva e ausência de NPC, prop ou equipamento preso.
- [x] Concluir cada exame e conferir ordem correspondente, a mesma pontuação de “Colher Sangue” e nenhum achado clínico novo.
- [x] Repetir o mesmo exame na mesma visita. Após concluir ambos, acomodar o paciente, selecionar **Encaminhar paciente** novamente e repetir os exames. Conferir que o progresso e os pontos permanecem iguais após recarregar.
- [x] Encerrar plantão e descarregar/recarregar o plugin com a sessão em cada fase; conferir limpeza e persistência das ordens concluídas.
- [x] Repetir no Legacy se a distribuição compartilhada continuar suportada; não usar resultado Legacy para afirmar compatibilidade visual no Enhanced.

## Critério de conclusão

Os fluxos completos de Raio X e MRI, a integração clínica aprovada, as falhas e a limpeza precisam de evidência local. Movimento, alinhamento, navegação, animação e colisão só ficam validados após confirmação no GTA V Enhanced do usuário. A milestone não será marcada como totalmente validada antes dessa confirmação.

## Evidências

### Operação

Com o Eclipse 1.6 instalado, use a DLL da edição correspondente. Durante o plantão, pressione E ao lado do paciente e selecione **Encaminhar paciente**. Aproxime-se da lateral da mesa com o paciente e pressione E para **Deitar paciente**. Deixe o acesso livre. Na cabine entre as salas, aproxime-se do monitor correspondente e pressione E para **Sentar**. Clique em **Iniciar exame** para ver a ilustração do tórax no Raio X ou o sinal na MRI. O médico aguarda sentado até o fim da varredura. **Cancelar exame** ou Backspace encerra a sessão.

O paciente se levanta e volta a seguir o jogador. É possível repetir qualquer exame na mesma visita ou pressionar E junto ao leito de origem ou a um leito livre para **Deitar paciente**. O paciente assume a pose configurada para o leito e pode ser encaminhado novamente. Backspace após a conclusão encerra o acompanhamento e preserva o exame salvo.

Backspace cancela em qualquer fase. O encaminhamento também é interrompido se a distância ultrapassar 24 m ou se o paciente ficar parado longe do jogador por 15 s. O retorno usa a navegação da população para voltar ao ponto original, mantendo a visita. A posição deitada usa o clipe `anim@gangops@morgue@table@ / body_search`. A interpolação local ocorre apenas ao sair do leito, deitar e levantar da mesa. A rota usa [TASK_FOLLOW_NAV_MESH_TO_COORD](https://github.com/citizenfx/natives/blob/master/TASK/TaskFollowNavMeshToCoord.md) com destinos atualizados pela posição do médico.

### Medidas do Eclipse 1.6

Foram inspecionados o MLO `shmann_ehos_props.ytyp`, o catálogo de arquétipos, as colisões e cinco YDRs extraídos com CodeWalker do `eclipse-story.rpf` local. Coordenadas em metros. A aproximação está no piso e o alvo da mesa corresponde à pelve.

| Exame | Aproximação | Pelve | Monitor | Alcance |
| --- | --- | --- | --- | --- |
| Raio X | −670,850 / 336,189 / 87,010 | −669,770 / 336,182 / 88,055 | −667,205 / 334,731 / 88,065 | 1,65 m |
| MRI | −660,332 / 336,141 / 87,010 | −661,332 / 336,141 / 87,950 | −664,208 / 335,987 / 88,065 | 2 m |

As duas mesas apontam para o eixo (0,08716 / 0,99619 / 0), heading −5°. O campo luminoso vai de −0,78 m a +0,70 m ao longo do corpo. Os monitores são as entidades 954 e 961 (`hash_E228B050`), com acesso pelo lado da cabine. A inspeção das faces e caixas altas do YBN estimou distâncias mínimas de 2,47 m e 2,63 m dos centros das mesas às divisórias detectadas. Essas estimativas excluem os próprios móveis. Não comprovam a folga de colisão no jogo.

- Raio X, entidades 200 e 201. A mesa `shmann_ehos_roentgen01` tem o topo a 0,98 m. O conjunto superior `roentgen02` inclui os trilhos na mesma malha e desce até Z 88,405. Deslocar o conjunto moveria também os trilhos. A luz percorre a mesa em 5,2 s.
- MRI, entidades 198, 199 e 2279. O aro `shmann_ehos_tomograph01` começa a abrir perto de 0,74 m. A base `tomograph02` e o suporte `tomograph03` compartilham a origem. O suporte desce até 0,561 m e tem largura de 0,631 m. Transladar a peça inteira conflita com o aro. A varredura luminosa faz ida e volta em 8 s.

Os modelos são colocações do interior. A inspeção não demonstrou controle independente seguro em jogo. Por isso as duas salas usam a alternativa visual prevista no escopo, com luz no console e varredura sobre o paciente. O deslocamento físico dos equipamentos é zero. A sessão não cria entidades de equipamento nem troca a câmera. O log `Imaging` registra transições, falhas e gravação.

### Verificações locais

A leitura de `reloaded.xml` e `created.json` confirmou que os 61 acessos de paciente do catálogo e os dois pontos de aproximação pertencem à rede conectada ao polígono 338. A análise cobre os três pisos e as escadas. A cobertura continua separada. Dez verificações de alcance por edição aceitaram os pontos de operação e rejeitaram o outro console, o lado posterior e o andar errado. O comportamento dos NPCs e o alcance físico aguardam o checklist acima.

O registro `ImagingVisits` grava tipo e identificador de visita no perfil. A gravação usa uma cópia do estado clínico. Somente a primeira conclusão de cada ordem no plantão concede a recompensa de sangue. A migração preserva o ID e o progresso da coleta de sangue. A visita corresponde ao ator ativo. Um novo ator recebe uma nova visita.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` geraram os dois pacotes com SHA-256 `DBF5CF0249C7F4107862D344A99E4EF6F0017DF09A8EBD057AF8B93592431676`. A sessão e os efeitos estão na DLL. Os dois pacotes excluem a referência ScriptHookVDotNet3. Houve avisos de TLS na auditoria do NuGet e de permissão no cache ProjectData. Com o cache local, `scripts/Validate-Startup.ps1` passou em 765 verificações, incluindo migração, independência dos exames, recarga, falha de gravação e repetição.

### Revisão do acompanhamento após o exame

Em 26/12/2026, os builds Legacy e Enhanced geraram a DLL `3273EF66`. As 765 verificações de startup e dez verificações de alcance dos consoles por edição passaram. A revisão do fluxo confirmou que a gravação precede a saída da mesa e que a sala é liberada antes da volta ao acompanhamento. A transição, a navegação até o leito e a pose final aguardam observação no GTA.

### Revisão dos consoles

O Raio X usa a cadeira 957 (−666,095 / 334,885 / 87,612, orientação 115°) e a MRI usa a 959 (−665,311 / 336,740 / 87,612, orientação 225°). A população do hospital deixa o posto `Exam-957-0` livre para o médico.

Legacy e Enhanced geraram a DLL com SHA-256 `7B6EC4FDBA75BBD75097176A8BF20D39746B71312A14AED8ED41B66FF990A342`. Passaram as 765 verificações de startup, dez verificações de alcance por edição e 28 amostras da área do botão em quatro resoluções. O alinhamento das cadeiras, o clique e a saída do cenário ainda aguardam teste no GTA.

### Repetição de exames

`scripts/Build-Plugin.ps1` gerou as DLLs Legacy e Enhanced com SHA-256 `C67F604F8F4893C806E7B87D7205C92A11F7B95AC172EA772C10BF8F7A11794A`. As 768 verificações de `scripts/Validate-Startup.ps1` passaram, incluindo repetição antes e depois da conclusão do quadro, nova gravação e recarga. O encaminhamento pelo menu após a volta ao leito aguarda validação no GTA.

### Painel da ressonância

`scripts/Build-Plugin.ps1` gerou Legacy e Enhanced com SHA-256 `9C1ECC8B6A63BCBC0871A39BBF43B484549A6BAC9BAACE5A73969893C52AE76A`. As 771 verificações de `scripts/Validate-Startup.ps1` passaram, incluindo o formato RGBA8 das duas telas, a posição da ação e a proteção contra clique mantido. As prévias estáticas foram inspecionadas fora do GTA. A interação e a animação em jogo aguardam validação.

### Painel de Raio X

`scripts/Build-Plugin.ps1` gerou Legacy e Enhanced com SHA-256 `8D8922B2AC59CE952846DE110C55D0E210F90F48E6811319A96F8046B0615D32`. As 773 verificações de `scripts/Validate-Startup.ps1` passaram, incluindo as duas telas de cada exame. As prévias de preparação e captura do Raio X foram conferidas fora do GTA. O cursor e a animação aguardam validação em jogo.

## Referências técnicas consultadas

- [SHVDN: criação de props e entidades](https://github.com/scripthookvdotnet/scripthookvdotnet/wiki/How-Tos/dea0c9dad3c491aa32f3a0698a8fdd0bbfe4fb0d)
- [Native reference: TASK_FOLLOW_TO_OFFSET_OF_ENTITY](https://runtime.fivem.net/doc/natives/?_0x38BAAA5DD4C9D19F=)


## Aceite ingame e validação final

Em 2026-12-29, o usuário solicitou o encerramento da milestone. Conforme a skill de encerramento, esse pedido aceita os critérios ingame e os itens do checklist foram marcados como aceitos. O usuário não informou a edição/runtime instalado nem observações específicas dos cenários.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram sem erros. `scripts/Validate-Startup.ps1` passou com 1.081 verificações depois da remoção da barra de progresso. A DLL Legacy tem SHA-256 `239EB71056D67DAF9894D8C3875103CEFBDAD14CC304DDBE3299A6E4BCE0EB54`. A DLL Enhanced, `debug/LumenSante.dll` e `release/LumenSante.dll` têm SHA-256 `3F40F8DAA676A1F571F06A9312D4CCAF63667999FBF5822488D0B9D95B527950`. O ZIP final `release/LumenSante.zip` tem SHA-256 `FF31BC33DFB4DCBA959122DB67DA94492DEFDE6D4CE5421A2CBE0C420EAEBD94`.

O pacote foi gerado com `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release`. O build terminou sem erros e registrou três avisos sobre acesso ao índice de vulnerabilidades NuGet e escrita de ProjectData do VS Code. O ZIP contém a DLL, assets, instruções e manifesto. A referência `ScriptHookVDotNet3.dll` está excluída. `GameRuntimeNotValidated=True` permanece no manifesto porque o usuário não informou edição/runtime nem observações específicas de execução.

O repositório não fornece `scripts/Validate-Docs.ps1`. Os links locais dos documentos alterados serão conferidos após integrar os commits em `main`.
