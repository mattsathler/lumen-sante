# Documentação do Lumen Santé

Esta pasta organiza as decisões e o planejamento da nova versão do plugin. A direção de produto de 12/12/2026 foi distribuída por assunto; o [documento original](fontes/LUMEN_SANTE_V2.md) permanece preservado. [Plugin Start](milestones/concluidas/plugin-start.md), [Character Selection](milestones/concluidas/character-selection.md) e [player-cellphone](milestones/concluidas/player-cellphone.md) foram encerradas por aceite do usuário.

[player-vehicle](milestones/concluidas/player-vehicle.md) e [Legacy Version](milestones/concluidas/legacy-version.md) foram encerradas em 13/12/2026; [player-cellphone](milestones/concluidas/player-cellphone.md) foi concluída em 15/12/2026 após validação ingame. Consulte o [guia de operação do celular](arquitetura/celular-proprio-operacao.md), as [decisões de veículo/celular/Banco](decisoes/veiculo-e-celular-do-jogador.md) e o [plano de integração](arquitetura/veiculo-e-celular-do-jogador.md).

[AstraOS](milestones/concluidas/astra-os.md) foi entregue por aceite do usuário em 28/12/2026, com o pacote Release registrado na milestone.

[patients-diseases](milestones/concluidas/patients-diseases.md) foi entregue em 28/12/2026 com dez doenças e atendimento autônomo entre NPCs.

[player-diagnostic](milestones/concluidas/player-diagnostic.md) foi entregue por aceite do usuário em 29/12/2026, com o ciclo clínico do jogador em plantão, da fila Clinic à alta do paciente.

[xray-mri](milestones/concluidas/xray-mri.md) foi entregue por aceite do usuário em 29/12/2026, com encaminhamento e exames de imagem no Eclipse Hospital.

[LS Real Estate](milestones/em-andamento/ls-real-estate.md) está implementada e aguarda validação no jogo.

O [apartamento de alto padrão](milestones/em-andamento/ls-real-estate-high-end.md) de 4 Integrity Way está no catálogo. Também está à venda [3655 Wild Oats Drive](milestones/em-andamento/ls-real-estate-wild-oats.md).

| Pasta | Uso |
|---|---|
| `produto/` | Visão do jogo, princípios e escopo acordado |
| `arquitetura/` | Decisões técnicas, integrações e limites da plataforma |
| `roadmap/` | Sequência de etapas e critérios gerais de avanço |
| `milestones/planejadas/` | Uma página por milestone aprovada para implementação |
| `milestones/em-andamento/` | Milestones com implementação ativa |
| `milestones/em-andamento/` | Milestones em execução |
| `milestones/concluidas/` | Milestones encerradas, com resultado e validação |
| `decisoes/` | Registro de decisões que alterem direção ou escopo |
| `fontes/` | Documentos recebidos, preservados para rastreabilidade |
| `auditorias/` | Achados, correções, evidências e limites das revisões |

Comece por [visão](produto/visao.md), [carreira e mundo aberto](produto/carreira-e-mundo-aberto.md), [atendimento](produto/atendimento.md), [interface e IA](produto/interface-e-ia.md) e [decisões de produto](decisoes/direcao-v2.md). O [roadmap](roadmap/README.md) reúne direções de planejamento e [pendências](roadmap/pontos-em-aberto.md).

Milestones seguem a skill local [milestone-creator](../Skills/milestone-creator/SKILL.md), que exige checklist completo de implementação e validações do Codex, além de uma lista separada de testes que dependem do jogo instalado pelo usuário.

O repositório antigo `lspdfr-lumensante` é referência histórica. Decisões conflitantes do documento V2 prevalecem para produto; propostas antigas não se tornam requisitos automaticamente. A adoção de Enhanced e ScriptHookVDotNet foi discutida nesta conversa e está registrada separadamente da fonte V2.
