# player-diagnostic

**Status:** entregue por aceite do usuário em 2026-12-29. **Refino concluído:** 2026-12-28.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-28.

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-29.



## Objetivo

Permitir que o médico jogador assuma pacientes durante um plantão, investigue sintomas e histórico, solicite e execute exames, diagnostique uma doença, registre tratamento e dê alta. O ciclo completo fica visível no app Clinic do AstraOS e usa os dez casos de `patients-diseases`.

## Escopo

- Preparar uma lista fixa de visitas antes do plantão regular e reservar seus pacientes ao jogador no app **Clinic**. Médicos NPC não assumem essa lista. A hora extra chama pacientes restantes da mesma fila. Outras visitas continuam no ciclo NPC→NPC de `patients-diseases`.
- Criar e persistir os agendamentos de cada plantão regular da semana atual. O tamanho Clinic de LSHP vale por plantão e fica congelado quando a agenda semanal é criada. Agendamentos futuros permanecem como dados e viram visitas na recepção dentro da janela pré-plantão.
- Ao encerrar um plantão com paciente em atendimento, devolver essa visita ao ciclo NPC→NPC na mesma identidade, preservando doença, queixa, background e resultados já salvos. Pacientes ainda não chamados permanecem na fila congelada para uma possível hora extra; ao encerrar a janela final, os que restarem voltam ao ciclo NPC. Não criar visita duplicada.
- No app Clinic, listar quem aguarda atendimento e permitir chamar o paciente selecionado para o consultório da estação em que o jogador está usando o computador.
- Na estação, consultar as respostas na ficha. Perguntar sobre sintomas, trabalho e histórico recente pelo menu de interação com o paciente.
- Permitir selecionar e registrar o diagnóstico a partir das doenças ainda possíveis no caso. Um diagnóstico selecionado permanece na ficha e pode ser revisto antes da alta.
- Permitir a avaliação clínica por entrevista e a execução manual ou pela enfermagem de temperatura, coleta de sangue, Raio X e MRI. Os resultados de cada exame são salvos na ficha e removem doenças incompatíveis da lista até sobrar uma.
- Usar os fluxos físicos existentes para coleta, Raio X e MRI. O paciente pode seguir o jogador por rotas e escadas existentes até um leito. O jogador pode colher sangue no leito ou encaminhar o paciente a uma cama livre da enfermaria do segundo andar.
- Permitir prescrever e salvar o tratamento na ficha do paciente pelo app Clinic.
- Permitir dar alta pelo menu de interação junto ao paciente. Comparar diagnóstico e tratamento prescritos com a doença verdadeira. Se ambos estiverem corretos, creditar a recompensa de carreira uma vez e concluir a tarefa ativa **Tratar Paciente**, quando existir. Se algum estiver incorreto, encerrar a visita e enviar uma push notification informando o erro, sem crédito de tarefa ou XP.
- Preservar caso, sintomas/background, resultados, diagnóstico, prescrição e estado de internação durante Reload do plugin até a alta ou um caminho de cancelamento aprovado.
- Liberar a visita, cama, estação e recursos de acompanhamento após alta, remoção do paciente, cancelamento, fim do plantão, troca de médico ou unload.

## Dependências

- [patients-diseases](../concluidas/patients-diseases.md): catálogo de dez doenças, queixas, background e ações genéricas de tratamento.
- [AstraOS](../concluidas/astra-os.md): sessão do computador e instalação dos apps.
- [blood-driver](../concluidas/blood-driver.md): coleta física de sangue, reserva e recuperação da sessão.
- [xray-mri](../em-andamento/xray-mri.md): acompanhamento, mesas, sessão de exame e consoles. Esta milestone acrescenta resultados diagnósticos às sessões.
- [clinical-working](../concluidas/clinical-working.md) e [medical-duty](../concluidas/medical-duty.md): plantão, tarefas, pontuação e carreira.
- [Hospital Anchors](../concluidas/hospital-anchors.md) e [Eclipse Hospital Navigation](../concluidas/eclipse-hospital-navigation.md): consultórios, leitos, enfermaria e navegação.

## Exclusões explícitas

- Mais de dez doenças, internação prolongada, evolução de doença ou efeitos médicos em atributos GTA.
- Diagnóstico automático ou seleção automática de tratamento pelo plugin.
- Prescrever medicamento e dose específicos sem mapeamento aprovado.
- Elevador ou teleporte de paciente entre andares. A proposta usa rotas e escadas existentes.
- Gravação de histórico clínico permanente depois que a visita recebe alta, salvo campos já retidos por carreira/plantão.
- Atendimento de pacientes fora do plantão ativo do jogador pelo app Clinic. Nesses períodos vale o comportamento NPC existente.

## Decisões confirmadas

- Durante um plantão regular, o Clinic apresenta uma lista fixa de pacientes que já aguardam atendimento. Na hora extra, o jogador chama pacientes que ainda restam nessa fila. Não entram pacientes novos no meio do plantão.
- O tamanho dessa lista é uma configuração separada em LSHP → Settings, entre 0 e 16 pacientes, com padrão 3. A fila usa assentos livres da recepção e posições de espera em pé dedicadas, sem depender de todos os assentos de paciente estarem livres.
- A entrevista estruturada de sintomas e background é a avaliação clínica deste piloto. Não há uma ação separada de exame físico para avaliar.
- O jogador pode registrar um diagnóstico em qualquer momento, mesmo enquanto ainda restam várias doenças possíveis, e pode corrigi-lo antes da alta. A visita só compara os valores finais salvos na alta.
- Os achados são numéricos e simulados ou inconclusivos. A lista suspensa mostra apenas diagnósticos compatíveis e preenche o tratamento automaticamente.
- A alta exige diagnóstico e tratamento correspondentes à doença verdadeira. Um resultado correto concede a recompensa de carreira uma vez e conclui **Tratar Paciente** se estiver ativa. Se algum estiver errado, o paciente sai e recebe aviso no telefone, sem tarefa/XP.
- `Tratar Paciente` é adicionada ao conjunto de tarefas possíveis dos três espaços existentes no quadro. Ela pode não estar ativa em um plantão. A tarefa e o XP usam a regra atual de recompensa.
- Ao criar o quadro de cada plantão, escolher três tipos distintos entre `collect`, `xray`, `mri` e `treat`. Persistir a escolha com o plantão; Reload não sorteia novamente nem abre um quarto espaço.

## Matriz determinística de achados

Os códigos A e B continuam internos para manter os dados salvos. A interface apresenta os achados simulados do exame ou indica ausência de alterações. A ordem das colunas é entrevista, temperatura, sangue, Raio X e MRI.

| Doença | Avaliação | Temperatura | Sangue | Raio X | MRI |
|---|---|---|---|---|---|
| `common-cold` | A | A | A | A | A |
| `mild-influenza` | B | B | B | B | B |
| `seasonal-rhinitis` | A | A | A | A | B |
| `mild-sinusitis` | B | B | B | B | A |
| `acute-otitis` | A | A | A | B | A |
| `conjunctivitis` | B | B | B | A | B |
| `mild-reflux` | A | A | B | A | A |
| `mild-gastroenteritis` | B | B | A | B | B |
| `migraine` | A | B | A | A | A |
| `contact-dermatitis` | B | A | B | B | B |

