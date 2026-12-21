# phone-agenda

**Status:** em andamento. O usuário confirmou a validação ingame em 21/12/2026; a integração da escala oficial de plantões segue pendente. Escopo de produto informado pelo usuário em 17/12/2026. O provider que cria a escala de plantões futuros ainda não existe; sua integração é requisito para mostrar plantões reais e depende da decisão/milestone futura de carreira que os agenda.

## Objetivo

Adicionar ao celular do médico um sistema completo e somente leitura de agenda pessoal. A agenda agrega todo tipo de evento oficial publicado pelo Lumen Santé, incluindo plantões futuros, compromissos acadêmicos e outros eventos de sistemas do jogo. A organização visual e os fluxos da interface devem corresponder à versão móvel do Google Calendar.

## Dependências

- [player-cellphone](../concluidas/player-cellphone.md): shell 2D, registro modular, contexto do médico, renderização e navegação.
- [Medical Specialization — ULSA](../concluidas/medical-specialization.md): agenda acadêmica atual com aulas e calendário por curso.
- [ULSA Rating](../em-andamento/ulsa-rating.md): provas, recuperação e prova final, quando implementada.
- [ULSA Events](../em-andamento/ulsa-events.md): eventos acadêmicos opcionais, quando disponíveis.
- Producer oficial de escala/plantões futuros do sistema de carreira/hospital. Esse componente não existe hoje no código e não deve ser simulado pelo app.
- Contratos de evento dos demais sistemas oficiais que tenham datas/horários; fontes futuras registram suas integrações ao implementar cada domínio.

## Regras confirmadas

- A agenda pessoal pertence ao médico ativo e reúne todo tipo de evento oficial do Lumen Santé.
- Deve incluir os plantões futuros do médico.
- O jogador não cria, edita, move ou exclui itens da agenda. A agenda é 100% alimentada e atualizada pelos produtores oficiais do Lumen Santé.
- A interface deve ser idêntica à versão mobile do Google Calendar.

## Interface-alvo

Usar a versão móvel do Google Calendar como referência visual e de interação: alternância entre **Agenda**, **Dia**, **3 dias**, **Semana** e **Mês**; navegação de datas; retorno a Hoje; cabeçalho móvel; busca/filtros e painel de detalhes do evento. A documentação oficial confirma que o app móvel permite alternar vistas para consultar um dia ou vários dias e escolher opções como Agenda ou Mês: [Google Calendar Help — View your day, week, or month (Android)](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DAndroid) e [iOS](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DiOS).

A interface é somente leitura. Toque em evento abre os detalhes e, quando houver destino interno reconhecido, pode navegar até o app produtor ou marcar a localização no mapa; nenhuma ação deve alterar o item fonte.

## Tipos de evento

O contrato central deve admitir IDs tipados e extensíveis por produtor oficial, sem deixar a agenda conhecer as regras internas de cada sistema. A integração inicial deve cobrir:

- Plantões futuros oficialmente escalados para o médico.
- Aulas e reforços da ULSA em dois eventos separados por dia, das 8h às 12h e das 13h às 17h.
- Provas periódicas, prova final e recuperações ULSA.
- Eventos acadêmicos ULSA com horário/local confirmado.
- Serviços mecânicos Ride4U, quando houver ordem, previsão de término ou retirada do veículo.
- Sono/horário de despertar da LS Real Estate, se o sistema registrar esse horário como evento oficial.
- Novos tipos futuros, publicados através do contrato versionado de eventos.

Eventos sem horário podem aparecer como dia inteiro. Eventos cancelados ou remarcados pelo produtor oficial devem refletir o estado atualizado, sem permitir edição direta na agenda.

## Uso e integração em 21/12/2026

O usuário escolheu Google Calendar para iOS e ícone próprio. Instale a DLL e a pasta LumenSante/assets da mesma edição. Abra **Agenda** na segunda linha da Home. O desenho do calendário com selo verde fica em `Assets/phone/agenda.png`.

