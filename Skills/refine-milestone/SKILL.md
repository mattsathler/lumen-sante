---
name: refine-milestone
description: Resolve milestone-specific open decisions and document a concrete implementation architecture before marking a Dead-Drop milestone ready for development.
---

# Refinar milestones do Dead-Drop

Use esta skill depois da criação da milestone e antes de `milestone-implementer`. O resultado é uma milestone sem dúvidas de escopo ou implementação ainda abertas, com arquitetura concreta registrada no próprio documento e carimbo de prontidão verificável.

Leia `AGENTS.md`, `Docs/README.md`, a milestone alvo, as decisões e pontos em aberto relacionados, os documentos de produto/arquitetura aplicáveis e `../milestone-creator/SKILL.md`. Inspecione código, testes, dependências e APIs existentes que afetem as escolhas técnicas. Não presuma que uma proposta documentada já foi aprovada.

Todo texto incluído, mostrado ou registrado pelo plugin deve ser inglês, inclusive strings de diagnóstico e logs. Mantenha a documentação do repositório em português. Identifique conteúdo existente fora do padrão dentro do escopo e inclua sua correção nos critérios e checklists antes de liberar o carimbo.

## Refino

1. Liste toda questão relevante da milestone: propostas, critérios ambíguos, dependências sem contrato, decisões técnicas pendentes, lacunas entre aceite e checklists e referências contraditórias. Inclua pontos em `Docs/roadmap/pontos-em-aberto.md` que afetem o escopo.
2. Classifique cada ponto como decisão já aceita, detalhe técnico que pode ser definido dentro da arquitetura aprovada, decisão de produto que requer o usuário ou item explicitamente fora do escopo. Resolva o que já estiver decidido e defina detalhes técnicos com base no repositório e nas APIs verificadas.
3. Para cada decisão de produto ainda necessária, reúna as perguntas em uma solicitação concisa ao usuário. Continue a análise independente enquanto aguarda. Não escolha por conta própria entre alternativas de produto e não aplique o carimbo até receber as respostas necessárias.
4. Registre decisões de escopo em `Docs/decisoes`, com data, origem, decisão, alternativa substituída e impacto. Atualize os pontos em aberto e links afetados. Uma exclusão explícita pode permanecer como escopo excluído; não deixe uma dúvida necessária para os critérios de aceite marcada como proposta ou pendente.
5. Atualize a milestone com decisões finais e uma seção `## Plano arquitetural para implementação`. Descreva componentes e responsabilidades, contratos e propriedade de estado, fluxo de eventos/ações entre domínio e Runtime, ciclo de vida, persistência quando aplicável, falhas e limpeza, dependências/build e como verificar regras sem GTA. Use os módulos e APIs existentes; não invente capacidades de ScriptHookV nem presuma uma stack ainda não escolhida.
6. Revise objetivo, escopo, exclusões, dependências, critérios e checklists. Todo critério de aceite deve mapear para ações de implementação e verificações do Codex ou do usuário. Atualize a checklist e preserve os testes ingame como trabalho do usuário.
7. Se uma decisão, dependência ou API essencial continuar sem resposta verificável, registre o bloqueio e deixe o carimbo pendente. Não declare a milestone pronta com um plano arquitetural genérico, alternativa não aprovada ou item de escopo sem destino.

## Carimbo de prontidão

Só quando todos os pontos relevantes estiverem resolvidos, a seção arquitetural for concreta e os checklists estiverem completos, substitua o carimbo pendente da milestone por esta linha, usando a data real do refino:

`**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em AAAA-MM-DD.`

O carimbo libera a etapa de implementação; não marca código, build, validação do Codex ou teste ingame como concluídos. Se depois do carimbo mudar escopo, critério de aceite, decisão ou arquitetura, invalide-o e refaça o refino antes de continuar a implementação.

Execute `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Validate-Docs.ps1` e registre o resultado na milestone. Não mova a milestone de pasta nem implemente código nesta etapa. Ao finalizar, informe decisões resolvidas, arquitetura registrada, resultado da validação e qualquer bloqueio que impediu o carimbo.
