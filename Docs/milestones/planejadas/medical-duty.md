# medical-duty

**Status:** planejada; escopo funcional solicitado pelo usuário em 21/12/2026. As propostas de escala e as questões listadas abaixo ainda precisam de confirmação antes de serem tratadas como regras fechadas.

## Objetivo

Criar a escala oficial de plantões do hospital e o ciclo jogável do médico ativo: consultar o próximo turno, vestir o uniforme cadastrado na sala de uniformes, iniciar o plantão na recepção e cumprir os horários de entrada e saída. A escala deve cobrir os funcionários do hospital, equilibrar carga e descanso, e alimentar as notificações push e a agenda pessoal do telefone pela mesma fonte de dados.

## Escopo

- Manter um roster persistente de funcionários com identificador, nome, sobrenome, função, modelo freemode, uniforme registrado e escala.
- Disponibilizar 100 primeiros nomes e 100 sobrenomes norte-americanos para nomes estáveis dos funcionários gerados. A combinação completa deve ser única no roster.
- Gerar e manter escalas balanceadas para a equipe e para cada médico jogável, com horas de início/fim, folgas e cobertura hospitalar.
- Permitir ao médico ativo vestir na sala de uniformes o uniforme de Médico cadastrado para seu modelo freemode.
- Permitir ao médico iniciar seu plantão na recepção do hospital e registrar sua entrada e saída conforme o horário escalado.
- Fazer os funcionários NPC chegarem e saírem do hospital no começo e no fim dos respectivos turnos, usando `mp_f_freemode_01` ou `mp_m_freemode_01` e o uniforme cadastrado correspondente.
- Publicar lembretes de plantão pelo serviço de push do telefone e turnos reais do médico ativo pelo producer oficial consumido pela phone-agenda.
- Integrar a escala à população e aos anchors do hospital sem impedir o funcionamento das cenas existentes de pacientes e acompanhantes.

## Dependências

- [Character Selection](../concluidas/character-selection.md): identidade e ID estável do médico jogável.
- [LSHP](../concluidas/lshp.md): uniformes editáveis e persistentes de Enfermeiros, Médicos e Cirurgiões por médico e modelo.
- [Hospital Anchors](../concluidas/hospital-anchors.md): pontos e população atual do Eclipse, incluindo lugares de médicos e recepcionistas.
- [Phone Notifications](../concluidas/phone-notifications.md): fila e apresentação de push no celular.
- [phone-agenda](../em-andamento/phone-agenda.md): contrato da agenda pessoal e destino `career` para ocorrências de plantão.
- Relógio ingame do [Time Adjustments](../concluidas/time-adjustments.md): horários de escala são locais do jogo e acompanham a progressão natural atual.
- Inspeção e validação do mapa, modelos e natives no runtime-alvo. A validação histórica do Eclipse foi feita no Legacy e não demonstra compatibilidade no Enhanced.

## Regras e propostas

### Confirmado pelo pedido

- A recepção é o ponto onde o jogador inicia o plantão.
- A sala de uniformes permite vestir o uniforme de médico cadastrado.
- O hospital tem uma escala para todos os funcionários, com horários de chegada e saída.
- A carga precisa ter bom balanceamento, incluindo a escala do médico jogável.
- Cada funcionário tem nome e sobrenome escolhidos a partir de duas listas de 100 nomes norte-americanos.
- Os funcionários usam uniformes cadastrados e modelos `mp_female`/`mp_male` (IDs técnicos esperados: `mp_f_freemode_01` e `mp_m_freemode_01`).
- Notificações push alertam o jogador e os plantões aparecem na agenda pessoal do telefone.

### Propostas para fechar antes da implementação

