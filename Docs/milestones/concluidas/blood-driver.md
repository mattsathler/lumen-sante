# blood-driver

**Encerrada por solicitação do usuário em 26/12/2026.** Iniciada em 22/12/2026, com prioridade para GTA V Legacy no modo história. Os pacotes Legacy e Enhanced usam C# e .NET Framework 4.8.

## Objetivo

A ordem “Colher Sangue” exige que o jogador retire uma seringa na dispensa da enfermaria. A seringa acompanha a mão do personagem até a coleta. O jogador encontra o ponto na dobra do cotovelo, insere a agulha, puxa o êmbolo e retira a agulha manualmente. Cada amostra salva consome uma agulha. Cancelar a coleta devolve a agulha à mão, exceto ao largá-la com G.

## Escopo

- Preparar uma sessão somente para um paciente clínico elegível, reservando sua visita durante o procedimento.
- Disponibilizar o menu “Dispensa” no anchor `(-680.128, 329.148, 88.017, 93.24)` e permitir retirar uma seringa `prop_syringe_01` para a mão do jogador.
- Bloquear a opção “Colher Amostra de Sangue” e a inicialização do procedimento enquanto o jogador não tiver retirado a seringa.
- Anexar `prop_syringe_01` à mão esquerda do jogador.
- Permitir largar a seringa com G a qualquer momento; durante a coleta, G cancela a sessão e larga a seringa no chão. Sem posse, outra coleta exige retirar uma seringa na dispensa.
- Ocultar a seringa da mão durante a coleta e exigir outra agulha após salvar a amostra.
- Remover cada agulha largada após 60 segundos de jogo ativo.
- Exibir o painel do plantão com cantos retos e ícones alinhados aos respectivos fundos.
- Inspecionar se o paciente está sentado ou deitado. Manter o paciente sentado quando já estiver sentado; se estiver deitado, conduzi-lo por uma transição animada e suave até sentar-se na cama e estender o braço.
- Realizar a coleta exclusivamente no braço esquerdo do paciente, mantendo a dobra do cotovelo visível em todas as etapas, independentemente da lateral de acesso ao leito.
- Girar a câmera com o botão direito mantendo fixos o foco inicial, a distância e o campo de visão.
- O médico se vira para o paciente e faz um gesto de atendimento durante a preparação, se disponível. A câmera da coleta oculta o médico localmente para manter a seringa e o paciente visíveis.
- O jogador controla diretamente a seringa com o mouse, sem vínculo com o braço do médico.
- Cumprir três etapas com a prop nativa.
  1. Ache o ponto.
  2. Empurre a agulha, solte e puxe o êmbolo.
  3. Remova a agulha.

- O volume aspirado acompanha o curso manual do êmbolo.
- Ao concluir a retirada, registrar uma única amostra válida vinculada à visita, concluir a ordem clínica “Colher Sangue” existente e deixar a amostra disponível para a futura entrega à pharmacy.
- Manter o alvo de apoio do paciente e a transformação da seringa independentes do esqueleto do médico.
- Manter a aparência de prop_syringe_01. A preparação não inclui tampa.
- Restaurar câmera, controles, foco, IK, tarefas, entidades e reservas ao sair, cancelar, falhar ou descarregar o plugin.

## Dependências

- [clinical-working](clinical-working.md): ordem geral de sangue, paciente elegível e conclusão idempotente do plantão.
- [Hospital Anchors](hospital-anchors.md): identidade, pose e anchor da população clínica, incluindo camas e pacientes sentados.
- [medical-duty](medical-duty.md): estado de serviço e encerramento seguro da sessão se o plantão terminar.
- Runtime ScriptHookVDotNet Enhanced API v3.9+, compilação Legacy e pipeline de `scripts/Build-Plugin.ps1`.
- Catálogo de animações, modelos de ped, objeto `prop_syringe_01` e natives disponíveis na build Legacy suportada. Referências de documentação abaixo não substituem validação ingame.

## Fora do escopo

- Coleta de sangue executada automaticamente por animação, clique único, temporizador ou interação abstrata em menu.
- Procedimentos de outros exames, coleta de outros fluidos, laboratório, entrega de amostra, resultados diagnósticos, tratamento ou evolução de doença.
- Novo sistema de carreira, recompensa, pagamento ou persistência independente da ordem clínica já existente.
- Recriar o interior, as camas ou os anchors do hospital.
- Substituir a seringa nativa por uma malha completa própria.
- Declarar comportamento de IK, animação, câmera ou visibilidade do braço como validado por compilação ou simulador.

## Natives e recursos a avaliar

- SET_IK_TARGET é reaplicado por quadro exclusivamente para o apoio do braço do paciente.
- `SET_PED_CAN_ARM_IK` (`0x6C3B4D6D13B4C841`) e `SET_PED_CAN_TORSO_IK` (`0xF2B7106D37947CE0`) devem ser considerados para habilitar o ajuste do braço e do tronco. Aplicar ao ped apropriado e restaurar os estados no encerramento.
- `TASK_PLAY_ANIM` (`0xEA47FE3719165B94`) deve conduzir a transição do paciente de deitado para sentado e a recuperação da pose; escolher animações existentes depois de inspecionar compatibilidade e transições no Legacy. Não usar `TASK_PLAY_ANIM_ADVANCED` para reposicionar o ped, pois essa variante recebe posição/rotação iniciais.
- O pacote ls_sante separa o objeto nativo prop_syringe_01 em corpo fixo e êmbolo móvel.
- O projeto já lê cursor e clique em `PlayerPhoneScreen`; avaliar os controles de mouse e os natives de raycast/colisão disponíveis antes de criar um caminho de entrada próprio. A seleção deve atingir as peças tridimensionais reais e não um menu de etapas.

## Comportamento observável e critérios de aceite

