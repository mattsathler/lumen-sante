# Atendimento e progressão

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 3.5–3.7 e 3.10. **Status:** mecânicas centrais confirmadas; fórmulas e catálogo em aberto.

## Fluxo físico do atendimento

O piloto [patients-pilot](../milestones/concluidas/patients-pilot.md) simula uma visita autônoma. O paciente passa pela recepção, aguarda sentado na Clínica do primeiro andar, é atendido por um médico NPC no consultório e sai pela porta principal. Consulte a [decisão revisada](../decisoes/recepcao-e-leitos.md).

## Diagnóstico acessível

O sistema de diagnóstico do jogador define uma doença verdadeira por caso. O jogador investiga sintomas e recebe possibilidades diagnósticas. Exames descartam ou destacam possibilidades. Ele pode continuar a investigação até restar uma opção ou arriscar um diagnóstico antecipado, registrando sua escolha. O atendimento termina conforme as regras do caso, ainda a definir.

O jogo não deve exigir interpretação clínica detalhada, protocolos complexos ou conhecimento especializado. O catálogo, os estágios, resultados numéricos e protocolos antigos do fluxo de diagnóstico do jogador precisam ser reavaliados antes de qualquer migração.

## Exames

No fluxo de diagnóstico do jogador, o próprio jogador executa os exames; NPCs não substituem o jogador nesse fluxo. Interações físicas, animações e interfaces são possibilidades para o desenho de cada exame; não há exigência de um minigame complexo para todos. O processamento laboratorial após uma coleta feita pelo jogador ainda é proposta pendente.

## Consulta autônoma NPC→NPC

A [decisão de doenças NPC](../decisoes/patients-diseases.md) e a milestone [patients-diseases](../milestones/em-andamento/patients-diseases.md) estendem o ciclo ambiental do [patients-pilot](../milestones/concluidas/patients-pilot.md): cada visita recebe doença verdadeira, queixa e background procedural, e um médico NPC de plantão conduz exames simulados, diagnóstico correto e tratamento sem o jogador. A cena sentada existente é mantida; os passos são registrados no `startup.log`. Esta simulação clínica é independente do diagnóstico e dos exames que o jogador fará em outro fluxo.

Na consulta NPC, resultados de exames podem eliminar possibilidades do diagnóstico interno do caso. Uma regra futura separada fará exames do jogador removerem doenças das opções de tratamento oferecidas ao jogador; essa filtragem não faz parte de `patients-diseases`.

## Grafo de passivas

O projeto terá um grafo interconectado de escala menor que a referência Path of Exile. O XP de missões alimenta a progressão. Passivas facilitam o trabalho e personalizam a experiência, podendo influenciar a investigação e a chance de falha de procedimentos. O conceito deve permitir passivas próprias de especialização no futuro. Nível de especialização determina elegibilidade para callouts; vantagens da build são um sistema distinto.

Exemplos expressos na fonte: melhorar a chance de descartar ou destacar doenças respiratórias ou oncológicas e reduzir a chance de falha na coleta sanguínea. Percentuais, custos, nós, conexões e fórmulas não foram definidos.

A frequência em um curso da ULSA poderá liberar elegibilidade para passivas daquela área antes da formação completa. O registro acadêmico e os efeitos das habilidades são tratados em [ULSA e formação acadêmica](universidade-ulsa.md); o conteúdo e a implementação dos efeitos permanecem futuros.

## Cirurgias

Procedimentos cirúrgicos estão fora do escopo atual. Uma formação e progressão próprias podem ser estudadas futuramente.