Os resultados são IDs internos de jogo apresentados em inglês. Eles servem apenas para particionar os dez diagnósticos. Não afirmam sensibilidade, especificidade, valor clínico ou eficácia de exame real. A combinação das cinco colunas é única por doença. Cada resultado mantém o caso verdadeiro entre os candidatos.

## Fluxo proposto

1. Antes do plantão, a fila Clinic apresenta a lista fixa do tamanho configurado. As visitas permanecem reservadas ao jogador e não aparecem na fila dos médicos NPC.
2. No computador de um consultório, o jogador abre **Clinic**, chama o paciente selecionado e abre a ficha quando ele chega.
3. A queixa e os sintomas iniciais ficam registrados ao entrar no hospital. Pela interação, o jogador pergunta por detalhes dos sintomas e pelo histórico. A entrevista registra a avaliação no caso.
4. O jogador pede exames pela ficha e realiza as sessões físicas que exigem sua participação. Temperatura só pode ser medida diretamente pelo médico junto a um leito com o paciente deitado. Cada resultado salvo atualiza apenas a lista de diagnósticos possíveis. A doença verdadeira nunca é excluída.
5. O jogador seleciona um diagnóstico, revisa o tratamento automático e salva o plano.
6. O jogador pode conduzir o paciente até um leito disponível, colher sangue ou levá-lo pela rota existente à enfermaria do segundo andar.
7. Perto do paciente, o menu de interação oferece alta. A validação compara doença verdadeira, diagnóstico e tratamento salvo antes de liquidar tarefa/XP ou publicar a notificação de erro.
8. A visita só é removida depois que o desfecho e a notificação/recompensa correspondente estiverem salvos.
9. O paciente em atendimento aparece no topo da fila e pode ser aberto pela própria linha. `Call patient` atua apenas sobre a linha selecionada e não há ação separada `Resume visit`.
10. Fechar a janela Queue ou o app Clinic mantém fichas e janelas filhas abertas. Sair e voltar ao computador restaura a pilha de janelas do Clinic.
11. A ficha não exibe os rótulos `Symptoms Saved`/`History Saved`, o botão genérico `Escort` nem o atalho `Review diagnoses`. A janela se chama `Exams`.

## Plano arquitetural para implementação

### Janelas e autorização dos pedidos

- AstraOS guarda posições por app na sessão e aplica o mesmo deslocamento ao desenho, aos cliques e aos indicadores. Arrastar a barra limita a janela ao monitor.
- ClinicDesktop mantém uma ficha por visita aberta, com posição e foco próprios. Reabrir a mesma visita traz a ficha à frente. O fim do atendimento remove as janelas vinculadas. Os laudos permanecem disponíveis.
- HospitalPopulation confere a presença do paciente ativo no consultório da estação antes de habilitar e novamente antes de gravar pedidos. Recepção, trajeto e enfermaria permitem consulta dos registros. Preservar cancelamentos, resultados e pedidos já enviados.
- [x] No GTA, arrastar LSHP, X-ray e MRI, verificar os controles, abrir e mover duas fichas, alternar entre elas e solicitar exames somente para o paciente presente.

### Alta, laudos, enfermagem e jornada

- VisitBook deixa de reservar a sala na alta, preservando os dados de saída. NurseExams coordena um atendimento por enfermeiro disponível e reserva paciente, leito e aparelho durante cada etapa. A maca da clínica não permite coleta.
- AstraOS mantém os dois apps em camadas e dá foco por clique. Clinic oferece um arquivo de laudos e uma janela de documento por resultado selecionado. PatientExamRecord guarda autoria e data. O arquivo reúne visitas em andamento e exames das últimas 100 altas no histórico do médico.
- DutySchedule mantém o ponto aberto até o trocador. ClinicalCareer separa remuneração e pontos do período excedente com o adicional de hora extra. A transição preserva a visita e as tarefas.
- [x] Conferir no GTA duas chamadas consecutivas na mesma sala, apps sobrepostos, enfermeiros em paralelo, bloqueio de coleta na maca, laudos com paciente ausente e saída no trocador após o horário.

### Encaminhamento e retorno

- ImagingSession oferece cancelamento durante o encaminhamento e devolve o paciente ao último lugar confirmado. HospitalPopulation usa os quatro pontos Couch do Eclipse como macas com o paciente sentado.
- A entrevista acontece exclusivamente na interação. O Clinic exibe somente as respostas registradas.
- VisitBook permite chamar a própria visita internada para uma sala livre. O leito permanece reservado até a chegada e serve de destino de retorno se a rota falhar.
- [x] No GTA, cancelar a partir de cadeira e leito, sentar nas macas, conferir notas de entrevista e chamar paciente internado com e sem outras pessoas na fila.

### Entrevista dirigida e computador

O menu do paciente oferece perguntas sobre sintomas e histórico. A apresentação do caso determina as respostas simuladas. O ID da visita varia as falas e o VisitBook salva as perguntas respondidas. A avaliação continua usando a matriz existente. AstraOS reinicia o temporizador da câmera ociosa durante o uso e carrega ícones distintos da Pixel Icon Library.

- [x] Conferir no GTA a câmera durante uma sessão longa, ícones distintos, conversa sentada e no leito, respostas de casos semelhantes e consulta das respostas após Reload.

### Ajustes de interação

- A linha do paciente ativo aparece primeiro na fila com estado da consulta. `Open patient` abre essa linha e `Call patient` chama somente uma visita selecionada que ainda aguarda atendimento.
- Queixa e sintomas de intake ficam visíveis na ficha ao materializar a visita. A pergunta de sintomas revela detalhes no mesmo registro.
- ClinicDesktop e a pilha de janelas vivem além do renderer de cadeira. Fechar Queue ou Clinic não descarta as janelas de prontuário. Voltar ao computador restaura as janelas e a seleção. Fechar ficha só remove as janelas filhas dela.
- Na medição manual, temperatura só registra quando o médico interage com o paciente deitado em uma cama de paciente alinhada. A enfermagem pode executá-la quando estiver em um pedido; o app não conclui a medição manual.
- A ficha mostra a queixa desde a entrada e acrescenta detalhes após a conversa. Não há rótulos de estado salvo, botão genérico Escort nem link Review diagnoses.
- A janela de exames usa o nome `Exams`.
- [x] Verificar prioridade do paciente ativo, fila selecionada, fechamento independente, pilha após levantar e sentar, intake, detalhes por conversa e temperatura à beira do leito no GTA.

### Revisão de atendimento e alta

- `VisitBook` valida a visita selecionada na fila e deriva o tratamento do diagnóstico. `ClinicDesktop` reduz as dimensões, incluindo áreas de clique e retrato.
- `HospitalVisits` aguarda a saída da cadeira antes de iniciar o percurso até a porta. O LSHP guarda os desfechos por médico e visita, acessíveis no telefone e no computador.
- [x] Conferir no GTA chamada específica, resultados, plano automático, saída do consultório e histórico após recarga.

### Clinic em janelas (substitui a navegação em abas)

