# patients-diseases

**Status:** entregue por aceite do usuário em 2026-12-28. **Branch:** `milestone/patients-diseases`, base main `989da156dd9616ca0d5c116e997a40dfcc922481`.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-28.

Escopo e catálogo confirmados pelo usuário. **Decisão:** [patients-diseases](../../decisoes/patients-diseases.md).

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-28.

## Objetivo

Dar a cada visita uma doença verdadeira, uma queixa e um background procedural. Durante a consulta já existente, um médico NPC considera esses dados, realiza exames simulados, fecha o diagnóstico e aplica o tratamento NPC correspondente sem participação do jogador. Este é o piloto do sistema de doenças e usa dez condições simples.

## Escopo

- Criar exatamente um caso clínico para cada visita admitida no esquema v3. A doença verdadeira, a queixa, os dados de background e as escolhas já realizadas devem permanecer estáveis durante a visita e após Reload do plugin.
- Gerar uma queixa curta de sintomas e um background procedural com faixa etária, rotina/profissão e uma informação breve de histórico relevante. Esses dados são gerados uma vez por visita, dão contexto ao médico e não substituem a doença verdadeira.
- O médico NPC considera a queixa e o background, escolhe e executa um ou mais exames simulados e atualiza seu conjunto interno de possibilidades. Depois de evidência suficiente, sempre diagnostica corretamente a doença verdadeira; não há chance de erro diagnóstico neste piloto.
- Após o diagnóstico, aplicar uma ação de tratamento NPC mapeada à doença e só então concluir a consulta e liberar a saída normal do paciente.
- Fazer os médicos NPCs de plantão disponíveis usarem o fluxo autonomamente. Manter a reserva de um médico e de um consultório por paciente conforme os contratos do `patients-pilot`.
- Usar a cena sentada e a duração total de consulta já existentes. As etapas clínicas são registradas com o ID da visita no `startup.log`; não adicionar animações, props ou interface clínica nesta etapa.
- O tratamento é uma ação genérica mapeada para a doença e marcada como concluída no caso. Não prescrever medicamento ou dose nem alterar atributos GTA do paciente.
- O exame feito pelo médico NPC pode eliminar possibilidades do diagnóstico interno daquele caso. Isso não implementa a regra futura em que exames do jogador removem doenças das opções de tratamento apresentadas ao jogador.

## Catálogo inicial confirmado

O usuário confirmou os dez nomes e estes mapeamentos genéricos. Os exames e tratamentos são regras internas do NPC; não definem remédios, doses, eficácia clínica nem opções para o jogador.

| ID | Doença | Queixa e sinais base | Exame simulado pelo médico NPC | Ação de tratamento NPC |
|---|---|---|---|---|
| `common-cold` | Resfriado comum | Coriza, congestão e irritação na garganta | Avaliação respiratória simples | Cuidados sintomáticos e repouso |
| `mild-influenza` | Gripe leve | Febre, cansaço e dores no corpo | Avaliação geral e teste rápido simulado | Cuidados sintomáticos e repouso |
| `seasonal-rhinitis` | Rinite alérgica sazonal | Espirros, coceira nasal e olhos lacrimejantes | Revisão de sintomas e histórico de exposição | Controle de sintomas e orientação de acompanhamento |
| `mild-sinusitis` | Sinusite aguda leve | Congestão e pressão facial | Avaliação dos seios da face simulada | Cuidados sintomáticos e acompanhamento |
| `acute-otitis` | Otite média aguda | Dor de ouvido e possível febre | Exame de ouvido simulado | Alívio sintomático e acompanhamento |
| `conjunctivitis` | Conjuntivite | Olho vermelho, irritação e secreção leve | Inspeção ocular simulada | Higiene e cuidado de suporte |
| `mild-reflux` | Refluxo gastroesofágico | Queimação após refeições e gosto ácido | Revisão de sintomas e hábitos | Manejo sintomático e orientação de rotina |
| `mild-gastroenteritis` | Gastroenterite leve | Náusea, cólicas e diarreia | Avaliação abdominal e hidratação simulada | Hidratação e repouso |
| `migraine` | Enxaqueca | Dor de cabeça recorrente e sensibilidade à luz | Avaliação neurológica breve simulada | Alívio sintomático e repouso |
| `contact-dermatitis` | Dermatite de contato | Irritação e coceira localizada na pele | Inspeção da pele e histórico de exposição | Evitar o irritante e cuidado sintomático |

## Dependências

- [patients-pilot](../concluidas/patients-pilot.md): admissão, fila, consulta NPC→NPC, persistência durante Reload e saída.
- [Hospital Anchors](../concluidas/hospital-anchors.md): consultórios, assentos e acesso dos pacientes e médicos.
- [medical-duty](../concluidas/medical-duty.md) e [LSHP](../concluidas/lshp.md): médicos NPCs escalados e população do hospital.
- O fluxo clínico do jogador não é dependência e permanece separado.

