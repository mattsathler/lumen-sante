# Atendimento pela recepção e pelos leitos

**Decisão original:** 12/12/2026. **Atualização:** 27/12/2026. **Status:** direção de produto informada pelo usuário; ver milestone planejada.

## Decisão

**Atualização de 27/12/2026:** para a primeira etapa do rework, [patients-pilot](../milestones/planejadas/patients-pilot.md), o usuário definiu o fluxo **entrada → recepção/conversa → Clínica → espera sentada → chamada pelo médico → acompanhamento até um anchor de atendimento controlado pelo plugin → End visit → saída pela porta principal**. “Clínica” é o nome adotado para a sala de emergência no primeiro andar. O médico jogador chama e encerra a visita por interação. Pacientes têm nome e sobrenome em inglês estáveis durante a visita, o limite LSHP vale para todas as visitas ativas, e ID/nome sobrevivem a reload do plugin enquanto o paciente estiver no hospital. Anchors de macas, camas/leitos e cadeiras de médicos ficam sob controle do plugin e não podem ser tomados por pedestres aleatórios.

Esta atualização supersede, para o piloto, o fluxo anterior abaixo, que mantinha o paciente na recepção até ir diretamente a um leito. **End visit** encerra a visita do ponto de vista do fluxo do plugin; a ação não representa cura, diagnóstico ou alta clínica.

### Decisão anterior, preservada como histórico

Inicialmente, o Lumen Santé não teria uma sala do médico como etapa do atendimento. O paciente permaneceria na recepção até ser encaminhado a um leito. A investigação e as ações de atendimento aconteceriam a partir do leito, em uma dinâmica inspirada em *The Sims 4: Ao Trabalho*.

O objetivo é aumentar a rotatividade dos pacientes e reduzir o tempo gasto em deslocamentos entre recepção, sala de consulta e leito.

## Consequências vigentes para o desenho

- A direção vigente do piloto é **entrada → recepção/conversa → Clínica → espera sentada → chamada → anchor de atendimento → End visit → saída**.
- A ocupação clínica depois da chamada depende de anchors controlados pelo plugin e compatíveis com a ação iniciada pelo médico.
- Reload do plugin preserva o ID e o nome da visita; somente a saída física encerra e libera a visita.
- Cada paciente tem uma identidade de visita mantida durante sua permanência no hospital.
- Anchors de macas, camas/leitos e cadeiras de médicos têm reserva sob controle do plugin.
- O ponto de início do plantão já usado no protótipo permanece uma questão separada; esta decisão não valida a compatibilidade do mapa com GTA V Enhanced.

Em 20/12/2026, o usuário definiu a milestone [Hospital Anchors](../milestones/concluidas/hospital-anchors.md) para cadastrar cadeiras, camas/leitos, recepção e pontos de idle, além de povoar o hospital com cenas de pacientes e acompanhantes. As cadeiras das salas de consultório também serão posicionadas junto às mesas e verificadas contra a navegação. Isso melhora a ambientação e o espaço físico, sem definir por si só triagem, casos ou atendimento clínico.

## A definir

- Como selecionar o anchor de atendimento compatível com a ação clínica e com vaga livre.
- Duração e liberação de leitos em atendimento continuam abertas. A fila da Clínica usa ordem de chegada, e cada setor respeita as vagas físicas cadastradas.
- Qual anchor de atendimento é compatível com cada ação clínica e como a disponibilidade dele afeta a chamada.
- Se todo paciente em leito é formalmente internado e como funcionam observação e internação prolongada.

## Histórico da decisão original

O objetivo original era aumentar a rotatividade e reduzir o tempo de deslocamento entre recepção, sala de consulta e leito. A direção anterior previa **chegada → espera na recepção → leito → atendimento → desfecho**, sem sala do médico. Essa sequência foi substituída para o piloto pela atualização de 27/12/2026 acima; as definições clínicas de leito e desfecho seguem abertas.
