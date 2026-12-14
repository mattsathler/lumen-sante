# Documentação do Lumen Santé

Esta pasta organiza as decisões e o planejamento da nova versão do plugin. A direção de produto de 12/12/2026 foi distribuída por assunto; o [documento original](fontes/LUMEN_SANTE_V2.md) permanece preservado. [Plugin Start](milestones/concluidas/plugin-start.md) e [Character Selection](milestones/concluidas/character-selection.md) foram encerradas por aceite do usuário em 13/12/2026. A milestone [player-cellphone](milestones/em-andamento/player-cellphone.md) está em andamento.

[player-vehicle](milestones/concluidas/player-vehicle.md) e [Legacy Version](milestones/concluidas/legacy-version.md) foram encerradas por aceite do usuário em 13/12/2026. O [estudo de viabilidade Legacy](arquitetura/legacy-version-viabilidade.md) registra a matriz validada antes da milestone [player-cellphone](milestones/em-andamento/player-cellphone.md), agora em andamento pela tela navegável sem moldura. Consulte as [decisões de veículo/celular/Banco](decisoes/veiculo-e-celular-do-jogador.md) e o [plano de integração](arquitetura/veiculo-e-celular-do-jogador.md).

| Pasta | Uso |
|---|---|
| `produto/` | Visão do jogo, princípios e escopo acordado |
| `arquitetura/` | Decisões técnicas, integrações e limites da plataforma |
| `roadmap/` | Sequência de etapas e critérios gerais de avanço |
| `milestones/planejadas/` | Uma página por milestone aprovada para implementação |
| `milestones/em-andamento/` | Milestones em execução |
| `milestones/concluidas/` | Milestones encerradas, com resultado e validação |
| `decisoes/` | Registro de decisões que alterem direção ou escopo |
| `fontes/` | Documentos recebidos, preservados para rastreabilidade |
| `auditorias/` | Achados, correções, evidências e limites das revisões |

Comece por [visão](produto/visao.md), [carreira e mundo aberto](produto/carreira-e-mundo-aberto.md), [atendimento](produto/atendimento.md), [interface e IA](produto/interface-e-ia.md) e [decisões de produto](decisoes/direcao-v2.md). O [roadmap](roadmap/README.md) reúne direções de planejamento e [pendências](roadmap/pontos-em-aberto.md).

Milestones seguem a skill local [milestone-creator](../Skills/milestone-creator/SKILL.md), que exige checklist completo de implementação e validações do Codex, além de uma lista separada de testes que dependem do jogo instalado pelo usuário.

O repositório antigo `lspdfr-lumensante` é referência histórica. Decisões conflitantes do documento V2 prevalecem para produto; propostas antigas não se tornam requisitos automaticamente. A adoção de Enhanced e ScriptHookVDotNet foi discutida nesta conversa e está registrada separadamente da fonte V2.