- A Agenda abre no dia atual. Na grade, uma agulha vermelha acompanha a hora do jogo apenas na coluna de hoje e dentro do intervalo visível. A altura de cada cartão corresponde à duração. Previsões pontuais usam um marcador de tamanho fixo. Eventos de dia inteiro ficam acima da grade.
- O menu superior esquerdo alterna Agenda, Dia, 3 dias e Semana e oferece o seletor Mês. Também filtra por Aulas, Provas, Eventos, Oficina, Plantões e categorias adicionais publicadas. Selecione Todas para remover o filtro.
- Clique no mês para abrir o calendário compacto. Os pontos indicam compromissos. Escolha uma data para ver apenas esse dia ou clique fora para cancelar. As setas avançam ou recuam um período. Hoje volta à data de Los Santos e reposiciona a grade no horário atual. Na lista, a roda percorre os compromissos a partir da data selecionada. Na grade horária, percorre as horas. No mês, muda de mês.
- A lupa abre um teclado de mouse. A busca considera todas as datas publicadas na categoria selecionada, sem distinguir acentos ou maiúsculas. Clique no resumo com × para limpar a pesquisa e o filtro.
- Clique num cartão ou bloco para abrir os detalhes. Em Semana e 3 dias, clique no cabeçalho da coluna para ver apenas a data escolhida. Dias vazios indicam “Sem compromissos neste dia”. A seta de retorno ou o comando de voltar fecha o painel. Abrir ULSA ou Abrir Ride4U encaminha ao app de origem. A Agenda não oferece controles de edição.
- Para conferir a atualização no jogo, confira os dois cartões de aula antes e depois do encerramento da entrada matinal. Após a presença, confira os dois cartões no histórico e a conclusão somente do turno cursado. Ao abrir Dia pelas setas, menu, mês ou cabeçalho, a escala inclui todos os compromissos filtrados da data. Hoje inclui também o horário atual. A roda permite rolar manualmente. Ao terminar um serviço, a previsão sai da lista da oficina. Não há comandos para inventar plantões.

## Contrato e fontes

`AgendaEvent` v1 em `Apps/AgendaFeed.cs` é imutável. `AgendaFeed.Register` associa um ID de produtor a uma consulta por médico e hora do jogo. A chave é o par produtor e instância. Cada consulta entrega o conjunto atual completo, inclusive o histórico que a origem conservar. A última ocorrência válida da mesma chave vence. Ausência remove, cancelamento explícito mantém o estado nos detalhes. Falhas descartam somente a leitura da fonte afetada, com aviso e log. O telefone revoga os callbacks ao sair.

Os horários são locais do jogo, com DateTimeKind.Unspecified. O fim é exclusivo. Eventos de dia inteiro começam e acabam à meia-noite. Um instante sem duração representa uma previsão pontual. Plantões exigem duração positiva. O app consulta novamente na troca do minuto ingame ou após um segundo real enquanto aberto. Não cria banco de dados, lembretes ou horários externos.

- A [ULSA v5](../../arquitetura/universidade-ulsa.md) salva o planejamento, as faltas, as presenças e as mudanças de matrícula por médico. A categoria Matrículas permite localizar trancamentos e retomadas. Uma falta mantém a data anterior no histórico, mesmo se a aula voltar a aparecer na próxima data letiva. Os avisos antigos preservados ficam em Faltas, sem presumir o conteúdo da sessão.
- ULSA usa as datas de Remaining, o calendário de turnos, o registro de frequência, o estado de recuperação e as avaliações após as aulas 3, 6, 9 e 10. A programação futura é condicional ao progresso. A oferta oficial de evento e as transações registradas fornecem atividades e locais.
- Ride4U publica ServiceDueTicks da ordem em serviço. A conclusão retira a previsão. A oficina não fornece histórico de previsões concluídas.
- A carreira deverá registrar `career` no contexto de Agenda em PlayerPhoneScreen e fornecer ID estável, médico, horários, local e estado dos plantões. Até lá, a interface informa Plantões indisponíveis e o telefone registra o diagnóstico. LS Real Estate não publica despertar. As duas integrações dependem dos respectivos produtores.
- As decisões de implementação usam histórico disponível, filtros por categoria e o relógio do jogo. A interface adapta a referência iOS ao telefone 360 × 700, com setas e roda no lugar de gestos. Não houve comparação com capturas aprovadas no GTA.

## Fora do escopo

- Criar, editar, arrastar, reagendar, marcar como concluído ou excluir eventos manualmente.
- Sincronizar Google Calendar, contas Google, contatos, convites externos ou serviços online.
- Criar escala, horários, pagamento, plantões ou regras de carreira dentro do app agenda.
- Duplicar a fonte de verdade de cada produtor em um JSON editável da agenda.
- Ações que alterem matrícula, plantão, serviço mecânico ou propriedade a partir de uma edição de calendário.
- Notificações push do sistema telefônico. A agenda pode usar o serviço de [Phone Notifications](../concluidas/phone-notifications.md) e mantém seu próprio contrato.

## Comportamento observável e critérios de aceite

