# ULSA Rating

**Status:** planejada. Escopo funcional acordado pelo usuário em 17/12/2026; fórmula de conversão do rating em resultado de prova e apresentação das provas aguardam decisão durante a implementação.

## Objetivo

Adicionar avaliação acadêmica aos cinco cursos ULSA. O estudante começa com nota B, melhora ao comparecer e perde desempenho quando falta às duas sessões do dia. Provas periódicas e uma prova final atualizam a nota visível. C permite recuperação; D ou F reprova o curso. A aprovação conclui o curso; reprovação exige reinício.

## Dependências

- [Medical Specialization — ULSA](../concluidas/medical-specialization.md): cursos, matrícula, cronograma de dez aulas, frequência, app, persistência por médico e janelas diárias.
- [Decisão ULSA](../../decisoes/universidade-ulsa.md) e [integração técnica](../../arquitetura/universidade-ulsa.md).
- A arquitetura atual permite uma presença por médico e dia; o turno da tarde repete a aula da manhã. Essa regra permanece nesta milestone.

## Decisões confirmadas

- A avaliação vale para Cardiologia, Oncologia, Neurologia, Pneumologia e Endocrinologia.
- Cada curso continua tendo dez aulas frequentadas. Há provas após as aulas 3, 6 e 9 e uma prova final após a décima aula.
- A nota inicial visível e o rating interno inicial correspondem a B. O rating interno não é exibido ao jogador.
- O jogador pode registrar no máximo uma presença por dia útil, de manhã ou à tarde. Comparecer em qualquer um dos turnos aumenta o rating uma unidade. Se as duas janelas do dia terminarem sem presença, o rating diminui uma unidade. Não há penalidade adicional por não usar a reprise após já comparecer naquele dia.
- Os níveis de nota, em ordem, são F, D, C, B, A e A+.
- Cada prova atualiza a nota visível a partir do rating interno, sem permitir variação maior que dois níveis em relação à nota visível anterior.
- Nota C em qualquer prova, inclusive a final, libera recuperação agendada para três dias depois, com duas aulas de reforço nos dois primeiros dias e a prova no terceiro. Há no máximo duas tentativas de recuperação para aquela prova.
- Nota D ou F em qualquer prova reprova imediatamente. A nota C após a segunda tentativa de recuperação também reprova. Reprovação não forma o jogador e exige reiniciar o curso.
- Nota B ou superior na prova final aprova e conclui o curso.

## Propostas ainda não confirmadas

Estas propostas deixam a milestone implementável sem registrar detalhes de produto como decisões já aprovadas:

| Tema | Proposta para implementação | Ponto a confirmar |
|---|---|---|
| Escala interna | Guardar um inteiro ordinal de 0 a 5 (F a A+), iniciar em 3 (B), adicionar/subtrair 1 por dia letivo conforme presença/falta e limitar aos extremos. | Confirmar se cada variação do rating interno deve equivaler diretamente a um nível da escala. |
| Cálculo da nota em prova | Converter o rating interno atual para a nota-alvo; limitar a nota publicada a no máximo dois níveis acima/abaixo da nota publicada anteriormente. Em recuperação, avaliar o rating atualizado no dia da prova. | Confirmar se esse cálculo simples representa o resultado desejado ou se provas precisam de desempenho aleatório/minigame. |
| Calendário da recuperação | Contar três dias consecutivos no relógio do jogo; manter as duas aulas de reforço sujeitas às janelas regulares da ULSA, e aplicar a prova no terceiro dia. Se o terceiro dia não permitir aula regular, realizar a prova pela agenda do app. | Confirmar se “em 3 dias” significa dias corridos ou dias letivos. |
| Reprovação e reinício | Marcar tentativa reprovada, zerar as dez aulas e reiniciar aquele curso em B quando o jogador confirmar reinício. | Confirmar se o curso reiniciado deve começar sempre em B. |
| Apresentação da prova | Resolver a prova no app ULSA no dia previsto, sem minigame, apresentando a nota obtida e os próximos passos. | Confirmar local e forma de interação das provas. |

## Escopo

- Estender estado e persistência acadêmica com rating interno, nota publicada, provas concluídas, recuperações disponíveis/usadas, situação do curso e dados de reinício.
- Registrar falta acadêmica somente depois do fechamento das duas janelas diárias; impedir penalidade dupla por reprise, reload, troca de médico ou recuo do relógio.
- Agendar avaliações a cada três aulas frequentadas e prova final após a décima. Uma ausência não conta como aula frequentada nem avança o marco de prova.
- Exibir nota atual, rating por letra, próxima prova, recuperação, aprovação/reprovação e reinício no app ULSA.
- Preservar compatibilidade e isolamento da persistência para médicos e cursos existentes.

## Fora do escopo

- Alterar XP, níveis de carreira, habilidades ou seus efeitos.
- Permitir duas presenças/créditos no mesmo dia; as aulas da manhã e da tarde continuam sendo opções de horário para a mesma aula diária.
- Alterar o catálogo de cursos, os temas do cronograma ou a duração de dez aulas frequentadas.
- Usar resultados de simulador como evidência de funcionamento de natives no Enhanced.

## Comportamento observável e critérios de aceite

