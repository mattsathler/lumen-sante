# ULSA Rating

**Status:** implementada, aguardando validação ingame. Escopo funcional acordado pelo usuário em 17/12/2026; regras de prova e lembretes confirmadas durante a implementação.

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
- O celular avisa dez minutos antes das aulas regulares nos dois turnos (07h50 e 12h50) e trinta minutos antes de provas periódicas, finais e de recuperação (07h30 e 12h30). A presença em um turno suprime o aviso da reprise do mesmo dia.

## Decisões confirmadas durante a implementação

| Tema | Regra confirmada |
|---|---|
| Escala e cálculo | Rating ordinal F, D, C, B, A, A+, começando em B. Cada presença/falta altera uma posição, limitada à escala. A nota alvo é o rating interno e a nota publicada se move no máximo dois níveis por prova. |
| Recuperação | Três dias corridos após C. Duas sessões de reforço nos dois primeiros dias e prova no terceiro. Usa os mesmos horários de entrada; em fins de semana, a exceção vale somente para sessões de recuperação para cumprir os três dias corridos. |
| Reprovação e reinício | Reiniciar exige confirmação; as dez aulas recomeçam com nota e rating B. |
| Apresentação | Provas e recuperações são presenciais no campus, usando a mesma interação/transição de uma aula, sem app ou minigame. |
| Notificações | Aula regular recebe push 10 minutos antes do início em cada turno; avaliações presenciais recebem push 30 minutos antes. Recuperações em fins de semana também recebem seus lembretes. |

## Escopo

- Estender estado e persistência acadêmica com rating interno, nota publicada, provas concluídas, recuperações disponíveis/usadas, situação do curso e dados de reinício.
- Registrar falta acadêmica somente depois do fechamento das duas janelas diárias; impedir penalidade dupla por reprise, reload, troca de médico ou recuo do relógio.
- Agendar avaliações a cada três aulas frequentadas e prova final após a décima. Uma ausência não conta como aula frequentada nem avança o marco de prova.
- Exibir a nota visível, a próxima sessão/prova, recuperação, aprovação/reprovação e reinício no app ULSA; manter o rating interno oculto.
- Preservar compatibilidade e isolamento da persistência para médicos e cursos existentes.
- Publicar push único antes de cada turno disponível: 10 minutos antes de aula/reforço e 30 minutos antes de avaliações, inclusive recuperação no fim de semana.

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
11. O celular avisa aula e reforço às 07h50/12h50 e prova periódica/final/recuperação às 07h30/12h30; avisos deduplicados não se repetem após reload ou mudança de horário.

## Checklist de implementação

- [x] Inspecionar `University`, `AcademicRecord`, `AcademicStore`, `UlsaApp`, o modelo `Course` e os marcos de aula antes de escolher a integração final.
- [x] Formalizar e registrar as propostas pendentes de cálculo, calendário de recuperação, reinício e interação de prova antes de implementar essas regras.
- [x] Definir modelos validados para rating, nota, provas, recuperações, reprovação e conclusão, com limites e invariantes explícitos.
- [x] Migrar o formato de persistência acadêmica sem perder matrículas, presenças, cursos pausados, cursos concluídos, habilidades adquiridas ou campos desconhecidos.
- [x] Isolar o estado de avaliação por ID do médico e ID do curso.
- [x] Aplicar aumento único por presença diária, sem permitir crédito ou rating duplicado na reprise.
- [x] Aplicar uma única redução diária após ambas as janelas expirarem sem presença.
- [x] Persistir os marcos das provas após a 3ª, 6ª e 9ª aulas e a prova final após a 10ª.
- [x] Aplicar a variação máxima de dois níveis por prova e persistir nota interna e nota publicada de forma consistente.
- [x] Implementar agenda, aulas de reforço, duas tentativas máximas de recuperação e resultado da prova de recuperação para provas periódicas e final.
- [x] Implementar reprovação em D/F e após C na segunda recuperação, sem marcar formação.
- [x] Implementar confirmação e reinício do curso reprovado com a regra de nota inicial aprovada.
- [x] Concluir o curso somente com nota final B ou superior e preservar os demais cursos do médico.
- [x] Atualizar telas/resumos do app ULSA para nota, próxima prova, recuperação e estados reprovado/concluído.
- [x] Invalidar respostas e ações de prova quando a sessão do médico mudar ou o app/plugin for encerrado.
- [x] Atualizar a documentação do formato persistido, diagnósticos e instruções necessárias.
- [x] Atualizar os lembretes push da ULSA para os dois turnos, diferenciando aula/reforço e prova, com IDs estáveis por data e horário.