| Tema | Proposta de trabalho | Decisão necessária |
|---|---|---|
| Duração e cobertura | Três turnos de 8 horas, 06:00–14:00, 14:00–22:00 e 22:00–06:00, cobrindo as 24 horas do hospital. | Confirmar ou substituir horários, duração e cobertura noturna. |
| Carga e folgas | Cinco turnos por semana e dois dias consecutivos de folga por funcionário; distribuir funções e horários para manter cobertura diária e evitar sobreposição de um funcionário consigo mesmo. | Confirmar carga semanal, descanso e se há rotação entre turnos. |
| Conflitos com ULSA | Para o médico ativo, não sobrepor turnos a aulas, provas e eventos oficiais já publicados na agenda. | Confirmar se a escala deve evitar compromissos acadêmicos automaticamente ou se o jogador pode aceitar conflito/falta. |
| Funções no roster | Incluir médicos, enfermeiros, cirurgiões e recepcionistas, além do médico jogável. Cadastrar também uniforme de recepcionista no LSHP, com variantes masculina e feminina, para cumprir o requisito de uniforme de toda a equipe. | Confirmar categorias e quantidade de funcionários por categoria/turno. O runtime atual instancia médicos e recepcionistas; LSHP cadastra uniformes de enfermeiros, médicos e cirurgiões, mas não de recepcionistas. |
| Uniforme do jogador | Usar o uniforme de Médico do LSHP correspondente ao modelo freemode do médico ativo; preservar e restaurar a roupa anterior ao fim/cancelamento do plantão. | Confirmar que a roupa de turno do jogador é o uniforme de Médico da equipe e se deve restaurar a roupa anterior ao sair. |
| Nome do médico jogável | Usar o nome persistido no perfil do Character Selection; sortear nome apenas para NPCs. | Confirmar se o perfil do jogador deve ser preservado (proposta) ou também receber nomes da lista. |
| Geração de turnos futuros | Persistir ocorrências identificadas por funcionário e data; gerar uma janela futura renovável de 28 dias, sem rerrolar turnos já publicados. | Confirmar horizonte e regra de renovação da escala. |
| Push | Proposta: um aviso 30 minutos antes e outro no início; nunca emitir lembrete de saída como push. | Confirmar antecedência e quais transições devem alertar. Definir também o que fazer com turnos que começaram enquanto o jogo estava fechado. |
| Entrada e atraso | Aceitar início apenas no plantão escalado, com interação na recepção; a janela de tolerância a atraso e o comportamento de início antecipado ainda precisam ser definidos. | Confirmar tolerância e se o jogador pode iniciar antes do horário. |

## Fora do escopo

- Implementar triagem, casos clínicos, atendimento, exames, tratamentos, desfechos, internação ou callouts.
- Criar edição manual da escala pelo jogador ou pelo app da agenda.
- Alterar os uniformes cadastrados pelo LSHP a partir da rotina de plantão.
- Sobrescrever nome, aparência ou roupa casual persistidos no perfil do médico.
- Simular funcionários em tempo real quando o interior está descarregado. Os horários continuam persistidos; aparições e saídas físicas são sincronizadas quando o hospital/runtime estiver disponível.
- Declarar compatibilidade de mapa, ped, roupa, navegação ou natives Enhanced com base somente em fixtures ou dados do Legacy.

## Comportamento observável e critérios de aceite

1. O sistema mantém IDs estáveis de funcionário, nomes completos válidos e exclusivos, função, modelo, uniforme e ocorrências de escala persistidos sem regenerar nomes ou turnos já publicados.
2. O roster contém as categorias e quantidades aprovadas, e os dados de staff não se confundem entre médicos jogáveis nem entre funcionários NPC.
3. As escalas cobrem os períodos e as funções aprovados; a carga, os dias de trabalho, as folgas, a rotação e a cobertura resultam no balanceamento aprovado e não criam turnos inválidos ou conflitantes.
4. O perfil de cada médico ativo tem suas próprias ocorrências futuras; trocar de médico muda escala, nome e notificações para o perfil selecionado.
5. Na sala de uniformes, o médico ativo vê o uniforme de Médico salvo no LSHP para seu modelo, consegue vesti-lo e retorna à aparência anterior ao encerrar/cancelar a sessão conforme a regra confirmada.
6. Na recepção, o jogador pode iniciar apenas um plantão permitido pela escala e recebe resultado claro para plantão inexistente, antecipado, já iniciado, concluído ou fora da tolerância aprovada.
7. O início e o fim do plantão do jogador são registrados uma única vez e coincidem com a escala; recarregar o plugin não duplica nem apaga ocorrências ou registros concluídos.
8. Cada funcionário NPC usa `mp_f_freemode_01` ou `mp_m_freemode_01` e o uniforme LSHP cadastrado para sua função e modelo, incluindo recepcionistas se essa categoria for aprovada; registro inválido não aplica roupa de outra função e gera fallback seguro e diagnóstico.
9. Os NPCs escalados chegam ao hospital no horário publicado e saem ao terminar o turno, liberando anchors e recursos; turnos sobrepostos não tentam usar o mesmo funcionário/anchor de forma incompatível.
10. Um turno do médico ativo é publicado na phone-agenda com início, fim, local, estado, ID estável, categoria de carreira e destino interno reconhecível. A agenda não cria nem edita turnos.
11. O serviço de notificação publica os avisos de plantão aprovados no horário devido, sem repetir push em cada tick, sem enviar para outro médico e sem bloquear a escala se a fila estiver cheia ou indisponível.
12. Reabrir/recarregar o sistema, trocar de médico, fechar o celular, sair do interior, morrer, interromper a interação ou descarregar o plugin não deixa roupa, foco, controles, tarefas, peds ou anchors em estado indevido.
13. Falha de leitura, corrupção, versão futura, indisponibilidade de anchor, ped ou uniforme preserva os dados recuperáveis e mantém os demais sistemas do hospital disponíveis.

