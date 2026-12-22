# blood-driver

**Status:** planejada em 22/12/2026. **Prioridade de jogo:** GTA V Legacy, modo história. O código continua na base C#/.NET Framework 4.8 e deve compilar para os pacotes Legacy e Enhanced.

## Objetivo

Transformar a ordem geral “Colher Sangue” da [clinical-working](../concluidas/clinical-working.md) em um procedimento manual em primeira pessoa. O jogador prepara uma seringa, posiciona e insere a agulha e puxa o êmbolo com o mouse. A postura do paciente, a mão do médico e a câmera sustentam o foco na região da dobra do cotovelo.

## Escopo

- Preparar uma sessão somente para um paciente clínico elegível, reservando sua visita durante o procedimento.
- Inspecionar se o paciente está sentado ou deitado. Manter o paciente sentado quando já estiver sentado; se estiver deitado, conduzi-lo por uma transição animada e suave até sentar-se na cama e estender o braço.
- Ajustar e manter o braço do paciente acessível e relativamente estável, com o cotovelo visível durante todas as etapas.
- Posicionar a câmera para o enquadramento inicial e travá-la perto do braço/cotovelo antes do primeiro gesto. Depois de travada, não mover, girar nem alterar perspectiva, distância ou campo de visão até a saída do procedimento.
- Exibir o braço e a mão do médico segurando a seringa. Sincronizar pegada, deslocamento e rotação da mão com o objeto, sem flutuação ou separação perceptível.
- Permitir controle direto de peças tridimensionais por clique e arraste. O clique deve selecionar a peça visível; o deslocamento deve vir do mouse e manter a seringa presa à mão enquanto o jogador a segura.
- Cumprir as quatro etapas abaixo por ações distintas do jogador, sem concluir nenhuma etapa por tempo, animação ou proximidade automática:
  1. Arrastar a tampa para fora da ponta e deixá-la separada da agulha.
  2. Arrastar a agulha destampada até o alvo visível de punção na dobra do cotovelo.
  3. Arrastar a agulha manualmente para dentro do ponto de punção, mantendo o controle do movimento.
  4. Segurar e puxar o êmbolo pela extremidade da seringa. O volume visual de sangue cresce em proporção ao deslocamento do êmbolo.
- Mostrar sangue como geometria tridimensional no interior translúcido da seringa, com progressão visível durante o gesto manual de aspiração.
- Ao concluir a aspiração, registrar uma coleta válida na visita e na ordem clínica “Colher Sangue” existente, respeitando os guardas e a idempotência atuais.
- Tratar posição da mão, alvo do IK, seringa, tampa, êmbolo, sangue e feedback visual como componentes da mesma interação. Pequena suavização pode filtrar o mouse, mas o jogador sempre determina o destino e a progressão.
- Usar `prop_syringe_01` como primeira opção para o corpo da seringa, confirmando escala, materiais e disponibilidade no Legacy. Criar em Blender apenas as peças auxiliares que o prop nativo não consiga mover ou mostrar separadamente; preservar o prop nativo como referência/corpo quando possível.
- Restaurar câmera, controles, foco, IK, tarefas, entidades e reservas ao sair, cancelar, falhar ou descarregar o plugin.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): ordem geral de sangue, paciente elegível e conclusão idempotente do plantão.
- [Hospital Anchors](../concluidas/hospital-anchors.md): identidade, pose e anchor da população clínica, incluindo camas e pacientes sentados.
- [medical-duty](../concluidas/medical-duty.md): estado de serviço e encerramento seguro da sessão se o plantão terminar.
- Runtime ScriptHookVDotNet Enhanced API v3.9+, compilação Legacy e pipeline de `scripts/Build-Plugin.ps1`.
- Catálogo de animações, modelos de ped, objeto `prop_syringe_01` e natives disponíveis na build Legacy suportada. Referências de documentação abaixo não substituem validação ingame.

## Fora do escopo

- Coleta de sangue executada automaticamente por animação, clique único, temporizador ou interação abstrata em menu.
- Procedimentos de outros exames, coleta de outros fluidos, laboratório, entrega de amostra, resultados diagnósticos, tratamento ou evolução de doença.
- Novo sistema de carreira, recompensa, pagamento ou persistência independente da ordem clínica já existente.
- Recriar o interior, as camas ou os anchors do hospital.
- Criar um modelo completo de seringa em Blender antes de verificar o objeto nativo. A criação de peças auxiliares só entra se for necessária para tampa, êmbolo ou conteúdo de sangue realmente independentes.
- Declarar comportamento de IK, animação, câmera ou visibilidade do braço como validado por compilação ou simulador.

## Natives e recursos a avaliar