1. A ordem clínica só inicia o procedimento perto de paciente válido, disponível e ainda sem coleta nesta visita. A interação reserva exatamente esse paciente até concluir ou cancelar.
2. Antes da montagem da câmera, o runtime identifica a pose atual. Um paciente deitado se senta com transição animada e sem teletransporte; um paciente sentado continua sentado e ajusta naturalmente o braço. Uma pose não suportada encerra a preparação com segurança antes de bloquear os controles.
3. Durante o procedimento, o paciente mantém a postura sentada e o braço estendido/estável. O alvo de IK acompanha continuamente o ponto de apoio aprovado quando necessário; a mão não perde o alvo entre quadros.
4. A câmera só gira durante o arraste direito, sem deslocar o ponto focal nem mover a seringa.
5. O gesto do médico ocorre antes da câmera de coleta. Se a animação estiver indisponível, a preparação prossegue. A seringa acompanha o arraste durante o procedimento.
6. O cursor seleciona e arrasta diretamente cada componente tridimensional. Movimento do mouse altera a posição/rotação manipulada; soltar o botão encerra o gesto sem avançar etapas não concluídas.
7. O ponto de punção fica na dobra do cotovelo esquerdo, sem marcador visual.
8. Ao arrastar a ponta até 10 mm do ponto, ela se alinha ao centro. A inserção exige soltar e arrastar novamente.
9. A punção só ocorre enquanto o jogador arrasta a agulha para dentro do ponto. Um simples toque, proximidade ou animação não conclui a inserção.
10. Após inserir a agulha, o jogador puxa o êmbolo pela extremidade traseira. A profundidade permanece fixa durante a aspiração.
11. Somente a retirada completa após a aspiração permite registrar a amostra.
12. A coleta completa marca a visita como coletada, persiste uma amostra válida para a futura entrega à pharmacy e conclui a ordem clínica apenas uma vez. Coleta incompleta, paciente inválido ou salvamento recusado não concede pontos nem muda a ordem para `[1/1]`.
13. Interrupção, morte/remoção do paciente, fim do plantão, troca de perfil, fechamento de menu que cancele a interação, erro de animação/prop e unload encerram a sessão sem deixar controles ou recursos presos. Uma nova tentativa fica disponível quando a visita continua elegível.
14. No encerramento normal, o braço do paciente retorna suavemente à postura anterior quando a postura anterior era deitada; um paciente inicialmente sentado permanece sentado. Não há reposicionamento brusco durante entrada, procedimento ou saída.
15. Girar a câmera não altera a profundidade da agulha nem move a seringa.
16. Build Legacy contém o recurso e o build Enhanced continua compilável a partir das fontes compartilhadas. Compatibilidade visual/IK do Enhanced não é inferida do build Legacy.
17. A até 1,65 m do anchor da dispensa (`-680.128, 329.148, 88.017`; heading `93.24`), o menu LemonUI permite retirar `prop_syringe_01`, que fica anexada à mão esquerda do personagem.
18. Sem a seringa, a ação de coleta fica desabilitada e uma tentativa de inicialização também é recusada pelo runtime.
19. Ao iniciar uma coleta válida, a seringa da mão fica oculta. Salvar a amostra consome a agulha mesmo quando a tarefa já estava concluída. Cancelar ou falhar antes da gravação restaura a posse.
20. Encerrar o plantão ou descarregar o plugin remove o prop e libera o modelo sem deixar entidade órfã.
21. Pressionar G com a seringa na mão cancela uma coleta ativa, solta a prop com física no mundo, limpa a posse e exige uma nova retirada para coletar novamente.
22. Cada objeto largado com G desaparece após 60 segundos, independentemente das outras retiradas.
23. A retirada bem-sucedida exibe “Você pegou uma agulha”.
24. O painel usa cantos retos e mostra relógio, maleta e curativo ou marca de conclusão. A barra de uma tarefa concluída permanece cheia.

## Checklist de implementação

- [x] Inspecionar contratos atuais de paciente/visita, reserva, `BloodTaken`, ordem clínica, perfil ativo e encerramento de plantão antes de integrar o controlador.
- [x] Confirmar por catálogo/inspeção que `prop_syringe_01` pode ser solicitado e criado no Legacy suportado.
- [x] Inspecionar malha, escala e materiais da seringa nativa e registrar quais componentes podem ser movidos separadamente sem Blender.
- [x] Remover peças auxiliares e gestos anteriores.
- [ ] Inventariar animações de paciente deitado, transição para sentado, braço estendido, pose de repouso e retorno; registrar nomes e fallback aprovados após validação de jogo.
- [x] Definir pontos de punção e enquadramento por pose/anchor sem alterar posições permanentes dos anchors do hospital.
- [x] Implementar uma sessão clínica exclusiva com fases fechadas e transições que só aceitam o gesto manual esperado.
- [x] Reservar um paciente e liberar a reserva em todo caminho de sucesso, erro, cancelamento e unload.
- [x] Implementar a detecção de pose inicial antes de montar a câmera.
- [x] Interpolar a posição e orientação até a borda lateral durante a transição animada e restaurar o leito ao encerrar.
- [x] Implementar permanência sentada do paciente sentado e ajuste natural do braço para cada família de ped/pose suportada.
- [x] Restringir IK ao paciente.
- [x] Implementar órbita manual com foco, raio e FOV constantes.
- [x] Implementar input de mouse, captura/liberação de cursor, raycast e teste de acerto sobre as peças 3D reais.
- [x] Implementar escala de profundidade e limite espacial de arrasto para que posição, rotação e inserção manual sejam precisas sem permitir que a seringa atravesse objetos/alvos inválidos.
- [x] Suavizar somente as transições visuais necessárias entre gestos sem mover a seringa independentemente do destino indicado pelo mouse.
- [x] Manter o médico parado e desarmado durante a coleta.
- [x] Remover a calibração e o controle do braço do médico.
- [x] Calcular o arraste no plano inicial após girar a câmera.
- [x] Implementar posicionamento manual da ponta com encaixe a até 10 mm, sem marcador.
- [x] Implementar inserção incremental da agulha controlada pelo mouse, sem autoavanço e sem deslocamento automático do braço/objeto.
- [x] Implementar aspiração por arraste após a inserção e retirada manual.
- [x] Aplicar a transformação diretamente ao objeto controlado pelo mouse.
- [x] Integrar conclusão com a ordem de sangue e marcação da visita existentes usando a idempotência de `ClinicalRuntime`/`HospitalPopulation`.
- [x] Persistir uma amostra vinculada à visita para consumo pela milestone de entrega à pharmacy, sem produzir resultado laboratorial ou diagnóstico.
- [x] Manter a ordem e a recompensa pendentes se qualquer fase for cancelada ou a gravação falhar.
- [ ] Restaurar valores anteriores de câmera, controles, visibilidade, animações, estados de IK, props, cursores, foco, reservas e entidades em todos os caminhos de saída.
- [x] Registrar falhas de streaming/animação/IK/input com contexto no log sem repetir natives inválidas em loop.
- [x] Documentar controles de mouse, critérios de conclusão, cancelamento e limites de compatibilidade Legacy/Enhanced.
- [x] Criar o menu de retirada na coordenada da dispensa e anexar `prop_syringe_01` à mão esquerda do jogador.
- [x] Exigir posse da seringa tanto no menu de exames quanto na entrada de `StartBlood`.
- [x] Consumir a agulha após gravar a amostra e restaurá-la em caso de falha anterior à gravação ou cancelamento normal.
- [x] Exibir a frase de retirada somente ao adquirir a agulha.
- [x] Controlar a expiração de cada objeto largado pelo relógio do jogo.
- [x] Usar retângulos e converter a posição dos ícones para a escala virtual da HUD.
- [x] Orientar o médico para o leito e solicitar o gesto opcional durante a preparação.
- [x] Tratar G como entrada de largar em todos os quadros da duty; cancelar a coleta ativa antes de soltar a prop física.
- [x] Rastrear as props largadas e removê-las no unload para evitar entidades órfãs.
- [x] Limpar a seringa e o pedido do modelo ao encerrar o plantão ou descarregar o runtime.

