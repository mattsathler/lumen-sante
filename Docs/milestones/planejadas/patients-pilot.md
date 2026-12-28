# patients-pilot

**Status:** planejada; fluxo, chamada, limite global, persistência em reload do plugin, idioma dos nomes e encerramento da visita definidos pelo usuário em 27/12/2026.

## Objetivo

Iniciar o rework dos pacientes com uma visita hospitalar identificável e controlada pelo plugin. O piloto acompanha o paciente desde a entrada, passando pelo atendimento na recepção, até a espera sentada na **Clínica** — nome adotado para a sala de emergência no primeiro andar — aguardando ser chamado por um médico.

## Escopo confirmado

- Receber pacientes no hospital e encaminhá-los à recepção.
- Mantê-los conversando com uma recepcionista antes de seguirem para a Clínica.
- Encaminhá-los à Clínica e acomodá-los sentados, aguardando o médico.
- O médico jogador chama um paciente ao interagir com ele na Clínica. O paciente acompanha o médico até um anchor de atendimento controlado pelo plugin.
- O médico encerra a visita por uma ação explícita **End visit**. O paciente segue até a porta principal e a visita só é liberada quando ele sai do hospital.
- Atribuir nome e sobrenome à visita e manter essa identidade até o paciente sair do hospital.
- Usar nomes e sobrenomes em inglês. O limite Patient Limit do LSHP conta todas as visitas ativas, desde a entrada até a saída.
- Salvar ID e nome da visita para sobreviver a reload do plugin enquanto o paciente estiver no hospital.
- Controlar pelo plugin a ocupação clínica: anchors de macas, camas/leitos e cadeiras de médicos não recebem pedestres aleatórios. Cada ocupação deve ter um papel ou uma visita válida sob controle do plugin.
- Substituir, nas HUDs e menus referentes a um paciente específico, o texto genérico “Paciente”/“Patient” pelo nome completo. O cabeçalho LemonUI atualmente chamado “Exams” deve mostrar o nome do paciente ativo.
- Aplicar a mesma regra a prompts e notificações contextuais, por exemplo “Maria Silva is following you”. Uma tarefa geral sem paciente-alvo não deve inventar um nome.
- Preservar o mesmo paciente/visita ao mover o ator entre anchors e ao abrir interfaces clínicas.

## Dependências

- [Hospital Anchors](../concluidas/hospital-anchors.md): catálogo existente e limpeza/reserva de cenas.
- [LSHP](../concluidas/lshp.md): configuração atual do limite de pacientes.
- [clinical-working](../concluidas/clinical-working.md) e [blood-driver](../concluidas/blood-driver.md): carreira, interações e coleta que já consomem pacientes.
- [xray-mri](../em-andamento/xray-mri.md): manter encaminhamentos associados à mesma visita durante a integração.
- Interior do Eclipse Hospital usado pelo catálogo atual. A compatibilidade de mapa deve ser validada no jogo; o build do plugin não comprova natives, navmesh ou posicionamento.

## Situação atual no repositório

- `HospitalPopulation.Actor` já tem um ID de visita, mas ele é gerado em memória, não tem nome associado e se perde quando o ator é liberado.
- As fases atuais são carregamento, chegada, ocupação e saída. O lugar é escolhido aleatoriamente entre anchors do papel; a permanência atual dura de 65 a 155 segundos e termina com saída pela porta.
- `Eclipse.tsv` separa a recepção (`Reception`), uma zona de espera (`Waiting`), consultórios, camas e outros setores, mas não declara uma zona `Clinic`. O inventário precisa mapear a sala de emergência do primeiro andar a anchors explícitos antes de reutilizar a zona `Waiting`.
- `ClinicalRuntime` seleciona o paciente elegível mais próximo. O encaminhamento de imagem já tem acompanhamento, cancelamento e retorno ao controlador hospitalar; esse ciclo é referência técnica para manter o ator associado à visita.

## Regras do piloto