- `SET_IK_TARGET` (`0xC32779C16FCEECD9`) recebe um alvo para uma parte do IK. A referência da API descreve que o alvo vale por uma atualização e precisa ser reaplicado continuamente. Atualizar o alvo do braço/mão a cada quadro em que o membro acompanha a seringa.
- `SET_PED_CAN_ARM_IK` (`0x6C3B4D6D13B4C841`) e `SET_PED_CAN_TORSO_IK` (`0xF2B7106D37947CE0`) devem ser considerados para habilitar o ajuste do braço e do tronco. Aplicar ao ped apropriado e restaurar os estados no encerramento.
- `TASK_PLAY_ANIM` (`0xEA47FE3719165B94`) deve conduzir a transição do paciente de deitado para sentado e a recuperação da pose; escolher animações existentes depois de inspecionar compatibilidade e transições no Legacy. Não usar `TASK_PLAY_ANIM_ADVANCED` para reposicionar o ped, pois essa variante recebe posição/rotação iniciais.
- Prop base proposto: `prop_syringe_01` (`0xFC4E7715`), catálogo de objeto base do GTA V. Confirmar se a malha permite o resultado visual pretendido; a existência do prop não comprova que tampa e êmbolo sejam componentes articuláveis.
- O projeto já lê cursor e clique em `PlayerPhoneScreen`; avaliar os controles de mouse e os natives de raycast/colisão disponíveis antes de criar um caminho de entrada próprio. A seleção deve atingir as peças tridimensionais reais e não um menu de etapas.

## Comportamento observável e critérios de aceite

1. A ordem clínica só inicia o procedimento perto de paciente válido, disponível e ainda sem coleta nesta visita. A interação reserva exatamente esse paciente até concluir ou cancelar.
2. Antes da montagem da câmera, o runtime identifica a pose atual. Um paciente deitado se senta com transição animada e sem teletransporte; um paciente sentado continua sentado e ajusta naturalmente o braço.
3. Durante o procedimento, o paciente mantém a postura sentada e o braço estendido/estável. O alvo de IK acompanha continuamente o ponto de apoio aprovado quando necessário; a mão não perde o alvo entre quadros.
4. A câmera pode ajustar posição e rotação durante a preparação. Depois do enquadramento próximo ao cotovelo ser travado, coordenada, rotação, perspectiva, distância e FOV permanecem constantes até a saída.
5. O braço e a mão do médico aparecem segurando a seringa durante toda a coleta. A seringa não se desloca ou gira independentemente da pegada apresentada.
6. O cursor seleciona e arrasta diretamente cada componente tridimensional. Movimento do mouse altera a posição/rotação manipulada; soltar o botão encerra o gesto sem avançar etapas não concluídas.
7. A tampa sai somente quando o jogador a arrasta para fora da ponta. A agulha permanece coberta se a ação for interrompida antes da remoção.
8. A seringa só passa ao posicionamento quando a tampa foi removida. O alvo da punção fica visível na região da dobra do cotovelo; o jogador leva a ponta até ele manualmente.
9. A punção só ocorre enquanto o jogador arrasta a agulha para dentro do ponto. Um simples toque, proximidade ou animação não conclui a inserção.
10. O sangue começa a preencher a seringa somente após a punção. Seu volume aumenta e diminui proporcionalmente ao deslocamento manual do êmbolo, dentro da geometria translúcida.
11. Nenhuma etapa é avançada por temporizador. Cada mudança de etapa exige a ação manual definida e não ocorre enquanto o mouse estiver solto ou o objeto estiver fora do alvo/faixa tolerada.
12. A coleta completa marca a visita como coletada e conclui a ordem clínica apenas uma vez. Coleta incompleta, paciente inválido ou salvamento recusado não concede pontos nem muda a ordem para `[1/1]`.
13. Interrupção, morte/remoção do paciente, fim do plantão, troca de perfil, fechamento de menu que cancele a interação, erro de animação/prop e unload encerram a sessão sem deixar controles ou recursos presos. Uma nova tentativa fica disponível quando a visita continua elegível.
14. No encerramento normal, o braço do paciente retorna suavemente à postura anterior quando a postura anterior era deitada; um paciente inicialmente sentado permanece sentado. Não há reposicionamento brusco durante entrada, procedimento ou saída.
15. Build Legacy contém o recurso e o build Enhanced continua compilável a partir das fontes compartilhadas. Compatibilidade visual/IK do Enhanced não é inferida do build Legacy.

## Checklist de implementação

