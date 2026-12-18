# Decisão: Time Adjustments

**Data:** 17/12/2026. **Status:** regra de produto confirmada pelo usuário para planejamento.

## Decisão

Reduzir a passagem natural do relógio de GTA V para 1/4 da velocidade-base, equivalente a cada dia e noite durarem quatro vezes mais tempo real. O objetivo é ampliar o tempo de atividades e deslocamentos em cada período.

O ajuste afeta apenas a taxa natural do relógio. A simulação geral permanece na velocidade normal, os horários de sistemas continuam expressos em tempo ingame e saltos explícitos de horário dos rabbit holes mantêm seu destino.

## Proposta de integração

Usar a propriedade `GameClock.MillisecondsPerGameMinute` capturando o valor-base e aplicando `baseline × 4`; restaurar o valor ao descarregar o plugin e manter o ciclo de reload idempotente. Essa integração e a política caso outro script altere a mesma propriedade serão verificadas durante a implementação, conforme a [milestone](../milestones/planejadas/time-adjustments.md).

## Referência técnica

A referência local `Dependencies/ScriptHookVDotNet3.dll` expõe `GTA.Chrono.GameClock.MillisecondsPerGameMinute` como propriedade estática com getter e setter. A implementação deve verificar seu comportamento no Enhanced e não usar escala global de simulação para alongar o dia.

## Planejamento

Critérios, ciclo de vida e validação estão na [milestone Time Adjustments](../milestones/planejadas/time-adjustments.md).