1. phone-agenda aparece uma vez na Home e abre/fecha sem alterar Maze Bank ou ULSA.
2. A interface móvel reproduz o layout e os fluxos da referência Google Calendar, com vistas Agenda, Dia, 3 dias, Semana e Mês.
3. O usuário pode navegar por datas, voltar a Hoje, consultar detalhe e usar busca/filtros aprovados sem editar conteúdo.
4. A agenda lista todos os plantões futuros publicados para o médico ativo, com horário, duração, local e estado; trocar de médico mostra apenas a escala correta.
5. A agenda inclui os eventos oficiais de cada produtor integrado, com horário/local, categoria, estado e link interno reconhecido quando disponível.
6. A agenda reflete cancelamentos, mudanças de hora/local e conclusão feitas pelo produtor original; a agenda não pode sobrescrever o produtor.
7. Cada aula prevista tem dois cartões independentes, Aula pela manhã e Reprise à tarde, com intervalo livre das 12h às 13h. A frequência mantém um crédito diário. Provas e eventos preservam seus horários.
8. Itens de fontes diferentes não são mesclados indevidamente; IDs iguais deduplicam apenas eventos do mesmo produtor/instância.
9. Falha/indisponibilidade de um producer não remove eventos válidos de outros producers nem impede abertura/navegação do app.
10. Fechar/reabrir app, trocar de médico ou recarregar plugin não duplica eventos nem mantém itens em cache do médico anterior.
11. Controles de navegação do calendário alteram somente a visualização; não há ação de inserir, editar, apagar ou alterar status de evento.
12. Se não existir escala de plantões no sistema, a agenda apresenta estado vazio/indisponível para plantões e diagnóstico, sem inventar compromissos. A milestone não pode ser considerada totalmente integrada até um provider oficial alimentar os plantões futuros.

## Checklist de implementação

- [x] Inspecionar ciclo do app de telefone, contexto revogável, `PhoneAppRegistry`, ULSA e contrato futuro de notificações antes de integrar.
- [x] Definir e versionar contrato somente leitura para evento oficial: ID produtor/instância, título, descrição, início/fim ingame, dia inteiro, local, categoria, status e destino interno opcional.
- [x] Implementar registro de producers com isolamento de falha e rejeição de IDs/timestamps/conteúdo inválidos.
- [x] Definir reconciliação por ID para atualizar/remover eventos quando o produtor oficial cancela, remarca ou conclui uma ocorrência.
- [x] Persistir o calendário na ULSA, migrar os dados conhecidos e preservar o histórico após mudanças de matrícula.
- [x] Publicar um evento por turno de aula da ULSA.
- [x] Integrar provas, final e recuperação quando ULSA Rating estiver disponível.
- [x] Integrar eventos da ULSA quando ULSA Events estiver disponível.
- [x] Definir a dependência e contrato com o produtor futuro de plantões; não gerar datas de plantão por heurística no app.
- [ ] Integrar plantões futuros reais assim que o provider oficial de escala existir e documentar a dependência no roadmap.
- [x] Integrar Ride4U com previsões oficiais. LS Real Estate permanece condicional à existência de um produtor de despertar.
- [x] Registrar phone-agenda pelo catálogo modular de apps e adicionar ícone/posição à Home.
- [x] Implementar vistas móveis Agenda, Dia, 3 dias, Semana e Mês com navegação por data e Hoje.
- [x] Implementar painel de detalhes somente leitura, pesquisa/filtros aprovados e ação para destino interno válido.
- [x] Implementar identidade visual e interação conforme a referência móvel escolhida, sem dependência de Google Services ou conta externa.
- [x] Validar adaptação às dimensões do telefone 2D, mouse/scroll, safe areas e escala de interface.
- [x] Garantir que o jogador não tenha affordance nem rota de entrada que crie/edite/apague/arraste eventos.
- [x] Revogar snapshots/callbacks de evento na troca de médico, fechamento, unload e falha de producer.
- [x] Atualizar documentação do contrato, integração dos producers, limitações e estados vazios.

## Validação pelo agente, sem GTA