- [ ] Inspecionar contratos atuais de paciente/visita, reserva, `BloodTaken`, ordem clínica, perfil ativo e encerramento de plantão antes de integrar o controlador.
- [ ] Confirmar por catálogo/inspeção que `prop_syringe_01` pode ser solicitado e criado no Legacy suportado.
- [ ] Inspecionar malha, escala e materiais da seringa nativa e registrar quais componentes podem ser movidos separadamente sem Blender.
- [ ] Criar apenas peças auxiliares 3D necessárias para tampa removível, êmbolo móvel e volume interno de sangue; manter dimensões/orientações coordenadas com o prop nativo.
- [ ] Inventariar animações de paciente deitado, transição para sentado, braço estendido, pose de repouso e retorno; registrar nomes e fallback aprovados após validação de jogo.
- [ ] Definir pontos de punção e enquadramento por pose/anchor sem alterar posições permanentes dos anchors do hospital.
- [ ] Implementar uma sessão clínica exclusiva com fases fechadas e transições que só aceitam o gesto manual esperado.
- [ ] Reservar um paciente e liberar a reserva em todo caminho de sucesso, erro, cancelamento e unload.
- [ ] Implementar a detecção de pose inicial antes de montar a câmera.
- [ ] Implementar transição animada deitado→sentado sem coordenadas forçadas, freeze que interrompa a transição ou native de animação avançada que teleporte o ped.
- [ ] Implementar permanência sentada do paciente sentado e ajuste natural do braço para cada família de ped/pose suportada.
- [ ] Habilitar braço/tronco IK quando necessário e reaplicar `SET_IK_TARGET` a cada atualização em que a mão do paciente ou do médico precisa seguir um alvo.
- [ ] Implementar câmera de preparação e congelar todos os parâmetros da câmera após o lock do enquadramento no cotovelo.
- [ ] Implementar input de mouse, captura/liberação de cursor, raycast e teste de acerto sobre as peças 3D reais.
- [ ] Implementar escala de profundidade e limite espacial de arrasto para que posição, rotação e inserção manual sejam precisas sem permitir que a seringa atravesse objetos/alvos inválidos.
- [ ] Implementar representação visível do antebraço/mão do jogador no enquadramento de primeira pessoa e mantê-la coerente com o objeto selecionado.
- [ ] Implementar a pegada sincronizada entre mão e corpo da seringa durante todos os arrastos e rotações.
- [ ] Implementar a tampa como peça independente e remover a cobertura apenas pelo gesto concluído de arrastar.
- [ ] Implementar posicionamento manual da ponta na área de punção, com indicação visual legível da área válida.
- [ ] Implementar inserção incremental da agulha controlada pelo mouse, sem autoavanço e sem deslocamento automático do braço/objeto.
- [ ] Implementar êmbolo independente, direção de arrasto longitudinal e relação determinística entre curso e quantidade de sangue.
- [ ] Renderizar o sangue em volume 3D proporcional dentro da seringa e atualizar a geometria durante o gesto de aspiração.
- [ ] Integrar conclusão com a ordem de sangue e marcação da visita existentes usando a idempotência de `ClinicalRuntime`/`HospitalPopulation`.
- [ ] Manter a ordem e a recompensa pendentes se qualquer fase for cancelada ou a gravação falhar.
- [ ] Restaurar valores anteriores de câmera, controles, visibilidade, animações, estados de IK, props, cursores, foco, reservas e entidades em todos os caminhos de saída.
- [ ] Registrar falhas de streaming/animação/IK/input com contexto no log sem repetir natives inválidas em loop.
- [ ] Documentar controles de mouse, critérios de conclusão, cancelamento e limites de compatibilidade Legacy/Enhanced.

## Validação pelo agente, sem GTA

- [ ] Conferir no contrato que cada critério de aceite tem pelo menos um item de implementação/validação correspondente.
- [ ] Conferir hashes, nomes e assinaturas das natives contra a referência ScriptHookVDotNet usada pelo build.
- [ ] Conferir que o código chama IK continuamente durante o acompanhamento, sem depender de uma única chamada na entrada da fase.
- [ ] Conferir no fluxo de estados que somente ação manual válida move uma etapa adiante e que interrupção do arrasto não simula conclusão.
- [ ] Conferir que nenhum caminho de animação ou atualização chama reposicionamento absoluto do ped durante a transição/postura.
- [ ] Conferir que depois do lock não há atualização de coordenada, rotação ou FOV da câmera até o início da saída.
- [ ] Conferir a correspondência entre movimento do cursor, componente selecionado, pose da mão e transformação da seringa.
- [ ] Conferir que volume de sangue deriva do deslocamento atual do êmbolo e nunca de tempo decorrido.
- [ ] Conferir que somente coleta completa salva `BloodTaken`, conclui `[0/1]→[1/1]` e concede recompensa uma vez.
- [ ] Conferir cancelamento e falha de persistência em cada uma das quatro fases, sem bloquear nova tentativa elegível.
- [ ] Conferir que todos os recursos temporários têm um dono e são liberados em cancelamento, troca de perfil, encerramento de turno e unload.
- [ ] Confirmar referências de todos os assets 3D no pacote Legacy e no build Enhanced, sem incluir a DLL externa do ScriptHookVDotNet.
- [ ] Gerar `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced`; registrar ambos os resultados sem declarar validação ingame.

