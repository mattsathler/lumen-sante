# phone-agenda

**Status:** planejada. Escopo de produto informado pelo usuário em 17/12/2026. O provider que cria a escala de plantões futuros ainda não existe; sua integração é requisito para mostrar plantões reais e depende da decisão/milestone futura de carreira que os agenda.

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
- Aulas ULSA, inclusive reprise lógica da tarde sem criar duplicata diária.
- Provas periódicas, prova final e recuperações ULSA.
- Eventos acadêmicos ULSA com horário/local confirmado.
- Serviços mecânicos Ride4U, quando houver ordem, previsão de término ou retirada do veículo.
- Sono/horário de despertar da LS Real Estate, se o sistema registrar esse horário como evento oficial.
- Novos tipos futuros, publicados através do contrato versionado de eventos.

Eventos sem horário podem aparecer como dia inteiro. Eventos cancelados ou remarcados pelo produtor oficial devem refletir o estado atualizado, sem permitir edição direta na agenda.

## Propostas de implementação ainda abertas

| Tema | Proposta inicial | Ponto a confirmar |
|---|---|---|
| Escala de plantões | A agenda consome turnos gerados e persistidos pelo futuro sistema oficial de carreira; não cria datas nem repetições por conta própria. | Qual milestone implementará e manterá a escala futura de plantões? Sem ela, o app não pode exibir plantões reais. |
| Eventos passados | Mostrar eventos passados na mesma navegação por data; estado concluído/cancelado fica visível nos detalhes. | Manter histórico sem limite ou limitar o intervalo navegável? |
| Filtros | Oferecer filtro de leitura por categoria/produtor, sem apagar dados nem mudar a agenda fonte. | Quais filtros e categorias aparecem inicialmente? |
| Marca visual | Replicar hierarquia, densidade, navegação e vistas mobile do Google Calendar; usar nome/ícone do Lumen Santé e conteúdo próprio. | Confirmar plataforma móvel de referência (Android ou iOS) e versão/capturas de referência no início da implementação. |
| Fusos e relógio | Exibir horários no relógio/calendário ingame de Los Santos; os produtores fornecem instantes locais ingame e não timestamps UTC de calendário externo. | Confirmar regra para horário de verão/data se futuramente existir calendário real/externo. |
| Eventos sem produtor ativo | O contrato recebe produtores conforme cada domínio existe; se um sistema ainda não estiver implementado, exibir estado vazio ou indisponível sem criar fixtures como conteúdo de produção. | Aprovar integração da agenda por etapas conforme os produtores forem implementados? |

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
7. Uma aula/reprise lógica ULSA não aparece como duas aulas no mesmo dia; provas/recuperações/eventos distintos preservam suas próprias datas.
8. Itens de fontes diferentes não são mesclados indevidamente; IDs iguais deduplicam apenas eventos do mesmo produtor/instância.
9. Falha/indisponibilidade de um producer não remove eventos válidos de outros producers nem impede abertura/navegação do app.
10. Fechar/reabrir app, trocar de médico ou recarregar plugin não duplica eventos nem mantém itens em cache do médico anterior.
11. Controles de navegação do calendário alteram somente a visualização; não há ação de inserir, editar, apagar ou alterar status de evento.
12. Se não existir escala de plantões no sistema, a agenda apresenta estado vazio/indisponível para plantões e diagnóstico, sem inventar compromissos. A milestone não pode ser considerada totalmente integrada até um provider oficial alimentar os plantões futuros.

## Checklist de implementação

