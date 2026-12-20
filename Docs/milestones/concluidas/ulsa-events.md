# ULSA Events

**Status:** implementada, aguardando validação ingame. Regras de produto confirmadas pelo usuário em 18/12/2026. Depende de [ULSA Rating](ulsa-rating.md), também aguardando validação ingame.

## Objetivo

Permitir que o estudante participe opcionalmente de congressos, palestras e outros eventos acadêmicos relacionados ao curso ativo. Os rabbit holes acontecem em diferentes locais de Los Santos, fora dos horários regulares de aula, duram no máximo quatro horas do jogo e reutilizam a transição de câmera e timelapse das aulas. A participação aumenta o rating do curso; alguns eventos cobram entrada da carteira Maze Bank do médico.

## Dependências

- [ULSA Rating](ulsa-rating.md): fornece rating por curso e a regra para aumentar o rating por uma participação acadêmica.
- [Medical Specialization — ULSA](../concluidas/medical-specialization.md): catálogo, curso ativo, agenda, janelas de aula, runtime rabbit hole, persistência acadêmica e app ULSA.
- [Carteira e interfaces próprias](../../decisoes/carteira-e-interfaces-proprias.md): saldo persistido por médico no Maze Bank.
- [Integração técnica da ULSA](../../arquitetura/universidade-ulsa.md): ciclo de vida do médico ativo, controle de blips, relógio do jogo e cleanup de câmera.

## Escopo confirmado

- Disponibilizar um evento opcional por semana, durante o curso ativo e relacionado à especialização matriculada.
- Criar ao menos 20 eventos distintos por curso, totalizando pelo menos 100 registros distintos para os cinco cursos ULSA.
- Variar eventos entre locais do mapa: hospitais (incluindo Sandy Shores), um prédio diferente do acesso de aulas da ULSA, hotéis e auditórios.
- Agendar eventos em horários variáveis fora dos blocos regulares de aula, sem ultrapassar quatro horas de tempo de jogo por evento.
- Tornar eventos opcionais. A participação usa a transição já usada nas aulas: câmera sobe, timelapse, câmera retorna.
- A participação aumenta o rating do curso. Alguns eventos têm preço variável e debitam a carteira Maze Bank do médico.
- Descobrir cada oferta na aba Eventos da navegação principal do app ULSA, com detalhes e blip de coração relacionado à saúde no mapa e no minimapa, ativo a partir de 24 horas antes do início.
- Enviar uma notificação no celular 30 minutos antes do evento e outra no horário de início, abrindo a aba Eventos da ULSA ao tocar no aviso.
- A oferta dura de uma a quatro horas do jogo e não conta para as dez aulas curriculares; só aumenta o rating.
- Misturar ofertas gratuitas e pagas; preços pagos de $50 a $500. Mostrar o preço antes da confirmação, cobrar ao iniciar e reembolsar se o rabbit hole for interrompido.
- Contar semanas corridas de segunda a domingo. Oferta ignorada expira sem custo ou rating; a semana seguinte apresenta outro evento. Após percorrer o catálogo, os conteúdos podem voltar a aparecer.

## Regras de agenda e transação