- A fila é a janela principal. Agenda, ficha, histórico, exames e plano de tratamento abrem em janelas arrastáveis com foco por clique. Fechar uma janela preserva a seleção e a rolagem da anterior. A troca de paciente descarta rascunhos da visita anterior.
- `ClinicDesktop` controla foco, arraste, seleção e rascunhos. `AstraArtwork` compõe as janelas e `AstraOsRenderer` encaminha o mouse e gerencia a foto nativa do ped, com iniciais enquanto indisponível. O formulário de tratamento confirma diagnóstico e prescrição juntos.
- `VisitBook` persiste a seleção de exames em ordem de clique junto da reserva do paciente. `NurseExams` grava cada resultado e continua com o mesmo enfermeiro até finalizar os pedidos. A execução manual continua disponível e a entrevista permanece manual.
- [x] No GTA, verificar sobreposição, arraste, foto, fechamento, troca de paciente, agenda, confirmação do plano, exames em ordem, retorno único e recarga entre exames.

### Encaminhamento pela enfermagem

- O Clinic oferece execução manual direta e pedido à enfermagem para temperatura, sangue, X-ray e MRI. A avaliação continua sendo a entrevista do jogador.
- `VisitBook` salva o pedido e a devolução à recepção na mesma gravação. A consulta fica livre. A internação mantém o leito. O pedido permanece recuperável após recarga ou falha de navegação.
- `HospitalPopulation` reserva um enfermeiro do turno e o destino, busca o paciente, acompanha a pé até a enfermaria ou sala e o traz de volta. O resultado exige presença dos dois no destino. A chamada pula pedidos em andamento e prioriza retornos.
- `PatientExamRecord` guarda a autoria do resultado para que `ClinicalRuntime` não credite coleta ou imagem delegada, inclusive após recarga.
- [x] Validar no GTA a busca na recepção, consulta seguinte, escolta de ida e volta, cancelamento, retomada após recarga, resultado sem crédito e execução manual com crédito.

### Estado e propriedade

- `VisitBook` continua sendo o dono do ID da visita e do ciclo ambiental. A versão v4 acrescenta um estado de atendimento do jogador ao registro da mesma visita. A migração v3 preenche esse estado sem sortear outra doença.
- `PatientCase` existente continua sendo a fonte canônica da doença verdadeira, queixa e background. `PlayerClinicalCase` guarda exclusivamente ações do jogador, exames, resultados, candidatos, diagnóstico, prescrição, leito, proprietário, alta e liquidação.
- Cada visita tem um modo de proprietário persistido (`NPC`, `PlayerQueue`, `PlayerCalled`, `PlayerFollowing`, `PlayerExam`, `PlayerWard`, `ReturningToNPC` ou `Discharged`). Só o proprietário atual pode avançar a visita ou reservar seu ped.
- `HealthSettings` guarda `ClinicQueueSize` separadamente de `PatientLimit`. A agenda semanal persiste um tamanho congelado e um agendamento por paciente em cada plantão regular.
- `VisitBook` persiste a semana, identidades, nomes, modelos e `PatientCase` completos dos agendamentos. O ID do agendamento é também o ID da futura `Visit`, preservando identidade e doença após Reload.
- Agendamentos futuros não ocupam anchors nem contam como visitas ativas. Na janela de 30 minutos antes de cada plantão, `HospitalPopulation` materializa os agendamentos daquele dia nos lugares da recepção e os vincula à fila Clinic. Admissões NPC reservam somente os lugares físicos do plantão próximo.
- Alterar `ClinicQueueSize` depois que a agenda semanal existe aplica-se à semana seguinte. Dias sem plantão não recebem agendamentos. Casos materializados seguem o ciclo atual de hora extra, alta e handoff ao NPC.
- A preparação da fila acontece antes de o jogador bater ponto no plantão regular do dia. O coordenador reserva os IDs das visitas e lugares físicos da recepção; admissões NPC respeitam esses lugares enquanto estiverem reservados. A lista preparada é imutável até consumir seus pacientes ou encerrar seu ciclo.
- A configuração por médico define o tamanho dos agendamentos semanais, entre 0 e 16 por plantão regular. Na janela de 30 minutos, as visitas agendadas são materializadas nas âncoras da recepção. Admissões NPC não ocupam as vagas reservadas. Não há reposição durante o turno.
- A fila física usa assentos de paciente e visitante livres na recepção, além de cinco posições em pé. Pacientes agendados mantêm a mesma identidade em qualquer posição e podem ser chamados enquanto outros ainda aguardam um ponto livre.
- Ao fim de um plantão regular, `ClinicalRuntime` salva a transferência de cada caso já chamado para `ReturningToNPC` antes de liberar o jogador. `HospitalVisits` conduz o mesmo ped e ID de visita de volta a uma vaga segura da fila NPC, preservando o caso canônico e resultados do jogador. Pacientes ainda não chamados mantêm `PlayerQueue` para a hora extra. No fim da última hora extra ou da janela do dia, as visitas restantes são liberadas ao ciclo NPC. Nenhuma visita é admitida de novo.

### App Clinic e interações

- `AstraOsAppRegistry` identifica Clinic como app das estações clínicas `Doctor-*`. As estações de Raio X e MRI continuam instalando apenas os apps de imagem autorizados por AstraOS.
- `AstraOsRenderer` recebe um modelo de visualização imutável do app. O controlador de Clinic em `ClinicalRuntime` entrega ações tipadas para chamar paciente selecionado, abrir perguntas, solicitar exame, registrar diagnóstico, prescrever ou acompanhar paciente.
- `AstraOsRuntime` continua dono da cadeira, estação, foco e ciclo de abertura. Clinic não chama natives diretamente e não duplica reserva de sessão no desktop.
- Perguntas de sintomas/background leem os campos de apresentação do mesmo `PatientCase`. A ficha nunca lê nem expõe `DiseaseId` verdadeiro. O diagnóstico escolhido permanece separado da verdade oculta.

### Evidências e exames

- A matriz de resultados utiliza IDs estáveis. O Clinic apresenta um valor numérico simulado por visita e achado ou informa que o exame foi inconclusivo.
- `PlayerClinicalCase` inicia com os dez IDs de doença. Cada resultado confirmado conserva somente definições com o mesmo resultado esperado para aquele tipo. A validação proíbe remover a doença verdadeira e exige uma assinatura total única para as dez definições.
- `ClinicalRuntime` persiste o resultado diagnóstico antes de publicar a ficha atualizada. Repetir X-ray/MRI pode repetir o procedimento físico conforme o contrato existente, mas não duplica o resultado por visita nem a pontuação do quadro.
- Sangue usa `BloodDraw` e a seringa existente. X-ray/MRI usam `ImagingSession` e o contrato de computador atual. Avaliação e temperatura acrescentam interações do jogador e persistem seus resultados abstratos no mesmo registro.

### Fila, consulta e enfermaria

