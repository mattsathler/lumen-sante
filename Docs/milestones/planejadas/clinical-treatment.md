# clinical-treatment

**Status:** planejada. Implementa somente a ordem de tratar paciente.

**Escopo incorporado:** esta proposta foi reunida em [player-diagnostic](../em-andamento/player-diagnostic.md). A página permanece como histórico e não define uma milestone futura independente.

## Objetivo

Adicionar “Tratar Paciente” como tarefa clínica própria, apoiada por estado clínico válido e persistente.

## Escopo

- Permitir concluir tratamento para paciente elegível. Uma ordem geral pode não escolher alvo; prompts ou HUDs vinculados a uma visita mostram o nome completo.
- Validar condição de tratamento e ação aprovada antes de aplicar qualquer resultado.
- Definir com o usuário os tratamentos, os efeitos e os estados que habilitam a tarefa.
- Pontuar e persistir o resultado uma única vez por paciente/visita e tarefa.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): quadro, plantão, carreira e pontuação.
- [medical-duty](../concluidas/medical-duty.md): estado de serviço.
- [clinical-patient-assessment](clinical-patient-assessment.md): fonte possível de avaliação do paciente.
- As dependências clínicas exatas serão registradas quando os efeitos de tratamento forem definidos.

## Fora do escopo

- Definir doenças, diagnóstico ou eficácia médica sem aprovação do usuário.
- Prescrever ou administrar medicação, cirurgia, alta ou internação sem escopo explícito.
- Incluir outras tarefas no fluxo de tratamento.

## Comportamento observável e critérios de aceite

1. A ordem geral só aceita paciente com estado elegível para a ação aprovada.
2. A interação mostra o nome completo do paciente selecionado e aplica apenas o efeito definido, com resultado persistido e legível.
3. Tratamento repetido na mesma visita não aplica efeito nem concede pontos novamente.
4. Paciente removido, estado incompleto ou falha de gravação não resulta em tratamento parcial publicado.
5. Cancelamento e encerramento limpam controles, HUD e reservas de forma segura.

## Checklist de implementação

- [ ] Definir com o usuário quais estados habilitam tratamento e quais efeitos são permitidos.
- [ ] Integrar a tarefa sem alterar tipos de ordens fora deste escopo.
- [ ] Validar paciente, visita, estado anterior e duplicidade da ação.
- [ ] Mostrar o nome completo do paciente nos prompts e estados da interação.
- [ ] Persistir resultado clínico e recompensa de forma atômica/idempotente.
- [ ] Tratar paciente removido, falha de escrita, cancelamento e unload.
- [ ] Atualizar documentação e executar build/regressões aplicáveis.

## Validação pelo agente, sem GTA

- [ ] Verificar estados elegível e inelegível, tratamento repetido e paciente ausente.
- [ ] Verificar persistência, rollback em erro, recuperação e isolamento por perfil.
- [ ] Verificar que resultado e pontos não duplicam após reload.
- [ ] Verificar limpeza de UI, controles e reservas nos caminhos de falha.
- [ ] Executar build e verificações locais aplicáveis.

## Validação ingame, dependente do GTA do usuário

- [ ] Confirmar que a ordem só pode ser concluída com paciente em estado elegível.
- [ ] Tratar um paciente e conferir o efeito aprovado, conclusão e pontos.
- [ ] Conferir que os prompts e o resultado contextual usam o nome completo do paciente.
- [ ] Repetir a tentativa e confirmar ausência de segundo efeito ou recompensa.
- [ ] Interromper, encerrar ou recarregar e conferir persistência e cleanup.

## Critério de conclusão

As regras clínicas precisam ser definidas antes da implementação. A milestone só fecha após evidência local e confirmação ingame dos efeitos e controles.

## Evidências

Milestone planejada, ainda sem implementação. Build, regressões e cenários ingame serão registrados após a execução.
