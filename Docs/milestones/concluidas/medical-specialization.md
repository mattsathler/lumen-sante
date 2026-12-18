# Medical Specialization — ULSA

**Status:** concluída por solicitação explícita do usuário em 16/12/2026. A implementação, o build Release e as verificações locais estão concluídos. Os itens de validação ingame permanecem em aberto porque não houve confirmação desses cenários. **Escopo definido em conjunto em 15/12/2026. Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8. A DLL de referência não será distribuída.

## Objetivo

Entregar a University of San Andreas, Los Santos como sistema acadêmico jogável: o médico escolhe um curso pelo app ULSA no celular, frequenta aulas em horários fixos por rabbit hole e acompanha a formação até concluir dez sessões. A frequência acadêmica também fornece a base para verificar a elegibilidade de habilidades futuras por curso e quantidade de aulas.

## Dependências

- Character Selection fornece identidade e ID estável do médico ativo; a frequência precisa permanecer associada ao médico correto.
- player-cellphone fornece Home, registro modular de apps, entrada, navegação e ciclo de vida do telefone.
- O runtime do jogo precisa identificar uma porta acessível da universidade e validar a transição de câmera/relógio no Enhanced.
- Especificação de produto: [ULSA e formação acadêmica](../../produto/universidade-ulsa.md). Decisão: [universidade ULSA](../../decisoes/universidade-ulsa.md). Integração: [arquitetura ULSA](../../arquitetura/universidade-ulsa.md).

## Escopo funcional

### Catálogo, matrícula e acompanhamento

- Adicionar o app ULSA à Home do telefone, mantendo Maze Bank e registrando ULSA pelo contrato modular.
- Exibir os cinco cursos: Cardiologia, Oncologia, Neurologia, Pneumologia e Endocrinologia. Hematologia não faz parte do catálogo.
- Permitir matrícula pelo celular sem exame, pré-requisito ou XP acadêmico; limitar cada médico a um curso ativo.
- Mostrar curso atual, frequência `0/10` a `10/10`, horários de aula e estado de conclusão. Após formar, permitir matrícula em outro curso.
- Persistir matrícula, contagem de aulas e cursos concluídos por ID do médico, isolando perfis e mantendo os dados após reload/reinício.

### Gestão do curso

O app abre no portal da ULSA. Com matrícula ativa, a Home mostra a próxima aula e o progresso, e Meu curso abre o resumo diretamente. A agenda considera a tolerância, a reprise e os dias úteis restantes. É possível trancar para cursar outra especialização e retomar depois. Desistir zera o curso e preserva as habilidades. A lista de aquisições fica disponível mesmo sem matrícula ativa.

### Aulas e frequência

- Aulas de segunda a sexta, das 08h às 12h e das 13h às 17h.
- Janelas para iniciar a aula na porta: 07h30–08h30 e 12h30–13h30.
- Uma aula frequentada inicia a câmera ascendente, avança o relógio do jogo até 12h ou 17h e desce a câmera de volta à porta; controles e movimento retornam ao estado anterior.
- A tarde repete a aula da manhã. Há no máximo uma presença por médico e data, inclusive após nova matrícula. A frequência é confirmada ao concluir a transição; interromper ou falhar a aula não conta.
- Se houver curso ativo e o médico perder os dois horários, mostrar uma notificação única após as 13h30. A aula perdida não reduz o progresso.
- Dez aulas frequentadas concluem o curso. A contagem é por sessões concluídas, sem níveis nem XP universitário.

### Elegibilidade de habilidades futuras

- Preparar um contrato data-driven no qual uma habilidade futura informa curso e quantidade mínima de aulas; a elegibilidade surge assim que a frequência alcançar esse limite, antes da décima aula quando o limite for menor.
- Testar essa regra com fixtures de habilidades, sem incluir uma lista de habilidades de produção.

## Critérios de aceitação