| Tema | Decisão confirmada |
|---|---|
| Descoberta | Aba Eventos na navegação principal do app ULSA. Blip automático no mapa e minimapa enquanto existir uma oferta futura válida. Participação presencial no local como uma aula normal, sem app durante o evento. |
| Frequência | Um evento por semana, contado em semana de calendário. A seleção e agenda são determinísticas e variam por semana e curso. |
| Duração e horário | Duração variável de 1 a 4 horas de jogo. O evento começa fora dos blocos 08h–12h e 13h–17h e sua janela não atravessa meia-noite. |
| Rating e currículo | Uma concessão de rating ao completar. Não altera presença, avaliação ou progresso das dez aulas. |
| Preço | Mistura de eventos gratuitos e pagos, pagos entre $50 e $500. Mostrar e confirmar o valor no ponto de participação antes da cobrança. |
| Cobrança | Cobrar uma única vez ao iniciar, pela carteira do médico ativo. Interrupção reembolsa pela mesma carteira, com IDs idempotentes. |
| Ausência | Não comparecer até o fim da janela encerra a oferta sem cobrança nem rating; a semana seguinte oferece outro evento. Interrupção também encerra a ocorrência após o reembolso. |
| Notificações | Enviar um aviso 30 minutos antes do início e outro no horário de início, com IDs únicos por médico, ocorrência e etapa; tocar no aviso abre Eventos no app ULSA. |
| Catálogo e locais | Catálogo data-driven com pelo menos 20 eventos distintos por curso e resumos curtos, além de locais de hospitais, anexo ULSA, hotéis e auditórios. Pontos exatos serão verificados no jogo pelo usuário. |

## Fora do escopo

- Minigames, palestrantes/NPCs, interiores jogáveis ou teletransporte.
- Eventos simultâneos ou acessíveis a médicos sem matrícula ativa no curso correspondente.
- Pagamentos em dinheiro vanilla/Michael, transações online ou saldo separado do Maze Bank.
- Conceder XP profissional, habilidades, formação automática ou iniciar casos médicos.
- Aumentar o rating mais de uma vez pela mesma ocorrência, inclusive após reload ou interrupção.

## Comportamento observável e critérios de aceite

1. Cada um dos cinco cursos tem pelo menos 20 eventos distintos, com conteúdo médico/acadêmico próprio à especialização.
2. O catálogo cobre hospitais (com um evento/local de Sandy Shores), prédio secundário da ULSA, hotéis e auditórios distribuídos por diferentes regiões do mapa.
3. A aba Eventos na navegação principal do app ULSA mostra curso, resumo curto, local, data/hora, duração e preço; no próprio dia, a data aparece como “Hoje”.
4. A oferta tem um blip `HealthHeart` no mapa e no minimapa, sem botão para ativar a localização; ele surge exatamente 24 horas antes do início e é removido quando a oferta expira.
5. Cursos mostra apenas Resumo, Agenda e Matrícula; Habilidades permanece oculta e Eventos fica na navegação principal.
6. Nenhum evento fica disponível fora do curso ativo correspondente ou durante os blocos de aula regulares.
7. A duração avançada do relógio para qualquer evento é positiva e nunca excede quatro horas do jogo.
8. Ao iniciar uma ocorrência válida, a câmera sobe, o timelapse acontece e a câmera retorna à região do local do evento, sem teleportar o médico.
9. Completar o evento concede exatamente uma alteração positiva de rating ao curso correto; não muda curso, médico ou rating de outro curso.
10. Eventos gratuitos não movimentam saldo. Evento pago mostra o preço antes da confirmação e usa a carteira própria do médico via Maze Bank.
11. Saldo insuficiente, recusa do jogador ou arquivo de carteira indisponível não inicia o evento, não cobra e não concede rating.
12. Repetir comando, recarregar plugin, trocar médico ou interromper o evento não duplica rating ou débito; interrupção reembolsa o débito inicial uma vez.
13. Fechar ou descarregar o plugin durante a transição limpa câmera, congelamento, controles e marcador do evento.
14. O celular notifica 30 minutos antes e no horário de início de cada oferta, sem duplicação por ocorrência, e os avisos abrem a aba Eventos da ULSA.

## Checklist de implementação

