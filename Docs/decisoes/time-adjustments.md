# Decisão: Time Adjustments

**Data:** 17/12/2026. **Status:** regra de produto confirmada pelo usuário para planejamento.

## Decisão

Reduzir a passagem natural do relógio de GTA V para 1/4 da velocidade-base, equivalente a cada dia e noite durarem quatro vezes mais tempo real. O objetivo é ampliar o tempo de atividades e deslocamentos em cada período.

O ajuste afeta apenas a taxa natural do relógio. A simulação geral permanece na velocidade normal, os horários de sistemas continuam expressos em tempo ingame e saltos explícitos de horário dos rabbit holes mantêm seu destino.

## Integração

No primeiro tick, o plugin multiplica por quatro os milissegundos de cada minuto do jogo. A taxa vale durante toda a sessão, inclusive antes da seleção do médico. A ULSA abre a primeira janela às 7h30; aulas regulares recebem lembrete às 7h50 e provas às 7h30. O turno da tarde começa às 13h e usa a mesma antecedência. As aulas terminam às 12h ou 17h. A prévia do celular continua durando cinco segundos reais.

Se outro script mudar a taxa, o plugin não disputa a escrita a cada quadro. Ao sair, restaura a base somente se a taxa ainda coincidir com a aplicada. Escritas externas do mesmo valor são indistinguíveis. O log `LumenSante/startup.log` registra aplicação, restauração, conflito ou falha.

## Referência técnica

A referência local `Dependencies/ScriptHookVDotNet3.dll` expõe `GTA.Chrono.GameClock.MillisecondsPerGameMinute` como propriedade estática com getter e setter. A implementação deve verificar seu comportamento no Enhanced e não usar escala global de simulação para alongar o dia.

## Planejamento

Critérios, ciclo de vida e validação estão na [milestone Time Adjustments](../milestones/concluidas/time-adjustments.md).
