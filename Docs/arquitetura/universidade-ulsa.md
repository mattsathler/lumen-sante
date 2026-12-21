# Integração técnica da ULSA

[Medical Specialization — ULSA](../milestones/concluidas/medical-specialization.md) está implementada e aguarda validação no Enhanced.

## Operação e diagnóstico

- A Home usa a ordem e os ícones do `PhoneAppRegistry` para desenhar e localizar os atalhos do Maze Bank e da ULSA. O app universitário recebe acesso acadêmico revogável pelo `PhoneAppContext`. A seleção só se torna matrícula ao confirmar.
- A aba Eventos da navegação principal consulta o catálogo incorporado `ULSA.Events.json` e mostra a próxima oferta semanal. O blip `BlipSprite.HealthHeart` aparece no mapa e no minimapa a partir de 24 horas antes do início. A confirmação presencial ocorre a pé no local, com a tecla E e preço visível antes de iniciar.
- F6 abre temporariamente as Dev Settings: o relógio atual do jogo, seletores para ajustar hora/minuto, ações para avançar ou retroceder um dia e acesso a Gerenciar médicos. Ajustes ficam indisponíveis durante atividades ULSA.
- A porta fica em (-1635, 181, 61). O rumo da entrada é 105°. O blip de mochila (`BlipSprite.Rucksack`) usa `BothMapSelectable` para o mapa principal e o minimapa, sem seta no mundo nem ajuste pela malha de pedestres.
- Aproxime-se a pé a até 3 m da porta com a interface fechada. Acione a ação de contexto (E). A câmera enquadra o centro de Los Santos acima dos telhados de Richman. Entre fades de 300 ms, o relógio avança por quadro durante seis segundos. A presença depende da leitura do minuto final após o retorno. Uma interrupção durante o avanço pode deixar o tempo avançado, sem registrar presença. O runtime não altera foco de streaming, tarefas ou visibilidade. Só inicia com câmera de jogo e médico descongelado. O bloqueio de controles dura um frame por atualização.
- Pressione F7 com menus fechados para exibir as coordenadas e a orientação atual. Copie a última linha ULSA F7 em `scripts/LumenSante/startup.log`.
- Use Ctrl+Shift+F9 no local para registrar posição, distância, horário e estado da transição em `scripts/LumenSante/startup.log`. O mesmo log registra início, interrupções, saída e falhas de câmera. Falhas de persistência e recuperação ficam em `characters.log`.

O app abre em `Portal.Home`. A Home e suas páginas são desenhadas por `PortalArtwork` com o banner `ulsa_campus.png`. O shell consulta `IPhoneAppNavigation.TryGoBack` antes de sair pelo comando Voltar. A barra do aparelho continua encerrando o app diretamente. As páginas do curso guardam a origem para voltar ao início, perfil ou catálogo.

O app compõe o cabeçalho, a Dynamic Island e a barra inferior em todas as telas. O relógio e os ícones de status são desenhados sobre as páginas. A ULSA prepara a textura antes de desenhar a moldura e envia apenas uma página por quadro. Durante 230 ms, o indicador dourado se desloca e muda de largura. O cache da sessão reaproveita a Home e cada página da Agenda enquanto o conteúdo visível permanecer igual. Ao sair do aplicativo, o renderizador libera essas referências. Os nomes de campos dos arquivos persistidos permanecem compatíveis com os dados de habilidades.

O rabbit hole de evento usa a mesma transição da aula, mas enquadra o local do evento e avança o relógio de uma a quatro horas. A conclusão soma apenas um ponto ao rating do curso ativo, sem alterar frequência curricular. Eventos pagos debitam a carteira do médico no início; o registro acadêmico e as chaves idempotentes do livro-razão permitem reembolso uma vez se a transição for interrompida.

O painel de gestão é renderizado por `CourseArtwork`. O app recalcula a agenda ao atravessar janelas de entrada e datas no relógio do jogo. O [cronograma temático](../produto/universidade-ulsa-cronograma.md) fica incorporado na DLL como `ULSA.Curriculum.md`. Cada seção usa o nome do curso como título e dez linhas numeradas com ID, tema e resumo. Após alterar a grade, recompile e execute as verificações de startup. A frequência continua vinculada ao ID do curso e ao número de presenças.

## Limites de módulos

| Componente | Responsabilidade | Não deve assumir |
|---|---|---|
| Catálogo acadêmico | IDs, nomes, duração, janelas e eventos dos cinco cursos | XP, carreira ou efeitos de habilidades |
| Serviço de cursos | Matrícula única, aulas frequentadas, conclusão e elegibilidade por curso/aulas | Renderização, JSON direto pela UI ou entidades GTA |
| Persistência acadêmica | Estado da ULSA e ocorrências de evento isolados por ID do médico, com versão/backup e escrita segura | Saldo, aparência ou posição no mundo |
| App ULSA | Catálogo, curso atual, horários, frequência, eventos e ações de matrícula/mapa | Natives de câmera/relógio ou acesso direto à persistência |
| Runtime de aula/evento | Checagem presencial, câmera, avanço do relógio, notificações, pagamento/reembolso e cleanup | Regras de elegibilidade ou desenho do app |