## Validação pelo agente, sem GTA

- [x] Conferir no contrato que cada critério de aceite tem pelo menos um item de implementação/validação correspondente.
- [x] Conferir hashes, nomes e assinaturas das natives contra a referência ScriptHookVDotNet usada pelo build.
- [x] Conferir que o único alvo de IK da coleta pertence ao paciente.
- [x] Conferir que o curso completo libera a retirada sem concluir a coleta.
- [x] Conferir que o ajuste da raiz do paciente fica restrito à entrada e ao retorno, sem mover os anchors permanentes.
- [x] Conferir a geometria do giro e a projeção do cursor.
- [x] Conferir o controle direto do objeto sem leitura dos ossos do médico.
- [x] Verificar que a retirada parcial não conclui a coleta.
- [x] Conferir que somente coleta completa salva `BloodTaken`, conclui `[0/1]→[1/1]` e concede recompensa uma vez.
- [x] Conferir que o registro da amostra e a conclusão da ordem ocorrem juntos e não duplicam após reload ou callback repetido.
- [ ] Conferir cancelamento e falha de persistência nas três etapas.
- [x] Conferir que todos os recursos temporários têm um dono e são liberados em cancelamento, troca de perfil, encerramento de turno e unload.
- [x] Confirmar referências de todos os assets 3D no pacote Legacy e no build Enhanced, sem incluir a DLL externa do ScriptHookVDotNet.
- [x] Gerar `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced`; registrar ambos os resultados sem declarar validação ingame.
- [x] Inspecionar que o anchor, o modelo nativo, o bloqueio de posse e os caminhos de retorno/limpeza estão ligados ao runtime clínico.
- [x] Conferir que o objeto preso usa `PH_L_Hand`, que G é edge-triggered e que soltar na coleta passa pelo cancelamento e pela mesma limpeza.
- [x] Conferir o centro do cilindro e o sentido da agulha em poses simuladas da mão esquerda e rejeitar coordenadas degeneradas.
- [x] Conferir a posse após gravação e cancelamento, os prazos independentes e a passagem do temporizador pelo limite de inteiro.
- [x] Conferir os quatro PNGs nos dois pacotes e a conversão de coordenadas dos ícones.
- [x] Conferir o nome do clipe, a janela de reprodução e a liberação do dicionário.

## Validação ingame, dependente do GTA V do usuário

