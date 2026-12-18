# ULSA Events

**Status:** planejada. Escopo de produto informado pelo usuário em 17/12/2026. A implementação depende de [ULSA Rating](../em-andamento/ulsa-rating.md). Cadência, interface de descoberta, faixa de preço, aplicação ao progresso de aulas e política de cobrança após interrupção estão como propostas, não requisitos confirmados.

## Objetivo

Permitir que o estudante participe opcionalmente de congressos, palestras e outros eventos acadêmicos relacionados ao curso ativo. Os rabbit holes acontecem em diferentes locais de Los Santos, fora dos horários regulares de aula, duram no máximo quatro horas do jogo e reutilizam a transição de câmera e timelapse das aulas. A participação aumenta o rating do curso; alguns eventos cobram entrada da carteira Maze Bank do médico.

## Dependências

- [ULSA Rating](../em-andamento/ulsa-rating.md): fornece rating por curso e a regra para aumentar o rating por uma participação acadêmica.
- [Medical Specialization — ULSA](../concluidas/medical-specialization.md): catálogo, curso ativo, agenda, janelas de aula, runtime rabbit hole, persistência acadêmica e app ULSA.
- [Carteira e interfaces próprias](../../decisoes/carteira-e-interfaces-proprias.md): saldo persistido por médico no Maze Bank.
- [Integração técnica da ULSA](../../arquitetura/universidade-ulsa.md): ciclo de vida do médico ativo, controle de blips, relógio do jogo e cleanup de câmera.

## Escopo confirmado

- Disponibilizar eventos durante o curso ativo e relacionados à especialização matriculada.
- Criar ao menos 20 eventos distintos por curso, totalizando pelo menos 100 registros distintos para os cinco cursos ULSA.
- Variar eventos entre locais do mapa: hospitais (incluindo Sandy Shores), um prédio diferente do acesso de aulas da ULSA, hotéis e auditórios.
- Agendar eventos em horários variáveis fora dos blocos regulares de aula, sem ultrapassar quatro horas de tempo de jogo por evento.
- Tornar eventos opcionais. A participação usa a transição já usada nas aulas: câmera sobe, timelapse, câmera retorna.
- A participação aumenta o rating do curso. Alguns eventos têm preço variável e debitam a carteira Maze Bank do médico.

## Propostas para fechar antes da implementação

| Tema | Proposta inicial | Questão em aberto |
|---|---|---|
| Descoberta | Mostrar o próximo evento do curso na Home/Agenda do app ULSA, com detalhes, preço e atalho de mapa; exibir mochila/blip no local somente enquanto o evento estiver disponível. | Confirmar se app e blip são os pontos de entrada desejados. |
| Frequência de agenda | Oferecer no máximo um evento por dia de jogo enquanto houver curso ativo, escolhendo horários variáveis e alternando os 20 eventos do curso sem repetir o último. | Quantos eventos devem ser oferecidos por dia/semana? |
| Duração | Sortear ou selecionar durações inteiras de 1 a 4 horas de jogo, e rejeitar qualquer janela que cruze um bloco 08h–12h ou 13h–17h. | Confirmar se o limite de quatro horas deve ser sempre a duração real avançada ou um máximo entre durações variadas. |
| Rating | Aplicar uma única alteração positiva de rating, equivalente à participação numa aula, sem somar presença curricular nem adiantar os marcos de prova. | Confirmar se eventos também devem contar para as dez aulas do curso. |
| Preço | Misturar eventos gratuitos e pagos; escolher preço entre $50 e $500 e mostrar o valor antes da participação. Usar somente o saldo do médico ativo. | Aprovar faixa ou informar outro intervalo. |
| Cobrança | Exigir confirmação para eventos pagos e debitar apenas uma vez, por ID estável do evento e do médico, ao concluir a participação. Não cobrar por saldo insuficiente ou falha antes da conclusão. | Confirmar se a cobrança ocorre na inscrição/início ou depois da conclusão e se há reembolso em interrupção. |
| Agenda após falha | Persistir ocorrência e resultado; ao pular o horário ou interromper o rabbit hole, não conceder rating e não cobrar. Oferecer nova ocorrência futura do conteúdo. | Confirmar a regra de reagendamento. |
| Conteúdo e locais | Manter catálogo data-driven de 100+ eventos com ID, curso, nome, resumo, local/coordenadas, data/hora ou regra de geração, duração, preço e chave de deduplicação. Validar coordenadas e entradas no jogo. | Definir nomes dos prédios e os pontos exatos durante a implementação. |