- [x] Inspecionar ULSA Rating, ciclo do app, `UniversityRuntime`, `DoctorWalletStore`, API de contexto de apps e registro/cleanup de blips antes de integrar eventos.
- [x] Resolver e registrar agenda, descoberta, duração, relação com frequência curricular, cobrança e expiração em `Docs/decisoes/ulsa-events.md`.
- [x] Definir catálogo data-driven com 20 entradas únicas para cada um dos cinco cursos.
- [x] Validar ID, curso, texto, local, coordenadas e limites do catálogo carregado; geração limita duração e preço às regras aprovadas.
- [x] Garantir títulos e resumos únicos, específicos de cada curso, sem templates repetidos.
- [x] Selecionar apenas eventos da especialização ativa e invalidar ações/marker quando a matrícula muda ou termina.
- [x] Implementar uma oferta determinística por semana, sem colisão com 08h–12h ou 13h–17h e terminando até 23h.
- [x] Exibir curso, local, resumo curto, horário, duração e preço na aba Eventos da navegação principal do app ULSA; usar “Hoje” na data da própria ocorrência.
- [x] Criar blip `HealthHeart` registrado em `StoryBlipVisibility`, visível no mapa/minimapa a partir de 24 horas antes do início e limpá-lo ao expirar, concluir, cancelar, trocar médico, pausar/desistir do curso ou descarregar plugin.
- [x] Remover Eventos da navegação de Cursos e ocultar Habilidades nessa tela.
- [x] Reutilizar a transição presencial existente para interação no local, subida de câmera, timelapse, retorno à região e cleanup.
- [x] Usar o relógio do jogo e duração de uma a quatro horas, com fim antes de meia-noite.
- [x] Aplicar uma concessão de rating sem tocar na presença curricular.
- [x] Integrar débito/reembolso à carteira do médico com comandos idempotentes e descrições no extrato Maze Bank.
- [x] Mostrar o preço antes da confirmação presencial e rejeitar saldo insuficiente sem iniciar a atividade.
- [x] Persistir a intenção, o início, a conclusão e a restituição; reconciliar falhas sem duplicar débito ou rating.
- [x] Reconstruir a oferta por semana e conciliar transações pendentes após reload.
- [x] Revogar wrappers do app e interromper/reembolsar atividade antes de trocar o médico ou descarregar o plugin.
- [x] Registrar falhas e resultados sem expor IDs internos ou dados pessoais no jogo.
- [x] Publicar notificações únicas 30 minutos antes e no início do evento, vinculadas à aba Eventos da ULSA.
- [x] Atualizar guias de uso, persistência e catálogo.

## Validação pelo agente, sem GTA

- [x] Confirmar pelo catálogo que existem 20 IDs por curso e 100 eventos no total (leitura JSON e contagem estática).
- [x] Confirmar associação entre curso e tópicos e cobertura de hospitais, anexo, hotéis e auditórios pelo validador do catálogo.
- [x] Implementar rejeição de IDs duplicados, dados incompletos, coordenadas inválidas e limites inválidos no carregamento do catálogo.
- [x] Revisar seleção ativa e isolamento por médico/curso no serviço acadêmico, carteira e wrapper revogável do app.
- [x] Revisar os limites matemáticos do gerador semanal: horários fora das aulas, duração até quatro horas e fim até 23h.
- [x] Revisar transação atômica de conclusão: status e rating são persistidos juntos, sem frequência curricular.
- [x] Revisar eventos gratuitos sem transação e pagamentos/reembolsos no extrato idempotente do médico correto.
- [x] Revisar saldo insuficiente, gravação falha, repetição de comando, troca de médico e recuperação após reload no fluxo de compensação.
- [x] Revisar expiração e interrupção sem rating; ocorrência interrompida é reembolsada e consumida.
- [x] Revisar cleanup/revogação na troca de médico, encerramento da matrícula, app e unload.
- [x] Revisar os gatilhos de lembrete de evento, IDs estáveis por ocorrência e destino reconhecido pelo app ULSA.
- [x] Revisar o limite `StartsAt - 24h` para criação do blip e o sprite médico usado no mapa/minimapa.
- [x] Atualizar leitor e migração acadêmica v1/v2/v3 para v4, preservando backups e carteira separada.
- [x] Confirmar build Release Enhanced.
- [x] Executar `scripts/Validate-Startup.ps1` (433 checks passaram em 19/12/2026).

