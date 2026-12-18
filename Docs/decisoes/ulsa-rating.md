# Decisão: ULSA Rating

**Data:** 17/12/2026. **Status:** regras de produto confirmadas pelo usuário para planejamento; detalhes de cálculo de prova, calendário de recuperação, reinício e interação ainda propostos.

## Regras confirmadas

- O ULSA Rating vale para os cinco cursos atuais: Cardiologia, Oncologia, Neurologia, Pneumologia e Endocrinologia.
- Cada curso continua com dez aulas frequentadas. Há provas após as aulas 3, 6 e 9, e uma prova final depois da décima.
- A nota começa em B. As letras, da menor para a maior, são F, D, C, B, A e A+.
- O rating usado pelas aulas é invisível ao jogador. Comparecer em qualquer turno do dia aumenta-o; perder as duas janelas do dia reduz-o.
- A regra atual de uma presença por médico e dia permanece. Manhã e tarde são oportunidades para a mesma aula do dia; a tarde não dá uma segunda presença.
- Uma prova pode mudar a nota atual em no máximo dois níveis para cima ou para baixo.
- Nota C em qualquer prova, inclusive a final, permite até duas tentativas de recuperação. A recuperação ocorre três dias depois, com duas aulas de reforço e uma prova no terceiro dia.
- Nota D ou F reprova imediatamente. C na segunda tentativa de recuperação também reprova. D/F, ou esgotar as recuperações com C, exige reiniciar o curso e não concede formação.
- Nota B ou superior na prova final aprova e conclui o curso.

## Questões propostas para implementação

Consultar [milestone ULSA Rating](../milestones/planejadas/ulsa-rating.md) para as propostas sobre escala interna, cálculo determinístico das provas, dias corridos versus dias letivos, rating após reinício e apresentação da prova. Essas propostas ainda não são decisões confirmadas.

## Relação com a decisão ULSA anterior

Esta decisão amplia o escopo da [decisão original da ULSA](universidade-ulsa.md) e da milestone Medical Specialization, que tratavam provas, notas e reprovação como fora de escopo da primeira entrega. A matrícula, duração de dez aulas, horários e limite de uma presença diária permanecem válidos.
