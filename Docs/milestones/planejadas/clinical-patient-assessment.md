# clinical-patient-assessment

**Status:** planejada. Implementa uma ordem clínica específica sem incluir as demais tarefas hospitalares.

**Escopo incorporado:** esta proposta foi reunida em [player-diagnostic](../em-andamento/player-diagnostic.md). A página permanece como histórico e não define uma milestone futura independente.

## Objetivo

Adicionar ao plantão a tarefa geral “Analisar Paciente no Leito”, usando a carreira, pontuação, persistência e HUD de clinical-working.

## Escopo

- Registrar uma tarefa geral de análise que possa ser atendida em um leito elegível, sem ID ou distância de paciente na HUD. Quando a interação identifica uma visita, mostrar o nome completo do paciente.
- Validar paciente e leito no momento da interação e impedir análise repetida na mesma visita.
- Concluir a unidade da tarefa e pontuar uma única vez quando a interação válida terminar.
- Definir com o usuário quais observações a análise registra. Não presumir diagnóstico, doença ou resultado clínico nesta milestone.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): carreira, plantão, quadro, HUD, pontuação e persistência.
- [medical-duty](../concluidas/medical-duty.md): ciclo de plantão do jogador.
- [Hospital Anchors](../concluidas/hospital-anchors.md): pacientes, leitos e aproximação.

## Fora do escopo

- Medir temperatura, colher ou entregar amostras, editar prontuário, entregar documentos ou tratar pacientes.
- Inferir diagnóstico ou alterar doença sem regra aprovada.
- Mudar a frequência geral de geração ou a prioridade das tarefas do plantão.

## Comportamento observável e critérios de aceite

1. O quadro pode exibir “Analisar Paciente no Leito [0/1]” sem definir alvo; durante uma interação vinculada a uma visita, as referências ao paciente mostram o nome completo.
2. A interação só aceita um paciente presente em leito elegível e ainda não analisado naquela visita.
3. A conclusão válida persiste e concede os pontos correspondentes uma única vez; falha ou repetição não concede pontos.
4. A tarefa não cria nem completa outro tipo de ordem.
5. Interromper, trocar de perfil ou recarregar não deixa controles, HUD ou reservas presos.

## Checklist de implementação

- [ ] Definir com o usuário quais observações fazem parte da análise e como a interação termina.
- [ ] Integrar a ordem ao contrato atual de tarefas sem criar outras ordens.
- [ ] Validar elegibilidade do paciente/leito e bloquear repetição na visita.
- [ ] Mostrar o nome completo do paciente nos prompts e painéis da interação sem adicionar ID técnico ou distância.
- [ ] Persistir conclusão e pontuação de modo idempotente por médico e plantão.
- [ ] Liberar reserva e limpar HUD/controles em cancelamento, erro e encerramento.
- [ ] Atualizar instruções e evidências da milestone.

## Validação pelo agente, sem GTA

- [ ] Verificar elegibilidade, paciente ausente, repetição e concorrência de reserva.
- [ ] Verificar conclusão, persistência, crédito único e recuperação de save.
- [ ] Verificar isolamento por médico/plantão e limpeza em todos os caminhos de saída.
- [ ] Executar build e verificações locais aplicáveis.

## Validação ingame, dependente do GTA do usuário

- [ ] Iniciar plantão e confirmar que a ordem aparece sem nome, ID ou distância de paciente.
- [ ] Analisar um paciente em leito elegível e conferir conclusão, pontuação e persistência.
- [ ] Conferir que os prompts da análise mostram o nome completo da visita selecionada.
- [ ] Tentar repetir a análise na mesma visita e confirmar que não concede pontos novamente.
- [ ] Interromper a interação e encerrar o plantão; confirmar limpeza de controles e HUD.

## Critério de conclusão

Critérios funcionais, persistência, falhas e build têm evidência local; validação visual e de interação fica aberta até confirmação do usuário no GTA V.

## Evidências

Milestone planejada, ainda sem implementação. Build, regressões e cenários ingame serão registrados após a execução.
