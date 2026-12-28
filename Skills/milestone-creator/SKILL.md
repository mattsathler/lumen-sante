---
name: milestone-creator
description: Define or revise Lumen Santé milestones with complete scope, Codex-verifiable checklists, and a separate in-game checklist.
---

# Criar milestones do Lumen Santé

Para implementar uma milestone, siga `../milestone-implementer/SKILL.md`. Conclua os itens de implementação e validação do Codex antes de entregar os testes ingame ao usuário. Não marque comportamento como concluído sem evidência.

Use esta skill ao criar, revisar ou preparar uma milestone. Leia `Docs/README.md`, decisões relevantes de produto e arquitetura e a milestone atual. Trate decisões aceitas pelo usuário como autoritativas. Identifique propostas e perguntas abertas sem transformá-las silenciosamente em requisitos.

## Estrutura obrigatória

Cada documento de milestone deve conter:

- objetivo, escopo, dependências e exclusões explícitas;
- comportamento observável e critérios de aceite para cada fluxo pedido pelo usuário;
- checklist de implementação com ações verificáveis individualmente;
- checklist de validação do Codex para verificações possíveis sem iniciar ou operar o jogo;
- checklist ingame com observações e interações que exigem a instalação GTA do usuário;
- critérios de conclusão e um registro curto de build e validação.

Use caixas de seleção Markdown. Mantenha cada item atômico. Mapeie cada critério de aceite a ao menos um item de implementação e a uma verificação do Codex ou do usuário. Inclua erros, persistência, limpeza e alternativas seguras quando fizerem parte do escopo.

## Responsabilidades

O Codex é responsável pelo código, dados, integração, builds, inspeção estática, serialização e verificações automatizadas aplicáveis. Continue até concluir os itens que podem ser executados no repositório e no ambiente de desenvolvimento. Não peça ao usuário para implementar trabalho do projeto.

O usuário é responsável por validações que exigem sua instalação GTA V ou observação direta do jogo. Escreva passos específicos e reproduzíveis com preparação, ação e resultado esperado. Mantenha-os separados das verificações do Codex. Se o jogo não estiver disponível ao Codex, mantenha os itens ingame em aberto até o aceite do usuário ou um pedido direto de encerramento conforme `../close-milestone/SKILL.md`.

## Planejamento e implementação

1. Inspecione código, assets, decisões, dependências e APIs antes de escolher o que reutilizar. Registre o projeto antigo como referência quando a compatibilidade de runtime/API for incerta.
2. Resolva perguntas bloqueantes com decisões já registradas quando possível. Se restar escolha de produto, apresente uma proposta concreta e continue o trabalho independente. Não implemente uma proposta sem aprovação.
3. Divida o escopo em checklists completos para caminhos principais e alternativos, persistência, falhas, limpeza, build e empacotamento quando aplicável.
4. Durante a implementação, atualize checklists quando houver entrega e verificação correspondentes. Execute build e verificações aplicáveis. Um build limpo não comprova comportamento no jogo.
5. Relate separadamente implementação, validação do Codex e itens ingame aceitos ou pendentes. Dê passos reproduzíveis para os testes que ainda exigem o jogo do usuário.

Prefira itens concretos, como salvar o ID do perfil selecionado e a posição válida separadamente ou confirmar no jogo a restauração correspondente após reiniciar. Evite itens vagos como “terminar o recurso” ou “testar tudo”.