## Validação ingame, dependente do GTA V do usuário

- [ ] No GTA V Legacy e no Eclipse suportado, iniciar plantão, escolher um paciente clínico sentado e começar a ordem “Colher Sangue”; confirmar que um paciente não clínico/indisponível não inicia sessão.
- [ ] Repetir com paciente inicialmente deitado; observar a transição até sentado e confirmar ausência de salto, teleport ou mudança abrupta de posição.
- [ ] Com paciente inicialmente sentado, confirmar que ele continua sentado e ajusta o braço sem deixar a dobra do cotovelo fora do enquadramento.
- [ ] Aguardar o enquadramento próximo do cotovelo e, com o mouse parado, observar por alguns segundos; confirmar câmera completamente imóvel, sem zoom, rotação, perspectiva ou tremor.
- [ ] Confirmar que braço e mão do médico permanecem visíveis, segurando a seringa, e acompanham giros e deslocamentos em todas as fases.
- [ ] Clicar e arrastar a tampa para fora da ponta; interromper antes de remover e confirmar que a agulha continua coberta e a fase não avança.
- [ ] Arrastar a agulha sem tampa para fora do alvo; confirmar que a punção não começa. Levá-la até a dobra do cotovelo e confirmar feedback de alvo válido.
- [ ] Arrastar a agulha manualmente para dentro do ponto; soltar antes do curso necessário e confirmar que a punção não é concluída automaticamente.
- [ ] Depois de inserida, arrastar o êmbolo e confirmar visualmente o aumento proporcional de sangue 3D dentro do cilindro; soltar e confirmar que o volume para de crescer.
- [ ] Puxar o êmbolo até o curso de coleta definido; confirmar conclusão manual e atualização única para “Colher Sangue [1/1]”.
- [ ] Tentar coletar novamente do mesmo paciente/visita e confirmar ausência de segunda conclusão ou recompensa.
- [ ] Cancelar separadamente antes da remoção da tampa, após remoção, durante posicionamento, durante inserção e durante aspiração; confirmar que cada tentativa incompleta não marca coleta.
- [ ] Interromper por saída da área, encerramento do plantão e reload/unload; confirmar restauração da câmera, controles, IK, mão, props e postura sem objetos órfãos.
- [ ] Após cancelar paciente inicialmente deitado, confirmar retorno animado à postura de repouso; após cancelar paciente inicialmente sentado, confirmar que permanece sentado.
- [ ] Repetir o fluxo funcional no Legacy depois de compilar o pacote. No Enhanced, fazer regressão ingame somente se as fontes/recursos compartilhados também forem instalados; não inferir IK do build.

## Critério de conclusão

Todos os itens de implementação e validação pelo agente precisam estar concluídos, com build Legacy e Enhanced registrados. O recurso só fica plenamente validado depois de o usuário confirmar os cenários ingame Legacy; qualquer observação de IK, pose, visibilidade ou câmera permanece pendente até essa confirmação.

## Evidências

- Build Legacy: pendente de implementação.
- Build Enhanced: pendente de implementação.
- Validação ingame Legacy: pendente de confirmação do usuário.
- Validação ingame Enhanced: não substitui a aceitação Legacy; pendente se a regressão compartilhada for necessária.

## Fontes técnicas consultadas

- [SHVDN `Ped.SetIKTarget`](https://github.com/scripthookvdotnet/scripthookvdotnet/blob/main/source/scripting_v3/GTA/Entities/Peds/Ped.cs): wrapper C# da native e validade do alvo por atualização.
- [Native `TASK_PLAY_ANIM`](https://github.com/citizenfx/natives/blob/master/TASK/TaskPlayAnim.md): assinatura, duração e flags de animação.
- [Native `SET_IK_TARGET`](https://lsmp.gg/docs/natives/ped/set-ik-target), [SET_PED_CAN_ARM_IK](https://lsmp.gg/docs/natives/ped/set-ped-can-arm-ik) e [SET_PED_CAN_TORSO_IK](https://docs.mint-mp.com/api/javascript/natives/ped.html): nomes e assinaturas observáveis dos natives de IK.
- [Registro de `prop_syringe_01`](https://archive.l7y.media/asset/prop_syringe_01): prop do jogo base e metadados do objeto.