- [ ] No GTA V Legacy e no Eclipse suportado, iniciar plantão, escolher um paciente clínico sentado e começar a ordem “Colher Sangue”; confirmar que um paciente não clínico/indisponível não inicia sessão.
- [ ] Ir ao anchor `-680.128, 329.148, 88.017`, abrir “Dispensa” e retirar a seringa; conferir se `prop_syringe_01` fica alinhada à mão enquanto o jogador se move.
- [ ] Confirmar que a seringa acompanha a mão esquerda e que sua ponta/orientação ficam corretas em repouso e ao caminhar.
- [ ] Observar a mão de frente e de lado após retirar a seringa e após cancelar a coleta. Conferir se o cilindro encosta na face interna da mão junto à base dos dedos, com a agulha saindo pelo lado do mindinho.
- [ ] Pressionar G com a seringa na mão; confirmar que ela cai no chão e que a coleta fica bloqueada até pegar outra na dispensa.
- [ ] Durante cada etapa da coleta, pressionar G; confirmar cancelamento, queda visível da prop e restauração do paciente/controles sem crash.
- [ ] Sem retirar a seringa, abrir “Exames” e confirmar que “Colher Amostra de Sangue” está desabilitada e não inicia o procedimento.
- [ ] Conferir “Você pegou uma agulha” ao retirar a seringa.
- [ ] Largar duas agulhas com alguns segundos de intervalo. Conferir que cada uma desaparece um minuto após a própria queda.
- [ ] Concluir a coleta e conferir a mão vazia. Em outro leito elegível, confirmar que a coleta só volta a ficar disponível após nova retirada.
- [ ] Conferir cantos retos, ícones centralizados e barra cheia em [1/1] na resolução da captura das 12h13.
- [ ] Repetir e cancelar antes da conclusão; confirmar que a seringa retorna à mão. Encerrar o plantão e confirmar que a entidade é removida sem ficar no mundo.
- [ ] Repetir com paciente inicialmente deitado; observar a transição até sentado e confirmar ausência de salto, teleport ou mudança abrupta de posição.
- [ ] Com paciente inicialmente sentado, confirmar que ele continua sentado e ajusta o braço sem deixar a dobra do cotovelo fora do enquadramento.
- [ ] Aguardar o enquadramento próximo do cotovelo e, com o mouse parado, observar por alguns segundos; confirmar câmera completamente imóvel, sem zoom, rotação, perspectiva ou tremor.
- [ ] Observar o médico se virar e movimentar as mãos em direção ao paciente antes da câmera aproximar. Cancelar durante o gesto e conferir a liberação dos controles.
- [ ] Conferir a ausência do médico na câmera da coleta, inclusive durante o giro.
- [ ] Girar com o botão direito e confirmar foco fixo e arraste alinhado em vários ângulos.
- [ ] Validar no jogo a visibilidade da ponta durante as três etapas.
- [ ] Arrastar até o alvo e soltar. Confirmar que a inserção exige novo arraste.
- [ ] Arrastar a agulha manualmente para dentro do ponto; soltar antes do curso necessário e confirmar que a punção não é concluída automaticamente.
- [ ] Puxar o êmbolo pela metade e soltar. Conferir a posição da ponta, o volume e a retomada do arraste.
- [ ] Retirar a agulha e conferir uma única conclusão.
- [ ] Tentar coletar novamente do mesmo paciente/visita e confirmar ausência de segunda conclusão ou recompensa.
- [ ] Cancelar em cada etapa e confirmar que nenhuma tentativa incompleta conta.
- [ ] Interromper por saída da área, encerramento do plantão e reload/unload; confirmar restauração da câmera, controles, IK, mão, props e postura sem objetos órfãos.
- [ ] Após cancelar paciente inicialmente deitado, confirmar retorno animado à postura de repouso; após cancelar paciente inicialmente sentado, confirmar que permanece sentado.
- [ ] Repetir o fluxo funcional no Legacy depois de compilar o pacote. No Enhanced, fazer regressão ingame somente se as fontes/recursos compartilhados também forem instalados; não inferir IK do build.

## Registro de encerramento

A entrega inclui a retirada na dispensa, a coleta manual em primeira pessoa, o consumo de uma agulha por amostra salva e a atualização da HUD. A última revisão registrada (`611A8955`) compilou para Legacy e Enhanced e passou nas 758 verificações de startup. A entrega da amostra à farmácia fica em [clinical-lab-delivery](../planejadas/clinical-lab-delivery.md).

O encerramento preserva os itens em aberto sobre animações, restauração de estados, cancelamento e falhas de gravação. Os cenários no GTA seguem sem confirmação nos respectivos checklists.

## Evidências

### Agulha de uso único e HUD do plantão — 26/12/2026, captura das 12h13

