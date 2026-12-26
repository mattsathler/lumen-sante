# clinical-working

**Encerrada por solicitação do usuário em 22/12/2026.** O escopo entregue inclui a carreira de oito níveis, a HUD e uma única ordem geral, “Colher Sangue”, com a interação temporizada existente. As próximas tarefas clínicas foram separadas em milestones próprias; o fluxo especial da coleta também será especificado à parte. Os itens de validação ingame abaixo permanecem sem confirmação.

## Objetivo

Transformar o plantão em um ciclo jogável com carreira de oito níveis e uma única tarefa geral de coleta de sangue, acompanhada na HUD e pontuada no plantão. Plantões concluídos também consolidam XP, remuneração e eventual promoção.

## Escopo

- Definir uma carreira de oito níveis, de Interno a Gestor Clínico, persistida separadamente por médico jogável.
- Associar a cada nível atribuições, remuneração e carga/horário de plantão próprios, respeitando a escala e o estado de serviço publicados pelo sistema de plantões.
- Exibir uma única tarefa geral no quadro: “Colher Sangue [0/1]”. Uma coleta válida conclui a tarefa e mostra “[1/1]” pelo restante do plantão.
- Manter a interação temporizada simples de coleta neste escopo. O fluxo manual posterior foi entregue em [blood-driver](blood-driver.md).
- Apresentar no canto superior direito uma HUD contextual com atribuições atuais, progresso das ordens, pontos do plantão e dados úteis do turno.
- Conceder pontos uma única vez ao concluir cada ordem. Consolidar pontos em XP de carreira no encerramento do plantão e aplicar a bonificação acordada para trabalho em Hora Extra.
- Não criar tarefas de análise, temperatura, transporte, entrega, prontuário, documentação ou tratamento nesta versão do quadro.
- Persistir nível, XP, pontos, ordens, estado de amostras, remuneração e transações de modo idempotente por perfil.

## Parâmetros iniciais

Valores adotados para o piloto, sujeitos a ajuste após jogar.

### Carreira, carga horária e remuneração

| Nível | Cargo proposto | Plantão proposto | Salário base por plantão |
|---:|---|---|---:|
| 1 | Médico Interno | 5 por semana, 8 h; turnos rotativos | GTA$ 400 |
| 2 | Médico Residente | 5 por semana, 8 h; turnos rotativos | GTA$ 650 |
| 3 | Médico Assistente | 5 por semana, 8 h; turnos rotativos | GTA$ 900 |
| 4 | Médico Especialista | 4 por semana, 8 h; prioridade diurna/vespertina | GTA$ 1.250 |
| 5 | Médico Sênior | 4 por semana, 8 h; prioridade diurna/vespertina | GTA$ 1.600 |
| 6 | Chefe de Serviço | 4 por semana, 8 h; prioridade diurna | GTA$ 2.000 |
| 7 | Diretor Clínico | 5 por semana, 6 h; janela diurna | GTA$ 2.500 |
| 8 | Gestor Clínico | 4 por semana, 6 h; janela diurna | GTA$ 3.200 |

Proposta de progressão: avaliar promoção ao concluir cada plantão, subindo no máximo um nível por fechamento. XP acumulado de referência para os níveis 1–8: 0, 500, 1.500, 3.000, 5.000, 8.000, 12.000 e 17.000. O salário é creditado uma vez por plantão regular concluído na carteira do médico. Ordens concluídas em Hora Extra mantêm os mesmos pontos do plantão e concedem 1,5× o XP correspondente; remuneração de Hora Extra proposta em 1,5× o valor-hora do cargo.

### Ordens e diferenças por nível

| Cargo | Tarefa disponível nesta versão |
|---|---|
| Todos os oito níveis | Colher sangue de qualquer paciente próximo que ainda não forneceu sangue naquela visita. |

Proposta de pontuação: uma coleta válida conclui a única ordem e concede a recompensa laboratorial da hierarquia. A coleta não gera entrega, resultado laboratorial, diagnóstico ou tarefa subsequente.

## Dependências

