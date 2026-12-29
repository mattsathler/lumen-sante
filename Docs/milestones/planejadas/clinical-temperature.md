# clinical-temperature

**Status:** planejada. Implementa somente a ordem de medição de temperatura.

**Escopo incorporado:** esta proposta foi reunida em [player-diagnostic](../em-andamento/player-diagnostic.md). A página permanece como histórico e não define uma milestone futura independente.

## Objetivo

Adicionar “Medir Temperatura” como uma tarefa clínica geral durante o plantão.

## Escopo

- Permitir medir a temperatura de um paciente elegível. A tarefa geral não precisa escolher um alvo; prompts e HUDs ligados a uma visita mostram o nome completo.
- Validar a visita e impedir que a mesma medição seja contabilizada duas vezes.
- Concluir e pontuar a tarefa uma única vez após a interação válida.
- Definir com o usuário unidade, instrumento, leitura e eventual interpretação. A milestone não presumirá faixa de febre nem diagnóstico.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): HUD, plantão, pontuação e persistência.
- [medical-duty](../concluidas/medical-duty.md): estado de serviço.
- [Hospital Anchors](../concluidas/hospital-anchors.md): pacientes e aproximação no hospital.

## Fora do escopo

- Análise clínica, coleta laboratorial, entrega à farmácia, prontuário, documentação ou tratamento.
- Diagnóstico automático ou alteração de estado de saúde sem regra aprovada.
- Rebalancear a escala ou a geração geral de tarefas.

## Comportamento observável e critérios de aceite

1. A ordem geral “Medir Temperatura [0/1]” não fixa paciente-alvo; a interação mostra o nome completo da visita selecionada, sem ID técnico ou distância.
2. A medição só é aceita para um paciente presente e elegível; alvo removido ou visita inválida não progride.
3. A conclusão e seus pontos são persistidos e não podem ser duplicados.
4. A tarefa não cria nem conclui outra ordem clínica.
5. Cancelamento, recarga e troca de perfil limpam estado transitório sem perder conclusão salva.

## Checklist de implementação

- [ ] Confirmar com o usuário unidade, instrumento, apresentação da leitura e significado clínico.
- [ ] Integrar a tarefa ao quadro e à HUD sem incluir outras ordens.
- [ ] Implementar interação e validação do paciente/visita, incluindo cancelamento e alvo removido.
- [ ] Usar o nome completo nos prompts e estados de HUD ligados ao paciente selecionado.
- [ ] Persistir conclusão e crédito único de pontos por plantão.
- [ ] Liberar reservas e limpar controles/indicadores em saídas e falhas.
- [ ] Atualizar documentação e executar build/regressões aplicáveis.

## Validação pelo agente, sem GTA

- [ ] Verificar paciente elegível, removido, repetido e reserva concorrente.
- [ ] Verificar estados pendente/concluído em save, reload e migração.
- [ ] Verificar idempotência de pontos e isolamento por perfil.
- [ ] Verificar limpeza da interação em interrupção, unload e erro.
- [ ] Executar build e verificações locais aplicáveis.

## Validação ingame, dependente do GTA do usuário

- [ ] Abrir a tarefa no plantão e observar o texto/ícone da HUD.
- [ ] Medir temperatura de um paciente elegível e conferir resultado e pontuação conforme a regra aprovada.
- [ ] Conferir que os prompts ligados à medição mostram o nome completo do paciente.
- [ ] Repetir no mesmo paciente/visita e confirmar que não há crédito duplicado.
- [ ] Cancelar e recarregar a interação; confirmar HUD e controles normais.

## Critério de conclusão

Implementação e validações locais precisam passar. O comportamento visual, leitura e interação só serão confirmados após o teste do usuário no GTA V.

## Evidências

Milestone planejada, ainda sem implementação. Build, regressões e cenários ingame serão registrados após a execução.
