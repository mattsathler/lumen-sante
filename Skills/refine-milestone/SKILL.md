---
name: refine-milestone
description: Resolve milestone-specific product and architecture questions for Lumen Santé before development readiness.
---

# Refinar milestones do Lumen Santé

Use esta skill depois de criar ou atualizar uma milestone e antes de implementá-la. O resultado deve resolver decisões de escopo e registrar um plano técnico concreto, com um carimbo de prontidão verificável.

Leia `AGENTS.md`, `Docs/README.md`, a milestone, decisões e pontos em aberto relacionados, documentos de produto e arquitetura aplicáveis e `../milestone-creator/SKILL.md`. Inspecione código, testes, dependências e APIs existentes que afetam as escolhas. Não trate propostas documentadas como decisões aprovadas.

Todo texto incluído, mostrado ou registrado pelo plugin deve estar em inglês, inclusive mensagens de diagnóstico e logs. Mantenha a documentação do repositório em português.

## Refino

1. Liste propostas, critérios ambíguos, dependências sem contrato, decisões técnicas pendentes, lacunas entre aceite e checklists e referências contraditórias. Inclua pontos em `Docs/roadmap/pontos-em-aberto.md` que afetem o escopo.
2. Classifique cada ponto como decisão aceita, detalhe técnico definível, decisão de produto ou item fora do escopo. Resolva o que já foi decidido e defina detalhes com base no repositório e nas APIs verificadas.
3. Reúna perguntas necessárias ao usuário numa solicitação concisa. Continue a análise independente enquanto aguarda. Não escolha por conta própria entre alternativas de produto nem aplique o carimbo antes de receber respostas.
4. Registre decisões de escopo em `Docs/decisoes` com data, origem, decisão, alternativa substituída e impacto. Atualize pontos em aberto e links.
5. Inclua `## Plano arquitetural para implementação` com componentes, responsabilidades, contratos, propriedade de estado, fluxo de ações entre domínio e Runtime, ciclo de vida, persistência, falhas, limpeza, dependências/build e verificações sem GTA.
6. Revise objetivo, escopo, exclusões, dependências, critérios e checklists. Mapeie cada critério a implementação e validação do Codex ou do usuário.
7. Se uma decisão, dependência ou API essencial continuar sem resposta verificável, registre o bloqueio e deixe o carimbo pendente.

Quando decisões, arquitetura e checklists estiverem completos, use a data real do refino nesta linha:

`**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em AAAA-MM-DD.`

O carimbo não marca código, build, validação do Codex ou testes ingame como concluídos. Se o escopo ou a arquitetura mudarem depois, invalide-o e refine novamente.

Valide links Markdown locais e índices afetados. Execute `scripts/Validate-Docs.ps1` somente se esse arquivo existir no repositório. Caso contrário, registre a verificação local de links. Não mova a milestone de pasta nem implemente código nesta etapa.
