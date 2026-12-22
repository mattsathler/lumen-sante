# clinical-blood-collection

**Status:** planejada. O usuário indicou que a coleta terá um fluxo especial e fornecerá sua especificação antes da implementação.

## Objetivo

Substituir a interação temporizada simples de “Colher Sangue” por um fluxo mais interessante, mantendo a ordem geral de coleta no plantão.

## Escopo

- Implementar a interação de coleta que o usuário especificar.
- Manter a tarefa sem paciente identificado na HUD e permitir selecionar um paciente elegível pela interação no hospital.
- Vincular a coleta válida ao estado clínico necessário para a milestone de entrega à pharmacy.
- Concluir a tarefa e aplicar pontos uma única vez, com persistência por perfil e plantão.

## Decisões pendentes

- O usuário ainda definirá as etapas, controles, duração, animação, instrumento/objeto e resultado da coleta.
- Não assumir coleta por minigame, item de inventário, animação específica ou penalidade até receber essa especificação.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): tarefa básica, HUD, carreira e pontuação.
- [medical-duty](../concluidas/medical-duty.md): plantão ativo.
- [Hospital Anchors](../concluidas/hospital-anchors.md): pacientes e locais elegíveis.
- [clinical-lab-delivery](clinical-lab-delivery.md): consome uma coleta válida, portanto depende deste estado de amostra.

## Fora do escopo

- Entrega, processamento laboratorial, diagnóstico, prontuário, documentação ou tratamento.
- Criar tarefa específica de paciente ou exibir destino/distância do paciente na HUD.
- Escolher detalhes de interação que o usuário ainda não forneceu.

## Comportamento observável e critérios de aceite

1. A ordem de coleta mantém apresentação geral na HUD e não revela o paciente selecionado.
2. O fluxo executa as etapas que o usuário especificar e recusa paciente ausente, inelegível ou já coletado naquela visita.
3. Uma coleta válida gera estado de amostra suficiente para a etapa de entrega, sem duplicar amostras ou pontos após reload.
4. Falha ou cancelamento preserva uma forma segura de tentar outro paciente elegível.
5. Controles, animação e reservas são limpos ao concluir, cancelar, trocar perfil ou descarregar o plugin.

## Checklist de implementação

- [ ] Incorporar a especificação de coleta fornecida pelo usuário neste documento antes de codificar.
- [ ] Inspecionar as APIs e recursos de animação/objeto compatíveis com a edição alvo.
- [ ] Implementar o fluxo e os caminhos de falha/cancelamento conforme a especificação aprovada.
- [ ] Persistir amostra, visita, estado da tarefa e recompensa de forma idempotente.
- [ ] Expor o estado mínimo de amostra necessário à milestone de entrega, sem acoplar outras tarefas.
- [ ] Atualizar instruções, build e evidências locais.

## Validação pelo agente, sem GTA

- [ ] Verificar cada transição do fluxo especificado, cancelamento, falha, paciente removido e repetição.
- [ ] Verificar persistência e recuperação da amostra após reload e isolamento entre perfis.
- [ ] Verificar crédito único de pontos e compatibilidade do estado com entrega posterior.
- [ ] Verificar limpeza de animação, objeto, controles e reservas em cada saída.
- [ ] Executar build e verificações locais aplicáveis.

## Validação ingame, dependente do GTA do usuário

- [ ] Executar a coleta conforme a sequência especificada e observar animação, controles e resposta da HUD.
- [ ] Cancelar e repetir a coleta com outro paciente elegível.
- [ ] Tentar repetição na mesma visita e confirmar que não cria crédito ou amostra duplicada.
- [ ] Recarregar após coleta e confirmar que o estado pode ser entregue à pharmacy.

## Critério de conclusão

O fluxo só será implementado após a especificação do usuário. Build e verificações locais devem passar; animações, objetos e controles dependem de confirmação no GTA V alvo.

## Evidências

Milestone planejada; a especificação de interação ainda não foi recebida e nenhum build ou teste desta entrega foi executado.
