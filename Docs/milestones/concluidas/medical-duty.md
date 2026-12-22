# medical-duty

**Status:** concluída em 21/12/2026. O usuário confirmou os 14 cenários ingame, inclusive no GTA V Enhanced.

## Objetivo

Criar a escala oficial de plantões do hospital e o ciclo jogável do médico ativo: consultar o próximo turno, iniciar o plantão ao vestir o uniforme no armário e cumprir os horários de entrada e saída. A escala deve cobrir os funcionários do hospital, equilibrar carga e descanso, e alimentar as notificações push e a agenda pessoal do telefone pela mesma fonte de dados.

## Escopo

- Manter um roster persistente de funcionários com identificador, nome, sobrenome, função, modelo freemode, uniforme registrado e escala.
- Disponibilizar 100 primeiros nomes e 100 sobrenomes norte-americanos para nomes estáveis dos funcionários gerados. A combinação completa deve ser única no roster.
- Gerar e manter escalas balanceadas para a equipe e para cada médico jogável, com horas de início/fim, folgas e cobertura hospitalar.
- Permitir ao médico ativo vestir na sala de uniformes o uniforme de Médico cadastrado para seu modelo freemode.
- Permitir Hora Extra fora da janela regular e saída manual em qualquer local.
- Fazer os funcionários NPC chegarem e saírem do hospital no começo e no fim dos respectivos turnos, usando `mp_f_freemode_01` ou `mp_m_freemode_01` e o uniforme cadastrado correspondente.
- Publicar lembretes de plantão pelo serviço de push do telefone e turnos reais do médico ativo pelo producer oficial consumido pela phone-agenda.
- Integrar a escala à população e aos anchors do hospital sem impedir o funcionamento das cenas existentes de pacientes e acompanhantes.

## Dependências

- [Character Selection](../concluidas/character-selection.md): identidade e ID estável do médico jogável.
- [LSHP](../concluidas/lshp.md): uniformes editáveis e persistentes de Enfermeiros, Médicos e Cirurgiões por médico e modelo.
- [Hospital Anchors](../concluidas/hospital-anchors.md): pontos e população atual do Eclipse, incluindo lugares de médicos e recepcionistas.
- [Phone Notifications](../concluidas/phone-notifications.md): fila e apresentação de push no celular.
- [phone-agenda](phone-agenda.md): contrato da agenda pessoal e destino `career` para ocorrências de plantão.
- Relógio ingame do [Time Adjustments](../concluidas/time-adjustments.md): horários de escala são locais do jogo e acompanham a progressão natural atual.
- Inspeção e validação do mapa, modelos e natives no runtime-alvo. A validação histórica do Eclipse foi feita no Legacy e não demonstra compatibilidade no Enhanced.

## Regras e propostas

### Confirmado pelo pedido

- O armário do terceiro andar inicia o plantão ao vestir o uniforme de Médico. A recepção atende somente à população do hospital.
- A sala de uniformes permite vestir o uniforme de médico cadastrado.
- O hospital tem uma escala para todos os funcionários, com horários de chegada e saída.
- A carga precisa ter bom balanceamento, incluindo a escala do médico jogável.
- Cada funcionário tem nome e sobrenome escolhidos a partir de duas listas de 100 nomes norte-americanos.
- Os funcionários usam uniformes cadastrados e modelos `mp_female`/`mp_male` (IDs técnicos esperados: `mp_f_freemode_01` e `mp_m_freemode_01`).
- Notificações push alertam o jogador e os plantões aparecem na agenda pessoal do telefone.

### Regras confirmadas em 21/12/2026

- Três turnos fixos de oito horas cobrem o dia inteiro, das 06h às 14h, das 14h às 22h e das 22h às 06h. Cada pessoa trabalha cinco dias e folga dois dias consecutivos. A janela da Agenda é de 28 dias e se renova diariamente.
- Além do jogador, cada turno tem pelo menos cinco médicos, cinco enfermeiros, dois cirurgiões e cinco recepcionistas. A LSHP inclui as quatro funções em ambos os modelos. Somente NPCs recebem nomes gerados.
- A escala preserva uma das duas opções de aula e evita provas e eventos oficiais publicados. Vestir o uniforme durante todo o intervalo escalado permite iniciar o turno regular. Após 30 minutos a entrada registra atraso. A falta só aparece no fim do turno sem entrada. Fora do intervalo ou após saída já registrada, abre Hora Extra. O turno regular encerra no fim da escala ou ao sair manualmente.
- Os avisos ocorrem 30 minutos antes e no início. Ao carregar, não se reproduzem avisos vencidos.