- A Home do telefone apresenta ULSA e Maze Bank, e o app ULSA abre/fecha sem alterar o ciclo do Banco.
- Um médico pode se matricular em qualquer curso ainda não concluído quando não houver curso ativo; não consegue manter dois ativos.
- O app mostra o horário e a frequência corretos e marca o curso concluído após a décima aula frequentada.
- Uma aula na porta dentro da janela avança o relógio até o fim do bloco e retorna o jogador à mesma área com câmera e controles liberados.
- Uma chegada fora da janela ou longe da porta não inicia rabbit hole nem altera a frequência; o aviso não se repete a cada frame.
- Cursos, frequência e conclusão persistem e permanecem isolados entre médicos.
- Uma habilidade de fixture com limite inferior a dez aulas torna-se elegível ao alcançar seu limite, antes de formar; uma habilidade de outro curso continua bloqueada.
- Matrícula/formação ULSA não concede XP, níveis ou progresso profissional e não inicia casos de carreira.

## Fora do escopo

- XP, níveis, rank, chamadas, casos, missões ou qualquer outro progresso de carreira.
- Efeitos de habilidades, catálogo de habilidades, árvore de habilidades navegável, pontos, custos, alocação ou respec. A entrega inclui consulta de elegibilidade e histórico de aquisições.
- Aulas com minigames, provas, notas, mensalidade, vestibular, pré-requisitos, reprovação ou penalidade por falta.
- Interiores/aulas jogáveis, teletransporte, integração com NPCs docentes, cursos noturnos ou em fins de semana.

## Checklist de implementação — Codex