- `DutyRuntime` comunica início/fim do plantão a `ClinicalRuntime`. A lista fixa fica reservada à Clinic antes do turno. Visitas fora dessa lista continuam no ciclo NPC→NPC.
- `HospitalPopulation` mantém ped, lugares e reserva. `HospitalVisits` pausa sem apagar as visitas de propriedade do jogador. Clinic chama o paciente selecionado para o `Office-*` correspondente à estação utilizada.
- `ImagingSession` fornece o padrão de acompanhamento a pé. O fluxo da ficha escolhe um destino válido entre as salas de exame, camas existentes e camas `UpperWard-*` do segundo andar. A rota não teleporta o ped; falha de rota mantém o caso e oferece retorno seguro.
- A reserva do paciente permanece exclusiva entre Clinic, exames, trânsito e leito. `BedAvailable` e os anchors existentes validam a vaga antes de deitar/internar.

### Alta, pontuação e notificação

- A alta cria um resultado de desfecho persistido por `VisitId`. Diagnóstico e tratamento são comparados separadamente com a definição verdadeira do catálogo.
- `ClinicalCareer` recebe uma chave idempotente por visita para creditar a recompensa de carreira uma única vez após alta correta. Se a tarefa `treat` estiver ativa, também marca sua conclusão sem duplicar a recompensa. Sem essa tarefa, registra o desfecho e a recompensa, sem criar progresso retroativo de tarefa.
- O quadro mantém três posições. `treat` entra no conjunto de tarefas possíveis junto de `collect`, `xray` e `mri`; a lista escolhida fica persistida no plantão e não cria uma quarta posição.
- Ao iniciar um plantão novo, o gerador escolhe três tipos distintos entre os quatro tipos disponíveis. A seleção é salva junto aos `ClinicalBoardTask` do plantão; a recuperação de estado reutiliza exatamente esses três tipos.
- Falha diagnóstica ou terapêutica grava um estado de aviso pendente. O publisher de `PhoneNotificationService` recebe o app Clinic e uma ID estável baseada na visita. O aviso e o crédito ficam em uma pequena rotina de reconciliação após Reload.
- Só depois de persistir o desfecho e liquidar seus efeitos `VisitBook` libera paciente, cama, sala e controle do ator. Falha de gravação conserva a visita e torna a operação repetível pela mesma chave.

### Verificações e dependências

- Testes sem GTA cobrem a migração v3→v4, propriedade exclusiva, matriz completa, filtro de candidatos, diagnóstico antecipado, caso e tratamento, cenários de alta, handoff NPC e reconciliação idempotente de XP/push.
- Builds Legacy e Enhanced usam `scripts/Build-Plugin.ps1`. Não inferir comportamento de navegação, animação, cena de cama ou natives Enhanced por build ou teste gerenciado.
- A validação ingame deve provar o trajeto no Eclipse 1.6, especialmente consultórios, X-ray/MRI e subida real à `UpperWard`.

## Comportamento observável e critérios de aceite

1. Antes do plantão regular, o app Clinic apresenta a lista fixa de pacientes. Nenhum médico NPC inicia atendimento dessas visitas.
2. Um computador em um consultório chama o paciente selecionado para sua sala. A chamada mantém um único paciente, consultório e sessão reservados.
3. A ficha mostra nome, queixa/sintomas de intake, faixa etária, rotina/profissão, histórico breve, exames solicitados/concluídos, resultados, diagnóstico e tratamento prescrito.
4. Perguntar sobre sintomas ou background retorna apenas os campos pertinentes do caso, sem revelar a doença verdadeira diretamente.
5. Cada resultado de exame é salvo uma vez e remove apenas doenças incompatíveis. Depois da sequência necessária, resta a doença verdadeira como única possibilidade.
6. O jogador pode corrigir o diagnóstico e salvar a prescrição automática antes da alta. Depois da alta, o desfecho não pode ser alterado ou recompensado novamente.
7. Temperatura é medida pelo médico quando o paciente repousa num leito. O paciente segue o jogador a pé até áreas e leitos válidos. O percurso ao segundo andar usa rota navegável existente e não teleporta o paciente.
8. A coleta, Raio X e MRI existentes podem ser executados no mesmo paciente durante a visita, e seus resultados ficam associados à ficha correta.
9. Uma cama ocupada, sala/console ocupado, paciente removido ou rota indisponível bloqueia a ação com estado recuperável. Cancelar o acompanhamento não encerra a visita.
10. Alta com diagnóstico e tratamento corretos salva o desfecho, completa a tarefa ativa **Tratar Paciente** se houver e credita o XP correspondente uma vez.
11. Alta com diagnóstico ou tratamento incorreto salva o desfecho e publica uma única push notification com erro. Não concede conclusão da tarefa nem XP.
12. Se não houver tarefa ativa **Tratar Paciente**, uma alta correta ainda concede a recompensa de carreira uma vez, sem criar uma ordem retroativa.
13. Pacientes reservados ao Clinic não são assumidos por médicos NPC durante Reload, falta de computador, sessão inválida ou ausência temporária do jogador enquanto aguardam a hora regular ou extra. Falha que não possa ser recuperada conserva a visita sem alta automática.
14. Fim do plantão, troca de perfil, unload, falha de save e remoção de ped liberam sala, leito, controles e recursos temporários sem perder etapa já salva. A fila não chamada fica reservada para a hora extra e só é liberada ao NPC quando sua janela termina.
15. Fora do plantão ativo do jogador, pacientes continuam pelo ciclo NPC→NPC da milestone `patients-diseases`.
16. Encerrar um plantão devolve ao ciclo NPC→NPC cada visita já chamada e ainda não concluída, com mesma identidade, doença e evidências persistidas. Visitas não chamadas continuam reservadas para a hora extra; após a janela final, as restantes retornam ao NPC. Não há visita duplicada nem crédito de tarefa/XP do jogador sem alta correta.
17. A fila Clinic respeita a configuração LSHP separada de 0–16, padrão 3. Alterar a configuração não redimensiona uma lista já criada. Hora extra só chama pacientes restantes da fila.
18. Cada plantão mostra exatamente três tarefas distintas escolhidas entre coleta, X-ray, MRI e Tratar Paciente. A lista de tarefas fica estável após Reload e pode não incluir Tratar Paciente.
19. A agenda Clinic contém pacientes para cada plantão regular restante da semana. Reload conserva identidade, doença, queixa e background dos agendamentos futuros e das visitas ainda não atendidas.
20. A fila Clinic pode ocupar os assentos de recepção livres e posições em pé dedicadas. Lotação dos assentos não impede materializar ou chamar pacientes enquanto houver outra posição livre.
21. Quando a chamada estiver desabilitada, o Clinic informa se falta plantão ativo, fila de hoje, paciente pronto, dados carregáveis, estação válida ou sala livre. Um vínculo salvo para fila ausente/expirada volta a ser associado à fila atual do plantão.

## Checklist de implementação

