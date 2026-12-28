# Atendimento e progressão

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 3.5–3.7 e 3.10. **Status:** mecânicas centrais confirmadas; fórmulas e catálogo em aberto.

## Fluxo físico do atendimento

O primeiro piloto do rework de pacientes segue **entrada → recepção/conversa → Clínica → espera sentada → chamada pelo médico jogador → acompanhamento até um anchor de atendimento controlado pelo plugin → End visit → saída pela porta principal**. “Clínica” é a sala de emergência no primeiro andar. A ação **End visit** encerra a visita no sistema sem registrar cura ou alta clínica. O destino clínico específico para cada ação continua por definir. Atendimento em leito não equivale automaticamente a internação clínica; essa regra ainda será definida. Consulte a [decisão sobre recepção e leitos](../decisoes/recepcao-e-leitos.md) e a milestone [patients-pilot](../milestones/planejadas/patients-pilot.md).

## Diagnóstico acessível

O sistema define uma doença verdadeira por caso. O jogador investiga sintomas e recebe possibilidades diagnósticas. Exames descartam ou destacam possibilidades. Ele pode continuar a investigação até restar uma opção ou arriscar um diagnóstico antecipado, registrando sua escolha. O atendimento termina conforme as regras do caso, ainda a definir.

O jogo não deve exigir interpretação clínica detalhada, protocolos complexos ou conhecimento especializado. O catálogo de doenças, estágios, resultados numéricos e protocolos antigos precisa ser reavaliado antes de qualquer migração.

## Exames

O próprio jogador executa todos os exames. Enfermeiros NPCs não executam os exames em seu lugar. Interações físicas, animações e interfaces são possibilidades para o desenho de cada exame; não há exigência de um minigame complexo para todos. O processamento laboratorial após uma coleta feita pelo jogador ainda é proposta pendente.

## Grafo de passivas

O projeto terá um grafo interconectado de escala menor que a referência Path of Exile. O XP de missões alimenta a progressão. Passivas facilitam o trabalho e personalizam a experiência, podendo influenciar a investigação e a chance de falha de procedimentos. O conceito deve permitir passivas próprias de especialização no futuro. Nível de especialização determina elegibilidade para callouts; vantagens da build são um sistema distinto.

Exemplos expressos na fonte: melhorar a chance de descartar ou destacar doenças respiratórias ou oncológicas e reduzir a chance de falha na coleta sanguínea. Percentuais, custos, nós, conexões e fórmulas não foram definidos.

A frequência em um curso da ULSA poderá liberar elegibilidade para passivas daquela área antes da formação completa. O registro acadêmico e os efeitos das habilidades são tratados em [ULSA e formação acadêmica](universidade-ulsa.md); o conteúdo e a implementação dos efeitos permanecem futuros.

## Cirurgias

Procedimentos cirúrgicos estão fora do escopo atual. Uma formação e progressão próprias podem ser estudadas futuramente.