### Como jogar e validar

Copie `LumenSante.dll` e `LumenSante/assets` de `artifacts/Enhanced` ou `artifacts/Legacy` para a pasta scripts da mesma edição com o plugin descarregado. Preserve os saves. A instalação do [hospital Eclipse](../../../tools/Eclipse/README.md) é separada. A versão 1.6 do mapa usada como referência foi validada no Legacy.

1. Abra **Agenda → Plantões** pelo filtro do menu. Selecione um cartão para conferir local, horário e estado. **Abrir LSHP** leva aos ajustes de uniformes. O aviso do celular abre a Agenda.
2. Use o ajuste de relógio do menu de desenvolvimento para chegar um minuto antes de cada aviso. Aguarde a virada do minuto. Verifique os avisos também com o celular fechado e depois de recarregar.
3. No terceiro andar, aproxime-se a pé do marcador verde no vestiário junto às roupas. O blip verde de roupa identifica o vestiário no mapa e minimapa. Pressione **E** para vestir o uniforme e iniciar o plantão indicado. O ponto fica em `(-666.026, 322.859, 91.744)`.
4. Para sair, use **E** no armário ou **F6 → Encerrar plantão** de qualquer lugar. A roupa anterior volta e a Agenda registra a saída. Se continuar em Hora Extra até o próximo turno regular, o sistema fecha a extra e abre o turno sem exigir nova troca de roupa.
5. Observe a passagem das 06h, 14h e 22h e a meia-noite. Confira no `scripts/LumenSante/startup.log` os registros Eclipse com nomes e IDs, as entradas pela rua e as reservas. A meia-noite mantém a equipe das 22h.

### Implementação e dados

- `scripts/LumenSante/duty/staff.json` v1 grava os 72 NPCs e sua regra semanal recorrente. Cada faixa tem sete pessoas por função, exceto cirurgia, com três. As folgas escalonadas deixam cinco por função e dois ou três cirurgiões. Cada ocorrência deriva do ID e dos ticks de início local, inclusive depois da meia-noite. O modelo e a função referenciam o uniforme LSHP do perfil ativo. As listas de nomes ficam em `Assets/duty` e são incorporadas à DLL.
- `duty/<id>.json` v2 lê saves v1 e grava intervalos de Hora Extra em `Extras`. Guarda semanas completas por médico. Cada dia tem data em ticks locais, hora inicial (zero indica folga), entrada, saída, indicação de período anterior à primeira escala e bits dos avisos aceitos. A gravação usa arquivo temporário e substituição com backup. Uma versão futura bloqueia a gravação. Histórico de frequência e nomes do jogador permanecem separados.
- A preferência inicial é 14h–22h com folga no fim de semana. A escala conserva os horários publicados enquanto compatíveis. Para um compromisso novo, prioriza o menor número de mudanças na semana, preserva entradas e dias passados e tenta outro par de folgas ou outra faixa. Se a semana já iniciada impedir essa solução, tenta substituir só o turno conflitante com oito horas de descanso. Na ausência de faixa compatível, esse dia fica livre.
- A fonte `career` da Agenda usa o mesmo registro do armário. Avisos usam a fila da sessão com ID por médico, turno e tipo. Fila cheia permite nova tentativa durante o minuto devido. O fim é exclusivo. Interrupção ou troca restaura a roupa e preserva o registro de entrada para retomada do mesmo turno. Não há controle de permanência física durante as oito horas.
- O mapa fornece cinco assentos de médico e nove de recepção. O segundo andar recebeu cinco postos de enfermagem e três de cirurgia em pontos da malha de navegação. A entrada física ocorre aos poucos pela rua, sujeita a carregamento, acesso livre e disponibilidade de uniforme. A descarga libera reservas. O limite de simulação é de 245 m e não se criam pedestres fora da área carregada.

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
6. O armário indica se a entrada inicia plantão regular ou Hora Extra. Apenas um registro pode ficar aberto por médico.
7. O início e o fim do plantão do jogador são registrados uma única vez e respeitam a hora efetiva de entrada e saída; recarregar o plugin não duplica nem apaga ocorrências ou registros concluídos.
8. Cada funcionário NPC usa `mp_f_freemode_01` ou `mp_m_freemode_01` e o uniforme LSHP cadastrado para sua função e modelo, incluindo recepcionistas se essa categoria for aprovada; registro inválido não aplica roupa de outra função e gera fallback seguro e diagnóstico.
9. Os NPCs escalados chegam ao hospital no horário publicado e saem ao terminar o turno, liberando anchors e recursos; turnos sobrepostos não tentam usar o mesmo funcionário/anchor de forma incompatível.
10. Um turno do médico ativo é publicado na phone-agenda com início, fim, local, estado, ID estável, categoria de carreira e destino interno reconhecível. A agenda não cria nem edita turnos.
11. O serviço de notificação publica os avisos de plantão aprovados no horário devido, sem repetir push em cada tick, sem enviar para outro médico e sem bloquear a escala se a fila estiver cheia ou indisponível.
12. Reabrir/recarregar o sistema, trocar de médico, fechar o celular, sair do interior, morrer, interromper a interação ou descarregar o plugin não deixa roupa, foco, controles, tarefas, peds ou anchors em estado indevido.
13. Falha de leitura, corrupção, versão futura, indisponibilidade de anchor, ped ou uniforme preserva os dados recuperáveis e mantém os demais sistemas do hospital disponíveis.