## Fora do escopo

- Minigames, palestrantes/NPCs, interiores jogáveis ou teletransporte.
- Eventos simultâneos ou acessíveis a médicos sem matrícula ativa no curso correspondente.
- Pagamentos em dinheiro vanilla/Michael, transações online ou saldo separado do Maze Bank.
- Conceder XP profissional, habilidades, formação automática ou iniciar casos médicos.
- Aumentar o rating mais de uma vez pela mesma ocorrência, inclusive após reload ou interrupção.

## Comportamento observável e critérios de aceite

1. Cada um dos cinco cursos tem pelo menos 20 eventos distintos, com conteúdo médico/acadêmico próprio à especialização.
2. O catálogo cobre hospitais (com um evento/local de Sandy Shores), prédio secundário da ULSA, hotéis e auditórios distribuídos por diferentes regiões do mapa.
3. O app ULSA e/ou o mapa mostram informações suficientes para localizar o evento disponível, conferir seu curso, horário, duração e eventual preço antes de escolher participar.
4. Nenhum evento fica disponível fora do curso ativo correspondente ou durante os blocos de aula regulares.
5. A duração avançada do relógio para qualquer evento é positiva e nunca excede quatro horas do jogo.
6. Ao iniciar uma ocorrência válida, a câmera sobe, o timelapse acontece e a câmera retorna à região do local do evento, sem teleportar o médico.
7. Completar o evento concede exatamente uma alteração positiva de rating ao curso correto; não muda curso, médico ou rating de outro curso.
8. Eventos gratuitos não movimentam saldo. Evento pago mostra o preço antes da confirmação e usa a carteira própria do médico via Maze Bank.
9. Saldo insuficiente, recusa do jogador, arquivo de carteira indisponível ou falha ao registrar pagamento não cobra e não concede rating.
10. Repetir comando, recarregar plugin, trocar médico ou interromper o evento não duplica rating ou débito.
11. Fechar ou descarregar o plugin durante a transição limpa câmera, congelamento, controles e marcador do evento.

## Checklist de implementação

- [ ] Inspecionar ULSA Rating, ciclo do app, `UniversityRuntime`, `DoctorWalletStore`, API de contexto de apps e registro/cleanup de blips antes de integrar eventos.
- [ ] Resolver e registrar as propostas de agenda, descoberta, duração, relação com frequência curricular, cobrança e reagendamento.
- [ ] Definir catálogo data-driven com pelo menos 20 entradas únicas para cada um dos cinco cursos.
- [ ] Validar ID, curso, texto, local, coordenadas, hora, duração, preço e limites de todo evento carregado.
- [ ] Garantir que os eventos e suas descrições sejam distintos; evitar gerar 20 entradas apenas trocando rótulos sobre o mesmo texto.
- [ ] Selecionar apenas eventos da especialização ativa do médico e invalidar a seleção ao trocar ou encerrar matrícula.
- [ ] Implementar agenda variável sem colisão com os blocos 08h–12h e 13h–17h, respeitando limite de duração e cadência aprovada.
- [ ] Exibir a oportunidade, curso relacionado, local, horário, duração, preço e ação opcional no app ULSA.
- [ ] Implementar blip de mapa temporário para o local disponível e removê-lo ao expirar, concluir, cancelar, trocar médico, pausar/desistir do curso ou descarregar plugin.
- [ ] Reutilizar/estender com segurança o rabbit hole de aula para entrada no ponto correto, subida de câmera, timelapse, retorno ao local e cleanup.
- [ ] Garantir que duração e avanço do relógio usem exclusivamente o relógio de jogo e nunca avancem mais de quatro horas.
- [ ] Aplicar exatamente uma concessão de rating pelo serviço do ULSA Rating após participação válida.
- [ ] Integrar pagamento à carteira do médico com ID idempotente de ocorrência e descrição compreensível no extrato Maze Bank.
- [ ] Exigir confirmação do custo e validar saldo suficiente antes de concluir evento pago conforme política aprovada.
- [ ] Tratar falha de gravação de rating/pagamento sem deixar estado parcial ou cobrar duas vezes.
- [ ] Persistir ocorrências ativas/concluídas ou reconstruí-las deterministicamente após reload, conforme regra aprovada.
- [ ] Invalidar ações/callbacks de app e eventos associados ao médico anterior após troca de perfil ou unload.
- [ ] Registrar diagnósticos sem vazar dados pessoais nem expor chaves internas ao jogador.
- [ ] Atualizar guias de uso e documentação de persistência e catálogo.

