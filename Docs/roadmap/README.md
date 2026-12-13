# Roadmap

Este espaço organiza a ordem de execução. Plugin Start, Character Selection e player-vehicle foram concluídas por aceite do usuário. Em 13/12/2026, Legacy Version foi inserida antes de player-cellphone; ambas permanecem planejadas, sem implementação iniciada.

## Ordem definida

1. [Plugin Start](../milestones/concluidas/plugin-start.md)
2. [Character Selection](../milestones/concluidas/character-selection.md)
3. [player-vehicle](../milestones/concluidas/player-vehicle.md): Blista permanente por médico, blip e recuperação gratuita (concluída por aceite do usuário em 13/12/2026).
4. [Legacy Version](../milestones/planejadas/legacy-version.md): portar as entregas atuais para GTA V Legacy e preservar Enhanced; [viabilidade e diferenças](../arquitetura/legacy-version-viabilidade.md).
5. [player-cellphone](../milestones/planejadas/player-cellphone.md): telefone 2D com mouse/tempo real, apps modulares e Banco da carteira atual. Seu identificador histórico “Milestone 4” é preservado; esta lista define a ordem de execução.

O telefone sucede a etapa do veículo, mas não é requisito para sua recuperação: o F6 atende esse fluxo. Compras de carros e operações bancárias além da consulta continuam para etapas futuras. Ver [decisões confirmadas](../decisoes/veiculo-e-celular-do-jogador.md).

Ao planejar uma etapa, descreva seu objetivo, dependências, resultado observável no jogo e validação necessária. Depois registre a milestone correspondente em `../milestones/planejadas/`.

## Direção sugerida pela fonte V2

A [fonte de 12/12/2026](../fontes/LUMEN_SANTE_V2.md) recomenda, sem aprovar uma ordem de execução:

1. Inspecionar o projeto anterior e identificar conflitos com a nova visão.
2. Propor um núcleo modular para carreira, especializações, callouts, agenda, diagnóstico, exames e passivas.
3. Validar um ciclo pequeno e completo: receber missão, deslocar-se, investigar, executar exames, diagnosticar e ganhar XP.
4. Validar no GTA V o freeroam, as interfaces e eventos cinematográficos.
5. Expandir o conteúdo das cinco especializações sobre sistemas centrais compartilhados.

As questões que impedem detalhar essas etapas estão em [pontos em aberto](pontos-em-aberto.md). O protótipo de início do plantão existente não define uma milestone nem fixa a ordem acima.