## Exclusões explícitas

- Diagnóstico, exames, queixa clínica, prontuário ou tratamento realizados pelo jogador.
- Interface do jogador para sintomas, background, lista de possibilidades, resultados, diagnóstico ou escolha de tratamento.
- Integração dos exames do jogador ao catálogo diagnóstico em [player-diagnostic](../em-andamento/player-diagnostic.md).
- Expansão por especialização, passivas, níveis de carreira, XP, remuneração ou efeitos em carteira.
- Medicamentos ou doses específicos, internação, cirurgia, progressão de doença e prognóstico de longo prazo.
- Conversa por voz ou integração com modelo de linguagem.
- Continuidade entre processos do GTA. A persistência segue o limite de sessão do `patients-pilot`.

## Plano arquitetural para implementação

### Componentes e contratos

- `PatientDiseaseCatalog` contém as dez definições imutáveis. Cada definição fornece ID, queixa/sinais, exame com resultados compatíveis e uma ação genérica de tratamento. A validação exige IDs únicos, conjunto de possibilidades não vazio e dados completos.
- `PatientCaseFactory` escolhe uma doença, queixa, faixa etária, rotina/profissão e histórico breve uma única vez. Os valores são guardados no caso; a geração não roda novamente ao materializar um ped ou executar `Reload`.
- `PatientCase` guarda a doença verdadeira, os IDs de apresentação, o conjunto interno de possibilidades, passo/tempo restantes, histórico de exames e resultados, diagnóstico e estado da ação de tratamento. É estado da visita, não do médico jogável nem do perfil.
- `VisitBook` permanece dono da identidade, fase, âncora, reservas e serialização. O objeto de caso fica dentro do registro `Visit`; transições para `Leaving` validam diagnóstico e tratamento concluídos.
- `HospitalVisits` dirige os passos da consulta e mantém a cena sentada existente. O runtime apresenta interação por olhar/fala já usados pelo piloto; o domínio executa exames e tratamento como passos registrados, sem novas natives, props ou menus.
- `HospitalPopulation` continua responsável por manter a visita ligada ao médico/consultório de plantão. Uma consulta sem médico permanece pausada e reservada até que o posto volte a ser atendido.

### Fluxo, tempo e persistência

1. `VisitBook.Admit` cria a visita e o `PatientCase` antes do primeiro save; falha de save remove a admissão e não materializa paciente.
2. Ao chegar ao consultório, `HospitalVisits` processa queixa/background, um ou mais exames, resultados, diagnóstico único e tratamento dentro do `ConsultMs` atual de 30–60 segundos ativos.
3. Cada passo muta uma cópia validada do registro e grava por substituição atômica antes de publicar o evento correspondente no `startup.log`. Exame já registrado não pode ser repetido como novo resultado.
4. O resultado remove somente candidatos incompatíveis. A doença verdadeira nunca sai do conjunto; o último passo diagnóstico deixa um único ID, igual à doença verdadeira.
5. Depois de `TreatmentCompleted`, o fluxo existente pode mover a visita para `Leaving`. O registro e suas reservas continuam até a travessia da porta; então `Cross` remove a visita como no piloto.
6. `VisitBook` passa de v2 para v3. Migração v1/v2 atribui caso às visitas que ainda não estão saindo. Registros antigos já em `Leaving` recebem `LegacyLeaving` e terminam a rota sem caso retroativo. Uma migração que encontre visita antiga em `Consulting` renova uma única janela completa de consulta.
7. Em v3, caso ausente é válido somente com `LegacyLeaving` e `Stage == Leaving`; visita recém-admitida sem caso, tratamento não concluído em `Leaving`, enum inválido ou referência desconhecida bloqueia progresso e preserva o arquivo.
8. Se o médico desaparecer, o relógio e a máquina de passos param. `Reload` ou retorno de um médico ao posto retoma o mesmo caso e passo sem repetir etapas persistidas.

### Integração, erros e validação

- O fluxo usa apenas `VisitBook`, `HospitalVisits` e `HospitalPopulation`; não chama `ClinicalRuntime` nem altera carreira, tarefas, carteira ou diagnóstico do jogador.
- Adicionar `PatientDiseaseChecks` a `tests/LumenSante.StartupChecks` para o catálogo, seleção, eliminação de possibilidades, estado por visita, migração, atomicidade, idempotência e falhas. Ampliar `VisitChecks` para invariantes de fase e reservas clínicas.
- Builds necessários: `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced`; regressões com `scripts/Validate-Startup.ps1`. Build não valida animações/native behavior no Enhanced.
- Todo texto de log é inglês, inclui ID estável da visita e identifica `CaseCreated`, `ExamStarted`, `ExamResult`, `Diagnosis`, `TreatmentCompleted`, `CasePaused`/retomada e saída. Não registrar nome completo em novas linhas clínicas; o ID basta para correlacionar com os logs de visita.