O arquivo `scripts/LumenSante/lsu/<id>.json` v5 surge na primeira gravação. O leitor aceita v1/v2/v3/v4, migra em memória para rating, nota, estado de prova e transações de evento, e mantém o original como backup na próxima gravação. `Paused` guarda os cursos trancados. `PastSessions` mantém as datas já usadas após desistência sem somar presenças ao novo curso. `Passives` registra apenas aquisições explícitas com ID, curso e título. `Evaluations` guarda rating, nota, marco avaliado, reforços/tentativas e estado terminal por curso. `EventTransactions` guarda débitos iniciados, eventos concluídos e reembolsos pendentes/concluídos; a ocorrência e a chave da carteira impedem duplicação após falha ou reload. A contagem de aulas deriva somente das sessões curriculares. Os avisos do curso ativo ficam no mesmo arquivo. A gravação usa arquivo temporário e substituição com backup `.bak`. Falhas preservam o estado anterior. Campos desconhecidos e versões futuras bloqueiam a escrita. O perfil v1 e a carteira permanecem independentes. Após a exclusão do perfil, o plugin remove os arquivos acadêmicos daquele ID.

### Calendário acadêmico por médico

O campo `Calendar` reúne o planejamento e o histórico da ULSA. Cada entrada tem `CourseId`, `Ticks` no horário do jogo, `Kind`, `Number` e `Status`. Uma sessão curricular representa a aula e a reprise. O horário da presença define qual turno recebeu o crédito. A Agenda do celular consulta a ULSA, sem manter arquivos próprios.

- `Recorded` guarda matrícula, trancamento, retomada, desistência e reinício. A data inicial conservada por versões anteriores aparece como início do período registrado. Um aviso antigo sem identificação de sessão aparece como ausência de dia inteiro.
- `Planned` guarda aulas e avaliações previstas até o fim do curso. Uma mudança acadêmica recalcula as previsões com o mesmo cronograma da faculdade. Trancar retira as previsões do curso. Retomar publica as próximas datas sem preencher os dias de trancamento.
- `Completed` e `Missed` conservam ocorrências encerradas. Apenas `Attendance` concede créditos. Desistir ou reiniciar mantém o histórico separado da nova contagem. Se o relógio pular dias letivos com o curso ativo, a ULSA registra as sessões regulares perdidas sem aplicar penalidades retroativas adicionais. A recuperação segue as datas especiais fornecidas pelo curso.
- A migração é feita na memória. A próxima gravação acadêmica bem-sucedida atualiza o arquivo e deixa a versão anterior no backup. Datas sem evidência, pausas antigas e sessões sem identificação em `PastSessions` não recebem atribuições presumidas. O leitor anterior à v5 não reconhece o novo esquema.

## Regras de estado e tempo

- Cada médico pode assistir à aula do dia uma única vez. O turno da tarde repete o da manhã. O atalho de teste pula datas já frequentadas.
- O runtime só confirma uma aula frequentada após completar a transição. A elegibilidade de habilidade futura consulta `CourseId` e `LessonsAttended >= RequiredLessons`; os dados de produção não contêm habilidades nesta etapa.
- Se o médico perder as duas janelas, emitir um aviso único de falta a partir das 13h31.
- O rabbit hole deve salvar e restaurar câmera, visibilidade, foco, movimento, controles e estado de congelamento, inclusive em morte, pausa, cutscene, troca de médico, unload ou erro nativo. Não teleportar o jogador.
- Usar o relógio do GTA para calendário e janela de aula. Ao concluir o bloco, avançar para o horário fixo de encerramento (12h ou 17h), respeitando a data e evitando avançar para o próximo dia.

## App e sessão

Adicionar o ULSA ao registro do telefone e à Home com metadados determinísticos de ícone/ordem. Estender o contexto do app com um serviço/DTO acadêmico por sessão. Ao trocar médico, fechar o telefone ou descarregar o plugin, invalidar o contexto e rejeitar ações/retornos associados ao médico anterior.

## Persistência e falhas

Manter a frequência isolada por médico, validar IDs/cursos/limites e proteger arquivos corrompidos ou de versão futura. Escritas falhas não podem confirmar matrícula, aula ou conclusão somente em memória. Exclusão de médico deve remover seu estado acadêmico sem afetar outros perfis. Dados v1 existentes devem continuar legíveis sem alteração de identidade, aparência, localização ou carteira.

## Validação

Checks sem GTA exercitam catálogo, matrícula, contagem/idempotência de sessões, conclusão na décima aula, elegibilidade antecipada de habilidades por aula, isolamento de médicos e persistência/migração. Somente o jogo instalado valida a porta, a câmera real, o avanço de relógio e a liberação de controles no Enhanced.
