# Atendimento e progressão

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 3.5–3.7 e 3.10. **Status:** mecânicas centrais confirmadas; fórmulas e catálogo em aberto.

## Fluxo físico do atendimento

O piloto [patients-pilot](../milestones/concluidas/patients-pilot.md) simula uma visita autônoma. O paciente passa pela recepção, aguarda sentado na Clínica do primeiro andar, é atendido por um médico NPC no consultório e sai pela porta principal. Consulte a [decisão revisada](../decisoes/recepcao-e-leitos.md).

## Diagnóstico acessível

O sistema de diagnóstico do jogador define uma doença verdadeira por caso. O jogador investiga sintomas e recebe possibilidades diagnósticas. Exames descartam ou destacam possibilidades. Ele pode continuar a investigação até restar uma opção ou arriscar um diagnóstico antecipado, registrando sua escolha. O atendimento termina conforme as regras do caso, ainda a definir.

No piloto de `player-diagnostic`, a alta compara o diagnóstico e o tratamento salvos com a doença verdadeira. Se ambos corresponderem, conclui a tarefa ativa `Tratar Paciente` e concede a recompensa de carreira uma vez. Se algum estiver incorreto, a visita termina com uma notificação de erro e sem recompensa. O jogo não exige interpretação clínica detalhada, protocolos complexos ou conhecimento especializado. Os achados de exame são abstratos, determinísticos e não usam valores médicos reais.

## Exames

O médico entrevista o paciente pessoalmente e consulta as respostas no prontuário. Durante o encaminhamento, a tecla K devolve o paciente à última cadeira, maca ou cama ocupada. As quatro macas dos consultórios recebem pacientes sentados. O médico pode selecionar o paciente internado no Clinic e usar Call patient para trazê-lo de volta ao consultório quando estiver livre de exames.

No Clinic, o jogador pode conduzir o paciente e executar exames ou solicitar à enfermagem que o busque na recepção e o acompanhe até a enfermaria ou a sala de imagem. A queixa e os sintomas iniciais são registrados na chegada; a conversa revela detalhes. Na medição manual, o médico mede a temperatura junto a um leito com o paciente deitado; a enfermagem também pode realizá-la quando incluída em um pedido. Sangue e imagem seguem pelos fluxos manuais ou de enfermagem. Ambos os caminhos registram os resultados na ficha. Só a execução manual conta para as tarefas de coleta e imagem.

## Consulta autônoma NPC→NPC

A [decisão de doenças NPC](../decisoes/patients-diseases.md) e a milestone [patients-diseases](../milestones/concluidas/patients-diseases.md) estendem o ciclo ambiental do [patients-pilot](../milestones/concluidas/patients-pilot.md): cada visita recebe doença verdadeira, queixa e background procedural, e um médico NPC de plantão conduz exames simulados, diagnóstico correto e tratamento sem o jogador. A cena sentada existente é mantida; os passos são registrados no `startup.log`. Esta simulação clínica é independente do diagnóstico e dos exames que o jogador fará em outro fluxo.

Na consulta NPC, resultados de exames podem eliminar possibilidades do diagnóstico interno do caso. A milestone [player-diagnostic](../milestones/em-andamento/player-diagnostic.md) estende essa filtragem aos diagnósticos possíveis do jogador. A lista de diagnósticos fica no seletor. A escolha preenche o tratamento automaticamente. A alta registra o resultado na aba Notifications do LSHP.

## Grafo de passivas

O projeto terá um grafo interconectado de escala menor que a referência Path of Exile. O XP de missões alimenta a progressão. Passivas facilitam o trabalho e personalizam a experiência, podendo influenciar a investigação e a chance de falha de procedimentos. O conceito deve permitir passivas próprias de especialização no futuro. Nível de especialização determina elegibilidade para callouts; vantagens da build são um sistema distinto.

Exemplos expressos na fonte: melhorar a chance de descartar ou destacar doenças respiratórias ou oncológicas e reduzir a chance de falha na coleta sanguínea. Percentuais, custos, nós, conexões e fórmulas não foram definidos.

A frequência em um curso da ULSA poderá liberar elegibilidade para passivas daquela área antes da formação completa. O registro acadêmico e os efeitos das habilidades são tratados em [ULSA e formação acadêmica](universidade-ulsa.md); o conteúdo e a implementação dos efeitos permanecem futuros.

## Cirurgias

Procedimentos cirúrgicos estão fora do escopo atual. Uma formação e progressão próprias podem ser estudadas futuramente.
