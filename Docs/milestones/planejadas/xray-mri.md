# xray-mri

**Status:** planejada. Fluxo físico e integração com o quadro seguem a decisão de “Colher Sangue”; os resultados não produzem achados clínicos.

## Objetivo

Implementar os exames de Raio X e MRI nas respectivas salas do Eclipse Hospital. O jogador encaminha um paciente, conduz o NPC até uma das salas, posiciona-o na mesa e inicia o exame no computador da sala.

## Escopo

- Disponibilizar **Encaminhar paciente** ao lado de um paciente clínico elegível.
- Fazer o paciente levantar da pose atual e seguir o médico usando a navegação do hospital, sem teleporte.
- Ao chegar com o paciente a uma sala de Raio X ou MRI, mostrar automaticamente **Deitar paciente**.
- Posicionar e deitar o paciente na mesa da sala escolhida; preservar a associação com a visita clínica durante o procedimento.
- Disponibilizar **Iniciar exame** ao interagir com o computador correspondente, depois que o paciente estiver deitado.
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
3. **Repetição e persistência:** a conclusão é registrada idempotentemente por tipo de exame e visita e sobrevive às recargas conforme a persistência clínica existente. Um tipo não dá progresso/pontos duplicados na mesma visita; repetição justificada fica para uma regra clínica futura.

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
5. Com o paciente deitado, o jogador pode ir ao computador da mesma sala; **Iniciar exame** aparece apenas dentro do alcance do console e inicia o tipo de exame daquela sala.
6. O Raio X executa uma sequência visual de posicionamento e varredura. O MRI executa uma sequência em que a mesa com o paciente avança para dentro do aparelho e retorna. Os movimentos respeitam folga e direção dos equipamentos e não deslocam o paciente em relação à mesa.
7. Se um prop, animação ou modelo de movimento falhar, o fluxo não deixa o jogador ou paciente preso: o exame usa o fallback visual aprovado ou cancela e restaura a cena com mensagem e log claros.
8. O jogador consegue cancelar o encaminhamento enquanto o paciente segue; isso para a sessão e devolve o paciente ao controlador da população sem removê-lo.
9. Só uma sessão pode controlar o paciente por vez. Interrupção, morte/remoção do paciente, perda da rota, afastamento, cancelamento, falha do console, fim do plantão, troca de perfil e unload liberam a reserva e restauram o controle normal da população.
10. Durante o plantão, o quadro mostra **Raio X [0/1]** e **MRI [0/1]** como ordens independentes, além da ordem de sangue existente.
11. Ao concluir Raio X, apenas a ordem de Raio X avança; ao concluir MRI, apenas a ordem de MRI avança. Cada uma concede a mesma pontuação de “Colher Sangue” uma única vez e persiste ligada ao tipo e visita.
12. Falha antes da conclusão ou falha ao salvar não avança o quadro nem concede pontos; uma tentativa válida continua disponível se a visita ainda permitir o exame.
13. Os dois fluxos e seus recursos visuais estão presentes no pacote; os builds Enhanced e Legacy compilam. O resultado de build não conta como validação de animação, colisão ou movimento no Enhanced.

## Estudo dos equipamentos e estratégia de movimento

O runtime já usa `World.CreatePropNoOffset` para uma peça de seringa, e o GTA oferece tarefa de ped para seguir outra entidade. Isso torna viável prototipar o acompanhamento do paciente e mover props que sejam entidades controláveis. A documentação de criação de props e o native `TASK_FOLLOW_TO_OFFSET_OF_ENTITY` servem como referências de API; não comprovam que os objetos específicos do Eclipse sejam móveis nem que a navegação funcione no Enhanced.