- [ ] Inspecionar ciclo do app de telefone, contexto revogável, `PhoneAppRegistry`, ULSA e contrato futuro de notificações antes de integrar.
- [ ] Definir e versionar contrato somente leitura para evento oficial: ID produtor/instância, título, descrição, início/fim ingame, dia inteiro, local, categoria, status e destino interno opcional.
- [ ] Implementar registro de producers com isolamento de falha e rejeição de IDs/timestamps/conteúdo inválidos.
- [ ] Definir reconciliação por ID para atualizar/remover eventos quando o produtor oficial cancela, remarca ou conclui uma ocorrência.
- [ ] Integrar aulas ULSA sem duplicar a reprise diária.
- [ ] Integrar provas, final e recuperação quando ULSA Rating estiver disponível.
- [ ] Integrar eventos da ULSA quando ULSA Events estiver disponível.
- [ ] Definir a dependência e contrato com o produtor futuro de plantões; não gerar datas de plantão por heurística no app.
- [ ] Integrar plantões futuros reais assim que o provider oficial de escala existir e documentar a dependência no roadmap.
- [ ] Integrar Ride4U e LS Real Estate somente quando esses produtores estiverem implementados e houver datas/horários oficiais para publicar.
- [ ] Registrar phone-agenda pelo catálogo modular de apps e adicionar ícone/posição à Home.
- [ ] Implementar vistas móveis Agenda, Dia, 3 dias, Semana e Mês com navegação por data e Hoje.
- [ ] Implementar painel de detalhes somente leitura, pesquisa/filtros aprovados e ação para destino interno válido.
- [ ] Implementar identidade visual e interação conforme a referência móvel escolhida, sem dependência de Google Services ou conta externa.
- [ ] Validar adaptação às dimensões do telefone 2D, mouse/scroll, safe areas e escala de interface.
- [ ] Garantir que o jogador não tenha affordance nem rota de entrada que crie/edite/apague/arraste eventos.
- [ ] Revogar snapshots/callbacks de evento na troca de médico, fechamento, unload e falha de producer.
- [ ] Atualizar documentação do contrato, integração dos producers, limitações e estados vazios.

## Validação pelo agente, sem GTA

- [ ] Verificar contrato tipado, IDs únicos, horários/durações, eventos de dia inteiro, localização e status.
- [ ] Verificar que IDs repetidos atualizam a mesma ocorrência e eventos de producers diferentes não colidem.
- [ ] Verificar cancelamento, remarcação, conclusão e falha de um producer sem corromper outras fontes.
- [ ] Verificar isolamento por médico e limpeza de cache/contexto após troca/reload.
- [ ] Verificar que a reprise ULSA não duplica item e que provas/recuperações/events acadêmicos conservam horários distintos.
- [ ] Verificar plantões futuros fornecidos pelo fixture do contrato, inclusive mudanças/cancelamento e dados por médico.
- [ ] Verificar busca, filtros, navegação de datas e cinco vistas sem nenhuma ação de escrita no producer.
- [ ] Verificar fallback de destino desconhecido e indisponibilidade de um app fonte.
- [ ] Verificar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Abrir phone-agenda e comparar com as capturas de referência mobile aprovadas; conferir navegação e aparência nas vistas Agenda, Dia, 3 dias, Semana e Mês.
- [ ] Conferir plantões futuros publicados pelo sistema de carreira com médico A; trocar para médico B e confirmar horários próprios.
- [ ] Consultar evento ULSA, prova/recuperação e eventos acadêmicos nos dias corretos, sem duplicação de aula/reprise.
- [ ] Abrir detalhes de evento com e sem localização/destino interno e confirmar fallback para destino indisponível.
- [ ] Alterar ou cancelar evento pelo sistema produtor de teste e confirmar atualização automática na agenda sem edição manual.
- [ ] Navegar meses/dias para trás e para frente, retornar a Hoje, buscar/filtrar e confirmar que nenhuma ação altera evento fonte.
- [ ] Fechar app, trocar médico e recarregar plugin; confirmar atualização do relógio ingame e ausência de itens antigos/duplicados.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. A aparência no telefone, os horários do jogo e a escala de plantões real dependem de validação no GTA V Enhanced e da existência do provider oficial de carreira; fixtures sem GTA não comprovam esses comportamentos.

## Evidências

- Estado atual: o app ULSA calcula agenda acadêmica a partir do cronograma e do relógio de jogo; ainda não existe app pessoal de agenda nem produtor de plantões futuros no código.
- Referência visual: [Google Calendar Help — Android](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DAndroid) e [iOS](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DiOS).
- Build, checks sem GTA e validação ingame: pendentes de implementação.