- Cada visita ativa conserva seu ID e nome completo nos estados de recepção, Clínica, acompanhamento médico e anchor de atendimento.
- O limite LSHP é um teto global de visitas ativas, incluindo pacientes em trânsito e em atendimento. Quando o teto ou a vaga inicial estiver indisponível, o plugin adia a próxima admissão e não cria um paciente sem visita/anchor reservado.
- Sem cadeira livre na Clínica, pacientes que já passaram pela recepção aguardam no anchor de espera de origem; são chamados para a próxima cadeira disponível por ordem de chegada. Sem recepcionista, aguardam na fila da recepção até existir posto disponível.
- O chamamento precisa reservar um anchor de atendimento compatível antes de retirar o paciente da cadeira da Clínica. O paciente segue o médico por navmesh; a visita e o nome continuam associados ao mesmo ator.
- Se não houver anchor de atendimento compatível, a opção de chamada fica indisponível e o paciente continua aguardando na Clínica.
- **End visit** encerra a visita no sistema do piloto sem inferir cura, diagnóstico ou alta clínica. A visita segue contando no limite LSHP durante a caminhada e termina ao cruzar a saída principal.
- A persistência de reload é da sessão ativa no hospital. Preservar visitas após fechar e reabrir o jogo ainda não faz parte do requisito confirmado.
- Os nomes vêm de listas locais em inglês. Para o piloto, nomes completos não se repetem entre visitas ativas; depois que a visita termina, o nome pode voltar ao catálogo.
- Uma visita ativa não termina por tempo aleatório, troca de perfil ou fim do plantão. Só **End visit** inicia a saída; o registro persistido e a contagem LSHP permanecem até a travessia da porta.

## Fora do escopo

- Criar regras de diagnóstico, novas doenças, sintomas, resultados laboratoriais, tratamentos, alta ou internação prolongada.
- Reescrever as tarefas de sangue, Raio X ou MRI além da integração necessária para preservar identidade e reserva da visita.
- Definir a duração clínica ou o desfecho médico de cada atendimento.
- Alterar o funcionamento dos acompanhantes e dos anchors sem função clínica.

O inventário atual do código não encontrou um catálogo de doenças: há estado de visita e achados simples, mas não um modelo de doença. Este piloto estabelece a identidade da visita à qual um futuro modelo clínico poderá se vincular; não declara doenças ou diagnósticos.

## Comportamento observável e critérios de aceite

1. Cada paciente atendido pelo piloto entra no hospital, ocupa uma vaga válida da recepção, fica em uma cena de conversa com uma recepcionista e depois caminha até um assento válido na Clínica.
2. Na Clínica, o paciente permanece sentado até o médico jogador interagir e chamá-lo; ele não retorna sozinho à população ambiental enquanto a visita continua ativa.
3. Ao ser chamado, o paciente segue o médico por navmesh e chega a um anchor de atendimento reservado e compatível. Falha de rota mantém o ID/nome e devolve o paciente a uma espera segura.
4. **End visit** encaminha o paciente à porta principal. A identidade e a vaga LSHP são mantidas durante a saída; ao cruzar a porta, o plugin libera o anchor e entrega o ped ao GTA, encerrando o registro da visita.
5. A visita tem nome e sobrenome atribuídos uma vez. O nome completo permanece igual durante recepção, Clínica, chamada, atendimento, reload do plugin e saída do paciente.
6. O Patient Limit do LSHP nunca é excedido. Sem vaga de admissão, recepção ou Clínica, a chegada é adiada ou o paciente espera no anchor atual; a fila da Clínica chama pela ordem de chegada.
7. Macas, camas/leitos e cadeiras de médicos só são reservados e liberados pelo plugin para um ocupante compatível com o papel da posição; visitantes ou população ambiente não tomam esses anchors.
8. Uma ação clínica identifica a visita correta mesmo após a movimentação do paciente, sem trocar seu nome ou associar a ação a outro paciente.
9. HUDs, menus, prompts e notificações que apontam para uma visita mostram o nome completo no lugar de “Paciente”/“Patient”; o cabeçalho do submenu de exames usa esse nome no lugar de “Exams”. Tarefas gerais sem paciente-alvo não inventam um nome.
10. Falha de spawn, falta de recepcionista, anchor ocupado, navegação indisponível, paciente removido ou falha de interação não deixa reserva presa, duplica paciente ou associa nome/visita a outro ator. O fallback mantém uma situação recuperável e registra diagnóstico.
11. Reload do plugin em qualquer fase não encerra nem duplica uma visita ativa; o paciente recupera o mesmo ID e nome, e retoma da fase/anchor persistidos.
12. Trocar o médico ativo, encerrar um plantão ou sair da área carregada não encerra visita clínica; estado e identidade continuam recuperáveis até **End visit**.