- [medical-duty](../concluidas/medical-duty.md): estado de plantão ativo, escala, horário de início/fim, Hora Extra, perfil ativo e eventos da agenda. O usuário informa que já consegue iniciar o plantão no hospital; esta milestone consome esse ciclo e acrescenta as ordens clínicas.
- [Hospital Anchors](../concluidas/hospital-anchors.md): anchors de pacientes, leitos e circulação para localizar pacientes próximos.
- [LSHP](../concluidas/lshp.md): perfil estável e uniformes existentes; nenhuma edição de uniforme é necessária nesta milestone.
- [Phone Notifications](../concluidas/phone-notifications.md), [phone-agenda](../concluidas/phone-agenda.md) e Maze Bank: feedback de fechamento, integração de turno e crédito de salário pelos serviços já existentes.
- [Time Adjustments](../concluidas/time-adjustments.md): cargas e ordens usam o relógio local do jogo.
- Eclipse Hospital e navegação do runtime escolhidos. O anchor informado para `pharma` é `(-667.928, 333.737, 83.083, 353.42)` (XYZ e heading) e está atualizado na matriz de rotas. A pharmacy não é destino de tarefa no quadro atual.

## Fora do escopo

- Acrescentar os cinco cursos, especializações acadêmicas, passivas ou um sistema geral de níveis diferente desta carreira de oito cargos.
- Implementar cirurgias, tratamentos, medicação, alta, internação prolongada ou o catálogo completo de doenças e exames.
- Entregar decisões diagnósticas verdadeiras ou permitir que um resultado de laboratório declare a doença do paciente.
- Criar coleta de urina/fluídos específicos fora da categoria simples de fluídos, análises de imagem ou exames não laboratoriais.
- Tornar NPCs enfermeiros responsáveis por executar exames no lugar do jogador.
- Reescrever a escala inteira de funcionários ou o início do plantão se os contratos de `medical-duty` já estiverem disponíveis na branch-alvo.
- Transformar cada paciente visual de `HospitalPopulation` em paciente clínico; somente pacientes vinculados a ordens recebem estado clínico.
- Confirmar anchors, poses, objetos de coleta, pharmacy interna ou compatibilidade Enhanced sem validação ingame no runtime-alvo.

## Comportamento observável e critérios de aceite

1. Cada perfil de médico possui nível 1–8, XP acumulado, histórico de promoções e estado de carreira independente. Um médico novo começa no nível e XP aprovados.
2. Cada nível tem cargo, escala semanal, duração/horários e salário base definidos pelos valores aprovados. Eventos exibidos na Agenda correspondem à escala efetiva daquele perfil e não se sobrepõem a si próprios.
3. O fechamento de um plantão regular registra pontos, XP e pagamento uma única vez, mostra um resumo legível e avalia promoção segundo o limite aprovado. Recarga ou repetição de callback não duplica promoção, XP nem crédito.
4. Ordens executadas durante Hora Extra ficam identificadas como tal e aplicam somente a bonificação de XP/remuneração aprovada; as regras de pontos e idempotência continuam iguais às do turno regular.
5. Ao iniciar o plantão, a HUD mostra cargo, fim previsto, pontos e uma única tarefa “Colher Sangue [0/1]”. O título fica centralizado, usa ícone Material e não mostra nome, ID, leito, distância nem paciente-alvo. As barras de pontuação e interação animam preenchimento e esvaziamento.
6. “Colher Sangue” é a única tarefa exibida em todos os oito níveis. Não são geradas tarefas de análise, temperatura, entrega, prontuário, documentação ou tratamento.
7. O jogador pode colher de qualquer paciente próximo que ainda não forneceu sangue naquela visita. A tarefa não seleciona nem identifica um paciente específico.
8. Uma coleta válida muda a tarefa de [0/1] para [1/1], anima a conclusão e não cria outra tarefa durante o plantão.
9. Uma coleta inválida, repetida no mesmo paciente/visita, paciente removido ou falha de persistência não concede pontos; a tarefa permanece disponível quando existir outro paciente elegível.
10. Trocar de perfil, morrer, interromper a interação, sair do interior ou recarregar o plugin não deixa HUD, controles ou animações presos. O estado [0/1] ou [1/1] da tarefa pertence ao perfil e ao plantão atuais.
11. NPCs e pacientes não ocupam dois anchors, não bloqueiam rotas necessárias e não são removidos da população visual ao concluir a tarefa.

## Checklist de implementação