## Checklist de implementação

- [ ] Inspecionar contrato do perfil, ciclo de vida da troca de médico, `HospitalPopulation`, catálogo `Eclipse.tsv`, ancoragem da recepção e APIs Enhanced de modelo/roupa/interação.
- [ ] Confirmar as propostas de jornada, cobertura, categorias, quantidade de pessoal, uniforme do jogador, horizonte de escala e antecedência de notificação antes de congelar os dados de produção.
- [ ] Definir DTOs versionados para funcionário, modelo, uniforme, turno, folga, estado, entrada/saída e identificadores de ocorrência.
- [ ] Se recepcionistas integrarem o roster, adicionar essa função ao catálogo, aos uniformes LSHP e aos padrões distribuídos com variantes masculina/feminina.
- [ ] Criar arquivos distribuídos com exatamente 100 primeiros nomes e 100 sobrenomes norte-americanos, sem entradas inválidas ou duplicadas por lista.
- [ ] Implementar atribuição determinística de nomes exclusivos para NPCs, mantendo o nome escolhido após reinício e evitando colisões no roster.
- [ ] Implementar geração de escala que respeita cobertura, horas, intervalos, folgas, rotação e balanceamento aprovados.
- [ ] Persistir escala e estado de geração de modo que recarregar o plugin não altere turnos publicados; tratar backups, corrupção e versões futuras.
- [ ] Implementar consulta da escala por ID do médico ativo e leitura independente da escala de staff do hospital.
- [ ] Implementar a interação da sala de uniformes para aplicar o uniforme LSHP de Médico do modelo correspondente ao perfil ativo.
- [ ] Preservar o estado da roupa do jogador e restaurá-lo em fim/cancelamento/interrupção/unload sem gravar sobre a aparência casual do perfil.
- [ ] Implementar interação de início de plantão na recepção com validação de data/hora, perfil ativo, duplicidade, atraso e estado do turno.
- [ ] Registrar conclusão/saída do jogador de modo idempotente, sem conceder plantão concluído duas vezes.
- [ ] Integrar funcionários agendados à população do hospital, usando modelos freemode, uniformes LSHP e anchors compatíveis com cada função.
- [ ] Sincronizar chegada e saída com o relógio ingame e liberar peds/anchors em unload, troca de perfil, falha de tarefa, saída do alcance e interior descarregado.
- [ ] Implementar fallback para função sem anchor ou uniforme cadastrado, sem colocar NPC em ponto inválido nem interromper a população de pacientes.
- [ ] Registrar o producer de carreira da phone-agenda e publicar apenas turnos do médico ativo, incluindo atualizações de estado sem duplicar instâncias.
- [ ] Integrar push pela interface existente, validar os momentos aprovados e deduplicar por médico/turno/tipo de aviso.
- [ ] Atualizar [phone-agenda](../em-andamento/phone-agenda.md) com a existência do producer oficial e remover o bloqueio de integração de plantões quando comprovado.
- [ ] Documentar esquema, regras de escala, roles, pontos físicos usados, controles, notificações, agenda e limites de simulação fora do interior.

## Validação pelo agente, sem GTA

