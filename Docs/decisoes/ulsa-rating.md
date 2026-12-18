# Decisão: ULSA Rating

**Data:** 17/12/2026, complementada durante a implementação. **Status:** regras confirmadas pelo usuário.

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

## Regras de implementação confirmadas

- Rating ordinal F, D, C, B, A, A+; inicia em B e se move uma posição por presença/falta, limitado aos extremos. A nota alvo da prova é o rating, com variação máxima de dois níveis sobre a nota publicada anterior.
- Recuperação três dias corridos depois de C: duas aulas de reforço nos dois primeiros dias e prova no terceiro, usando os mesmos horários de entrada; sessões de recuperação podem ocorrer em fins de semana para manter os três dias corridos.
- Reprovação requer confirmação para reiniciar as dez aulas com nota e rating B.
- Provas e recuperações acontecem presencialmente no campus, na mesma interação/transição das aulas, sem app ou minigame.
- O celular avisa dez minutos antes do início de cada aula regular, às 07h50 e 12h50; para provas periódicas, finais e de recuperação, avisa trinta minutos antes, às 07h30 e 12h30. A presença em qualquer turno suprime o lembrete da reprise no mesmo dia.

## Relação com a decisão ULSA anterior

Esta decisão amplia o escopo da [decisão original da ULSA](universidade-ulsa.md) e da milestone Medical Specialization, que tratavam provas, notas e reprovação como fora de escopo da primeira entrega. A matrícula, duração de dez aulas, horários e limite de uma presença diária permanecem válidos.
