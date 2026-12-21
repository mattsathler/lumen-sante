# Celular próprio: operação e diagnóstico

Esta referência acompanha a milestone concluída [player-cellphone](../milestones/concluidas/player-cellphone.md). O telefone é uma camada 2D do plugin durante a sessão de um médico ativo. O único app de produção na Home é Maze Bank.

As notificações push e o centro foram entregues em [Phone Notifications](../milestones/concluidas/phone-notifications.md), encerrada em 18/12/2026. O checklist registra os cenários ainda sem confirmação no GTA V Enhanced.

## Instalação e runtime

Compile com `scripts/Build-Plugin.ps1 -Edition Enhanced` e instale `LumenSante.dll` junto da pasta `LumenSante/assets` produzida em `artifacts/Enhanced`. O pacote usa ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8; a DLL da API permanece externa e não deve ser copiada do projeto para o jogo. Não há OIV, CEF, WebView2 ou processo de navegador.

O renderizador usa `CustomSprite`, natives de texto e imagens PNG pelo caminho do SHVDN. A composição da tela usa uma área lógica de 360 × 700, escalada pelo layout comum do desenho e do hit testing. Os assets do telefone ficam em `LumenSante/assets/phone`; `Assets/phone/README.md` descreve o preview e a geração das camadas estáticas.

`wallpaper.png`, `mazebank.png` e `mazebank_header.png` foram fornecidos pelo usuário. O projeto não recebeu metadados de licença para essas artes; mantenha a atribuição de origem e não as apresente como assets oficiais do GTA ou do Maze Bank. Os ícones derivados de Material Design Icons têm a licença Apache 2.0 em `Assets/material-icons/LICENSE`; a fonte e versão estão registradas em `Assets/material-icons/README.md`. A marca Maze Bank é usada como arte fornecida pelo usuário, sem vínculo com serviços bancários reais.

## Controles

- O botão direito do mouse usa a mesma navegação de retorno que Escape: fecha modais e volta uma tela por vez, retorna à Home e fecha o telefone quando já estiver na Home.

- O controle de telefone abre a tela durante uma sessão válida de médico. O plugin reserva o controle vanilla nesse contexto e consulta a mesma pressão como controle desabilitado.
- Clicar no atalho Maze Bank abre o app. Escape volta do app para a Home; Escape novamente fecha o telefone. Na Home, clicar no indicador inferior também fecha.
- A barra inferior navega entre Início, Extrato, Cartões e Perfil. A rolagem no painel de transações percorre os lançamentos disponíveis.
- Transferir, pagar contas, cartão decorativo, recarga e os elementos de apresentação não executam operações financeiras. O saldo e as transações exibidos vêm da carteira do médico.
- Enquanto o telefone está aberto, o código bloqueia os controles de gameplay e libera apenas movimento a pé; o mundo continua rodando. Fechar ou invalidar a sessão remove a pose/prop e deixa os controles voltarem ao jogo.
- Ao chegar um aviso com o telefone fechado, aparece uma prévia no canto inferior por 5 segundos; o toque abre o centro com o item recente destacado. O controle do telefone abre o centro se houver itens, e abre a Home quando a fila estiver vazia.
- Na Home, puxe do topo do visor para baixo e solte para abrir o centro. Clique na lixeira à direita para apagar só aquele aviso e manter a lista aberta. Clique no restante do cartão para abrir o app remetente e a rota reconhecida. Escape volta à Home.
- A roda do mouse percorre a lista do centro; o controle de abrir o celular destaca a notificação de horário mais recente, enquanto a lista permanece ordenada por prioridade e horário.
- Com o médico ativo e o telefone aberto, pressione `F12` para gerar um aviso de teste ULSA. `Ctrl+Shift+F12` funciona também com o aparelho fechado. O aceite fica em `LumenSante/startup.log`.
- Na Home ou em um app, o aviso aparece por cinco segundos abaixo da barra de status. Clicar nele abre o remetente. Se o centro já estiver aberto, o aviso aparece em destaque na lista.
- A fila e os IDs vistos são mantidos em memória durante a sessão do médico; trocar de médico, encerrar a sessão ou descarregar o plugin limpa esses dados. O serviço aceita até 50 avisos ativos e 1.000 IDs por sessão.

## Publicadores e comunicados

`PhoneNotification` e `IPhoneNotificationPublisher` ficam em `src/LumenSante/Apps/PhoneNotifications.cs`. Um app publica metadados pelo `PhoneAppContext.Notifications`; o app não chama natives nem acessa o serviço de tela. Os limites atuais são 128 caracteres para ID/destino, 64 para remetente, 96 para título e 512 para mensagem. IDs estáveis duplicados são rejeitados até o fim da sessão. A ordem é prioridade decrescente e, dentro dela, horário mais recente primeiro.