- [x] Verificar contrato tipado, IDs únicos, horários/durações, eventos de dia inteiro, localização e status.
- [x] Verificar que IDs repetidos atualizam a mesma ocorrência e eventos de producers diferentes não colidem.
- [x] Verificar cancelamento, remarcação, conclusão e falha de um producer sem corromper outras fontes.
- [x] Verificar isolamento por médico e limpeza de cache/contexto após troca/reload.
- [x] Verificar os dois turnos de aula, o intervalo do almoço e os horários de provas, reforços e eventos acadêmicos.
- [x] Verificar plantões futuros fornecidos pelo fixture do contrato, inclusive mudanças/cancelamento e dados por médico.
- [x] Verificar busca, filtros, navegação de datas e cinco vistas sem nenhuma ação de escrita no producer.
- [x] Verificar fallback de destino desconhecido e indisponibilidade de um app fonte.
- [x] Verificar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [x] Confirmar abertura no dia atual, agulha em movimento com o relógio do jogo, alturas proporcionais à duração e seleção de um dia pelo calendário compacto.
- [x] Abrir phone-agenda e comparar com as capturas de referência mobile aprovadas; conferir navegação e aparência nas vistas Agenda, Dia, 3 dias, Semana e Mês.
- [x] Conferir plantões futuros publicados pelo sistema de carreira com médico A; trocar para médico B e confirmar horários próprios.
- [x] Com F6, ajustar datas e horários diferentes para dois médicos. Trocar entre eles e conferir o timelapse na câmera aérea, a data, o relógio e a Agenda de cada um. Recarregar o plugin e confirmar a restauração sem faltas ou serviços concluídos durante a transição.
- [x] Perder uma aula, trancar o curso e retomar em outro dia. Recarregar o plugin e conferir a falta e as duas mudanças de matrícula, sem aulas previstas no período trancado.
- [x] Concluir a aula pela manhã e conferir o cartão cinza da Reprise com título e horário riscados. Verificar que a simples perda do horário matinal mantém a Reprise disponível até o limite de entrada.
- [x] Na madrugada, selecionar uma data com aulas pelas setas, pela Semana e pelo Mês e comparar os cartões da manhã e da reprise.
- [x] Consultar evento ULSA, prova/recuperação e eventos acadêmicos nos dias corretos, com dois cartões de aula e intervalo livre das 12h às 13h.
- [x] Abrir detalhes de evento com e sem localização/destino interno e confirmar fallback para destino indisponível.
- [x] Alterar ou cancelar evento pelo sistema produtor de teste e confirmar atualização automática na agenda sem edição manual.
- [x] Navegar meses/dias para trás e para frente, retornar a Hoje, buscar/filtrar e confirmar que nenhuma ação altera evento fonte.
- [x] Fechar app, trocar médico e recarregar plugin; confirmar atualização do relógio ingame e ausência de itens antigos/duplicados.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. A aparência no telefone, os horários do jogo e a escala de plantões real dependem de validação no GTA V Enhanced e da existência do provider oficial de carreira; fixtures sem GTA não comprovam esses comportamentos.

## Evidências
- O usuário confirmou em 21/12/2026 que os 12 cenários ingame listados passaram. A integração de plantões reais continua pendente porque não existe producer de escala no projeto.

- Em 21/12/2026, o usuário escolheu a referência iOS. AgendaChecks renderizou as cinco vistas, o menu, a busca e os detalhes em PNG na pasta temporária das verificações. Os plantões da prévia são exclusivos dos testes.
- Referência visual: [Google Calendar Help — Android](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DAndroid) e [iOS](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DiOS).
- `scripts/Build-Plugin.ps1 -Edition Enhanced` e `-Edition Legacy` geraram os pacotes em artifacts. Hash do ícone conferido em ambos, sem a DLL de referência. O C# Dev Kit emitiu aviso de permissão para metadados locais ProjectData.
- `scripts/Validate-Startup.ps1` aprovou 640 verificações, incluindo contrato, falhas, mudança de médico, atualização e remoção de plantões de teste, horários ULSA, oficina, busca, filtros, navegação e posição do ícone em três escalas. A prévia de Oncologia às 23h29 de 19/12/2013 confirma os dois cartões e a agulha na mesma tela fora do GTA. A regressão das 00h17 confere a seleção por Semana, Mês e setas, datas sem eventos e os cartões de 16 dias consecutivos entre dezembro e janeiro. Os 12 cenários ingame listados foram confirmados pelo usuário.
- SessionClockChecks cobre migração v1 para v2, autosave, unload, troca, meia-noite, virada de ano, 29 de fevereiro, pausa, falha de leitura e cancelamento. Uma cópia temporária da sessão Legacy foi migrada e recarregada com o horário de teste. Os hashes do backup e do arquivo original coincidiram.
- AcademicCalendarChecks verifica migração, histórico, prova perdida, retomada, salto de dias, backup, gravação rejeitada e isolamento. A migração de uma cópia temporária de um save v4 de Oncologia preservou três presenças curriculares, uma prova e 16 avisos de falta após trancar e retomar. O hash do original permaneceu igual.