- [x] Implementar a matriz de achados genéricos documentada para entrevista/avaliação, temperatura, sangue, Raio X e MRI. Cada resultado filtra apenas candidatos diagnósticos, sem usar valores médicos reais.
- [x] Adicionar à LSHP Settings uma configuração Clinic independente de 0–16, padrão 3, e congelar seu valor por lista/plantão.
- [x] Incluir `treat` como tipo possível entre as três tarefas do quadro. Preservar a seleção do plantão após Reload e permitir que um plantão não tenha a tarefa ativa.
- [x] Escolher três tipos distintos dos quatro tipos de tarefa ao criar cada plantão, salvar a seleção antes de exibi-la e não rerrolar durante reparo/migração ou Reload.
- [x] Criar estado persistente de atendimento do jogador por visita, incluindo dono, fila, sala, exames, conjunto de possibilidades, diagnóstico, prescrição, internação e alta.
- [x] Criar uma lista fixa antes do plantão regular e selecionar os pacientes restantes dessa fila para hora extra, sem admissions durante o plantão.
- [x] Salvar identidade e `PatientCase` para cada agendamento dos plantões regulares da semana e materializar cada visita somente na janela pré-plantão correspondente.
- [x] Expandir as posições físicas da fila Clinic com assentos de visitante livres e cinco pontos em pé na recepção. Permitir materialização parcial e chamadas sem esperar a lotação completa.
- [x] Exibir no Clinic o motivo atual que bloqueia a chamada do paciente selecionado.
- [x] Recuperar associação de fila diária ausente/expirada a partir da fila do plantão e diferenciar fila indisponível de arquivo de visitas bloqueado.
- [x] Integrar visitas da lista ao ciclo do hospital e impedir reserva simultânea por jogador e médicos NPC.
- [x] Implementar a lista Clinic no AstraOS com fila, próxima chamada, paciente em atendimento e ficha médica.
- [x] Mostrar o paciente ativo no topo, remover Resume visit e chamar apenas o paciente selecionado.
- [x] Preservar fichas e pilha de janelas ao fechar Queue/Clinic e ao sair e voltar à cadeira.
- [x] Mostrar a queixa no intake, remover os controles de estado salvos/Escort e o atalho redundante de diagnósticos, e renomear Examinations para Exams.
- [x] Implementar ações da ficha para perguntas de sintomas/background, exames, diagnóstico e tratamento.
- [x] Conectar avaliação e temperatura às interações apropriadas e registrar resultados estáveis por visita.
- [x] Restringir a medição manual da temperatura ao menu de interação junto a um paciente deitado em leito.
- [x] Integrar resultados de sangue, Raio X e MRI aos registros físicos existentes, preservando reserva, cancelamento e idempotência.
- [x] Implementar acompanhamento do paciente a pé entre consultório, exame, leito e enfermaria do segundo andar usando as rotas existentes.
- [x] Implementar seleção/reserva de leitos, estado de internação e retorno seguro quando o leito ou a rota não estiverem disponíveis.
- [x] Integrar alta ao menu próximo do paciente e comparar diagnóstico e tratamento com a doença verdadeira.
- [x] Creditar tarefa e XP corretos uma única vez. Publicar push de erro uma única vez para resultado incorreto.
- [x] Persistir cada mudança antes de atualizar UI, liberar paciente ou publicar recompensa/notificação.
- [x] Restaurar pacientes e reservas após Reload e migrações sem repetir exame, tarefa, XP ou push.
- [x] Devolver visitas já chamadas ao ciclo NPC ao encerrar cada plantão; manter as não chamadas na fila para hora extra e devolver as restantes ao NPC no fim do ciclo, preservando identidade e dados clínicos.
- [x] Limpar UI, controls, estação, sala, paciente, cama, props e tarefas temporárias em cancelamento, unload e erro.
- [x] Atualizar documentação e gerar os pacotes Release Legacy/Enhanced. A regressão automatizada permanece no checklist de validação do Codex.

## Validação pelo agente, sem GTA

- [x] Testar construção da lista fixa, tamanho 0/3/16, congelamento após alterar configuração, concorrência e troca de perfil.
- [x] Conferir agendamentos de todos os plantões da semana, reload antes de materializar, reload com fila parcial e ausência de duplicatas ao chamar pacientes.
- [x] Conferir assentos de paciente/visitante e posições em pé da recepção, incluindo lotação dos assentos, ocupantes ambiente e chamada de pacientes após Reload.
- [x] Testar chamadas da fila em mais de uma estação sem dupla reserva de paciente ou consultório.
- [x] Testar a ficha, perguntas, solicitação de exames e atualização de resultados por visita.
- [x] Testar cada matriz de exame: candidatos removidos, doença verdadeira preservada e resultado final único.
- [x] Conferir edição do diagnóstico e preenchimento automático da prescrição antes da alta.
- [x] Testar a geração das três tarefas entre os quatro tipos e preservar a seleção após Reload.
- [x] Testar alta correta com tarefa ativa e inativa, alta incorreta, XP/push uma vez e falhas de save.
- [x] Testar lotação de leitos, remoção do paciente, falha de rota e reserva durante Reload.
- [x] Testar fim do plantão regular com paciente não chamado e paciente em exame/internação. Confirmar que o primeiro permanece na fila de hora extra, o segundo volta ao NPC e nenhum caso duplica ou perde evidências/crédito.
- [x] Testar migração de visitas persistidas no esquema atual, sem NPC e jogador assumirem a mesma visita.
- [x] Verificar cleanup em cancelamento, perfil trocado, fim de plantão e unload.
- [x] Executar `scripts/Validate-Startup.ps1`.

## Validação ingame, dependente do GTA do usuário

- [x] Abrir a agenda, rolar a agenda e a fila separadamente e voltar à ficha sem perder a consulta.
- [x] Confirmar paciente ativo no topo, chamada por seleção e persistência da pilha após fechar Queue/Clinic e sair/voltar ao computador.
- [x] Solicitar três exames, cancelar o último, recarregar durante a escolta e conferir a ordem dos resultados em Exams. Conferir o plano salvo em Diagnosis & treatment.

- [x] Entrar em hora extra às 21h35 antes do turno das 22h. Conferir que a troca automática preserva a fila das 22h, chamar um paciente e repetir após Reload.

- [x] Sentar no consultório, escolher Open computer, chamar pelo Clinic e sair do desktop. Confirmar que Interact with patient habilita após o paciente sentar na mesma sala e que o jogador permanece sentado durante as perguntas.
- [x] Acionar Refer pelo menu sentado e conferir que ambos se levantam e o paciente acompanha o jogador. Cancelar com Backspace e conferir o retorno à cadeira. Repetir pelo menu em pé.

- [x] Com 28 visitas NPC ativas, reduzir Patient limit até zero e conferir a pausa das admissões e a continuidade das visitas existentes.
- [x] Rolar Settings no telefone até Reception, conferir os botões e voltar ao topo. Conferir os dois limites no computador.
- [x] Confirmar que médicos NPC ocupam no máximo duas das quatro mesas. Aproximar-se de uma ocupada para ver o aviso e sentar em uma livre para abrir Clinic.