- [x] Inspecionar o ciclo do telefone, o registro dos apps, as sessões de médico, persistência e recursos de câmera/relógio antes de integrar a ULSA.
- [x] Definir catálogo data-driven para os cinco cursos com ID estável, título, duração de dez aulas, turnos e janelas de presença.
- [x] Implementar estado acadêmico isolado por médico: curso ativo, aulas frequentadas por curso e cursos concluídos.
- [x] Garantir matrícula única, escolha de curso sem pré-requisitos e matrícula seguinte apenas depois da conclusão do curso ativo.
- [x] Implementar gravação atômica, backup, validação e migração segura sem modificar dados existentes de identidade, aparência, posição ou carteira.
- [x] Remover estado acadêmico do médico excluído sem alterar dados dos demais perfis.
- [x] Estender o contrato do app com serviços/DTOs acadêmicos e registrar ULSA pelo catálogo modular do telefone.
- [x] Atualizar Home e hit testing para exibir e abrir o app ULSA, preservando o atalho e a navegação do Maze Bank.
- [x] Implementar telas do app para catálogo, matrícula, curso ativo, grade semanal, frequência e conclusão.
- [x] Implementar regras de dia útil, turno, janelas de entrada, presença na porta e notificação única de aula perdida.
- [x] Implementar rabbit hole com plano fixo do horizonte e avanço do relógio para 12h/17h, sem teleportar o médico.
- [x] Restaurar câmera, controles, foco, movimento e congelamento em saída normal, pausa, morte, cutscene, troca de médico, unload e exceções.
- [x] Impedir crédito duplicado de frequência para a mesma data, inclusive na reprise, após clique repetido ou reload.
- [x] Implementar elegibilidade futura por `CourseId` e frequência mínima, sem efeitos nem catálogo de habilidades de produção.
- [x] Cobrir catálogo, matrícula, conclusão, persistência, migração, isolamento e elegibilidade antecipada com validação sem GTA.
- [x] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` com o SDK configurado.
- [x] Atualizar logs/diagnóstico e instruções de instalação sem incluir dados acadêmicos pessoais em mensagens visíveis.

- [x] Criar Home da ULSA com banner, comunicados, perfil, guia do campus e atalhos adaptados à matrícula.
- [x] Exibir resumo, progresso, próxima aula e agenda dos cinco cursos no celular.
- [x] Confirmar trancamento, retomada e desistência com preservação das habilidades.
- [x] Mostrar apenas habilidades adquiridas e estado vazio.

## Checklist de validação executável pelo Codex

- [x] Confirmar que os cinco IDs do catálogo são únicos e Hematologia não aparece.
- [x] Confirmar por checks que matrícula permite um único curso ativo e exige zero pré-requisitos.
- [x] Confirmar que nove sessões não concluem o curso e a décima sessão conclui.
- [x] Confirmar que repetir a aula no outro turno não incrementa frequência duas vezes.
- [x] Confirmar que sessões fora dos dias/turnos/janelas não alteram progresso e notificações são deduplicadas.
- [x] Confirmar que uma elegibilidade de habilidade configurada para a terceira aula abre com três presenças, antes da conclusão, e fica isolada ao curso correto.
- [x] Confirmar que dados acadêmicos de dois médicos permanecem separados após salvar, excluir um perfil e recarregar stores.
- [x] Confirmar leitura de dados existentes e recuperação/backups sem perder perfis ou reescrever campos desconhecidos de forma destrutiva.
- [x] Confirmar lifecycle do app ULSA, navegação de retorno, falha de serviço e mudança de médico sem manter contexto antigo.
- [x] Confirmar que o projeto não concede XP/níveis profissionais nem chama conteúdo de carreira.
- [x] Confirmar build e validação de regressão local registrados acima.

- [x] Testar migração v1, retomada após reload, matrícula alternativa, desistência, habilidades e falhas de gravação.
- [x] Verificar os 50 IDs do [cronograma temático](../../produto/universidade-ulsa-cronograma.md), o espaço para títulos e resumos e a paginação da agenda.
- [x] Testar navegação interna, volta ao perfil, comunicados e acesso direto ao curso sem catálogo intermediário.
- [x] Comparar o cabeçalho das prévias da ULSA e verificar as duas bordas das barras e a remoção dos alvos de clique da seta e do sino.
- [x] Verificar as cinco ações da barra inferior nas telas de curso, as posições do cabeçalho e da barra e a curva de transição.
- [x] Alternar 12 vezes entre Home e Agenda em teste de navegação e confirmar reutilização das duas texturas simuladas, atualização na reprise e limpeza ao sair.
- [x] Conferir prévias do resumo, da agenda, das habilidades e da gestão de matrícula.

## Checklist de validação ingame — usuário

Com o jogo fechado, instale a DLL e a pasta de assets conforme o [README](../../../README.md#universidade-ulsa). Use a mochila azul da ULSA no mapa principal em Richman. Se a posição não coincidir com a porta, pressione F7 na porta desejada e copie a linha ULSA F7 no log conforme o [guia técnico](../../arquitetura/universidade-ulsa.md).

- [ ] Confirmar a mochila no mapa principal e no minimapa, sem marcador 3D. Na porta (-1635, 181, 61, orientação 105°), verificar que a aula só começa a pé e dentro da janela.
- [ ] Enhanced: abrir o telefone, confirmar ULSA e Maze Bank na Home e navegar entre ambos; fechar o telefone sem foco ou controles presos.
- [ ] Abrir o portal antes e depois da matrícula. Verificar os três comunicados, Meu curso, Agenda, Perfil e o retorno à Home da ULSA e à tela do telefone.
- [ ] Com matrícula ativa, alternar rapidamente entre Início e Agenda pela barra inferior, depois abrir Agenda pelo cartão da aula. Confirmar que a página anterior não reaparece durante o movimento do indicador dourado.
- [ ] Verificar se as barras cobrem a tela sem linhas verticais e se a logo está centralizada. Conferir o cabeçalho atrás da Dynamic Island, os ícones de status, as transições e a barra inferior nas páginas do curso. Abrir Campus e verificar o endereço.
- [ ] Com médico A, matricular-se em Cardiologia; confirmar no app curso ativo, frequência `0/10` e os dois turnos.
- [ ] Com matrícula ativa e menus fechados, usar Ctrl+Shift+F8. O relógio avança ao próximo lembrete ainda por vir ou ao início da sessão se o lembrete já passou; confirmar que isso não concede presença automaticamente.
- [ ] Abrir o resumo, tocar na próxima aula e navegar entre as páginas da agenda e conferir temas, resumos e datas restantes. Verificar a troca para a reprise após 08h30 e o estado vazio em Habilidades.
- [ ] Trancar após uma aula, iniciar outro curso e conferir pelo catálogo que a retomada está bloqueada. Trancar o segundo curso e retomar o primeiro com a presença preservada.
- [ ] Em um curso de teste, cancelar a desistência, depois confirmar e verificar que uma nova matrícula começa em 0/10.
- [ ] Na porta, a pé e com o telefone fechado, pressionar E às 08h e repetir às 13h em outro dia útil. Conferir o horizonte, a mudança gradual de iluminação por seis segundos, o retorno do controle às 12h ou 17h e uma presença por dia.
- [ ] Em outro dia útil, perder a manhã e entrar entre 12h30 e 13h30. Confirmar relógio às 17h e uma presença.
- [ ] Após assistir de manhã, voltar à tarde na mesma data. Confirmar que a reprise está bloqueada e que Ctrl+Shift+F8 avança para o próximo dia útil.
- [ ] Perder as duas janelas com curso ativo e confirmar aviso único após as 13h30 e frequência inalterada.
- [ ] Completar dez sessões; confirmar curso concluído e matrícula disponível para outro dos quatro cursos restantes.
- [ ] Recarregar o plugin/jogo e alternar entre dois médicos; confirmar frequência, curso ativo e conclusão próprios de cada perfil.
- [ ] Repetir a transição durante condições de interrupção seguras (pause/cutscene ou troca de médico); confirmar limpeza de câmera/controles e ausência de frequência parcial.
- [ ] Confirmar que nenhuma aula altera XP, níveis, saldo, identidade, aparência ou ponto de surgimento.

## Critério de conclusão e evidências

A implementação, build e checks sem GTA foram concluídos. O usuário solicitou o encerramento da milestone. Os itens ingame abaixo continuam sem marcação e não foram considerados confirmados. O comportamento real de câmera, relógio e natives não é inferido dos checks sem GTA.

### Evidências locais de 15/12/2026

- SDK 11.0.100, .NET Framework 4.8, API 3.9.0.0. Com `$env:EnableProjectDataOnBuild='false'` para desativar a escrita de metadados da extensão do VS Code fora do workspace, `.\scripts\Build-Plugin.ps1` gerou Release Enhanced com zero avisos e zero erros.
- `artifacts/Enhanced/LumenSante.dll` com SHA-256 `F88E7D63B98FC2FBE878510042897AB7025A4C9D6529D288F63F613677A25D94`. Os três PNGs ULSA conferem com os originais por SHA-256. A DLL do plugin é a única DLL no pacote.
- `.\scripts\Validate-Startup.ps1` passou nas 311 verificações, incluindo o cálculo do próximo turno de teste, fins de semana e sessões já creditadas. `PhoneAppChecks` verifica registro e áreas de clique. `UniversityChecks` cobre horários, falta única, matrícula, dez dias de aula com reload, bloqueio da reprise e preservação de créditos anteriores, elegibilidade na terceira, falhas de escrita, backup, versão futura, campos desconhecidos, isolamento, exclusão, retorno e revogação do serviço. `CourseManagementChecks` cobre o painel, a persistência v2, a migração da v1, trancamentos, desistência e aquisição com habilidade de teste. A prévia GDI+ em `university/preview.png` das fixtures mostra o resumo de Endocrinologia. As prévias da Home, dos avisos, do perfil, de Cardiologia, agenda, catálogo, habilidades e matrícula estão em `artifacts/ULSA-previews/`.
- Revisão de `Plugin`, `UniversityRuntime`, `AcademicStore` e `University` verificou integração, limpeza e ausência de concessão de XP, saldo ou chamadas de carreira. Porta, marcador, relógio, controles e câmera reais aguardam validação no jogo.