Os comunicados estáticos editáveis são carregados de `LumenSante/assets/phone/notifications.json`. O schema começa em `Version: 1`, com lista `Messages`; cada item define `Id`, `SenderId`, `SenderName`, `Title`, `Message`, `Category`, `Priority` e `Destination` opcional. `Category` aceita `Academic`, `Hospital`, `System` ou `App`; `Priority` aceita `Low`, `Normal`, `High` ou `Urgent`. O arquivo entregue começa sem mensagens. Entradas inválidas são ignoradas, versões/arquivos inválidos não interrompem o plugin, e remetente/rota sem registro continuam legíveis no centro. Reinicie o plugin após editar o arquivo para carregar a lista da sessão.

A ULSA envia push dez minutos antes do início de cada aula/reforço: às 7h50 e 12h50. Para provas periódicas, finais e de recuperação, envia o aviso trinta minutos antes: às 7h30 e 12h30, quando abre a janela de entrada. O turno da tarde não avisa novamente depois de uma presença no mesmo dia. A falta continua sendo avisada após 13h30. Recuperações agendadas em fins de semana também recebem lembretes. Para validar o horário, `Ctrl+Shift+F8` avança ao próximo lembrete ainda por vir, ou ao início da sessão se esse horário já passou. O som usa `PLAY_SOUND_FRONTEND` com o evento `Notification` do soundset nativo do telefone; erro no áudio é registrado e não bloqueia a notificação. A escolha do evento e o volume perceptível ainda precisam de avaliação no Enhanced.

O controle de abertura vanilla é desabilitado somente quando há médico ativo e o menu do personagem está fechado. Fora desse contexto, o plugin não mantém essa supressão. A integração não encerra scripts de terceiros nem intercepta chamadas arbitrárias a natives; a ausência de conflito em uma instalação precisa ser confirmada no jogo e não garante compatibilidade com qualquer mod.

## Dados financeiros

`scripts/LumenSante/doctor-wallets.json` guarda saldos e ledger por ID estável de médico. O schema atual é v2. A criação real da carteira registra uma abertura de $1.000 uma única vez; arquivos v1 preservam exatamente o saldo e recebem um registro `Saldo migrado`, sem inventar transações anteriores.

Cada crédito/débito grava saldo e lançamento juntos, com sequência durável, horário UTC, descrição, origem e ID de transação. IDs de comando tornam a repetição idempotente; uma tentativa com dados divergentes é recusada. O app lê snapshots em memória, invalidados após commit, sem ler o JSON por frame. Falhas de leitura não aparecem como saldo zero.

O arquivo `.bak` conserva a última gravação durável. Originais inválidos são preservados com sufixo `.invalid-*`; schemas futuros ou incompletos ficam somente para leitura em vez de serem sobrescritos. Como ainda não há fluxos de gameplay que chamem crédito/débito, o extrato normal só contém abertura de carteira ou saldo migrado até surgir uma fonte real de movimentações.

## Diagnóstico e validação

- `scripts/Build-Plugin.ps1 -Edition Enhanced` compila e monta o pacote. O manifest registra a API externa e declara que o runtime do jogo não foi validado pelo build.
- `scripts/Validate-Startup.ps1` roda regressões sem GTA em diretórios temporários. As fixtures da carteira cobrem abertura, migração v1, ordem/idempotência, commit com falha controlada, backup/corrupção e schema futuro. As verificações do telefone cobrem catálogo, contrato/ciclo de vida de um app de fixture, navegação, controles decorativos, estado de erro e alinhamento/hit testing lógico.
- `scripts/LumenSante/startup.log` registra runtime, abertura dos componentes e erros de leitura/renderização. O caminho real é a pasta `LumenSante` junto da instalação do plugin; `characters.log` registra eventos de personagens e limpeza da apresentação.
- O Ride4U inicia o carregamento no primeiro ciclo do plugin. Procure `Ride4U preload complete` em `startup.log` para conferir quantas ofertas ficaram prontas com foto. O total depende dos modelos disponíveis no jogo. O catálogo completo usa 24 fotos em 31 ofertas. Se o app abrir antes do fim, os cartões visíveis têm prioridade. A rolagem reutiliza as imagens já carregadas.
- Nenhuma fixture edita os dados do jogador: os testes usam diretórios temporários. Para uma análise local, preserve `doctor-wallets.json`, `.bak` e arquivos `.invalid-*` antes de compartilhar logs.

Build e regressões locais não provam escala, cursor, animação/prop, supressão vanilla, estabilidade em diferentes assentos nem compatibilidade com scripts no Enhanced. Essas observações pertencem ao checklist ingame da milestone.

## Adicionar um app interno

`src/LumenSante/Apps/PhoneAppContracts.cs` define contexto, view e entrada; `PhoneAppRegistry` registra fábrica por ID e verifica duplicidade e metadados. `MazeBankApp` é o módulo de referência: recebe snapshots e só trata navegação/rolagem do próprio conteúdo. O shell mantém abertura, fechamento, foco e apresentação do telefone.

`tests/LumenSante.StartupChecks/Apps/PhoneAppChecks.cs` registra um app de fixture, cria instâncias isoladas e percorre o contrato de abrir, atualizar, receber entrada, voltar, fechar e descartar sem alterar o shell nem o Banco. Um novo app de produção precisa de seu módulo, registro e arte/posição de Home correspondentes; não deve acessar JSON diretamente, mudar dinheiro vanilla ou chamar natives fora do runtime.
