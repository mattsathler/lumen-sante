# Roadmap

Este espaço organiza a ordem de execução. Plugin Start, Character Selection, player-vehicle e Legacy Version foram concluídas por aceite do usuário; player-cellphone foi concluída em 15/12/2026 após validação ingame.

## Ordem definida

1. [Plugin Start](../milestones/concluidas/plugin-start.md)
2. [Character Selection](../milestones/concluidas/character-selection.md)
3. [player-vehicle](../milestones/concluidas/player-vehicle.md): Blista permanente por médico, blip e recuperação gratuita (concluída por aceite do usuário em 13/12/2026).
4. [Legacy Version](../milestones/concluidas/legacy-version.md): port com paridade funcional validada nas instalações locais Legacy e Enhanced; [viabilidade e diferenças](../arquitetura/legacy-version-viabilidade.md).
5. [player-cellphone](../milestones/concluidas/player-cellphone.md): concluída em 15/12/2026 após validação ingame do telefone próprio e do Maze Bank. Seu identificador histórico “Milestone 4” é preservado; esta lista define a ordem de execução.
6. [Medical Specialization — ULSA](../milestones/concluidas/medical-specialization.md): sistema acadêmico isolado para cursos, frequência e aulas no prédio. Encerrada por solicitação do usuário em 16/12/2026.
7. [Phone Notifications](../milestones/concluidas/phone-notifications.md) foi encerrada em 18/12/2026 com prévias, centro de notificações e contrato modular para apps.
8. [Time Adjustments](../milestones/concluidas/time-adjustments.md) foi encerrada em 18/12/2026 com a duração do dia e da noite multiplicada por quatro.
9. [Los Santos Health Program (LSHP)](../milestones/concluidas/lshp.md) foi concluída em 21/12/2026 com as configurações de hospital e saúde no telefone.
10. [Hospital Anchors](../milestones/concluidas/hospital-anchors.md): anchors e cenas para povoar o hospital, reposicionar cadeiras de consultório e validar acesso pela navmesh.
11. [phone-agenda](../milestones/concluidas/phone-agenda.md) reúne ULSA, oficina Ride4U e a escala oficial de plantões por médico. LS Real Estate depende de um horário de despertar publicado pelo produtor.
12. [medical-duty](../milestones/concluidas/medical-duty.md) — escala da equipe e do jogador, entrada no vestiário, Hora Extra, saída manual, avisos e agenda.
13. [clinical-working](../milestones/concluidas/clinical-working.md) — carreira médica de oito níveis, HUD e ordem geral “Colher Sangue”; encerrada por solicitação em 22/12/2026.
14. [patients-pilot](../milestones/concluidas/patients-pilot.md) — entregue em 27/12/2026. Ciclo autônomo e persistente de recepção, espera na Clínica, consulta com médico NPC e saída.
15. [patients-diseases](../milestones/em-andamento/patients-diseases.md) — catálogo inicial de dez doenças e atendimento autônomo NPC→NPC com diagnóstico, exames e tratamento.
16. [clinical-patient-assessment](../milestones/planejadas/clinical-patient-assessment.md) — analisar paciente no leito.
17. [clinical-temperature](../milestones/planejadas/clinical-temperature.md) — medir temperatura.
18. [blood-driver](../milestones/concluidas/blood-driver.md) — retirada na dispensa, coleta manual em primeira pessoa e consumo de uma agulha por amostra. Encerrada por solicitação do usuário em 26/12/2026.
   - [xray-mri](../milestones/em-andamento/xray-mri.md) — encaminhamento e exames de imagem em andamento.
19. [clinical-lab-delivery](../milestones/planejadas/clinical-lab-delivery.md) — levar amostra à pharmacy interna.
20. [clinical-records](../milestones/planejadas/clinical-records.md) — atualizar prontuário na recepção.
21. [clinical-documents](../milestones/planejadas/clinical-documents.md) — entregar documentação clínica.
22. [clinical-treatment](../milestones/planejadas/clinical-treatment.md) — tratar paciente.

A [ui-rework](../milestones/concluidas/ui-rework.md) foi entregue em 27/12/2026 com menus LemonUI e o plantão no LSHP.

A milestone em andamento é [patients-diseases](../milestones/em-andamento/patients-diseases.md), que acrescenta o ciclo procedural de doenças e tratamento autônomo NPC→NPC à consulta já existente.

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