- [x] Durante plantão ativo, abrir Clinic em cada computador de consultório e chamar pacientes. Confirmar que NPCs não chamam a mesma visita.
- [x] Perguntar sintomas/background e conferir os campos apresentados na ficha.
- [x] Conferir que a queixa aparece assim que o paciente chega e que a conversa acrescenta os detalhes dos sintomas.
- [x] Executar avaliação, temperatura, coleta de sangue, Raio X e MRI. Conferir resultados associados ao paciente e doenças eliminadas.
- [x] Tentar medir temperatura longe da cama e com o paciente sentado, depois medir junto a um paciente deitado em leito.
- [x] Concluir exames suficientes para sobrar uma doença e conferir a lista sem mostrar a doença verdadeira antes dos resultados.
- [x] Alterar o diagnóstico antes da alta e conferir a prescrição automática salva na ficha.
- [x] Conduzir paciente ao leito, colher sangue e levá-lo a uma cama disponível da enfermaria no segundo andar pelas escadas/rotas existentes.
- [x] Dar alta com diagnóstico e tratamento corretos. Conferir tarefa, XP e saída uma vez.

### Ajustes de UX e temperatura manual

A fila põe o paciente em atendimento na primeira linha, com `Open patient`; `Call patient` chama somente a linha selecionada. Fechar a Queue ou o app Clinic preserva as janelas do prontuário, e sair/voltar à cadeira mantém a pilha do Clinic. A ficha mostra a queixa desde a entrada e detalhes estruturados depois da conversa. Os rótulos de estado salvo e os atalhos redundantes foram removidos. A janela usa o nome `Exams`. A medição manual da temperatura fica no menu de interação ao lado de um paciente deitado em uma cama; pedidos de enfermagem continuam disponíveis.

Legacy e Enhanced compilaram sem erros, com três avisos no Legacy (NuGet/ProjectData) e dois no Enhanced (NuGet). As duas DLLs e `debug/LumenSante.dll` têm SHA-256 `07F1AA07816A1ECC9F7770EC2C35D67B0762B31DB1C11F9257424D669DC2DF90`. A validação de regressão e a confirmação ingame permanecem pendentes.
- [x] Repetir a alta com diagnóstico ou tratamento incorreto. Conferir push de erro e ausência de crédito de tarefa/XP.
- [x] Recarregar no consultório, durante exame e durante internação. Confirmar retomada da mesma visita sem duplicar exame ou recompensa.
- [x] Cancelar acompanhamento, trocar perfil, encerrar plantão e descarregar o plugin. Conferir liberação de paciente, cama, controls e estação.
- [x] Encerrar o plantão durante um atendimento e conferir que o mesmo paciente volta ao fluxo NPC→NPC.
- [x] Alterar a configuração de tamanho durante um plantão e conferir que a lista atual não muda e que a configuração vale na próxima lista.
- [x] Abrir Clinic antes e durante a semana, conferir os agendamentos por dia e recarregar o plugin para confirmar os mesmos nomes e casos pendentes.

## Mapa entre aceite e verificações

| Aceite | Implementação | Verificação sem GTA | Validação ingame |
|---|---|---|---|
| 1, 13, 15, 17 | Fila, configuração, reserva exclusiva e handoff ao ciclo NPC | Lista 0/3/16, capacidade, concorrência, expiração e fila estável | Clinic antes/durante plantão, ausência de dupla chamada e ajuste para próxima fila |
| 2–4 | App Clinic, chamada, ficha e entrevista estruturada | Chamadas em estações distintas; campos e privacidade da doença | Abrir ficha e perguntar sintomas/background |
| 5, 8 | Catálogo de achados e integração dos cinco exames | Matriz, candidatos, preservação da verdade e associação à visita | Executar entrevista, temperatura, sangue, X-ray e MRI |
| 6 | Diagnóstico editável e tratamento automático | Gravação conjunta antes da alta | Alterar o diagnóstico e conferir a prescrição |
| 7, 9 | Acompanhamento, rotas, enfermaria e reservas | Leitos cheios, ped removido, falha de rota e cancelamento | Percurso, coleta e leito no segundo andar |
| 10–12 | Alta e liquidação idempotente de tarefa/XP/push | Alta correta/incorreta, tarefa ativa/inativa, falha de save e repetição | Conferir alta correta e incorreta no jogo |
| 14, 16 | Persistência, cleanup e retorno da mesma visita ao ciclo NPC | Reload, migração, troca de perfil, fim do plantão e ausência de duplicação | Reload e encerramento durante consulta/exame/internação |
| 18 | Quadro de três posições entre quatro tipos persistido por plantão | Três tipos distintos e seleção estável após Reload | Conferir três posições e disponibilidade variável de Tratar Paciente |
| 19 | Agenda semanal persistida, com caso estável e materialização na recepção | Agendamentos por plantão, mudança de semana e Reload antes/depois da materialização | Conferir dias e pacientes no Clinic, reiniciar o plugin e confirmar os casos pendentes |
| 20 | Assentos de paciente/visitante e posições em pé na recepção | Âncoras únicas, ocupação concorrente e fila parcial chamável | Conferir pacientes sentados/em pé, capacidade ampliada e chamadas após Reload |
| 21 | Motivo visível para chamada indisponível e recuperação de vínculo | Turno, fila, paciente, storage, estação, sala e ID diário obsoleto | Abrir Clinic fora do turno, antes da materialização e com sala ocupada |

## Critério de conclusão

Os critérios locais e os builds precisam passar. O ciclo, a navegação até a enfermaria e os desfechos precisam ser aceitos no GTA V pelo usuário.

## Evidências

### 28/12/2026 — Janelas e autorização dos pedidos

`scripts/Validate-Startup.ps1` passou com 1.088 verificações na execução final. A suíte confere o alinhamento dos controles após reposicionar os três apps, a separação de fichas, o ID da visita no pedido e a recusa de pedidos na fila. As verificações de ponto e pagamento agora simulam a saída manual. Links locais da milestone e da decisão conferidos. A presença física na cadeira ou maca do mesmo consultório e o arraste no jogo aguardam validação no GTA.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com zero erros e, respectivamente, três e dois avisos. SHA-256 dos dois pacotes e da cópia Enhanced em `debug/LumenSante.dll` igual a `601660DB99829DCFC16D33D492C84D2BB8C4A5EAC3EE70C3C4FC9D8485563C7F`.

### 28/12/2026 — Alta, laudos, enfermagem e jornada

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com zero erros, com três e dois avisos respectivamente. Os pacotes e a cópia Enhanced em `debug/LumenSante.dll` têm SHA-256 `B470407D24DE67B37D502A9C03B828FF344F0B92AC53FDF296A24934398DC3B6`.

A reserva da sala termina na alta. A restrição anterior de uma escolta por hospital foi substituída por uma por enfermeiro e paciente, respeitando os destinos disponíveis. Clinic → Results reúne exames de visitas do médico e das últimas 100 altas registradas no perfil. A jornada continua em hora extra até a saída no trocador. Regressão automatizada e validação no GTA seguem pendentes nesta revisão.

### Encaminhamento, macas e chamada da enfermaria

K cancela o encaminhamento e inicia o retorno à última posição confirmada, inclusive durante o uso do console. As macas Couch usam a animação sentada de RaisedBed. O Clinic permite chamar o paciente internado quando livre de exames e mantém a entrevista somente para leitura.

Os builds de `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` terminaram sem erros, com três e dois avisos respectivamente. SHA-256 das DLLs e de `debug/LumenSante.dll` igual a `0E956FFABEFC75C055344FFDD3A7A66563059281FA914E8455D21EFCA18EDA40`. Regressões e validação no GTA pendentes.