## Checklist de implementação

- [ ] Identificar no interior os anchors da recepção, do balcão e da Clínica (sala de emergência no primeiro andar), confirmando papel, capacidade, aproximação e saída.
- [ ] Implementar a chamada do médico a partir da interação com um paciente sentado na Clínica.
- [ ] Reservar um anchor de atendimento compatível antes de liberar o paciente da cadeira da Clínica.
- [ ] Desabilitar a chamada enquanto nenhum anchor de atendimento compatível estiver livre.
- [ ] Fazer o paciente acompanhar o médico até o anchor reservado, validar navegação e cancelar/retornar com segurança se a rota falhar.
- [ ] Aplicar Patient Limit do LSHP ao total de visitas ativas em todas as fases e adiar admissões quando não houver capacidade.
- [ ] Manter pacientes sem vaga na Clínica em anchors de espera seguros e encaminhá-los por ordem de chegada quando uma vaga liberar.
- [ ] Implementar a ação **End visit** no contexto do paciente chamado.
- [ ] Encaminhar o paciente encerrado até a porta principal e remover a visita/reserva somente quando ele cruzar a saída.
- [ ] Criar listas locais de nomes e sobrenomes em inglês, sem duplicar nomes completos entre visitas ativas.
- [ ] Separar a população de pacientes com visita ativa das cenas ambientais e impedir ocupação aleatória dos anchors clínicos de maca, cama/leito e cadeira de médico.
- [ ] Implementar fases de visita para chegada, recepção/conversa, deslocamento, espera na Clínica, acompanhamento do médico, atendimento e saída.
- [ ] Reservar e liberar de forma exclusiva os anchors e os postos de recepcionista usados por cada visita.
- [ ] Persistir ID, nome completo, fase e anchor atual da visita para recuperar o mesmo paciente ao recarregar o plugin.
- [ ] Validar recuperação de registros sem ped correspondente, ped sem registro, arquivos inválidos e dados de versão futura sem associar nomes incorretamente.
- [ ] Persistir e recuperar corretamente as fases de acompanhamento, atendimento e saída, sem repetir a ação **End visit** ou criar outra visita.
- [ ] Gerar e guardar nome e sobrenome uma vez por visita, mantendo-os durante cada transição e interação clínica.
- [ ] Vincular as interações clínicas atuais e o fluxo xray-mri ao mesmo ID de visita, sem selecionar peds que não representem pacientes ativos.
- [ ] Atualizar cabeçalhos, descrições, prompts e notificações contextuais ligados à visita para apresentar o nome completo, incluindo a descrição de acompanhamento e o cabeçalho LemonUI de exames.
- [ ] Tratar indisponibilidade de modelo, recepcionista, anchor, navmesh ou entidade sem duplicar pacientes ou reter reservas inválidas.
- [ ] Limpar tarefas, controles e reservas temporárias ao terminar/cancelar interações, sem encerrar a visita nem remover seu nome ou ID.
- [ ] Encerrar somente as sessões/interações temporárias ao trocar de médico ou finalizar o turno; manter visitas ativas e suas identidades até **End visit**.
- [ ] No unload do plugin, gravar estado antes de liberar controles/recursos temporários e preparar reanexação das visitas sem disparar saída.
- [ ] Documentar as decisões pendentes resolvidas, o ciclo implementado e os limites de compatibilidade do interior.

