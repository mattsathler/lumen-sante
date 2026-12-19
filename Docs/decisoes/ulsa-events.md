# Decisão: ULSA Events

**Data:** 17/12/2026, complementada em 18/12/2026. **Status:** regras de produto confirmadas pelo usuário.

## Regras confirmadas

- A milestone ULSA Events depende de [ULSA Rating](../milestones/em-andamento/ulsa-rating.md).
- Durante o curso, o estudante pode participar opcionalmente de eventos acadêmicos relacionados à especialização ativa.
- Os eventos são rabbit holes e ocorrem em locais distribuídos pelo mapa: hospitais (incluindo Sandy Shores), outro prédio da ULSA, hotéis e auditórios.
- Congressos, palestras e conteúdos correlatos devem fornecer variedade. Haverá ao menos 20 eventos diferentes para cada curso atual.
- Eventos acontecem fora dos blocos regulares de aula, em horários variáveis, e duram no máximo quatro horas no relógio do jogo.
- A sequência visual é a mesma das aulas: câmera sobe, timelapse, câmera desce.
- Alguns eventos são pagos, com valores variáveis debitados do saldo Maze Bank do médico.
- A participação aumenta o rating do curso.
- A frequência é de um evento opcional por semana de calendário, disponível apenas para a matrícula ativa.
- A aba Eventos da navegação principal do app ULSA exibe os detalhes. O blip `HealthHeart` da oferta aparece automaticamente no mapa e no minimapa a partir de 24 horas antes do início e é removido quando a oferta expira. A participação acontece presencialmente, como uma aula normal, sem app, minigame ou teletransporte.
- O celular envia uma notificação 30 minutos antes do evento e outra no horário de início. Tocar em qualquer aviso abre a aba Eventos do app ULSA.
- Cada evento avança de uma a quatro horas do jogo. A duração e a cobrança não contam como presença curricular; só a conclusão aumenta o rating.
- Há eventos gratuitos e pagos entre $50 e $500. O custo é exibido antes da confirmação; o débito ocorre no início e a interrupção reembolsa pela carteira Maze Bank do mesmo médico.
- Uma oferta ignorada expira sem cobrança nem rating. A semana seguinte apresenta outro evento; o catálogo pode voltar a ciclar depois das vinte entradas do curso.

## Regras técnicas de implementação

- As ofertas usam semana de segunda a domingo e uma agenda determinística variável por curso e semana, fora dos blocos 08h–12h e 13h–17h.
- O débito e o reembolso usam IDs idempotentes e o registro acadêmico guarda a ocorrência/transação para conciliar falhas após reload.
- O [catálogo de eventos](../produto/ulsa-eventos.json) mantém pelo menos vinte eventos distintos por curso. Pontos no mundo são aproximados até confirmação no GTA V Enhanced.
- A [milestone ULSA Events](../milestones/em-andamento/ulsa-events.md) mantém os checklists e as evidências de implementação e validação.

## Relação com a ULSA anterior

Os eventos ampliam o sistema acadêmico sem alterar os horários e o limite atuais de uma presença de aula por dia. O rating será aplicado pelo sistema de ULSA Rating. Os pagamentos usam a carteira própria já integrada ao Maze Bank, sem saldo de Michael.
