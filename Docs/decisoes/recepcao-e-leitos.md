# Atendimento pela recepção e pelos leitos

**Data:** 12/12/2026. **Status:** decisão de produto informada pelo usuário.

## Decisão

Inicialmente, o Lumen Santé não terá uma sala do médico como etapa do atendimento. O paciente permanece na recepção até ser encaminhado a um leito. A investigação e as ações de atendimento acontecem a partir do leito, em uma dinâmica inspirada em *The Sims 4: Ao Trabalho*.

O objetivo é aumentar a rotatividade dos pacientes e reduzir o tempo gasto em deslocamentos entre recepção, sala de consulta e leito.

## Consequências para o desenho

- O fluxo principal passa a ser **chegada → espera na recepção → encaminhamento ao leito → atendimento → desfecho**.
- A disponibilidade de leitos e o tempo de ocupação passam a determinar a capacidade de atendimento.
- A antiga sala de diagnóstico e sua escolta deixam de ser pressupostos para o novo fluxo. Coordenadas, animações e interfaces antigas continuam como referências a avaliar, não como requisitos.
- O ponto de início do plantão já usado no protótipo permanece uma questão separada; esta decisão não valida a compatibilidade do mapa com GTA V Enhanced.

Em 20/12/2026, o usuário definiu a milestone [Hospital Anchors](../milestones/concluidas/hospital-anchors.md) para cadastrar cadeiras, camas/leitos, recepção e pontos de idle, além de povoar o hospital com cenas de pacientes e acompanhantes. As cadeiras das salas de consultório também serão posicionadas junto às mesas e verificadas contra a navegação. Isso melhora a ambientação e o espaço físico, sem definir por si só triagem, casos ou atendimento clínico.

## A definir

O uso de um leito para atendimento não define, por si só, se todo paciente é formalmente internado. Precisamos especificar quando o leito é liberado, como funcionam observação e internação prolongada, e quantos pacientes podem aguardar na recepção.