## Checklist de implementação

- [x] Inspecionar contrato do perfil, ciclo de vida da troca de médico, `HospitalPopulation`, catálogo `Eclipse.tsv`, ancoragem da recepção e APIs Enhanced de modelo/roupa/interação.
- [x] Confirmar as propostas de jornada, cobertura, categorias, quantidade de pessoal, uniforme do jogador, horizonte de escala e antecedência de notificação antes de congelar os dados de produção.
- [x] Definir DTOs versionados para funcionário, modelo, uniforme, turno, folga, estado, entrada/saída e identificadores de ocorrência.
- [x] Se recepcionistas integrarem o roster, adicionar essa função ao catálogo, aos uniformes LSHP e aos padrões distribuídos com variantes masculina/feminina.
- [x] Criar arquivos distribuídos com exatamente 100 primeiros nomes e 100 sobrenomes norte-americanos, sem entradas inválidas ou duplicadas por lista.
- [x] Implementar atribuição determinística de nomes exclusivos para NPCs, mantendo o nome escolhido após reinício e evitando colisões no roster.
- [x] Implementar geração de escala que respeita cobertura, horas, intervalos, folgas, rotação e balanceamento aprovados.
- [x] Persistir escala e estado de geração de modo que recarregar o plugin não altere turnos publicados; tratar backups, corrupção e versões futuras.
- [x] Implementar consulta da escala por ID do médico ativo e leitura independente da escala de staff do hospital.
- [x] Implementar a interação da sala de uniformes para aplicar o uniforme LSHP de Médico do modelo correspondente ao perfil ativo.
- [x] Preservar o estado da roupa do jogador e restaurá-lo em fim/cancelamento/interrupção/unload sem gravar sobre a aparência casual do perfil.
- [x] Implementar interação de início de plantão no armário com validação de data/hora, perfil ativo, duplicidade, atraso e estado do turno.
- [x] Registrar conclusão/saída do jogador de modo idempotente, sem conceder plantão concluído duas vezes.
- [x] Integrar funcionários agendados à população do hospital, usando modelos freemode, uniformes LSHP e anchors compatíveis com cada função.
- [x] Sincronizar chegada e saída com o relógio ingame e liberar peds/anchors em unload, troca de perfil, falha de tarefa, saída do alcance e interior descarregado.
- [x] Implementar fallback para função sem anchor ou uniforme cadastrado, sem colocar NPC em ponto inválido nem interromper a população de pacientes.
- [x] Registrar o producer de carreira da phone-agenda e publicar apenas turnos do médico ativo, incluindo atualizações de estado sem duplicar instâncias.
- [x] Integrar push pela interface existente, validar os momentos aprovados e deduplicar por médico/turno/tipo de aviso.
- [x] Atualizar [phone-agenda](phone-agenda.md) com a existência do producer oficial e remover o bloqueio de integração de plantões quando comprovado.
- [x] Documentar esquema, regras de escala, roles, pontos físicos usados, controles, notificações, agenda e limites de simulação fora do interior.

## Validação pelo agente, sem GTA