### Entrevista dirigida e câmera

O menu Patient interview mostra a pergunta e a resposta em legendas. A ficha permite reler as respostas. Uma pergunta de sintomas e a de histórico registram a avaliação, sem impedir novas perguntas. O AstraOS usa heart para LSHP e clipboard para Clinic e reinicia o temporizador da câmera ociosa enquanto o jogador está sentado.

Os builds de `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` concluíram com zero erros e três e dois avisos, respectivamente. SHA-256 dos dois pacotes e de `debug/LumenSante.dll` igual a `8F35F2B7800136604E85F02FC23AC2DA69D94C701814EC3CDA5D00AA92B72A9B`. Regressões e validação no GTA pendentes nesta revisão.

### Chamada por seleção, prescrição automática e alta

`Call patient` usa o ID da linha selecionada e respeita a reserva de enfermagem. As janelas usam escala de 85%, incluindo o retrato e as áreas clicáveis. `Diagnosis & treatment` exibe os candidatos somente no seletor. O diagnóstico determina a prescrição ao salvar. Os resultados usam medidas simuladas estáveis por visita ou `Inconclusive exam`, preservando os códigos internos de filtragem.

A alta aguarda o paciente sair da cadeira antes de iniciar a caminhada. O LSHP do celular e do computador guarda as 100 altas mais recentes por médico em `notifications.json`, inclusive fora do plantão. A caixa de notificações do telefone pode estar cheia sem impedir o registro no LSHP.

`scripts/Validate-Startup.ps1` passou com 1.106 verificações na última execução. A suíte cobre a seleção da segunda visita, recarga dos avisos, prescrição automática e transições de saída com ambos os desfechos. As prévias locais cobrem a ficha, a janela de diagnóstico e o histórico do telefone. O movimento físico após a alta ainda depende de confirmação no GTA.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` terminaram sem erros, com três e dois avisos, respectivamente, sobre NuGet e ProjectData. SHA-256 dos pacotes e de `debug/LumenSante.dll` é `C869804947BFCAC7E20AEA011D95887F223716C2B98F2B64797EDDF93EE11807`.

### Janelas, retrato e lote de exames

O Clinic substitui as sete abas das entregas anteriores. Clique para selecionar e use `Open patient` ou clique duas vezes para abrir a ficha. A barra de título move a janela com contorno durante o arraste. A fila e a agenda mantêm rolagem independente. A ficha usa o retrato nativo do paciente e exibe iniciais enquanto a foto não estiver disponível.

Em `Examinations`, as caixas numeram os pedidos na ordem de seleção. `Request nurse` envia o lote em uma gravação. Cada resultado salvo remove apenas a primeira pendência. A enfermagem segue para o próximo destino e devolve o paciente ao final. A chamada ignora o paciente durante o retorno. Em `Diagnosis & treatment`, `Save record` salva diagnóstico e prescrição juntos.

Os builds `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` terminaram com zero erros e três e dois avisos, respectivamente, sobre acesso ao NuGet e ProjectData. SHA-256 das duas DLLs e da cópia Enhanced em `debug/LumenSante.dll` é `9D08D8433A3BDAA619D631128473BD020C5758E8C88C6C4BB37E743D1E9325C9`.

`scripts/Validate-Startup.ps1` passou com 1.081 verificações na última execução. A suíte cobre foco e áreas clicáveis sobrepostas, recorte da foto, limites do arraste, sequência, recarga, reserva no retorno e gravação do plano. A recuperação de quadros antigos preserva tarefas válidas e créditos. As prévias locais usam dados simulados. Retrato nativo, navegação física e uso do mouse continuam pendentes de aceite no GTA.

### Detalhes do paciente no Clinic

`Details` abre ao selecionar uma linha de `Waiting` durante o plantão ou ao chamar o paciente. Mostra nome, estado, ID da visita, idade, telefone fictício, tipo sanguíneo e de dois a quatro exames anteriores. A idade respeita a faixa etária do caso. Os dados complementares são gerados a partir do ID da visita e permanecem estáveis após recarga. O histórico anterior é ilustrativo e não altera o diagnóstico. A entrevista libera a rotina e o relato recente. A tela dá acesso a `Record`, `Orders` e `Results`.

Os builds `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` terminaram sem erros, com três e dois avisos respectivamente (NuGet e ProjectData). As duas DLLs e `debug/LumenSante.dll` têm SHA-256 `1E83E484FE3D24317A6ECE71B9B0085E216E3E0066B8375704FD9F4D49373BDB`.

- [x] Conferir no GTA a abertura da ficha pela fila e pela consulta, o histórico após recarga e os dados liberados pela entrevista.

### Pedidos à enfermagem e encaminhamento manual

No Clinic, `Request` devolve a visita do consultório à recepção e libera a chamada seguinte. A linha em `Waiting` abre a ficha para novos pedidos e cancelamento dos que ainda não começaram. O estado passa de `Exam ordered` para `With nurse` e depois para `Review` ao concluir os pedidos. A coluna da direita oferece a execução manual durante a consulta. A entrevista continua manual.

O hospital coordena uma escolta de cada vez. O enfermeiro usa a equipe existente e acompanha o paciente até o destino e de volta. Temperatura e sangue usam o próprio leito quando o paciente já está internado. A recarga conserva os pedidos e reinicia a escolta a partir da recepção ou do leito. A ficha identifica resultados da enfermagem e a reconciliação ignora esses exames para tarefas de coleta e imagem.

Em 2026-12-28, `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com zero erros e três e dois avisos, respectivamente. Os avisos envolveram a consulta de vulnerabilidades do NuGet e a escrita de ProjectData do VS Code. SHA-256 de ambas as DLLs e da cópia Enhanced em `debug/LumenSante.dll` é `5B5D70AB562973BD0A4FCB18A28BC51F9D4030E7CFDE8587F484489B9A933C05`. Regressões de startup e validação no GTA permanecem pendentes.

### Navegação e pedidos no Clinic

O fluxo de abas segue o painel BedManagementPanel do projeto anterior. Waiting mostra a fila atual e Agenda distingue visitas em espera de agendamentos. Details reúne os dados do paciente e Record reúne a entrevista. Orders permite salvar e cancelar pedidos antes da execução. Results lista os achados e Treatment permite selecionar diretamente o diagnóstico e a prescrição. Os cinco exames cabem em uma página.

Legacy e Enhanced compilaram com zero erros. As duas DLLs e a cópia de debug têm SHA-256 `9131CD4BA458D332283C69485D6BCB4D6E82DC9956E4B3100F6AE36B1F0A7119`. Regressões e validação no GTA pendentes.

### Troca de hora extra para plantão regular

O log e a escala da sessão de 28/12 mostram que a hora extra foi encerrada às 22h com a fila seguinte já preparada. A seleção da fila agora usa o início previsto do último plantão para hora extra e o dia da entrada registrada para o turno regular. Reload preserva a consulta. A recuperação de uma fila antiga encerrada nessa transição usa apenas agendamentos semanais separados, ainda pendentes e dentro da janela de atendimento.

