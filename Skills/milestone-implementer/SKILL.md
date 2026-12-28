---
name: milestone-implementer
description: Implement Lumen Santé milestones through every implementation and Codex-validation checklist item, maintaining evidence and handing game-only validation to the user.
---

# Implementação de milestones

## Correções de bugs

Para restaurar um comportamento já previsto, consulte o código e os critérios existentes e siga diretamente para a correção na branch de trabalho. Bugs dispensam carimbo, plano arquitetural prévio, refino e abertura ou movimentação de milestone. Aplique as regras de build, regressão, evidências e validação ingame abaixo. Se houver ampliação de escopo, aplique o fluxo de prontidão apenas à ampliação.

## Prontidão de milestones

Ao iniciar ou continuar a implementação de uma milestone, leia seu documento, as decisões relevantes em `Docs`, `../milestone-creator/SKILL.md` e `../refine-milestone/SKILL.md`. Antes de mover a página ou editar código, exija o carimbo exato `**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em AAAA-MM-DD.` (com uma data ISO real), a seção `## Plano arquitetural para implementação` e nenhuma proposta ou decisão de escopo da milestone ainda sem resolução. O carimbo não substitui a autorização do usuário para a tarefa de implementação; ele comprova que o plano foi refinado.

Se faltar o carimbo, a arquitetura concreta ou a resolução de uma pendência, não inicie nem continue implementação. Informe o item ausente e solicite a etapa `refine-milestone`. Se o usuário pediu refino e implementação no mesmo trabalho, complete primeiro o refino e só avance quando as decisões necessárias estiverem registradas e o carimbo válido estiver na página.

Se escopo, critério, decisão ou arquitetura mudar após o carimbo, invalide-o e volte à etapa de refino antes de continuar. A autorização para implementar abrange o checklist completo acordado depois do gate.

## Branch e build

No início de uma milestone, use uma branch nova a partir da branch local `main`, com o nome exato `milestone/<nome-do-arquivo-da-milestone-sem-extensão>`. Crie-a antes de mover a página ou alterar código, com `git switch -c milestone/<nome> main`, e registre no documento o nome da branch e o hash de `main` usado como base.

Para continuar a mesma milestone, permaneça na branch correspondente. Se a árvore de trabalho estiver suja, identifique cada mudança antes de editar. Preserve alterações que pertencem à milestone e continue quando o escopo estiver claro. Não faça stash, reset, exclusão ou sobrescrita. Se houver trabalho alheio ou ambíguo, preserve-o e resolva a separação antes de tocar nesses caminhos.

## Regra de continuidade

Continue a implementação até concluir **todos** os itens de implementação e de validação que possam ser executados pelo Codex. Um build bem-sucedido, uma estrutura inicial, um placeholder ou um fluxo parcial não são motivo para encerrar o trabalho. Corrija falhas encontradas e continue pelos itens restantes sem pedir autorização novamente para trabalho já incluído no escopo.

Não substitua requisitos centrais por mensagens temporárias, fades genéricos ou stubs e declare a milestone pronta. Dependências entre milestones precisam de contratos implementados e um fluxo utilizável no escopo atual; registre explicitamente qualquer funcionalidade que dependa de entrega futura. Não amplie silenciosamente outra milestone para esconder uma dependência.

## Execução e evidências

1. Crie ou confirme a branch obrigatória a partir de `main`. Depois mova a milestone para `Docs/milestones/em-andamento` e atualize links. Inspecione código atual e decisões antes de editar.
2. Relacione cada comportamento proposto aos itens do checklist. Acrescente ações técnicas necessárias para cobrir lacunas sem alterar o produto acordado.
3. Implemente os itens e seus caminhos de erro, persistência e limpeza. Marque `[x]` somente após existir a entrega correspondente e sua verificação.
4. Mantenha todo texto incluído, exibido ou registrado pelo plugin em inglês. Revise também strings existentes no escopo afetado; mantenha a documentação do repositório em português.
5. Execute `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced`, mais `scripts/Validate-Startup.ps1` para regressões de startup/persistência. Esses builds gravam os pacotes em `artifacts/Legacy` e `artifacts/Enhanced`. Atualize `debug/LumenSante.dll` com a DLL do pacote Enhanced quando esse for o build validado mais recente. Registre comandos, resultados, hashes e limitações. Compilação não prova o resultado visual no jogo.
6. Revise todos os itens ainda abertos. Continue trabalhando em cada item executável em vez de terminar com uma lista de trabalho autorizado restante.
7. Entregue ao usuário somente os passos de validação que exigem executar GTA V Legacy. Prepare dados, instruções e meios de diagnóstico para que o usuário não precise implementar código nem editar arquivos para simular funcionalidades ausentes.

Depois da implementação, qualquer correção de bug ou melhoria deve gerar um novo build Release em `debug/`. Se houver outra mudança após o build, gere-o novamente antes de concluir ou entregar a alteração.

## Bloqueios e conclusão

Se um impedimento real de ambiente, API ou decisão de produto impossibilitar um item, investigue alternativas no escopo e registre a evidência do bloqueio. Só então informe exatamente o que impede avançar e qual informação ou ação externa é necessária. Falta de esforço, tempo de turno ou incerteza ainda investigável não constituem bloqueio.

Checklists de testes ingame pertencem ao usuário. Mantenha seus itens abertos até receber confirmação do resultado. Um pedido direto para fechar uma milestone aceita seus critérios ingame conforme `../close-milestone/SKILL.md`. Corrija falhas reportadas e repita as verificações afetadas. Nunca invente evidências ou presuma resultados fora desse aceite.

A milestone está **implementada, aguardando validação ingame** quando todos os itens do Codex estiverem concluídos com evidências. O aceite ingame e o encerramento seguem `../close-milestone/SKILL.md`. Nesse momento, gere o pacote final, registre a entrega, mova o documento para `concluidas`, atualize os índices, faça os commits de implementação e encerramento e integre a branch localmente em `main`.