1. Cada curso dos cinco cursos ULSA começa em B e mantém estado de rating separado por médico e curso.
2. Presença de manhã ou tarde aumenta o rating uma unidade e conta como uma aula; a reprise no mesmo dia não concede presença nem altera rating outra vez.
3. Faltar às duas janelas do dia reduz o rating uma unidade; o evento é processado uma vez mesmo após reload ou mudança do relógio.
4. As provas periódicas surgem após a 3ª, 6ª e 9ª aulas frequentadas; a prova final surge após a 10ª.
5. Uma prova atualiza a nota visível com variação máxima de dois níveis por avaliação e mostra o resultado e o próximo estado do curso.
6. C em qualquer avaliação, inclusive na final, agenda recuperação para três dias depois, com duas aulas de reforço seguidas da prova; cada prova admite no máximo duas tentativas de recuperação.
7. D/F reprova imediatamente; C na segunda recuperação também reprova. A reprovação não concede conclusão e oferece reinício do curso conforme a regra aprovada.
8. B, A ou A+ na prova final registra a formação e permite iniciar outro curso.
9. Fechar/reabrir o telefone, descarregar/recarregar o plugin, trocar de médico ou reiniciar o jogo não repete falta, prova, alteração de nota nem conclusão.
10. Falha de leitura/gravação, dados corrompidos ou versão futura não apagam nem sobrescrevem estado acadêmico válido.

## Checklist de implementação

- [ ] Inspecionar `University`, `AcademicRecord`, `AcademicStore`, `UlsaApp`, o modelo `Course` e os marcos de aula antes de escolher a integração final.
- [ ] Formalizar e registrar as propostas pendentes de cálculo, calendário de recuperação, reinício e interação de prova antes de implementar essas regras.
- [ ] Definir modelos validados para rating, nota, provas, recuperações, reprovação e conclusão, com limites e invariantes explícitos.
- [ ] Migrar o formato de persistência acadêmica sem perder matrículas, presenças, cursos pausados, cursos concluídos, habilidades adquiridas ou campos desconhecidos.
- [ ] Isolar o estado de avaliação por ID do médico e ID do curso.
- [ ] Aplicar aumento único por presença diária, sem permitir crédito ou rating duplicado na reprise.
- [ ] Aplicar uma única redução diária após ambas as janelas expirarem sem presença.
- [ ] Persistir os marcos das provas após a 3ª, 6ª e 9ª aulas e a prova final após a 10ª.
- [ ] Aplicar a variação máxima de dois níveis por prova e persistir nota interna e nota publicada de forma consistente.
- [ ] Implementar agenda, aulas de reforço, duas tentativas máximas de recuperação e resultado da prova de recuperação para provas periódicas e final.
- [ ] Implementar reprovação em D/F e após C na segunda recuperação, sem marcar formação.
- [ ] Implementar confirmação e reinício do curso reprovado com a regra de nota inicial aprovada.
- [ ] Concluir o curso somente com nota final B ou superior e preservar os demais cursos do médico.
- [ ] Atualizar telas/resumos do app ULSA para nota, próxima prova, recuperação e estados reprovado/concluído.
- [ ] Invalidar respostas e ações de prova quando a sessão do médico mudar ou o app/plugin for encerrado.
- [ ] Atualizar a documentação do formato persistido, diagnósticos e instruções necessárias.

## Validação pelo agente, sem GTA

- [ ] Verificar nota inicial B e limites F/A+ para rating interno nos cinco cursos.
- [ ] Verificar presença de manhã e de tarde como uma única aula e uma única alteração de rating por data.
- [ ] Verificar redução única apenas após perder as duas janelas e não repetir após reload/recuo do relógio.
- [ ] Verificar provas nos marcos 3, 6, 9 e prova final no marco 10, considerando faltas e aulas frequentadas.
- [ ] Verificar que nenhuma avaliação altera a nota visível mais de dois níveis em qualquer direção.
- [ ] Verificar limites de fronteira, como F/A+ e B no início, sem overflow nem ratings fora da escala.
- [ ] Verificar C em prova periódica e final, duas aulas de reforço, prova no terceiro dia e o limite de duas tentativas de recuperação.
- [ ] Verificar reprovação imediata por D/F e após segunda recuperação com C, sem formação.
- [ ] Verificar aprovação final com B, A ou A+ e registro de conclusão apenas uma vez.
- [ ] Verificar persistência após reinício, troca de médico, falha de gravação, backup e recuperação de dados válidos.
- [ ] Verificar migração do formato acadêmico anterior e preservar outros dados, cursos e habilidades.
- [ ] Verificar que estados de prova e recuperação de médicos/cursos distintos não se misturam.
- [ ] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Matricular um médico em cada um dos cinco cursos e confirmar nota inicial B no app.
- [ ] Em dia letivo, comparecer de manhã; confirmar uma aula e aumento único. Tentar a tarde na mesma data e confirmar que não há segunda presença nem mudança extra de rating.
- [ ] Perder as duas janelas em outro dia; confirmar uma redução após a segunda janela e nenhuma notificação/redução repetida.
- [ ] Completar três aulas e conferir prova e mudança de nota; repetir nos marcos 6 e 9 e conferir final após a décima aula.
- [ ] Induzir resultado C e percorrer as duas aulas de reforço e a prova no terceiro dia, verificando agenda e limite de tentativas.
- [ ] Induzir D/F e confirmar reprovação, ausência de formação e opção de reiniciar; aprovar a prova final com B e confirmar formação.
- [ ] Fechar/reabrir o app e recarregar plugin/jogo; confirmar que nota, faltas, provas, recuperação e conclusão permanecem corretas.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. Os itens ingame só podem ser marcados após confirmação do usuário na instalação GTA V Enhanced. Nenhum comportamento de native no Enhanced é inferido dos checks sem GTA.

## Evidências

- Planejamento: estado atual de ULSA em `src/LumenSante/Academics/University.cs`, `src/LumenSante/Persistence/AcademicStore.cs` e `src/LumenSante/Apps/Ulsa/UlsaApp.cs`; ver também a [decisão ULSA Rating](../../decisoes/ulsa-rating.md).
- Build, checks sem GTA e validação ingame: pendentes de implementação.
