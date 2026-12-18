# Time Adjustments

**Encerrada por solicitação do usuário em 18/12/2026** na branch `feat/phone-notifications`. Escopo definido em 17/12/2026. Os testes ingame sem confirmação individual permanecem em aberto.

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

## Integração

O ajuste segue a [decisão de produto](../../decisoes/time-adjustments.md).

- Ajustar apenas a taxa natural do relógio usando `GameClock.MillisecondsPerGameMinute` com base no valor encontrado ao carregar: `baseline × 4`.
- Não usar `SET_TIME_SCALE`; animações, movimento, física, tráfego e resposta dos controles continuam na velocidade normal.
- Manter saltos/avanços explícitos de relógio dos rabbit holes no horário-alvo pedido; alterar somente a passagem natural.
- Aplicar durante a vida do plugin e restaurar o valor capturado no unload/encerramento.
- Tornar inicialização/reload idempotente para não multiplicar o fator repetidamente.
- Não acrescentar seletor/configuração de velocidade; manter o fator fixo em quatro.

A fixture simulou outro script mudando a taxa para 3000 ms/min. O descarregamento preservou esse valor. A política adotada evita escritas contínuas e restaura a base apenas quando a taxa ainda coincide com a aplicada. O comportamento com mods reais depende da instalação.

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

- [x] Inspecionar lifecycle de `Plugin`, API instalada de `GameClock` e caminhos de unload/reload antes de instalar o ajuste.
- [x] Capturar uma única vez o valor-base de `MillisecondsPerGameMinute` antes de qualquer alteração do plugin.
- [x] Validar que o valor-base pode ser multiplicado por quatro sem zero, overflow ou faixa inválida.
- [x] Aplicar `baseline × 4` como taxa de passagem natural no início seguro do plugin.
- [x] Registrar valor-base e valor aplicado no diagnóstico sem sobrescrever o log de runtime a cada frame.
- [x] Garantir que reload/reativação não capture como base o valor já multiplicado nem aplique escala acumulada.
- [x] Restaurar o valor-base no unload e em falha durante a ativação, sem mascarar outras rotinas de cleanup.
- [x] Tratar indisponibilidade/erro da API de forma segura, preservando o relógio recebido e mantendo o restante do plugin funcional.
- [x] Documentar que todos os horários do jogo continuam em tempo ingame e que apenas sua progressão natural fica mais lenta.

## Validação pelo agente, sem GTA

- [x] Verificar por inspeção/fixture que o fator resulta em exatamente quatro vezes o valor-base.
- [x] Verificar valores extremos, zero, overflow, falha de leitura e falha de escrita sem deixar alteração parcial.
- [x] Verificar ciclo ativar, reload, desativar e ativar novamente sem multiplicação cumulativa.
- [x] Verificar que o cleanup restaura o valor original também quando a ativação falha depois de capturá-lo.
- [x] Verificar por inspeção que não há chamadas a `SET_TIME_SCALE` nem mudanças da simulação geral.
- [x] Verificar que operações explícitas de `GameClock.Now` mantêm o horário-alvo sem fator adicional.
- [x] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

Meça 120 segundos reais em modo história, sem pausa nem avanço de atividades. Compare os minutos transcorridos com e sem o plugin. Por exemplo, para uma base de 2000 ms/min, espere cerca de 60 minutos sem ajuste e 15 com ajuste. Confira as linhas `Clock rate` em `LumenSante/startup.log` ao recarregar. Para a aula, use `Ctrl+Shift+F8` com matrícula ativa e telefone fechado na entrada da ULSA e entre na aula. Confira saída às 12h ou 17h conforme o turno.

- [ ] Em duas sessões comparáveis, registrar o relógio e esperar um intervalo real medido com o plugin fechado e depois ativo; confirmar que com o plugin o relógio avança aproximadamente 1/4 do tempo natural.
- [ ] Observar progresso durante dia e noite, incluindo a virada de data, e confirmar o mesmo ritmo reduzido.
- [ ] Dirigir e caminhar no mesmo cenário antes/depois; confirmar velocidade normal de jogador, veículos, tráfego e animações.
- [ ] Executar um rabbit hole de aula e confirmar que ele continua chegando ao horário fixo de fim da aula apesar da passagem natural lenta.
- [ ] Recarregar/descarregar o plugin e confirmar que o fator não acumula e que o relógio retorna à velocidade anterior ao unload.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. A escala real do relógio e a restauração em reload/unload só são confirmadas após observação no GTA V Enhanced; simulador não comprova a taxa natural do jogo.

## Evidências

- Reflexão sobre `Dependencies/ScriptHookVDotNet3.dll` confirmou getter e setter estáticos de tipo Int32. O primeiro tick após a verificação de compatibilidade aplica e relê a taxa. `OnAborted` tenta restaurá-la antes das demais limpezas.
- `GameClockRate` mantém a base e um identificador de instância no ambiente do processo, com chave por PID. Uma recarga reconhece o valor aplicado e assume a restauração. Se a própria API impedir a restauração, o log registra a falha. A recuperação em reload depende da disponibilidade da API.
- `GameClockRateChecks.cs` cobre 18 verificações, incluindo 2137 → 8548 ms/min, limites, falhas parciais, conflito externo e recarga após falha de restauração.
- Inspeção de `src` sem uso de `SET_TIME_SCALE` ou `TimeScale`. Em `UniversityRuntime`, o salto de teste usa diretamente `GameClock.Now` e a aula interpola até `lesson.End` via `SET_CLOCK_TIME` em 6000 ms.
- `scripts/Build-Plugin.ps1 -Edition Enhanced -Configuration Release` gerou `artifacts/Enhanced/LumenSante.dll` com zero erros. `scripts/Validate-Startup.ps1` passou com 349 verificações. Ambos registraram aviso de permissão no cache externo ProjectData. Observações no Enhanced seguem pendentes.