## Validação pelo agente, sem GTA

- [ ] Confirmar pelo catálogo que existem pelo menos 20 IDs distintos por curso e 100 eventos no total.
- [ ] Confirmar que todos os eventos são relacionados ao curso correspondente e os locais cobrem as categorias/regiões definidas.
- [ ] Verificar rejeição de IDs duplicados, dados incompletos, coordenadas inválidas, preço negativo e duração acima de quatro horas.
- [ ] Verificar seleção de eventos somente para a matrícula ativa e isolamento entre cursos e médicos.
- [ ] Verificar geração/seleção de horários variáveis, sem interseção com blocos de aula e dentro da duração máxima.
- [ ] Verificar que concluir uma ocorrência altera uma única vez o rating do curso correto sem somar presença curricular, conforme regra aprovada.
- [ ] Verificar eventos gratuitos sem débito e pagos com extrato e saldo do médico correto.
- [ ] Verificar saldo insuficiente, cancelamento, falha de escrita, repetição de comando e deduplicação após reload.
- [ ] Verificar evento vencido ou interrompido sem concessão indevida de rating ou pagamento, conforme regra aprovada.
- [ ] Verificar limpeza/revogação na troca de médico, pausa/desistência/conclusão do curso, fechamento de app e unload.
- [ ] Verificar persistência/migração e que falhas de eventos não danificam arquivos existentes da ULSA ou carteira.
- [ ] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Matricular-se em cada curso e conferir que os eventos oferecidos correspondem à especialização ativa.
- [ ] Percorrer eventos em hospitais de Los Santos e Sandy Shores, no prédio secundário da ULSA, em hotel e em auditório; conferir o ponto no mapa e a chegada ao local.
- [ ] Em horários de aula, conferir que nenhum evento sobrepõe os blocos regulares; em horários válidos, iniciar e completar eventos com durações variadas, incluindo o limite de quatro horas.
- [ ] Participar de evento gratuito e confirmar aumento único de rating sem avanço de aula curricular, conforme decisão final.
- [ ] Participar de evento pago, conferir preço e confirmação, extrato e saldo Maze Bank do médico; tentar saldo insuficiente e confirmar que nada é cobrado.
- [ ] Durante eventos representativos, conferir câmera subindo, timelapse, câmera retornando junto ao local e relógio avançando pelo período indicado.
- [ ] Cancelar/ignorar um evento, trocar de médico e recarregar o plugin; confirmar expiração, isolamento e ausência de rating/débito duplicado.
- [ ] Interromper rabbit hole em condições seguras (pause/morte/cutscene) e confirmar limpeza de câmera, controles, blip e eventual transação.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. Os itens ingame só podem ser marcados após confirmação do usuário na instalação GTA V Enhanced. Resultados do simulador não comprovam câmeras, relógio, blips ou outros natives no Enhanced.

## Evidências

- Planejamento: runtime atual da aula em `src/LumenSante/Runtime/UniversityRuntime.cs`; carteira própria e histórico em `src/LumenSante/Persistence/DoctorWalletStore.cs`; decisões em [ULSA Rating](../../decisoes/ulsa-rating.md) e [carteira](../../decisoes/carteira-e-interfaces-proprias.md).
- Build, checks sem GTA e validação ingame: pendentes de implementação.