- [x] Inspecionar os contratos reais de `medical-duty`, `HospitalPopulation`, identidade de paciente/anchor, agenda e carteira na branch-alvo antes de definir integrações.
- [x] Aplicar como parâmetros iniciais a tabela dos oito cargos, remuneração, escala semanal/horários, limites de XP, pontos por ordem e bonificação de Hora Extra.
- [x] Modelar carreira, perfil, ordem única de coleta de sangue, pontos do plantão e recibo de pagamento com versões e IDs estáveis.
- [x] Persistir carreira e tarefa única por ID de médico, com substituição segura, backup, validação de versão e recuperação de corrupção.
- [x] Normalizar filas antigas de plantão ativo para a tarefa única de sangue.
- [x] Integrar estado de turno regular/Hora Extra sem duplicar agenda, escala ou eventos de pagamento existentes.
- [x] Implementar progressão avaliada no fechamento do plantão e liquidação idempotente de XP, promoção e salário.
- [x] Abrir cada plantão com uma única tarefa geral “Colher Sangue [0/1]”, sem ordens concorrentes.
- [x] Permitir a coleta em qualquer paciente próximo que ainda não forneceu sangue naquela visita.
- [x] Marcar a tarefa como [1/1], persistir a conclusão no plantão e impedir crédito duplicado.
- [x] Normalizar filas antigas de tarefas para a nova ordem única ao carregar um plantão ativo.
- [x] Manter a tarefa disponível quando o paciente alvo da interação deixa de existir ou já forneceu sangue.
- [x] Implementar HUD no canto superior direito com títulos centralizados, ícones Material, animação de conclusão, barra de interação e barra de pontos animada.
- [x] Integrar pagamentos confirmados à carteira existente, usando identificadores de comando que impeçam créditos duplicados.
- [x] Expor eventos do plantão concluído e do resumo de carreira à Agenda/telefone apenas onde o contrato existente exigir.
- [x] Adicionar telemetria/logs diagnósticos para coleta, conclusão da tarefa, pontos, XP e salário.
- [x] Documentar controles, cargos, tabelas aprovadas, horários, recompensa da coleta e limites do piloto.

## Validação pelo agente, sem GTA

- [x] Validar exatamente oito cargos, ordem hierárquica, valores, jornadas, pagamentos e limites de XP contra a tabela aprovada.
- [x] Verificar avanço e teto no nível 8, fechamento de turno com e sem promoção e isolamento entre dois perfis.
- [x] Verificar que a lista contém somente “Colher Sangue”, a coleta pode ser geral e a recompensa só entra uma vez.
- [x] Verificar que [1/1] permanece após recarga e não aparece tarefa de entrega nem ordem subsequente.
- [x] Verificar que os pontos param de decair quando a única tarefa está concluída.
- [x] Verificar cálculo de XP regular versus Hora Extra e pagamento regular versus adicional com os casos de fronteira de horário.
- [x] Verificar persistência/recovery da tarefa aguardando, tarefa concluída, turno fechado, backup válido, versão futura e corrupção.
- [x] Verificar migração de plantão ativo com fila antiga para a única tarefa de sangue.
- [x] Verificar que a tarefa usa paciente/anchor válido sem disputar ou liberar indevidamente as reservas da população ambiente.
- [x] Verificar que a HUD cria, atualiza, pausa, oculta e limpa suas referências em todos os caminhos de encerramento.
- [x] Verificar que eventos de carreira e pagamentos se integram aos contratos de agenda e carteira sem efeitos duplicados.
- [x] Executar build Release Enhanced e regressões sem GTA aplicáveis depois da implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Iniciar um plantão regular pela entrada disponível no hospital e confirmar cargo, horário e HUD no canto superior direito.
- [ ] Confirmar que o quadro mostra somente “Colher Sangue [0/1]” e que o título fica centralizado.
- [ ] Colher sangue de qualquer paciente elegível e conferir animação de conclusão, “[1/1]” e ausência de outra ordem.
- [ ] Tentar colher novamente do mesmo paciente na mesma visita e confirmar que não concede outra recompensa.
- [ ] Verificar que a HUD atualiza cada etapa sem encobrir controles do jogo, celular ou cenas importantes, e some ao encerrar o plantão.
- [ ] Completar plantões consecutivos até uma promoção e confirmar novo cargo, escala, remuneração e ordens correspondentes.
- [ ] Executar ordens em Hora Extra e conferir separadamente pontos, XP adicional, pagamento e resumo do plantão.
- [ ] Recarregar com a tarefa pendente e concluída; confirmar que o estado correto permanece no perfil ativo.
- [ ] Verificar pacientes e outros NPCs nos anchors enquanto a coleta é aceita e concluída.
- [ ] Repetir no runtime e mapa suportados. A prova de rota no Legacy não confirma a interação no Enhanced.

## Critério de conclusão

