# Decisão: phone-agenda

**Data:** 17/12/2026. **Status:** direção de produto confirmada pelo usuário para planejamento; integração de plantões depende do futuro provider oficial de escalas.

## Decisões confirmadas

- O médico terá uma agenda pessoal no celular que agrega todos os tipos de evento oficiais publicados pelo Lumen Santé.
- A agenda deve incluir plantões futuros.
- O jogador não altera eventos. O calendário é 100% alimentado e atualizado por sistemas oficiais do Lumen Santé.
- A interface deve ser idêntica ao Google Calendar mobile. A referência oficial mobile documenta vistas Agenda/Dia/Mês e navegação por períodos de um ou vários dias.

Em 21/12/2026 o usuário escolheu o Google Calendar para iOS como referência e um ícone próprio para o app. A implementação adapta a navegação para o mouse do telefone 2D e mantém o relógio de Los Santos.

A Agenda abre na vista Dia de hoje. Mês é um seletor compacto de datas. Na grade, a altura dos cartões segue a duração da tarefa e uma agulha vermelha acompanha o horário do jogo na coluna de hoje.

Cada aula prevista e cada reforço da ULSA aparece em dois eventos, Aula pela manhã (8h–12h) e Reprise (13h–17h). O intervalo das 12h às 13h fica livre. A regra de frequência continua com a ULSA. Após a presença, a Agenda conserva os dois cartões e marca como concluído somente o turno cursado. Com presença confirmada pela manhã, a Reprise fica cinza, com título e horário riscados e a indicação “Já cursada de manhã”. Se o médico perder os dois horários, a grade de hoje mantém a aula regular com a entrada encerrada.

A ULSA persiste o calendário acadêmico por médico junto da frequência. Faltas, presenças e mudanças de matrícula permanecem no histórico quando o calendário futuro muda. Trancar interrompe a previsão e retomar a reinicia. Saves anteriores contribuem apenas com informações verificáveis. Ver [persistência da ULSA](../arquitetura/universidade-ulsa.md).

## Limite de fonte

O código atual não tem provider de escala/plantões futuros. A agenda não inventará datas; a integração com plantões reais exige que o futuro sistema oficial de carreira publique ocorrências. A lista de tipos, contrato e critérios estão na [milestone phone-agenda](../milestones/em-andamento/phone-agenda.md).

## Referência visual

- [Google Calendar Help — Android](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DAndroid)
- [Google Calendar Help — iOS](https://support.google.com/calendar/answer/6110849/?co=GENIE.Platform%3DiOS)