## Validação pelo agente, sem GTA

- [ ] Validar que cada transição de visita conserva ID, nome e sobrenome e que uma visita não assume o estado de outra.
- [ ] Validar reservas exclusivas para recepção, Clínica, macas, camas/leitos e cadeiras de médico.
- [ ] Verificar fila cheia, falta de anchor/recepcionista, falha de navegação, ped removido, cancelamento e descarregamento.
- [ ] Verificar que Patient Limit inclui todos os pacientes admitidos e que o plugin adia nova admissão sem criar visita acima do teto.
- [ ] Verificar FIFO para a espera da Clínica, falta de recepcionista e a chamada indisponível sem anchor de atendimento.
- [ ] Verificar gravação e recuperação após reload do plugin, preservando ID, nome, fase e anchor atual da visita.
- [ ] Verificar que reload, troca de perfil, fim de turno e saída da área não disparam **End visit** nem reduzem a contagem LSHP.
- [ ] Verificar reconciliação de visitas/atores órfãos, arquivo corrompido ou futuro sem apagar dados válidos nem criar identidades duplicadas.
- [ ] Inspecionar todos os textos contextuais de paciente e confirmar nome completo no cabeçalho LemonUI de exames.
- [ ] Verificar integração com coleta, encaminhamento para Raio X/MRI e liberação de visitas sem regressões de ID ou reserva.
- [ ] Executar `scripts/Build-Plugin.ps1` e `scripts/Validate-Startup.ps1`; registrar comandos e resultados.
- [ ] Não inferir animação, pathfinding, alcance de cenário ou comportamento de natives no Enhanced a partir de inspeção ou simulador.

## Validação ingame, dependente do GTA do usuário

- [ ] Com o hospital carregado e sem paciente já em atendimento, observar um paciente novo entrar, ir à recepção, conversar com uma recepcionista e seguir até um assento da Clínica.
- [ ] Conferir que o paciente fica sentado e identificável na Clínica até uma ação explícita de chamada do médico.
- [ ] Interagir com um paciente na Clínica para chamá-lo; conferir que ele acompanha o médico e chega a um anchor de atendimento reservado.
- [ ] Anotar o nome completo antes e depois de cada transição; confirmar que ele não muda ao abrir o menu clínico nem ao encaminhar o paciente.
- [ ] Conferir que peds aleatórios não ocupam maca, camas/leitos ou cadeiras de médicos e que uma visita controlada consegue reservar e liberar as posições aplicáveis.
- [ ] Repetir com recepção/Clínica cheias ou uma rota indisponível; confirmar fallback visível, ausência de duplicata e recuperação das reservas.
- [ ] Com a Clínica cheia, confirmar que ninguém ocupa anchor indevido e que a próxima visita pela ordem de chegada avança quando um assento libera.
- [ ] Recarregar o plugin com pacientes na recepção, na Clínica e em acompanhamento; confirmar que cada visita retoma com o mesmo nome e ID.
- [ ] Usar **End visit** e acompanhar o paciente até a saída; confirmar que a visita deixa de contar no limite e que seu anchor é liberado ao cruzar a porta.
- [ ] Executar uma interação clínica existente e, se disponível no build testado, Raio X/MRI; confirmar que nome, visita e ator continuam associados.
- [ ] Recarregar durante a saída; confirmar que o paciente continua indo até a porta e que a visita só é removida ao cruzar o limiar.
- [ ] Registrar edição/build do GTA, versão do interior e resultado. Não marcar esta validação sem confirmação do usuário.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA têm evidência, o build e as regressões passam, e cada critério de aceite tem cobertura. A milestone só fecha após confirmação dos fluxos, das cenas, da ocupação exclusiva, das interações e da limpeza no GTA do usuário. Questões pendentes que alterem o comportamento do piloto precisam ser resolvidas e registradas antes de declarar escopo completo.

## Evidências

Milestone planejada, ainda sem implementação. Evidências de build, regressões e validação ingame serão registradas durante a execução.