Legacy e Enhanced compilaram sem erros. As DLLs e o pacote de debug têm SHA-256 `A1DDC5319560F99527CFEDA405BAF95E31C04643A0766426B9CC9CB411D31C73`. Regressões e validação no jogo pendentes.

### Consulta sentada e Refer

O menu do consultório abre ao sentar e ao sair do desktop. A tecla de contexto reabre o menu enquanto o jogador está sentado. Refer libera o médico para caminhar e aguarda o paciente sair da cadeira com a recuperação de assento do hospital. A restauração de sessões temporárias ocorre ao carregar a carreira.

Builds Release de `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` com zero erros e três e dois avisos, respectivamente. As DLLs dos pacotes e de `debug` têm SHA-256 `8ABD3A2A03664C7CA696EEFA17CC75DFB9BA0F2EE031C043800A4CB874B49A29`. Regressões e validação no GTA pendentes.

### Correções de LSHP e cadeiras

O limite geral de 0 a 40 controla novas admissões. A fila Clinic de 0 a 16 permanece congelada por lista. O telefone permite rolar Settings com abas fixas e o computador exibe os dois limites. As cadeiras comuns e as mesas da clínica usam a aproximação pela cadeira. A equipe pode ocupar até duas mesas.

Builds Release com `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` concluídos com zero erros e respectivamente três e dois avisos. SHA-256 das duas DLLs e de `debug/LumenSante.dll` atualizado para `7D3F94C6FEE67867E458A8A0B9F527970F8C824262DD89A0A6CA6FE36B3CD3A9`. Regressões e validação no GTA pendentes.

### Build inicial

**Branch:** `milestone/player-diagnostic`. **Base `main`:** `b889c977ae9dd0886d0d55b237a9cb9af8b50e99`.

### Agenda semanal da Clinic

`VisitBook` agora salva a agenda semanal no snapshot v5. Cada paciente futuro mantém ID, nome, modelo, queixa, background e doença. O Clinic mostra nome e dia para os agendamentos futuros. Na janela pré-plantão, o mesmo ID e caso são materializados na fila. Cada transição salva o estado de materialização para retomar filas parciais após Reload. Uma fila parcial permite chamar os pacientes já materializados, enquanto os demais aguardam assento. A leitura de snapshots aceita a versão 5, permitindo restaurar a agenda após Reload do plugin no mesmo processo do GTA.

### Persistência entre reinícios do GTA

O hospital abre `LumenSante/visits.json` e recupera o backup quando necessário. Na primeira abertura sem esses arquivos, importa o arquivo de processo mais recente, preservando os originais. Se uma versão anterior recriou a fila e nenhum atendimento começou nela, a importação procura uma fila v5 concluída com o mesmo ID, médico e dia. Preserva os agendamentos futuros do arquivo mais recente. Uma fila parcial ou em atendimento continua do estado salvo, sem combinar atendimentos de processos diferentes.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluídos. `scripts/Validate-Startup.ps1` passou nas 1.121 verificações, incluindo retomada parcial, fila concluída, agenda futura e importação única. Houve avisos de acesso ao índice de vulnerabilidades do NuGet e à pasta de metadados do SDK. SHA-256 das duas DLLs e de `debug/LumenSante.dll` atualizado com o pacote Enhanced — `BADB92D19E98DF05F9CA9D4D84736687705442A09CB63D6DC57630526A904853`.

- [x] No GTA V Legacy, reiniciar o jogo com pacientes aguardando e conferir nomes, presença na recepção e chamada. Concluir a fila e reiniciar de novo no mesmo plantão. Conferir fila vazia, histórico e agenda do próximo plantão.

Legacy e Enhanced compilaram com zero erros. As DLLs dos pacotes e `debug/LumenSante.dll` têm SHA-256 `8C0A4129A1D61879A0A7A2662BFFE45FC3554F7F5D928F6CF32C95D666351D99`. Os avisos restantes são a consulta NuGet indisponível e gravação de ProjectData do VS Code fora do workspace. `Validate-Startup.ps1` e o GTA não foram executados.

### Capacidade física da fila Clinic

O materializador agora considera os 16 assentos de paciente, oito assentos de visitante e cinco pontos em pé da recepção. Os pacientes em pé usam a animação de espera existente e seus anchors são persistidos como parte da mesma visita. A fila consegue chamar pacientes já materializados sem aguardar que o restante encontre uma posição livre.

Legacy e Enhanced compilaram com zero erros e respectivamente três e dois avisos. SHA-256 das duas DLLs e de `debug/LumenSante.dll`: `8C0A4129A1D61879A0A7A2662BFFE45FC3554F7F5D928F6CF32C95D666351D99`. A distribuição física dos pontos em pé e a movimentação dos pacientes ainda precisam ser conferidas no GTA.

### Recuperação de fila Clinic indisponível

Uma carreira com ID salvo para uma fila ausente, fechada ou expirada agora procura e salva a fila válida do plantão atual. Se não houver fila e o snapshot de visitas estiver bloqueado, o Clinic mostra uma mensagem diferente; falhas de criação da agenda/fila ficam registradas no log.

Legacy e Enhanced compilaram com zero erros e respectivamente três e dois avisos. SHA-256 das DLLs e de `debug/LumenSante.dll`: `63088219DA48EB6DD0DF805D046242EA0AB4DDA7966F1656288C665D61949FAB`. O cenário que apresentou a mensagem ainda precisa ser confirmado no GTA.


### Aceite ingame e entrega

Em 2026-12-29, o usuário solicitou o encerramento da milestone. Conforme a skill de encerramento, o pedido aceita os critérios ingame. O checklist GTA V Legacy foi marcado como aceito. O usuário não informou edição/runtime instalado nem observações específicas dos cenários.

A validação final de startup/persistência passou com 1.121 verificações após os builds Legacy e Enhanced. SHA-256 da DLL Legacy: `AE88BF9775F0033B157DCBAEFF6E1A40E992C232D29D8AB1569904CF03EF7959`. A DLL Enhanced, `debug/LumenSante.dll` e `release/LumenSante.dll` têm o SHA-256 `E8DF2A459628A9058D4BFC1D51278A3CBBEDD2B079F23E7984DF55ACC1B8DE2B`.

O build de entrega foi `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release`. Ele terminou sem erros e registrou três avisos sobre acesso ao índice de vulnerabilidades NuGet e escrita de ProjectData do VS Code.

Artefatos: `release/LumenSante.dll` e `release/LumenSante.zip`. A DLL tem SHA-256 `E8DF2A459628A9058D4BFC1D51278A3CBBEDD2B079F23E7984DF55ACC1B8DE2B`; o ZIP tem SHA-256 `2A4C3EB6CC6650C6159C94541889F59364553D99A808054BA9D28BD7DC9AF5FD`. O conteúdo do ZIP foi revisado e não inclui `ScriptHookVDotNet3.dll`. `debug/LumenSante.dll` foi atualizado com a DLL Enhanced.

O repositório não fornece `scripts/Validate-Docs.ps1`. Os links Markdown locais serão conferidos após integrar os commits em `main`.