- [x] Validar os 100 primeiros nomes e 100 sobrenomes, limites de texto, caracteres de controle e ausência de duplicatas dentro de cada lista.
- [x] Verificar que combinações atribuídas a funcionários são únicas, estáveis e independentes da ordem de leitura do JSON.
- [x] Verificar geração para dias consecutivos, passagem de semana/mês/ano, turnos que cruzam meia-noite, folgas e limites de cobertura.
- [x] Verificar invariantes de carga semanal, horas de trabalho/descanso e distribuição por turno depois de milhares de gerações determinísticas.
- [x] Verificar que regenerar a janela futura não muda ocorrências já publicadas e não duplica IDs de turno.
- [x] Verificar isolamento entre dois médicos ativos e entre escala pessoal e escala de NPCs.
- [x] Verificar uniforme correspondente a cada modelo e função, incluindo os padrões de recepcionista se aprovados, e rejeição de modelo, papel, slot ou textura incompatível sem perda de configuração válida.
- [x] Verificar restauração da aparência e limpeza da interação em conclusão, cancelamento, exceção, troca de perfil, morte simulada e unload.
- [x] Verificar que o início de plantão classifica Hora Extra e impede duplicidade conforme os limites confirmados e grava entrada/saída uma vez.
- [x] Verificar chegada/saída simuladas de NPC e liberação de anchor em cancelamento, falha de spawn e descarga do hospital.
- [x] Verificar eventos `career` da agenda com datas locais ingame, horário de fim, status, destino, troca de médico e ausência de duplicação.
- [x] Verificar push de preparação/início com IDs estáveis, falha da fila cheia e reentrada no mesmo turno sem repetição indevida.
- [x] Verificar fallback para store corrompido/ausente, backup válido, schema futuro, erro de escrita, modelo ou âncora indisponível.
- [x] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [x] Conferir cortes e cores de cabelo da equipe, homens com barba, bigode ou rosto liso e estabilidade do visual após recarregar o mesmo turno.

- [x] Com um médico freemode masculino e outro feminino, abrir a sala de uniformes e confirmar que cada um veste o uniforme LSHP correspondente sem alterar sua aparência casual salva.
- [x] Localizar o blip do vestiário, usar E no armário e conferir entrada automática, sem interação na recepção.
- [x] Iniciar Hora Extra na folga, recarregar e conferir a transição ao turno regular.
- [x] Encerrar no armário e pelo F6 longe do hospital. Conferir roupa e hora de saída na Agenda.
- [x] Em perfil sem personalização, conferir o padrão feminino de recepção importado do save Legacy.
- [x] Cumprir um turno, atravessar o horário de fim e confirmar saída/registro sem duplicação; repetir após recarregar o plugin.
- [x] Conferir a chegada e saída no hospital de médicos, enfermeiros, cirurgiões e recepcionistas de ambos os modelos, com uniformes cadastrados e nomes exibidos no diagnóstico/interface definida.
- [x] Confirmar que os NPCs usam anchors livres, não bloqueiam pacientes, portas ou circulação e desaparecem/liberam âncoras após o fim do turno.
- [x] Consultar a agenda antes e depois de alternar médicos; conferir os turnos, duração, local, estado e destino do perfil correto.
- [x] Aguardar os horários de aviso aprovados e conferir push, som/apresentação, texto e deduplicação no celular.
- [x] Avançar o relógio através de uma troca de turno e de meia-noite; conferir cobertura e ordem de chegada/saída sem salto ou repetição.
- [x] Fechar o celular, afastar-se do hospital, morrer/ser interrompido e descarregar/recarregar o plugin; confirmar restauração de roupa, controles, foco, NPCs e estado da escala.
- [x] Repetir as verificações no runtime Enhanced e no mapa de hospital aprovado para essa edição; não usar a validação Legacy como substituta.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada, o build Enhanced deve passar e cada critério de aceite deve ter validação associada. A milestone só pode ser marcada concluída depois que o usuário confirmar os cenários de interação, uniforme, horários, NPCs, notificações, agenda e compatibilidade de mapa no GTA V Enhanced. Até essa confirmação, os itens ingame ficam sem marcação.

## Evidências locais de 21/12/2026

- `scripts/Build-Plugin.ps1 -Edition Enhanced` e `-Edition Legacy` geraram os pacotes Release sem avisos ou erros. O cache ProjectData do editor foi desativado no processo.
- `scripts/Validate-Startup.ps1` aprovou 695 verificações. DutyChecks percorreu 9.000 turnos, dez semanas de conflitos acadêmicos, troca de médico, reserva e liberação, restauração com falha, tolerância, duplicidade, agenda, fila cheia, recarga, backup, falha de gravação e versão futura. HealthChecks cobre oito uniformes, slots, texturas e edição. As expectativas dos seis padrões preexistentes acompanham os arquivos do commit 118e28e. O padrão feminino de recepção veio do save Legacy. DutyChecks também cobre entrada regular às 14h36, encerramento às 22h, recarga após atraso, migração v1, Hora Extra, transição e saída antecipada.
- A inspeção dos XML do Eclipse identificou os objetos de roupa e a malha navegável. A simulação verifica regras de reserva e restauração. A execução de natives, a circulação, a aparência das peças e os pontos de interação dependem do checklist ingame.