- [ ] Validar os 100 primeiros nomes e 100 sobrenomes, limites de texto, caracteres de controle e ausência de duplicatas dentro de cada lista.
- [ ] Verificar que combinações atribuídas a funcionários são únicas, estáveis e independentes da ordem de leitura do JSON.
- [ ] Verificar geração para dias consecutivos, passagem de semana/mês/ano, turnos que cruzam meia-noite, folgas e limites de cobertura.
- [ ] Verificar invariantes de carga semanal, horas de trabalho/descanso e distribuição por turno depois de milhares de gerações determinísticas.
- [ ] Verificar que regenerar a janela futura não muda ocorrências já publicadas e não duplica IDs de turno.
- [ ] Verificar isolamento entre dois médicos ativos e entre escala pessoal e escala de NPCs.
- [ ] Verificar uniforme correspondente a cada modelo e função, incluindo os padrões de recepcionista se aprovados, e rejeição de modelo, papel, slot ou textura incompatível sem perda de configuração válida.
- [ ] Verificar restauração da aparência e limpeza da interação em conclusão, cancelamento, exceção, troca de perfil, morte simulada e unload.
- [ ] Verificar que o início de plantão rejeita antecipação/atraso/duplicidade conforme os limites confirmados e grava entrada/saída uma vez.
- [ ] Verificar chegada/saída simuladas de NPC e liberação de anchor em cancelamento, falha de spawn e descarga do hospital.
- [ ] Verificar eventos `career` da agenda com datas locais ingame, horário de fim, status, destino, troca de médico e ausência de duplicação.
- [ ] Verificar push de preparação/início com IDs estáveis, falha da fila cheia e reentrada no mesmo turno sem repetição indevida.
- [ ] Verificar fallback para store corrompido/ausente, backup válido, schema futuro, erro de escrita, modelo ou âncora indisponível.
- [ ] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Com um médico freemode masculino e outro feminino, abrir a sala de uniformes e confirmar que cada um veste o uniforme LSHP correspondente sem alterar sua aparência casual salva.
- [ ] Interagir na recepção antes, durante e depois do horário escalado; confirmar as mensagens e o início permitido conforme tolerância aprovada.
- [ ] Cumprir um turno, atravessar o horário de fim e confirmar saída/registro sem duplicação; repetir após recarregar o plugin.
- [ ] Conferir a chegada e saída no hospital de médicos, enfermeiros, cirurgiões e recepcionistas de ambos os modelos, com uniformes cadastrados e nomes exibidos no diagnóstico/interface definida.
- [ ] Confirmar que os NPCs usam anchors livres, não bloqueiam pacientes, portas ou circulação e desaparecem/liberam âncoras após o fim do turno.
- [ ] Consultar a agenda antes e depois de alternar médicos; conferir os turnos, duração, local, estado e destino do perfil correto.
- [ ] Aguardar os horários de aviso aprovados e conferir push, som/apresentação, texto e deduplicação no celular.
- [ ] Avançar o relógio através de uma troca de turno e de meia-noite; conferir cobertura e ordem de chegada/saída sem salto ou repetição.
- [ ] Fechar o celular, afastar-se do hospital, morrer/ser interrompido e descarregar/recarregar o plugin; confirmar restauração de roupa, controles, foco, NPCs e estado da escala.
- [ ] Repetir as verificações no runtime Enhanced e no mapa de hospital aprovado para essa edição; não usar a validação Legacy como substituta.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada, o build Enhanced deve passar e cada critério de aceite deve ter validação associada. A milestone só pode ser marcada concluída depois que o usuário confirmar os cenários de interação, uniforme, horários, NPCs, notificações, agenda e compatibilidade de mapa no GTA V Enhanced. Até essa confirmação, os itens ingame ficam sem marcação.

## Evidências e estado inicial

- `HospitalPopulation` atualmente tem limites de 5 médicos e 5 recepcionistas e cria médico com uniforme de Médico do LSHP e modelo freemode sorteado; recepcionistas usam modelos genéricos. Não há escala persistida nem chegada/saída coordenada por turno.
- LSHP persiste uniformes de Enfermeiro, Médico e Cirurgião, cada um com variantes masculina e feminina, por perfil de médico. A sala de uniformes e os anchors operacionais de staff precisam ser localizados/validados para a edição alvo.
- `phone-agenda` já define o contrato de eventos e registra indisponibilidade quando o producer `career` ainda não existe. `PhoneNotificationService` oferece o destino de publicação, com fila mantida na sessão.
- A passagem natural do relógio foi ajustada para um quarto da taxa base; compromissos seguem o horário local ingame.
- Build, regressões sem GTA e validação ingame desta milestone: pendentes de implementação.