## Validação pelo agente, sem GTA

- [x] Verificar nota inicial B e limites F/A+ para rating interno nos cinco cursos.
- [x] Verificar presença de manhã e de tarde como uma única aula e uma única alteração de rating por data.
- [x] Verificar redução única apenas após perder as duas janelas e não repetir após reload/recuo do relógio.
- [x] Verificar provas nos marcos 3, 6, 9 e prova final no marco 10, considerando faltas e aulas frequentadas.
- [x] Verificar que nenhuma avaliação altera a nota visível mais de dois níveis em qualquer direção.
- [x] Verificar limites de fronteira, como F/A+ e B no início, sem overflow nem ratings fora da escala.
- [x] Verificar C em prova periódica e final, duas aulas de reforço, prova no terceiro dia e o limite de duas tentativas de recuperação.
- [x] Verificar reprovação imediata por D/F e após segunda recuperação com C, sem formação.
- [x] Verificar aprovação final com B, A ou A+ e registro de conclusão apenas uma vez.
- [x] Verificar persistência após reinício, troca de médico, falha de gravação, backup e recuperação de dados válidos.
- [x] Verificar migração do formato acadêmico anterior e preservar outros dados, cursos e habilidades.
- [x] Verificar que estados de prova e recuperação de médicos/cursos distintos não se misturam.
- [x] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.
- [x] Verificar lembretes nos horários 07h50/12h50 e 07h30/12h30, incluindo recuperação em fim de semana, deduplicação e supressão após presença.

## Validação ingame, dependente do GTA do usuário

- [ ] Com o plugin instalado no GTA V Enhanced, crie um médico de teste e matricule-o em cada curso (um por vez); confirme nota B na tela do curso e no perfil acadêmico.
- [ ] Com matrícula ativa e menus fechados, use `Ctrl+Shift+F8` para avançar ao próximo lembrete ainda por vir (ou ao início se o lembrete passou). Com o telefone fechado, confirme prévia às 07h50/12h50 para aula/reforço e 07h30/12h30 para prova; depois entre na porta da ULSA (-1635, 181, 61) dentro da janela e confirme presença, nota inicial B e bloqueio da reprise na mesma data.
- [ ] Deixe passar as duas janelas em um dia letivo; confirme o aviso de falta após 13h30 e que avançar/recarregar o plugin não repete o evento. A queda do rating interno deve aparecer no resultado da avaliação seguinte.
- [ ] Complete 3, 6, 9 e 10 aulas frequentadas. Na sessão presencial seguinte, faça cada prova pelo mesmo comando de entrada; confira nota e próximo estado no telefone após a transição. Use F8 em horário anterior ao lembrete para conferir 30 minutos de antecedência nas provas.
- [ ] Compareça de manhã e confirme que o turno da tarde não gera lembrete de reprise; deixe de comparecer e confira que os dois horários avisam, cada um uma vez.
- [ ] Cause nota C e confira a data de recuperação três dias corridos depois; compareça às duas aulas de reforço e à prova no terceiro dia. Se as datas caírem no fim de semana, confirme as janelas especiais de recuperação.
- [ ] Cause D/F e confirme reprovação sem formação; abra Matrícula no app ULSA, confirme Reiniciar e confira dez aulas zeradas, nota B e rating reiniciado. Em outro percurso, aprove a prova final com B ou superior e confira formação registrada.
- [ ] Feche/reabra o telefone, troque de médico e recarregue o plugin/jogo; confira que nota, faltas, provas, recuperação, reinício e formação continuam consistentes.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. Os itens ingame só podem ser marcados após confirmação do usuário na instalação GTA V Enhanced. Nenhum comportamento de native no Enhanced é inferido dos checks sem GTA.

## Evidências


- Planejamento: estado atual de ULSA em `src/LumenSante/Academics/University.cs`, `src/LumenSante/Persistence/AcademicStore.cs` e `src/LumenSante/Apps/Ulsa/UlsaApp.cs`; ver também a [decisão ULSA Rating](../../decisoes/ulsa-rating.md).
- Build: `powershell -ExecutionPolicy Bypass -File scripts/Build-Plugin.ps1 -Edition Enhanced` passou sem avisos ou erros; DLL em `artifacts/Enhanced/LumenSante.dll`.
- Regressão: `powershell -ExecutionPolicy Bypass -File scripts/Validate-Startup.ps1` passou com 432 checks em 18/12/2026. O build de validação exibiu avisos do Visual Studio ProjectData ao gravar fora do workspace, sem falha de compilação; o build do plugin passou sem avisos. A validação ingame no Enhanced segue aberta e não inferimos funcionamento de natives.