A milestone foi encerrada por solicitação expressa do usuário após a implementação da carreira, da HUD e da tarefa única de coleta. Build e regressões locais passaram. Os cenários do GTA V permanecem abertos e não são declarados validados; a coleta especial e as demais tarefas hospitalares foram separadas em milestones planejadas.

## Operação e evidências

### Fluxo do quadro

- [ ] Conferir os cantos retos e os ícones do plantão conforme a revisão de [blood-driver](blood-driver.md).
- [ ] Iniciar o plantão e conferir apenas “Colher Sangue [0/1]”, centralizado e sem texto de paciente ou distância.
- [ ] Concluir uma coleta elegível e conferir a animação, “[1/1]” persistente e nenhuma tarefa nova.
- [ ] Tentar repetir a coleta no mesmo paciente durante a visita e conferir que não recebe pontos outra vez.

### Painel de tarefas

O relógio mostra horas, minutos e segundos até o fim do turno regular. Em Hora Extra aparece apenas o nome da modalidade. A barra roxa representa os pontos do plantão e anima aumentos e quedas. A escala inicial é de 300 pontos e acompanha o maior total atingido acima desse valor. A única linha mostra [0/1] e sua barra de ação acompanha o tempo segurando E. Após a coleta, a animação preenche a barra e a linha permanece em [1/1] até o fim do plantão. O ícone vem de Assets/material-icons.

Uma tarefa pendente reinicia a tolerância de 15 minutos do jogo. A cada 5 minutos completos além da tolerância, a tarefa pendente desconta 5 pontos até zero. O primeiro desconto ocorre aos 20 minutos. Depois da coleta concluída não há desconto por inatividade. O saldo final determina o XP. A remuneração continua proporcional ao tempo.

- [ ] No GTA, conferir relógio regressivo no turno regular e ausência de relógio em Hora Extra.
- [ ] Verificar a animação das barras de tarefa e de pontos quando avançam e quando a pontuação diminui.
- [ ] Com a tarefa pendente, aguardar 20 minutos no relógio do jogo e observar a queda de 20 para 15 pontos.

### Controles

Com o jogo fechado, copie LumenSante.dll e LumenSante/assets de artifacts/Enhanced para scripts da mesma edição. Use o Eclipse instalado. No armário do terceiro andar, pressione E. A HUD abre com somente “Colher Sangue [0/1]”. Aproxime-se de qualquer paciente próximo que ainda não forneceu sangue naquela visita e segure E por 1,5 s. A interação continua temporizada com amostra virtual até o usuário especificar o novo sistema. Não há objeto físico ou animação invasiva.

O anchor da pharmacy foi atualizado para (-667.928, 333.737, 83.083), heading 353.42°. Ele não participa do quadro atual de tarefa única. O histórico clínico conserva os resultados existentes; a tarefa de coleta ainda não cria resultado laboratorial. O startup.log registra ações e pagamentos.

Se o paciente sair durante a interação, a tarefa fica em [0/1] e o jogador pode tentar com outro paciente elegível. Sair pelo armário ou F6 encerra o plantão. A transição de extra para regular fecha a pontuação anterior. O pagamento é proporcional aos minutos registrados, com arredondamento para dólar inteiro. Cada ponto rende 1 XP ao fechar, ou 1,5 na extra com descarte da fração no total. A promoção exige XP suficiente e trabalho no turno, limitada a um nível por fechamento. A nova jornada entra na próxima semana. Turnos usam 06h, 14h e 22h nos níveis iniciais, 14h ou 06h nos níveis 4 e 5 e preferência pelas 06h nos demais.

- scripts/Build-Plugin.ps1 -Edition Enhanced gerou artifacts/Enhanced/LumenSante.dll sem erros; o ProjectData do editor emitiu um aviso de permissão de cache. A edição Legacy gerou artifacts/Legacy/LumenSante.dll sem avisos.
- scripts/Validate-Startup.ps1 aprovou 748 verificações, incluindo tarefa única, conclusão persistida, crédito idempotente, ausência de ordens subsequentes e normalização da fila antiga.
- Encerramento documental a pedido do usuário em 22/12/2026; nenhum teste ingame foi marcado como confirmado nesta revisão.
- Inspeção de HospitalPopulation, DutyRuntime e ClinicalRuntime confirmou a reserva de um único ator existente, liberação no encerramento e desenho por quadro condicionado à sessão e aos menus. O posicionamento, a circulação e os controles continuam no checklist ingame.