- **Raio X:** primeiro identificar se a coluna/cabeçote ou o braço de varredura do mapa é uma entidade independente. Se for geometria estática do YMAP, não tentar mover a peça estática diretamente. Preferir um conjunto de props dinâmicos separados, alinhado ao aparelho, animando o cabeçote sobre o paciente enquanto a mesa fica fixa.
- **MRI:** preferir uma plataforma própria que desliza no eixo do túnel. Durante o movimento, aplicar a mesma transformação incremental ao paciente deitado para mantê-lo alinhado à plataforma. Não mover o corpo do aparelho, a mesa estática do mapa ou o paciente separadamente.
- **Distribuição dos modelos:** primeiro usar um modelo nativo se houver peça adequada. Se precisar de geometria própria, incluí-la e registrá-la pelo DLC/OIV do Eclipse; a pasta genérica de imagens do plugin não registra um modelo de GTA. O pacote atual do plugin e o pipeline do Eclipse são separados.
- **Fallback:** se não houver modelo nativo adequado ou o alinhamento/collision não puder ser garantido, manter o equipamento do mapa fixo e usar uma curta sequência visual no console e na mesa. O jogador ainda deve conseguir terminar ou cancelar sem bloquear a sessão.
- Antes de escolher modelos/transformações, registrar modelo, coordenadas, heading, eixo de movimento, limites, colisão e distância a paredes para cada sala. Testar no Enhanced instalado; o simulador não estabelece comportamento dos natives.

## Checklist de implementação

- [ ] Adicionar duas ordens independentes ao quadro de plantão, uma de Raio X e outra de MRI, usando a pontuação aprovada para “Colher Sangue”.
- [ ] Inspecionar a geometria/modelos das duas salas e registrar anchors de aproximação, posicionamento do paciente, mesa, console e limites de movimento.
- [ ] Confirmar navegação viável entre pacientes elegíveis e salas, inclusive aproximação a partir de outro andar; não usar teleporte como fallback.
- [ ] Definir estados explícitos da sessão: paciente selecionado, seguindo, aguardando para deitar, posicionado, aguardando console, examinando, concluído e cancelado.
- [ ] Reservar o paciente desde o encaminhamento até a conclusão ou cancelamento e impedir que `HospitalPopulation` sobrescreva a tarefa durante a sessão.
- [ ] Implementar levantamento do paciente a partir das poses sentada e deitada, com retorno seguro se a transição ou a rota falhar.
- [ ] Adicionar a ação **Encaminhar paciente** ao menu/contexto do paciente clínico elegível.
- [ ] Adicionar anchors separados para o paciente e o computador em cada sala de imagem.
- [ ] Mostrar **Deitar paciente** somente quando paciente e jogador chegarem juntos à área configurada.
- [ ] Implementar alinhamento, animação de deitar e restauração do paciente na mesa de Raio X e na mesa de MRI.
- [ ] Adicionar **Iniciar exame** em cada console e validar a sala, a reserva e o estado da sessão no runtime.
- [ ] Avaliar props nativos e peças do mapa; registrar por sala se as partes existentes são entidades controláveis ou geometria estática.
- [ ] Se um modelo próprio for necessário, integrá-lo ao DLC/OIV Eclipse e confirmar que o build do mapa o inclui; não tratá-lo como arquivo comum de `LumenSante/assets`.
- [ ] Implementar movimento do cabeçote/gantry de Raio X ou o fallback visual documentado.
- [ ] Implementar avanço e retorno da mesa de MRI com o paciente acompanhado pela mesma transformação, ou o fallback visual documentado.
- [ ] Sincronizar a sequência, os tempos, os limites espaciais e as transições de props com estados canceláveis e recursos carregados sob demanda.
- [ ] Integrar conclusão, repetição, persistência e pontuação por tipo de exame e visita; só conceder progresso depois de salvar com sucesso.
- [ ] Liberar NPC, reserva, console, props, modelos, controles, foco e tarefas em todo caminho de saída.
- [ ] Registrar falhas de rota, streaming, animação, alinhamento, interação e persistência em `startup.log`.
- [ ] Atualizar documentação de operação e registrar evidências sem declarar validação ingame antes do aceite do usuário.

## Validação pelo agente, sem GTA