## Comportamento observável e critérios de aceite

1. Cada visita admitida no esquema v3 tem um caso com exatamente uma doença verdadeira, queixa e os três campos de background; o caso permanece vinculado ao mesmo ID após Reload. Apenas registros v1/v2 que já estavam `Leaving` terminam a saída sem caso novo.
2. O catálogo contém exatamente os dez IDs confirmados e cada definição inclui queixa/sinais, exame com resultado discriminante e ação genérica de tratamento.
3. Sem comando do jogador, um médico NPC disponível considera queixa/background, executa exames simulados, registra seus resultados, diagnostica corretamente e conclui a ação de tratamento mapeada.
4. Cada exame remove pelo menos uma possibilidade incompatível quando aplicável, nunca remove a doença verdadeira e o fluxo termina com um diagnóstico único correto.
5. A consulta usa a cena sentada e o intervalo ativo de 30–60 segundos existentes. Os eventos clínicos podem ser acompanhados no `startup.log`; não há interface, animação ou prop novos.
6. O paciente só inicia a saída após o tratamento estar registrado como concluído; a visita libera a reserva ao cruzar a porta conforme `patients-pilot`.
7. Uma visita não reserva simultaneamente dois médicos ou consultórios; salas distintas podem processar consultas em paralelo.
8. Reload ou indisponibilidade do médico preserva caso e passo atual, pausa a consulta quando necessário e não duplica exame, diagnóstico ou tratamento concluído. Visitas v1/v2 em `Leaving` mantêm a saída antiga sem regressão.
9. Nenhuma visita v3 com tratamento pendente pode entrar em `Leaving`; dados legados só usam a exceção `LegacyLeaving` criada na migração.
10. Qualquer médico NPC de plantão disponível pode conduzir qualquer uma das dez doenças; não há bloqueio por especialização neste piloto.
11. Nenhuma tarefa, interação, pontuação ou recompensa clínica é criada para o jogador. O caso NPC→NPC não altera carteira, carreira nem estado de perfil do jogador.
12. Dados inválidos ou de versão futura não são reinterpretados como outra doença, não publicam tratamento parcial e permanecem recuperáveis.

## Checklist de implementação

- [x] Implementar e validar os dez registros confirmados com IDs únicos, queixa/sinais, regra de exame e ação de tratamento.
- [x] Definir contratos validados para doença, caso, exame, resultado, diagnóstico e tratamento; rejeitar referências ausentes ou duplicadas.
- [x] Gerar exatamente um caso para cada nova visita v3 e associá-lo ao ID estável antes de salvar/materializar o paciente.
- [x] Gerar faixa etária, rotina/profissão, histórico breve e queixa compatíveis; manter todos os dados estáveis após Reload.
- [x] Implementar o conjunto inicial de possibilidades e resultados determinísticos que removem candidatos sem remover a doença verdadeira.
- [x] Implementar os passos autônomos de exame, diagnóstico correto e ação de tratamento concluída sem depender de comandos do jogador.
- [x] Integrar esses passos à cena sentada e ao intervalo de consulta existentes, registrando eventos clínicos por ID no `startup.log`.
- [x] Permitir consultas concorrentes em salas diferentes sem dupla reserva de médico, visita ou consultório.
- [x] Pausar e retomar a etapa clínica se o médico NPC ficar indisponível, sem repetir ações já persistidas.
- [x] Migrar `VisitBook` v1/v2 para v3: gerar caso para visitas ainda não em `Leaving`, marcar saídas legadas, e manter backup/substituição atômica.
- [x] Validar que somente `LegacyLeaving` em `Leaving` pode existir sem caso no esquema v3; bloquear qualquer outro caso ausente.
- [x] Validar que uma visita v3 com caso não pode entrar nem ser carregada em `Leaving` sem diagnóstico e tratamento concluído.
- [x] Na migração de uma visita v1/v2 já `Consulting`, reiniciar uma única janela clínica completa de 30–60 segundos; manter os tempos dos outros estágios.
- [x] Persistir cada etapa antes de anunciar sua conclusão e manter diagnóstico/tratamento idempotentes após Reload.
- [x] Fazer o paciente sair apenas depois do tratamento concluído e limpar o caso depois de cruzar a porta como no piloto.
- [x] Adicionar rastreamento clínico por visita e bloquear progressão segura quando dados clínicos ou runtime de NPC falharem.
- [x] Manter a separação do fluxo do jogador em código, contratos e documentação.
- [x] Atualizar documentos relacionados, compilar Release para Enhanced e Legacy e executar `scripts/Validate-Startup.ps1`.

## Validação pelo agente, sem GTA

