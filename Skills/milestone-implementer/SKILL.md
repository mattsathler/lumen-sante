---
name: milestone-implementer
description: Implement Lumen Santé milestones through every implementation and agent-validation checklist item, maintaining evidence and handing only in-game validation to the user.
---

# Implementação de milestones

Ao receber uma instrução para iniciar, continuar ou corrigir uma milestone, leia seu documento, as decisões relevantes em `Docs` e a skill `../milestone-creator/SKILL.md`. A autorização para implementar abrange o checklist completo acordado.

## Regra de continuidade

Continue a implementação até concluir **todos** os itens de implementação e de validação que possam ser executados pelo Codex. Um build bem-sucedido, uma estrutura inicial, um placeholder ou um fluxo parcial não são motivo para encerrar o trabalho. Corrija falhas encontradas e continue pelos itens restantes sem pedir autorização novamente para trabalho já incluído no escopo.

Não substitua requisitos centrais por mensagens temporárias, fades genéricos ou stubs e declare a milestone pronta. Dependências entre milestones precisam de contratos implementados e um fluxo utilizável no escopo atual; registre explicitamente qualquer funcionalidade que dependa de entrega futura. Não amplie silenciosamente outra milestone para esconder uma dependência.

## Execução e evidências

1. Mova a milestone para `Docs/milestones/em-andamento` e atualize links. Inspecione código atual e decisões antes de editar.
2. Relacione cada comportamento proposto aos itens do checklist. Acrescente ações técnicas necessárias para cobrir lacunas sem alterar o produto acordado.
3. Implemente os itens e seus caminhos de erro, persistência e limpeza. Marque `[x]` somente após existir a entrega correspondente e sua verificação.
4. Execute o build e as verificações aplicáveis. Registre comandos, resultados, artefatos e limitações. Verifique comportamento e invariantes relevantes; compilação não prova o resultado visual no jogo.
5. Revise todos os itens ainda abertos. Continue trabalhando em cada item executável em vez de terminar com uma lista de trabalho autorizado restante.
6. Entregue ao usuário somente os passos de validação que exigem executar GTA V Enhanced. Prepare dados, instruções e meios de diagnóstico para que o usuário não precise implementar código nem editar arquivos para simular funcionalidades ausentes.

## Bloqueios e conclusão

Se um impedimento real de ambiente, API ou decisão de produto impossibilitar um item, investigue alternativas no escopo e registre a evidência do bloqueio. Só então informe exatamente o que impede avançar e qual informação ou ação externa é necessária. Falta de esforço, tempo de turno ou incerteza ainda investigável não constituem bloqueio.

Checklists de testes ingame pertencem ao usuário. Mantenha seus itens abertos até receber confirmação do resultado. Corrija falhas reportadas e repita as verificações afetadas. Nunca marque testes como feitos por inferência ou presuma sucesso.

A milestone está **implementada, aguardando validação ingame** apenas quando todos os itens do Codex estiverem concluídos com evidências. Está **concluída** apenas quando todo o checklist, incluindo os resultados ingame, estiver confirmado. Nesse momento, mova o documento para `concluidas` e atualize os índices.