- [ ] Verificar que cada estado e transição tem guardas para paciente ausente, inválido, morto, ocupado e sessão concorrente.
- [ ] Verificar que as duas salas usam somente os próprios anchors, consoles e configurações de movimento.
- [ ] Verificar que toda saída libera reserva e entidades e restaura tarefas/controles sem concluir sessão incompleta.
- [ ] Verificar que o paciente acompanha a mesma transformação da mesa no MRI e que nenhum estado de sessão permite mover o paciente fora da área de segurança.
- [ ] Verificar que Raio X e MRI concluem somente suas próprias ordens e recebem a pontuação de sangue uma vez.
- [ ] Verificar persistência por tipo/visita, recarga do plugin, troca de perfil e falha de gravação sem crédito parcial ou duplicado.
- [ ] Verificar que exame concluído não cria achado, pista diagnóstica, diagnóstico ou doença.
- [ ] Verificar os modelos/arquivos novos nos pacotes Legacy e Enhanced e a ausência da DLL de referência ScriptHookVDotNet no pacote.
- [ ] Executar build Enhanced e Legacy e as regressões sem GTA aplicáveis após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] No GTA V Enhanced com o Eclipse suportado, iniciar um plantão e, ao lado de um paciente elegível, selecionar **Encaminhar paciente**; conferir que só esse paciente acompanha o jogador.
- [ ] Conferir que o quadro mostra **Raio X [0/1]** e **MRI [0/1]**, além da tarefa de sangue, e que nenhuma ordem altera o progresso das outras.
- [ ] Durante o acompanhamento, cancelar antes da chegada e conferir que o paciente retoma o fluxo normal sem NPC duplicado ou reserva presa.
- [ ] Conduzir o paciente até a sala de Raio X; conferir que ele segue a rota sem teleporte e que **Deitar paciente** aparece somente com ambos no local.
- [ ] Deitar o paciente e ir ao computador de Raio X; conferir que **Iniciar exame** aparece no alcance correto e não aparece no computador da outra sala.
- [ ] Iniciar o Raio X e conferir o movimento do cabeçote/gantry, alinhamento com o corpo, colisão e retorno à posição inicial.
- [ ] Repetir o encaminhamento até a sala de MRI; deitar o paciente, iniciar pelo computador e conferir entrada e saída da mesa sem separação entre corpo e plataforma.
- [ ] Conferir animações em pacientes sentados e deitados antes do encaminhamento e na mesa dos exames.
- [ ] Testar rota a partir do mesmo andar e de outro andar; confirmar que falha de navegação cancela com segurança e não teleporta o paciente.
- [ ] Cancelar antes de deitar, depois de deitar, durante a sequência do equipamento e ao afastar-se; conferir restauração de paciente, equipamento e controles.
- [ ] Remover ou interromper o paciente durante uma sessão; conferir liberação da reserva e ausência de NPC, prop ou equipamento preso.
- [ ] Concluir cada exame e conferir ordem correspondente, a mesma pontuação de “Colher Sangue” e nenhum achado clínico novo.
- [ ] Repetir o mesmo tipo no mesmo paciente/visita e conferir que não há pontos ou progresso duplicados; recarregar e confirmar que a conclusão persiste.
- [ ] Encerrar plantão e descarregar/recarregar o plugin com a sessão em cada fase; conferir limpeza e persistência das ordens concluídas.
- [ ] Repetir no Legacy se a distribuição compartilhada continuar suportada; não usar resultado Legacy para afirmar compatibilidade visual no Enhanced.

## Critério de conclusão

Os fluxos completos de Raio X e MRI, a integração clínica aprovada, as falhas e a limpeza precisam de evidência local. Movimento, alinhamento, navegação, animação e colisão só ficam validados após confirmação no GTA V Enhanced do usuário. A milestone não será marcada como totalmente validada antes dessa confirmação.

## Evidências

Milestone planejada, ainda sem implementação. Registrar o resultado do estudo de modelos e movimento por sala, comandos e resultados dos builds/regressões, arquivos incluídos no pacote e as confirmações ingame do usuário.

## Referências técnicas consultadas

- [SHVDN: criação de props e entidades](https://github.com/scripthookvdotnet/scripthookvdotnet/wiki/How-Tos/dea0c9dad3c491aa32f3a0698a8fdd0bbfe4fb0d)
- [Native reference: TASK_FOLLOW_TO_OFFSET_OF_ENTITY](https://runtime.fivem.net/doc/natives/?_0x38BAAA5DD4C9D19F=)