- [x] Validar os dez IDs confirmados, os vínculos de queixa, background, exame, resultados e ação de tratamento.
- [x] Testar atribuição única por visita e estabilidade dos dados procedurais após salvar e reabrir o `VisitBook`.
- [x] Testar cada doença do catálogo: resultado discriminante, remoção de candidatos incompatíveis, diagnóstico único correto e tratamento mapeado.
- [x] Testar consultas simultâneas em salas diferentes e impedir reserva dupla de paciente, médico ou consultório.
- [x] Testar falta/troca de médico em cada etapa e verificar pausa, retomada e ausência de repetição.
- [x] Testar Reload antes/depois de cada passo; migração v1/v2 em espera, consulta e saída; janela renovada apenas na consulta legada; e ausência de repetição de passos concluídos.
- [x] Testar `LegacyLeaving` sem caso e rejeitar visita v3 sem caso em qualquer outro estado.
- [x] Testar arquivo truncado, dados inconsistentes e versão futura sem perda silenciosa nem publicação parcial de tratamento.
- [x] Verificar que a saída espera pelo tratamento e que a limpeza final remove o caso sem alterar visitas ainda ativas.
- [x] Verificar que uma visita v3 incompleta em `Leaving` é rejeitada ou pausada sem liberar o paciente.
- [x] Verificar que nenhum passo acessa a carreira, a carteira ou as interações clínicas do jogador.
- [x] Executar builds Release e `scripts/Validate-Startup.ps1`; registrar contagens, resultados e limitações.

## Validação ingame, dependente do GTA do usuário

- [x] Com hospital e médico NPC de plantão, deixar uma visita completar sem interação; seguir um único ID no `startup.log` por caso, exame, resultado, diagnóstico, tratamento e saída.
- [x] Observar a cena sentada existente durante o atendimento; confirmar que as etapas avançam sem novos props, animações, menus ou ação do jogador.
- [x] Conferir no `startup.log` que diagnóstico e ação de tratamento correspondem ao caso e ao catálogo confirmados.
- [x] Recarregar o plugin durante uma consulta e confirmar que doença, background, exames concluídos e tratamento não são sorteados ou executados novamente.
- [x] Tornar um médico indisponível durante uma consulta e depois disponibilizar outro; confirmar que o caso retoma sem perda, duplicação ou saída prematura.
- [x] Confirmar que não surge tarefa, interface, prompt, pontuação ou recompensa clínica para o jogador durante esses atendimentos.
- [x] Repetir com pacientes em salas distintas e conferir que cada visita preserva seu próprio caso e médico.

## Critério de conclusão

O catálogo e os mapeamentos precisam estar confirmados, as validações locais e os builds precisam passar, e o usuário precisa confirmar os cenários do GTA V. Não marcar os itens ingame como concluídos sem essa confirmação.

## Evidências

- Implementação concluída na branch `milestone/patients-diseases`, baseada em `main` (`989da156dd9616ca0d5c116e997a40dfcc922481`).
- `scripts/Validate-Startup.ps1`: passou com **1076 verificações**.
- `scripts/Build-Plugin.ps1 -Edition Legacy`: compilação Release concluída, 0 erros.
- `scripts/Build-Plugin.ps1 -Edition Enhanced`: compilação Release concluída, 0 erros.
- DLL Enhanced copiada para `debug/LumenSante.dll`; SHA-256 idêntico na validação anterior ao empacotamento nos três arquivos (`debug/LumenSante.dll`, `artifacts/Enhanced/LumenSante.dll`, `artifacts/Legacy/LumenSante.dll`): `E55BD765ADED87A74E591FCD43995526BB99765F99985E0DA8FBC7783460A107`.
- Os builds emitiram avisos não fatais: NU1900 porque o feed de vulnerabilidade do NuGet não pôde ser acessado por SSL; o Legacy também registrou falha de permissão do VS ProjectData fora do workspace. As compilações e os artefatos terminaram corretamente.
- `git diff --check` passou. O agente não executou o GTA.

## Entrega

O pedido de encerramento em 28/12/2026 confirma o aceite do checklist ingame. O usuário não informou edição, versão do GTA ou observações por cenário.

- Implementação em `d5ed7a0`. O comando `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release` terminou com 0 erros e 3 avisos.
- `release/LumenSante.dll` tem SHA-256 `044A4978935C84F3236D4F994BAE86ED77E7FEA7AB237A458B476855AF45E8C8`, conferido no manifesto e na DLL do ZIP.
- `release/LumenSante.zip` tem SHA-256 `D2B740AAEE2910BB336CAB88612F7C6A58801375CF0D23DB6CF57F39BF7B2C29`. Inclui assets, instruções, manifesto, licenças e LemonUI. A API externa `ScriptHookVDotNet3.dll` ficou fora do pacote.