## Validação ingame, dependente do GTA do usuário

- [ ] Matricular-se em cada curso e conferir que os eventos oferecidos correspondem à especialização ativa.
- [ ] Conferir o mapa e o minimapa antes e depois do marco de 24 horas antes do evento: o ícone de coração deve estar ausente antes e aparecer nesse marco; confirmar que some após a oferta expirar.
- [ ] Percorrer eventos em hospitais de Los Santos e Sandy Shores, no prédio secundário da ULSA, em hotel e em auditório; conferir o ponto no mapa e a chegada ao local.
- [ ] Em horários de aula, conferir que nenhum evento sobrepõe os blocos regulares; em horários válidos, iniciar e completar eventos com durações variadas, incluindo o limite de quatro horas.
- [ ] Participar de evento gratuito e confirmar aumento único de rating sem avanço de aula curricular, conforme decisão final.
- [ ] Participar de evento pago, conferir preço e confirmação, extrato e saldo Maze Bank do médico; tentar saldo insuficiente e confirmar que nada é cobrado.
- [ ] Durante eventos representativos, conferir câmera subindo, timelapse, câmera retornando junto ao local e relógio avançando pelo período indicado.
- [ ] Cancelar/ignorar um evento, trocar de médico e recarregar o plugin; confirmar expiração, isolamento e ausência de rating/débito duplicado.
- [ ] No dia do evento, com o telefone fechado e matrícula ativa, use `F6 > Gerenciar horário atual` para ajustar o relógio para 30 minutos antes do início; confirme uma prévia no celular e, ao tocar nela, a aba Eventos. Ajuste para o horário de início e confirme o segundo aviso, sem cópias após alguns segundos.
- [ ] Interromper rabbit hole em condições seguras (pause/morte/cutscene) e confirmar limpeza de câmera, controles, blip e eventual transação.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. Os itens ingame só podem ser marcados após confirmação do usuário na instalação GTA V Enhanced. Resultados do simulador não comprovam câmeras, relógio, blips ou outros natives no Enhanced.

## Evidências

- Catálogo: [ulsa-eventos.json](../../produto/ulsa-eventos.json), 100 registros; leitura JSON confirmou 20 por curso, sem IDs/resumos duplicados e com resumos de até 72 caracteres. `UlsaEventCatalog` também valida a estrutura e categorias exigidas ao carregar.
- Persistência: `scripts/LumenSante/lsu/<id>.json` migra para v4 com histórico de evento e transações de compensação; a carteira usa o livro-razão existente com chaves idempotentes.
- Build: `./scripts/Build-Plugin.ps1` concluiu em Release Enhanced e produziu `artifacts/Enhanced/LumenSante.dll`, sem erros. O MSBuild emitiu um aviso de acesso negado ao cache ProjectData do usuário, fora do workspace.
- `scripts/Validate-Startup.ps1` passou com 433 checks em 19/12/2026; a primeira execução apontou uma expectativa antiga de navegação para Avisos, corrigida para Eventos antes da repetição aprovada. Não houve teste ingame.
- Correção de notificações (19/12/2026): `UlsaNotificationProducer` agora agenda aviso 30 minutos antes e no início, com deduplicação por ocorrência e destino `events`. `scripts/Build-Plugin.ps1 -Edition Enhanced` passou com 0 erros; persistiu 1 aviso do VS Code ProjectData ao gravar cache fora do workspace. `git diff --check` passou; não executei testes nem validei no GTA.
- Ajuste do marcador (19/12/2026): usa `BlipSprite.HealthHeart` e só é criado em `StartsAt - 24h`. Build Enhanced passou com 0 erros e 1 aviso não bloqueante do VS Code ProjectData fora do workspace; `git diff --check` passou. A confirmação visual e a remoção após expiração continuam pendentes no Enhanced.
- Referências e coordenadas candidatas: [guia do catálogo e validação ingame](../../produto/ulsa-eventos.md).
