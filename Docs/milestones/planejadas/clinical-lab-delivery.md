# clinical-lab-delivery

**Status:** planejada. Implementa somente a entrega de uma amostra de sangue à pharmacy interna.

## Objetivo

Adicionar a ordem geral “Levar Amostra de Sangue à Farmácia” depois de existir uma amostra válida da milestone [blood-driver](../concluidas/blood-driver.md).

## Escopo

- Aceitar apenas amostra válida ainda não entregue, vinculada a visita clínica persistida.
- Permitir entrega na pharmacy interna do Eclipse Hospital, sem usar a farmácia externa.
- Manter ID técnico e distância fora da HUD e não restringir a ordem geral a um alvo apresentado ao jogador. Se o painel indicar a visita dona de uma amostra, mostrar o nome completo do paciente.
- Registrar entrega uma única vez. O que o laboratório faz com a amostra será definido antes da implementação.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): quadro, plantão e recompensa.
- [blood-driver](../concluidas/blood-driver.md): fonte obrigatória da amostra persistida.
- [Eclipse Hospital Navigation](../concluidas/eclipse-hospital-navigation.md): referência de rotas do hospital.
- Anchor informado para a pharmacy interna: (-667.928, 333.737, 83.083), heading 353.42°.

## Fora do escopo

- Coletar amostra, gerar diagnóstico, decidir doença, tratar paciente ou editar prontuário.
- Usar a farmácia externa ou substituir o anchor hospitalar sem aprovação.
- Presumir processamento automático ou resultado laboratorial específico.

## Comportamento observável e critérios de aceite

1. A ordem aparece apenas quando existe uma amostra válida pendente de entrega.
2. A aproximação/ação de entrega só é aceita na pharmacy interna; quando a interface identifica a visita dona da amostra, mostra o nome completo, sem ID técnico ou distância.
3. A entrega é registrada uma vez; repetir interação ou recarregar não duplica conclusão, pontos ou resultado.
4. Sem amostra, a tarefa não é oferecida nem pode ser concluída por interação no balcão.
5. Cancelamento ou indisponibilidade do anchor mantém a amostra pendente e libera controles.

## Checklist de implementação

- [ ] Definir com o usuário se a entrega encerra a tarefa ou publica um resultado para outra ordem.
- [ ] Integrar apenas o tipo de tarefa de entrega e seu estado de amostra.
- [ ] Validar anchor, distância, interior e amostra pendente antes de registrar entrega.
- [ ] Exibir o nome completo se uma UI contextual mostrar a visita vinculada à amostra.
- [ ] Persistir entrega e recompensa idempotentemente e recuperar a amostra em falha.
- [ ] Limpar interação e reservas em cancelamento, unload e troca de perfil.
- [ ] Documentar coordenada e editar fontes regeneráveis de rota apenas se necessário.
- [ ] Executar build e verificações locais aplicáveis.

## Validação pelo agente, sem GTA

- [ ] Verificar ausência de amostra, amostra válida, inválida, já entregue e repetição.
- [ ] Verificar idempotência de entrega, resultado e pontos depois de reload.
- [ ] Validar coordenada/documento de rota contra a fonte versionada.
- [ ] Verificar limpeza e recuperação em falha de persistência e anchor indisponível.
- [ ] Executar build e verificações locais aplicáveis.

## Validação ingame, dependente do GTA do usuário

- [ ] Confirmar que a tarefa não aparece antes de colher uma amostra válida.
- [ ] Levar a amostra à pharmacy interna do Eclipse e conferir a aceitação no ponto informado.
- [ ] Se o fluxo mostrar a visita da amostra, confirmar o nome completo e ausência de ID técnico.
- [ ] Tentar entregar sem amostra e repetir uma entrega já registrada; confirmar bloqueio sem pontos duplicados.
- [ ] Recarregar com entrega pendente e concluída e conferir o estado mostrado.

## Critério de conclusão

O ciclo local e o anchor devem ser verificados no código e nos recursos. O ponto físico e a apresentação no mapa aguardam confirmação ingame do usuário.

## Evidências

Milestone planejada, ainda sem implementação. Build, regressões, rota e cenários ingame serão registrados após a execução.
