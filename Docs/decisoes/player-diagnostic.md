# Diagnóstico e ciclo clínico do jogador

**Data:** 28/12/2026. **Origem:** respostas do usuário durante a criação e o refino de `player-diagnostic`.

## Decisões confirmadas

Em 28/12/2026, o usuário pediu arraste para LSHP, X-ray e MRI e fichas simultâneas por paciente em lugar da ficha única. A leitura remota permanece disponível. Novos pedidos exigem presença no consultório do jogador, substituindo pedidos remotos pela fila ou enfermaria.

Em 28/12/2026 o usuário pediu liberação do consultório na alta, dois apps simultâneos, atendimento de pacientes distintos por vários enfermeiros, laudos consultáveis sem o paciente e bloqueio de coleta nas macas da clínica. O término automático do plantão dá lugar à saída manual no trocador, com hora extra após o horário previsto.

Em 28/12/2026, o usuário restringiu as perguntas à interação com o paciente. O computador passa a exibir apenas as respostas. O encaminhamento permite cancelar e retornar ao lugar anterior ou sentar na maca do consultório. A própria internação deixa de bloquear a chamada de volta ao consultório.

Em 28/12/2026, o usuário pediu perguntas clínicas individuais com falas variadas e coerentes com cada caso em lugar do relato genérico. Pediu também ícones distintos e a suspensão da câmera ociosa durante o uso do computador.

| Tema | Decisão e impacto | Alternativa substituída |
|---|---|---|
| Pacientes aguardando | Clinic mantém uma lista fixa que já aguarda o jogador antes do plantão regular. Na hora extra, o jogador chama pacientes que ainda restam nessa lista. Não surgem visitas novas durante o plantão. | Admissões aleatórias contínuas ou fila criada somente depois de o jogador entrar no plantão. |
| Tamanho da lista | Nova configuração separada em LSHP → Settings, de 0 a 16, padrão 3. A quantidade fica congelada para a lista já criada. A capacidade física usa assentos da recepção e cinco posições em pé dedicadas. | Reutilizar o limite geral de pacientes do hospital ou depender apenas dos 16 assentos de paciente da recepção. |
| Quadro de tarefas | `Tratar Paciente` entra no conjunto possível dos três espaços existentes. Cada plantão seleciona três tipos distintos entre `collect`, `xray`, `mri` e `treat`; a seleção é persistida e não muda em Reload. `Tratar Paciente` pode não estar ativa. | Sempre ativar a tarefa, criar um quarto espaço ou deixar sua conclusão para outra milestone. |
| Reserva e fim do plantão | Visitas já chamadas e ainda em atendimento voltam ao ciclo NPC ao fim daquele plantão, na mesma identidade. Visitas não chamadas permanecem reservadas para uma possível hora extra; as que sobrarem ao fim da janela final voltam ao NPC. Nenhuma visita duplica. | Permitir que o fluxo NPC execute em paralelo, devolver toda a fila ao fim do plantão regular ou criar uma segunda visita para o mesmo paciente. |
| Entrevista | A avaliação clínica deste piloto é uma entrevista estruturada sobre sintomas e background. Não existe um exame físico separado de avaliação. | Adicionar outra interação física além das perguntas. |
| Exames | Resultados simulados numéricos em inglês com taxas e achados ou indicação de exame inconclusivo. | Exibir os códigos internos de resultado. |
| Eliminação | A lista suspensa mostra os diagnósticos compatíveis com os achados. | Duplicar a lista na janela de tratamento. |
| Diagnóstico | O jogador pode escolher ou alterar diagnóstico a qualquer momento, inclusive antes de haver um candidato único. A alta valida a escolha final. | Bloquear o diagnóstico até o último candidato ou diagnosticar automaticamente. |
| Prescrição e alta | O diagnóstico define a prescrição automática. Ao dar alta, o paciente sai e o LSHP guarda sucesso ou falha por médico. Apenas o acerto concede XP e conclui a tarefa quando ativa. | Seleção manual de tratamento ou recompensa duplicada. |
| Enfermaria | O paciente acompanha o jogador ou a enfermagem pelas rotas e escadas existentes. | Usar elevador ou teleporte entre salas. |
| Clinic | Janelas independentes e arrastáveis para fila, agenda, ficha com retrato, histórico, exames e tratamento. | Sete abas permanentes. |
| Ajustes do Clinic | Paciente ativo no topo; `Call patient` opera sobre a linha selecionada. Fechar Queue/Clinic ou levantar preserva fichas e a pilha de janelas. A ficha mostra a queixa desde a entrada e a conversa acrescenta detalhes. A janela se chama `Exams`; não há estados `Symptoms Saved`/`History Saved`, `Escort` genérico ou `Review diagnoses`. | Botões redundantes, queixa escondida até entrevista e perda da navegação ao sair do computador. |
| Revisão da ficha | O paciente em consulta aparece no topo da fila. Fechar Queue preserva as janelas de prontuário. Levantar e voltar ao computador mantém a pilha de janelas. | Descartar todas as janelas ao sair da cadeira. |
| Intake | Queixa e sintomas base aparecem no prontuário quando o paciente entra. A conversa acrescenta os detalhes estruturados. | Esconder tudo até o jogador interrogar o paciente. |
| Temperatura | Medição manual pelo menu de interação do paciente junto ao leito alinhado. | Completar pelo botão no computador enquanto está sentado. |
| Pedidos | A enfermagem busca o paciente e executa o lote em ordem de seleção, com retorno ao final. Temperatura, sangue, X-ray e MRI são delegáveis. A entrevista é manual. | Creditar tarefas de coleta ou imagem ao jogador por trabalho da enfermagem. |

## Detalhe técnico adotado para a agenda semanal

A configuração Clinic de 0–16 será aplicada por plantão regular e congelada quando a agenda da semana for criada. A implementação guarda casos futuros como dados e materializa visitas na recepção apenas dentro da janela de 30 minutos anterior ao plantão. A fila usa assentos livres de paciente e visitante, além de cinco posições em pé dedicadas. Uma fila parcialmente materializada já permite chamar os pacientes que encontraram lugar, enquanto o restante aguarda vaga. A fila diária existente continua atendendo hora extra e retorno ao ciclo NPC. O arquivo permanente `LumenSante/visits.json` preserva agenda, filas e visitas do hospital ao recarregar o plugin e ao reiniciar o GTA. As altas permanecem contabilizadas na fila do plantão mesmo depois que o paciente sai do mundo.

## Impacto técnico

- Persistir uma fila fixa por ciclo de plantão, com tamanho ajustável em LSHP e pacientes associados a visitas únicas.
- Manter o proprietário da visita explícito para impedir concorrência entre Clinic e médicos NPC.
- Persistir achados e candidatos no estado da visita. A decisão final e a prescrição permanecem editáveis até a alta.
- Creditar o plantão e publicar push de erro com chaves estáveis baseadas na visita para suportar Reload.
- Persistir três tipos distintos escolhidos de quatro tipos de tarefa por plantão, mantendo a lista estável durante Reload.
- Reconciliar visitas já chamadas para NPC ao fim do plantão e devolver a fila restante somente quando termina a janela de hora extra.
- Guardar os casos e identidades agendados para cada dia da semana. Materializar uma visita por paciente na recepção no período pré-plantão e evitar regenerá-la depois de Reload.
- Expandir âncoras físicas de espera com assentos de visitante livres e posições em pé, sem depender da ocupação total da população NPC para chamar a fila Clinic.

Consulte o [plano detalhado em player-diagnostic](../milestones/em-andamento/player-diagnostic.md).
