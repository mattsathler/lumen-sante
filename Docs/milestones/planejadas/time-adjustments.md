# Time Adjustments

**Status:** planejada. Escopo informado pelo usuário em 17/12/2026.

## Objetivo

Reduzir em quatro vezes a velocidade da passagem natural do relógio do GTA V: cada dia/noite dura quatro vezes mais tempo real. Isso dá ao jogador mais tempo de jogo para atividades durante dia/noite e deslocamentos antes de horários agendados.

## Dependências

- Runtime compatível com ScriptHookVDotNet Enhanced API v3.
- A API instalada expõe `GTA.Chrono.GameClock.MillisecondsPerGameMinute` com leitura/escrita. O código atual usa `GameClock.Now` para leitura e saltos intencionais de horário, mas ainda não altera essa velocidade.
- Aulas ULSA e outros agendamentos usam o relógio do jogo; devem continuar seguindo a hora ingame, agora com a progressão natural mais lenta.

## Comportamento confirmado

- O relógio natural do jogo deve correr a 1/4 da velocidade atual, ou seja, cada minuto ingame leva quatro vezes mais tempo real que levaria sem o plugin.
- A mudança deve afetar dias e noites por igual.
- O objetivo é dar mais tempo para atividades e trajetos em cada período, sem perder um horário por causa da velocidade natural atual.

## Proposta técnica de integração

Para realizar a regra confirmada sem alterar velocidade de gameplay, a proposta é:

- Ajustar apenas a taxa natural do relógio usando `GameClock.MillisecondsPerGameMinute` com base no valor encontrado ao carregar: `baseline × 4`.
- Não usar `SET_TIME_SCALE`; animações, movimento, física, tráfego e resposta dos controles continuam na velocidade normal.
- Manter saltos/avanços explícitos de relógio dos rabbit holes no horário-alvo pedido; alterar somente a passagem natural.
- Aplicar durante a vida do plugin e restaurar o valor capturado no unload/encerramento.
- Tornar inicialização/reload idempotente para não multiplicar o fator repetidamente.
- Não acrescentar seletor/configuração de velocidade; manter o fator fixo em quatro.

O comportamento de outro script que também altere `MillisecondsPerGameMinute` durante a sessão precisa ser observado e documentado antes de escolher uma política de convivência.

## Fora do escopo

- Alterar a duração, velocidade ou frequência de eventos, aulas, animações, condução, física ou tarefas de NPC.
- Mudar calendários, horários de aula, janelas, salários, preços ou limites medidos em horas/dias ingame.
- Avançar automaticamente o tempo, pular trajetos, forçar amanhecer/noite ou escolher uma hora inicial.
- Adicionar opção ao app, menu de pausa ou configuração do usuário para alterar o fator.

## Critérios de aceite

1. Com o plugin ativo, a progressão natural do relógio fica quatro vezes mais lenta que o valor-base capturado no início da sessão.
2. O mesmo fator se aplica de manhã, tarde, noite e madrugada, incluindo a passagem de dia e noite.
3. Física, movimento do jogador, animações, tráfego e controles mantêm a velocidade normal.
4. Um avanço intencional de relógio feito por uma atividade continua atingindo o horário-alvo solicitado, sem ser escalado novamente pelo fator natural.
5. Reload não acumula fatores; unload restaura o valor de relógio anterior ao plugin.
6. Se a propriedade não puder ser lida/escrita ou o valor multiplicado não for válido, o plugin registra o erro e não deixa o relógio em estado parcialmente alterado.

## Checklist de implementação

- [ ] Inspecionar lifecycle de `Plugin`, API instalada de `GameClock` e caminhos de unload/reload antes de instalar o ajuste.
- [ ] Capturar uma única vez o valor-base de `MillisecondsPerGameMinute` antes de qualquer alteração do plugin.
- [ ] Validar que o valor-base pode ser multiplicado por quatro sem zero, overflow ou faixa inválida.
- [ ] Aplicar `baseline × 4` como taxa de passagem natural no início seguro do plugin.
- [ ] Registrar valor-base e valor aplicado no diagnóstico sem sobrescrever o log de runtime a cada frame.
- [ ] Garantir que reload/reativação não capture como base o valor já multiplicado nem aplique escala acumulada.
- [ ] Restaurar o valor-base no unload e em falha durante a ativação, sem mascarar outras rotinas de cleanup.
- [ ] Tratar indisponibilidade/erro da API de forma segura, preservando o relógio recebido e mantendo o restante do plugin funcional.
- [ ] Documentar que todos os horários do jogo continuam em tempo ingame e que apenas sua progressão natural fica mais lenta.

## Validação pelo agente, sem GTA

- [ ] Verificar por inspeção/fixture que o fator resulta em exatamente quatro vezes o valor-base.
- [ ] Verificar valores extremos, zero, overflow, falha de leitura e falha de escrita sem deixar alteração parcial.
- [ ] Verificar ciclo ativar, reload, desativar e ativar novamente sem multiplicação cumulativa.
- [ ] Verificar que o cleanup restaura o valor original também quando a ativação falha depois de capturá-lo.
- [ ] Verificar por inspeção que não há chamadas a `SET_TIME_SCALE` nem mudanças da simulação geral.
- [ ] Verificar que operações explícitas de `GameClock.Now` mantêm o horário-alvo sem fator adicional.
- [ ] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Em duas sessões comparáveis, registrar o relógio e esperar um intervalo real medido com o plugin fechado e depois ativo; confirmar que com o plugin o relógio avança aproximadamente 1/4 do tempo natural.
- [ ] Observar progresso durante dia e noite, incluindo a virada de data, e confirmar o mesmo ritmo reduzido.
- [ ] Dirigir e caminhar no mesmo cenário antes/depois; confirmar velocidade normal de jogador, veículos, tráfego e animações.
- [ ] Executar um rabbit hole de aula e confirmar que ele continua chegando ao horário fixo de fim da aula apesar da passagem natural lenta.
- [ ] Recarregar/descarregar o plugin e confirmar que o fator não acumula e que o relógio retorna à velocidade anterior ao unload.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. A escala real do relógio e a restauração em reload/unload só são confirmadas após observação no GTA V Enhanced; simulador não comprova a taxa natural do jogo.

## Evidências

- Referência local: a API instalada declara `GTA.Chrono.GameClock.MillisecondsPerGameMinute` como propriedade estática legível/escrevível. `Plugin` ainda não altera a taxa.
- Build, checks sem GTA e validação ingame: pendentes de implementação.