Esta revisão substitui a devolução após sucesso e o limite anterior de 16 objetos. A fila usa `Game.GameTime` e a remoção ocorre na primeira atualização a partir de 60.000 ms. A gravação em `ledger.Save` precede o consumo. O gesto de atendimento usa [idle_a do catálogo médico](https://gtahash.com/animations/amb%40medic%40standing%40tendtodead%40idle_a/idle_a) durante a preparação. O registro `Blood prep` indica se o jogo iniciou a animação. O contato visual com o paciente depende da posição no leito.

A HUD usava pixels da resolução física para desenhar os ícones. Agora usa o mesmo espaço virtual de 1280 × 720 do celular. Os ícones `watch_later`, `work`, `healing` e `check` estão nos dois pacotes e na instalação Legacy.

`Build-Plugin.ps1` gerou Legacy e Enhanced com SHA-256 `611A89551E25188D1A55B297D7AA213B176C644D4339493009593B43F205071B` e avisos de auditoria do NuGet por TLS e cache ProjectData. `Validate-Startup.ps1` passou nas 758 verificações com o cache local. `Test-Assembly.ps1` terminou sem erros. Em memória, a chamada por reflexão confirmou a posse após cancelamento, o consumo após sucesso e os limites de 59.999 e 60.000 ms para duas quedas, incluindo uma verificação adicional de estouro do relógio. A exclusão física e o visual aguardam validação no jogo.

### Dispensa da enfermaria e posse da seringa — 26/12/2026

`ClinicalRuntime` oferece o menu “Dispensa” no anchor `(-680.128, 329.148, 88.017, 93.24)`. A opção “Pegar Seringa” cria `prop_syringe_01` e o anexa ao osso `PH_R_Hand`. A opção de coleta e `StartBlood` exigem posse. Ao iniciar o controlador da coleta, o prop preso à mão é removido para evitar duplicação; o caminho comum de cancelamento o recria depois de sucesso, falha ou interrupção. `Clear` remove o prop e libera o modelo.

`Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` compilaram sem erros. Os dois assemblies têm SHA-256 `FE1CF6D3A3E1C537F799DB532E4862F75A3454A9CBB038C0B11FF00EF9698FAF`. Legacy emitiu um aviso de permissão ao cache ProjectData do VS; Enhanced não emitiu avisos. Os pacotes incluem `LemonUI.SHVDN3.dll` e sua licença, sem incluir `ScriptHookVDotNet3.dll`. GTA e PlayGTAV estavam ativos no momento da compilação; o pacote não foi instalado na pasta do jogo. Retirada, encaixe na mão e retorno após coleta aguardam validação ingame.

### Correção do crash ao iniciar a coleta — 26/12/2026

No `startup.log` instalado, o último registro antes do encerramento foi `Blood models ...`; não apareceu a mensagem seguinte de ocultação do prop. O caminho imediatamente posterior removia a seringa anexada passando o handle diretamente a `DELETE_ENTITY`. A remoção agora usa `Entity.FromHandle(...).Delete()`, como a apresentação nativa do telefone do projeto. Os builds Legacy e Enhanced passaram; ambos têm SHA-256 `03655EF89052B04E0247C5F7B0D176D698F5C028AECEA1795CD96997BA60EFD8`. A substituição com backup foi bloqueada pelo guard porque GTA5 e PlayGTAV voltaram a iniciar. A versão corrigida ainda não foi instalada nem validada no jogo.

### Mão esquerda e largada da seringa — 26/12/2026

`prop_syringe_01` agora usa `PH_L_Hand`. A tecla G é detectada por borda em todo update de duty; durante a coleta, cancela primeiro a sessão e depois solta a prop com colisão e gravidade, limpando a posse. As props largadas são rastreadas e removidas no unload, com limite de 16 entidades. Legacy e Enhanced compilaram sem erros, ambos com SHA-256 `1799DE3D5325E0CE9D0E7B10438287767B610761D87A414EE7B6C22C3328ADE1`; Legacy manteve o aviso de permissão no cache ProjectData do VS. O usuário instalou esse build depois; o log da sessão de 01h23 confirma o carregamento e registra retirada e largada por G. A captura seguinte mostra o encaixe visual incorreto, corrigido na revisão do offset abaixo.

### Ajuste de encaixe com a captura de 01h24 — 26/12/2026

A captura inicial mostra o prop deslocado para cima do antebraço. O offset local X `-0.12 m` afastava o objeto da palma; a primeira correção o levou a `+0.02 m`. A captura seguinte mostra que chegou à região da mão, mas ainda deve avançar um pouco em direção aos dedos; o offset foi ajustado para `+0.04 m`, mantendo a orientação atual. A imagem após esse ajuste ainda precisa de observação ingame.

O novo offset compilou para Legacy e Enhanced com SHA-256 `59083156B1B0D9B9663D82D87A49CAB004BF3D406F1B201899193E34C11136C0`. Legacy emitiu o aviso de permissão no cache ProjectData do VS; Enhanced compilou sem avisos. GTA5 e PlayGTAV continuam ativos, por isso o ajuste ainda não está instalado.

A segunda correção avançou o offset local X de `+0.02 m` para `+0.04 m`. Legacy e Enhanced compilaram com SHA-256 `0CC44B8FFAE2324A76BCA2FDAA9B94D53E9345E06F88A732077FBB06A0D4601C`; Legacy emitiu o mesmo aviso do cache ProjectData e Enhanced não teve avisos. O jogo ativo ainda usa `59083156`; `0CC44B8F` aguarda instalação e nova captura.

A captura de 01h29 ainda mostra o prop fora do ponto de pegada. O offset local X avançou de `+0.04 m` para `+0.06 m`, preservando os outros offsets e a rotação. A retirada agora registra offset e rotação no `startup.log` para identificar a calibração instalada. `Build-Plugin.ps1` compilou Legacy e Enhanced; Legacy manteve um aviso de permissão no cache ProjectData e Enhanced compilou sem avisos. Ambos os pacotes têm SHA-256 `A48DB18D770724B89B7A674498E98C1FAC1BE08B25FFC433A0FF24C706A159BB`. A validação de startup passou em 758 verificações após apontar `NUGET_PACKAGES` para o cache local; a tentativa pelo script sem essa variável falhou ao acessar NuGet por TLS. A posição visual precisa de nova observação no GTA depois da instalação.

### Encaixe pela base dos dedos — 26/12/2026

A captura das 12h08 mostra o cilindro sobreposto à mão. O SHA-256 da DLL instalada no Legacy começa com `A48DB18D` e o registro de 12h07min53s confirma o deslocamento de 60, 20 e −20 mm.

Na retirada e na devolução, `SyringeSupply` calcula a posição do punho, do indicador e do mindinho no espaço local de `PH_L_Hand`. O centro do cilindro (Z local de −16,5 mm na malha) fica 10 mm adiante da base dos dedos e 22 mm para o lado da palma. Essas duas distâncias são estimativas. O êmbolo aponta para o indicador. O registro `Syringe grip` inclui posição e rotação. Se os ossos auxiliares estiverem ausentes ou as medidas forem inválidas, `measured=False` identifica o encaixe fixo de reserva. A pose dos dedos continua a cargo do jogo.

`Build-Plugin.ps1` gerou Legacy e Enhanced com SHA-256 `796AF01DC94FD19B97CB0AD0DFF016CCBE4EBC4BFB586DA224AD70A6CC18C5DC`. Houve avisos de TLS na auditoria do NuGet e de permissão no cache ProjectData do Legacy. `Validate-Startup.ps1` passou nas 758 verificações com o cache local. A chamada direta a `TryGrip` por reflexão em PowerShell confirmou o centro e o eixo em 108 poses sintéticas e a rejeição de três entradas inválidas. O Legacy estava aberto com a DLL anterior. A instalação e a avaliação visual continuam pendentes.

### Build inicial da coleta

Em 22/12/2026, os builds Release de `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` geraram `artifacts/<edição>/LumenSante.dll` com SHA-256 `7034975A0FF2D71B6152202775EB5CE7E0141F1597AF98425D317ABDF1D94848`. Ambos os pacotes contêm somente a DLL do plugin e seus arquivos de suporte. O Legacy emitiu um aviso do cache ProjectData do editor. `scripts/Validate-Startup.ps1` passou nas 748 verificações existentes, incluindo conclusão única e recarga do quadro. A cobertura automatizada não exercita os gestos, a nova lista de amostras ou as natives.

### Correção de alcance no Legacy

Nove interrupções registradas em Recovery-112-0 e Recovery-113-0 mostraram desvios de 0,398 a 1,008 m entre mão e pegada. O limite de 0,085 m bloqueava o mouse e encerrava a sessão após 800 ms. A correção usa um alvo de IK em coordenadas do mundo. Se o desvio exceder 0,045 m após a preparação, a cena mantém o controle manual e desenha uma luva e manga em primeira pessoa até a saída. O ped do médico fica oculto localmente nesses quadros.

Os dois builds corrigidos têm SHA-256 `DEBE9A9A79E5D00C91168E12B7A73A2A23B538A75B05F3FFC3EC68BB238466AD`. As 748 verificações passaram novamente.

- [ ] Cancelar e conferir que o médico volta a aparecer no jogo.

## Como jogar no Legacy

Com o jogo fechado, copie a DLL e a pasta LumenSante/assets do pacote Legacy para scripts. Entre no plantão no armário do terceiro andar do Eclipse. Na dispensa da enfermaria em `-680.128, 329.148, 88.017`, pressione E e escolha “Pegar Seringa”. A seringa fica na mão esquerda; pressione G para largá-la a qualquer momento. Depois, abra “Exames” perto do paciente e escolha “Colher Amostra de Sangue”. Aguarde a câmera parar. Use o botão esquerdo e solte entre as etapas.

1. Arraste a ponta até a dobra do cotovelo esquerdo e solte quando ela encaixar.
2. Empurre a agulha, solte e arraste a extremidade traseira para fora até 100%.
3. Arraste no sentido contrário para remover a agulha.


Arraste com o botão direito para girar a câmera. Backspace cancela.

## Decisões de implementação e limites

- Critérios 1, 12 e 13. ClinicalRuntime reserva a visita, valida o mesmo ator a cada quadro e salva uma cópia do estado em DutyStore antes de marcar BloodTaken. BloodSamples usa o ID da tarefa, o ID da visita e o instante da coleta no arquivo do médico. Cancelar descarta o gesto parcial. A tarefa continua geral na HUD.
- Critérios 2 a 5 e 14. O paciente usa switch@michael@sitting / idle. O médico fica em repouso sem se aproximar automaticamente. A câmera gira em torno do foco inicial.
- A seleção usa o raio do cursor contra uma cápsula ao longo da prop. O deslocamento usa o plano de trabalho original e a profundidade usa a projeção sobre o eixo da agulha.
- A ponta corresponde à extremidade negativa de Z do objeto nativo.
- Critério 13. A saída interrompe os alvos por quadro, libera a reserva, remove prop e câmera e encerra as animações próprias. Os hashes das quatro natives foram conferidos na DLL de referência. A enumeração Hash oferece os setters de IK de braço e tronco sem getters correspondentes. Os alvos expiram, mas não há restauração garantida de uma restrição de IK anterior aplicada por outro script.
- Critério 16. A paridade dos builds não comprova o comportamento visual em nenhuma edição. Registrar o aceite do usuário por cenário.

## Fontes técnicas consultadas

- [SHVDN `Ped.SetIKTarget`](https://github.com/scripthookvdotnet/scripthookvdotnet/blob/main/source/scripting_v3/GTA/Entities/Peds/Ped.cs): wrapper C# da native e validade do alvo por atualização.
- [Native `TASK_PLAY_ANIM`](https://github.com/citizenfx/natives/blob/master/TASK/TaskPlayAnim.md): assinatura, duração e flags de animação.
- [Native `SET_IK_TARGET`](https://lsmp.gg/docs/natives/ped/set-ik-target), [SET_PED_CAN_ARM_IK](https://lsmp.gg/docs/natives/ped/set-ped-can-arm-ik) e [SET_PED_CAN_TORSO_IK](https://docs.mint-mp.com/api/javascript/natives/ped.html): nomes e assinaturas observáveis dos natives de IK.
- [Registro de `prop_syringe_01`](https://archive.l7y.media/asset/prop_syringe_01): prop do jogo base e metadados do objeto.
## Histórico de enquadramento e tentativas anteriores com o braço do médico

O apoio parte do ombro após a transição para sentado. A mão esquerda do médico conduz a seringa pela esquerda. A câmera e o cursor compartilham inclinação e FOV. Na projeção teórica em 16:9, com a mão no alvo, a dobra fica em 64% da largura e 40% da altura, e o disco inicial em 29% e 68%. A pose real e a oclusão dependem do jogo.

Build-Plugin.ps1 para Legacy (um aviso) e Enhanced gerou ambas as DLLs sem erros. Validate-Startup.ps1 passou em 748 verificações.



## Reteste de 23/12 às 12h48

A captura de Ward-101-0 mostra o cotovelo coberto e a seringa fora do quadro. O log registrou desvios de 0,407 a 0,565 m. A DLL instalada (4DE01E19) seguia os dedos mesmo nessa situação. A revisão 86B1D9C1 restaura a luva descrita acima, desloca o alvo sobre a manga e registra a distância da mão do paciente ao apoio. Builds Legacy e Enhanced sem erros, um aviso no Legacy, 748 verificações de startup aprovadas. Hash da DLL instalada conferido.


## Revisão após a captura das 12h56 de 23/12/2026

A decisão acima substitui a solução histórica de luva. O ped permanece visível. A mão segue a entidade usando o deslocamento local do punho até a pegada. A sessão exclui o objeto e libera o modelo ao sair. Builds Legacy e Enhanced sem avisos ou erros. Validate-Startup.ps1 passou nas 748 verificações. DLL Legacy instalada e conferida pelo hash AF54FA93.

- [ ] Conferir a orientação da ponta no eixo -Z durante o arraste.

## Revisão de posição e controle de 23/12, após Recovery-103-0

A versão anterior registrou desvios de 0,69 a 0,83 m na pegada. O braço esquerdo agora recebe o alvo mundial do punho após o arraste, sem exigir tags de permissão da animação. O log Blood fingers inclui alcance desde o ombro e distância do punho. Blood edge mede o erro da pelve. A câmera usa 46 graus de inclinação e FOV de 44 graus.

Dos 27 leitos de paciente em Eclipse.tsv, 22 têm acesso lateral. Nos cinco acessos pelos pés, a posição do médico determina a lateral e o assento avança 48 cm rumo aos pés. Deslocamento lateral inicial de 36 cm sujeito a ajuste visual. A saída interpola o retorno por 950 ms.

A mecânica desta versão foi substituída pela revisão de três etapas.

Legacy e Enhanced geraram C525FB8E, com um aviso no Legacy e nenhum erro. Validate-Startup.ps1 passou nas 748 verificações. Hash da instalação Legacy conferido. As verificações não executam IK ou gestos do GTA.

- [ ] Testar Recovery-103-0 e Recovery-113-0. Conferir pernas para fora, enquadramento do cotovelo e retorno ao cancelar.


## Revisão de três etapas após a captura das 13h35

A mão passa a abordar o cilindro por baixo e pela esquerda. A câmera gira até cerca de 47 graus de cada lado e inclina entre 30 e 72 graus, com foco inicial fixo. A espera configurada é de três segundos. O alcance real da mão e a visibilidade dependem do teste no GTA.

Builds Legacy e Enhanced sem erros, um aviso no Legacy. Validate-Startup.ps1 passou nas 754 verificações, incluindo seis do procedimento. A DLL Legacy instalada corresponde ao build 04198AB7.

## Histórico da calibração do punho removida

Com Num Lock ativo durante a coleta, use 8/2 para inclinação, 4/6 para giro lateral e 7/9 para rotação ao redor da seringa. Cada toque muda um grau. Segurar repete o ajuste. Use 5 para salvar agora ou 0 para voltar à postura padrão. Após 600 ms sem ajustes ou ao encerrar a sessão, as alterações são salvas em scripts/LumenSante/BloodWrist.json. O ajuste é compartilhado entre leitos e perfis nessa instalação.

A referência inicial é a orientação do osso da mão esquerda relativa à seringa no primeiro ajuste. O IK mantém o alvo de posição no mundo em todos os quadros. A rotação é aplicada separadamente às matrizes relativas da mão e dos 15 ossos dos dedos, com pivô no punho. O log Blood fingers registra os ângulos e a diferença angular observada em errorDeg. O controle não articula os dedos individualmente.

Legacy e Enhanced compilaram sem erros, com um aviso no Legacy. As 758 verificações passaram, incluindo gravação, recarga, limites, restauração e rejeição de referência inválida. A instalação Legacy corresponde ao build 81EC2147.




## Correção após perda do IK em Recovery-112-0

Ao girar, a versão anterior trocava o alvo mundial por uma entidade. A versão 08FB7D0A mantém a mesma chamada de IK, remove a entidade auxiliar e desfaz apenas as matrizes ainda iguais às escritas pelo plugin. A instalação Legacy foi conferida pelo hash e a calibração anterior foi preservada.

Builds Legacy e Enhanced sem avisos nem erros, 758 verificações de startup e 18 verificações geométricas de pivô e distância dos dedos aprovadas. A ordem de atualização do esqueleto no jogo ainda requer confirmação.


## Decisão vigente após o teste de calibração

A seringa é controlada diretamente pelo mouse. O médico permanece parado e desarmado, sem IK, rotação de ossos ou controles de punho. O arquivo BloodWrist.json existente fica intacto e não é mais consultado. O IK do paciente, a câmera orbital e o procedimento de três etapas foram preservados.

Builds Legacy e Enhanced sem avisos nem erros. Validate-Startup.ps1 passou nas 754 verificações restantes após remoção dos quatro testes da calibração descontinuada. DLL Legacy instalada e conferida pelo hash D1605619.

- [ ] Concluir e cancelar a coleta em tentativas separadas. Confirmar retorno do médico, controles e arma anterior quando disponível.

## Protótipo anterior de aspiração

Implementação provisória com o objeto nativo e geometria auxiliar. O objeto ainda contém o êmbolo estático. A separação da malha e a conferência dos materiais aguardam o arquivo do usuário. Builds Legacy e Enhanced sem erros, um aviso no Legacy. Validate-Startup.ps1 passou em 756 verificações. A revisão não foi instalada no jogo.

## Seringa articulada no Legacy

O arquivo prop_syringe_01.ydr fornecido pelo usuário foi aberto com CodeWalker. O pacote ls_sante registra ls_syringe (cilindro, bico e agulha, 592 triângulos) e ls_piston (haste e vedante, 306 triângulos). Ambos preservam a origem local. A aspiração desloca o segundo objeto até 55 mm no eixo Z. O sangue acompanha a face do vedante. A retirada manual libera a conclusão apenas após o curso inteiro. O jogador clica no disco traseiro. Sem o pacote, o plugin usa a mesma malha dividida em cinco partes com cores amostradas das texturas.

Para gerar os arquivos, execute tools/Syringe/Build-Syringe.ps1 com -Drawable apontando ao YDR original, -CodeWalker ao diretório com CodeWalker.Core.dll e -Python a um Python com NumPy e Pillow. Os resultados ficam em artifacts/Syringe. O GLB contém uma animação de inspeção do êmbolo e materiais aproximados para editores. Os YDR usam os shaders originais.

O teste de reabertura conferiu todos os 898 triângulos, posições, normais, UVs, cores, índices de material e definição dos shaders. O dlc.rpf foi reaberto com dois modelos e dois arquétipos. Os builds Legacy e Enhanced passaram sem avisos, e Validate-Startup.ps1 passou em 756 verificações. Apenas o Legacy recebeu o pacote.

No Legacy, a DLL 87DC0E6B foi instalada em scripts. O pacote fica em mods/update/x64/dlcpacks/ls_sante/dlc.rpf e foi acrescentado a common/data/dlclist.xml do mods/update/update.rpf. O diretório LumenSante-backup-syringe na raiz do jogo guarda update.previous.rpf e LumenSante.previous.dll. Para desfazer com o jogo fechado, restaurar esses arquivos com os nomes originais apenas se não houve modificações posteriores. Se houve, retirar só a linha ls_sante da lista e conservar os outros mods.

- [ ] Verificar Blood syringe com articulated=True no startup.log e conferir a aparência do corpo, graduação, agulha e vedante.
- [ ] Puxar, soltar, girar a câmera e terminar o arraste. Confirmar que só o êmbolo e o sangue avançam e que retirar a agulha registra uma única amostra.

## Correção após a captura das 14h14

Recovery-103-0 e Recovery-662-0 registraram articulated=False. A versão 87DC0E6B usou a seringa rígida. Uma segunda falha de rotação foi reproduzida com Quaternion.FromToRotation na DLL de referência. O ângulo agora deriva do produto escalar e a rotação usa o eixo perpendicular. O pacote solicita explicitamente o YTYP no content.xml.

O vedante vai de Z -50,293 mm na ponta até -46,387 mm no aro. O volume acompanha esse perfil cônico e fica dentro do raio interno do corpo. O modo YDR usa a transformação do corpo e do êmbolo. O modo embedded usa as mesmas coordenadas locais, com cores por face e sem os shaders do GTA. A extensão auxiliar e a esfera do êmbolo foram removidas. Para regenerar o recurso da DLL após alterar a malha, copiar artifacts/Syringe/Syringe.mesh para Assets/duty/Syringe.mesh antes do build.

Test-Assembly.ps1 passou em 2.016 combinações de direção e curso. verify.py conferiu os 898 triângulos e 101 amostras da animação do GLB. Ambos os builds passaram sem avisos e Validate-Startup.ps1 passou em 756 verificações.

- [ ] Conferir renderer=YDR ou renderer=embedded no log e confirmar a aparência da graduação e o custo por quadro.
- [ ] Girar a câmera com 0%, 50% e 100% de aspiração e conferir que o êmbolo não se separa do corpo e o líquido não atravessa a parede.

Com o GTA e o OpenIV fechados, foram instalados no Legacy o pacote 33DD5CB6 e a DLL 4B0E0D76. A reabertura do pacote instalado confirmou a solicitação do YTYP, dois arquétipos, 592 triângulos no corpo e 306 no êmbolo. Os hashes dos backups dlc.74654A0D.rpf e LumenSante.87DC0E6B.dll em LumenSante-backup-syringe conferem com os arquivos substituídos. O carregamento e a aparência no jogo aguardam confirmação.

## Ativação do pacote no modo história

O OpenIV registrou a abertura de ls_sante/dlc.rpf, sem registrar a abertura de x64/syringe.rpf. O pacote anterior 33DD5CB6 só associava LS_SANTE_STREAM ao GROUP_MAP. O novo 605D5D19 também associa esse conjunto ao GROUP_MAP_SP, seguindo o DLC do hospital instalado. O conteúdo de syringe.rpf e content.xml permaneceu idêntico. A instalação preservou a DLL e o update.rpf e guardou o pacote anterior em LumenSante-backup-syringe/dlc.33DD5CB6.rpf.

O teste tools/Syringe/Test-Package.ps1 detectou a ausência do grupo no pacote anterior e passou no arquivo instalado. A verificação lê os dois grupos, os caminhos ativos, os identificadores do catálogo e os dois YDRs. A reconstrução confirmou 898 triângulos e 101 amostras do GLB. Test-Assembly.ps1 passou em 2.016 combinações. Esses testes não comprovam o carregamento pelo GTA.

- [ ] Em uma nova sessão Legacy, iniciar a coleta e conferir ls_syringe=True, ls_piston=True e renderer=YDR em scripts/LumenSante/startup.log. Verificar o movimento do êmbolo e a graduação durante a aspiração.

## Coleta exclusiva no braço esquerdo

Nas capturas de 15h12 e 15h13, o log do Legacy registrou os dois modelos disponíveis e renderer=YDR. Recovery-104-0 selecionou o braço direito e Recovery-103-0 selecionou o esquerdo. A revisão 04E3B4C6 usa o ombro, antebraço, mão e IK esquerdos nos dois tipos de leito. A referência do apoio e da câmera é espelhada quando o médico se aproxima pela direita. O ponto de punção do braço esquerdo foi preservado.

Build-Plugin.ps1 gerou Legacy e Enhanced sem erros, com um aviso no Legacy. Validate-Startup.ps1 passou em 756 verificações. Test-Assembly.ps1 passou em 108 casos de aproximação e 2.016 amostras de orientação e curso. O hash da DLL instalada no Legacy foi conferido. O pacote da seringa permaneceu intacto.

- [ ] Repetir a coleta em Recovery-104-0 e Recovery-103-0 após reiniciar o Legacy. Conferir a posição da ponta na dobra esquerda e o enquadramento ao girar a câmera.

## Alinhamento da ponta após a captura das 15h19

Recovery-103-0 registrou arm=left e renderer=YDR. O ponto agora usa a orientação do antebraço esquerdo e uma estimativa da superfície da manga, com afastamento do braço superior. A ponta do bisel está deslocada 0,977 mm do eixo. A tolerância de busca de 7 mm deixa de gerar desvio lateral durante a inserção. A orientação inicial mantém o cilindro do lado externo estimado.

Legacy e Enhanced compilaram sem erros, com um aviso no Legacy. Validate-Startup.ps1 passou em 756 verificações. Test-Assembly.ps1 passou em 36 cenários de alinhamento e inserção, 108 aproximações e 2.016 amostras de curso. A DLL Legacy em scripts corresponde ao build 179E6547.

- [ ] Em Recovery-103-0, observar a ponta antes e depois da punção girando a câmera de lado. Conferir que a manga não esconde o cilindro e que a agulha não sai pelo lado oposto.

## Pacientes sem manga após a captura das 15h22

HospitalPopulation separa os pacientes dos visitantes. Para os pacientes, usa o traje padrão de seis modelos selecionados pelas prévias do [catálogo Cfx](https://docs.fivem.net/docs/game-references/ped-models/). A posição inicial passou de 20% para 14% do comprimento do antebraço esquerdo a partir do cotovelo. O raio é estimado entre 31 e 39 mm, com margem de 3 mm no braço superior. Blood start registra o hash do modelo para comparar resultados.

Legacy e Enhanced compilaram sem erros, com um aviso no Legacy. Validate-Startup.ps1 passou em 756 verificações e Test-Assembly.ps1 em 36 orientações de punção, 108 aproximações e 2.016 amostras de curso. A DLL Legacy instalada tem hash iniciado por 23FCABEB.

- [ ] Conferir se os seis modelos aparecem sem mangas. Girar a câmera de lado em cada coleta para conferir o contato da ponta com o braço antes e depois da inserção.

## Ajuste final do encaixe

Removido o marcador visual do ponto. O snap foi aumentado de 7 para 10 mm e apenas centraliza a ponta. O gesto de inserção continua separado. Validate-Startup passou em 758 verificações. Build Legacy e Enhanced sem erros. Test-Assembly passou em 2.016 amostras de curso, 108 aproximações e 36 verificações de alinhamento/inserção. A DLL Legacy instalada corresponde ao SHA-256 08E0F04C.
