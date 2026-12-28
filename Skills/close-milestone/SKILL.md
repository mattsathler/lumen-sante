---
name: close-milestone
description: Close an accepted Lumen Santé milestone with its final Release package, delivery record, scoped commits, and a local merge into main.
---

# Encerrar milestone

Use esta skill depois que o usuário aceitar a milestone. Um pedido direto para encerrar a milestone identificada conta como aceite de seus critérios, inclusive os testes ingame, salvo quando o pedido limita o aceite ou há evidência registrada em conflito. Esse pedido autoriza os commits e o merge locais deste fluxo. Não envie mudanças a um remoto.

## Preparação

1. Leia `AGENTS.md`, `Docs/README.md`, a milestone, as decisões relacionadas e os índices atuais.
2. Identifique a milestone por arquivo e slug. Ela deve ser a única milestone aceita em `Docs/milestones/em-andamento/`. Se já estiver em `concluidas/` com carimbo `ENTREGUE`, informe que já está encerrada e pare.
3. Confirme que os checklists de implementação e validação do Codex estão completos e têm evidências. Pelo pedido direto de encerramento, marque os testes ingame como aceitos. Não invente resultados, detalhes de instalação ou observações específicas que o usuário não forneceu.
4. Confira se todos os textos incluídos, exibidos ou registrados pelo plugin estão em inglês. Não encerre enquanto houver texto em outro idioma dentro do escopo.
5. Revise `git status`, branch, referências locais e remotas disponíveis e diffs. Identifique os arquivos da milestone e mantenha alterações alheias fora dos commits. Se o escopo das mudanças locais estiver ambíguo, preserve-as e pergunte quais caminhos pertencem à milestone.
6. Confirme que existe uma branch local `main`. Preserve e verifique o commit base registrado. Não atualize nem busque referências remotas.

Se a implementação ou validação do Codex estiver incompleta, informe os itens exatos. Se o pedido não confirmar o aceite ingame, mantenha esses itens abertos e aguarde.

## Branch e commits

Use o nome exato `milestone/<slug>`, sendo `<slug>` o nome da milestone sem `.md`.

- Se a branch local já existir, confirme que a árvore de trabalho pode permanecer nela sem perder alterações e verifique se seu histórico contém o commit base registrado.
- Se a branch não existir, crie-a a partir da branch local `main` com `git switch -c milestone/<slug> main` e registre o hash exato da base. Faça isso somente se não houver commits de implementação da milestone em outra branch e não houver alterações alheias ou ambíguas.
- Não use remoto, reset, force-push, rebase, exclusão de branch ou stash como recuperação automática. Se a troca puder atribuir ou perder trabalho, pare e descreva o estado.

Adicione somente caminhos identificados como parte da milestone. Primeiro, faça um commit da implementação, decisões e evidências já concluídas na branch da milestone. Revise o diff staged e execute `git diff --cached --check`. Não use `git add` indiscriminado quando houver mudanças alheias. Use uma mensagem clara, como `milestone(<slug>): implementation`. Preserve commits existentes.

Depois do commit de implementação e antes de mover a página para `concluidas/`, gere o pacote Release final:

    powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release

O projeto gera `release/LumenSante.dll` e `release/LumenSante.zip`, além dos assets, dependências permitidas, instruções e manifesto. A DLL externa `ScriptHookVDotNet3.dll` não pode entrar no pacote. Se precisar de outra DLL de referência, use `-ApiReferencePath`. Se precisar de outro executável do SDK, use `-DotNet`. Confirme os dois artefatos e revise o conteúdo do ZIP antes de registrar a entrega. Se o build falhar, corrija um problema dentro do escopo e tente de novo, ou registre o bloqueio concreto. Não marque a entrega nem faça merge antes do sucesso.

## Registro de entrega

Depois do build:

- Preserve o carimbo de prontidão como evidência histórica.
- Adicione `**Carimbo de entrega:** ENTREGUE — aceite do usuário em AAAA-MM-DD.` com a data real do aceite. Use a data local atual quando o usuário não informou uma data.
- Atualize a linha de estado com o mesmo aceite.
- Registre o comando de build, verificações, caminhos do DLL e ZIP, ambiente de GTA confirmado pelo usuário e limitações conhecidas. Se algum detalhe do ambiente não foi informado, registre essa ausência.
- Confirme que todos os itens de implementação, validação do Codex e validação ingame estão marcados corretamente. O pedido direto permite marcar o checklist ingame como aceito, mas não permite inventar resultados descritivos ou dados do ambiente.
- Mova a página de `em-andamento/` para `concluidas/`.
- Procure no repositório o caminho antigo, nome e título da milestone. Atualize `Docs/README.md`, os índices de milestones, roadmap, README da raiz e demais links afetados. Preserve o histórico e não altere conteúdo alheio.

Faça um segundo commit, separado, para o carimbo, a página movida, índices e evidência do pacote Release. Revise o diff staged e execute `git diff --cached --check`.

## Merge em main

Depois dos dois commits:

1. Confirme que a branch da milestone está limpa e que o commit documental de encerramento está presente.
2. Troque para a branch local `main` e faça `git merge milestone/<slug>` sem reescrever histórico.
3. Resolva conflitos somente quando a intenção dos dois lados estiver clara. Pare diante de conflito ambíguo, alterações alheias, falha de hook ou falta de identidade Git.
4. Execute `scripts/Validate-Docs.ps1` se o repositório o fornecer. Se não existir, verifique links Markdown locais e os índices relacionados. Revise o resultado do merge e o estado do Git. Não repita o build final nem testes ingame sem falha concreta que exija isso.
5. Confirme que `release/LumenSante.dll` e `release/LumenSante.zip` existem. Mantenha a branch disponível para histórico. Não faça push nem exclua a branch.

Informe a branch, os dois commits, o resultado do merge, o carimbo de entrega, os caminhos dos dois artefatos, a validação documental e limitações restantes. Não declare a milestone validada se o aceite ou a evidência necessária estiver incompleto.
