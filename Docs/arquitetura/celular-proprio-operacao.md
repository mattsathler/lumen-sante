# Celular próprio: operação e diagnóstico

Esta referência acompanha a milestone concluída [player-cellphone](../milestones/concluidas/player-cellphone.md). O telefone é uma camada 2D do plugin durante a sessão de um médico ativo. O único app de produção na Home é Maze Bank.

## Instalação e runtime

Compile com `scripts/Build-Plugin.ps1 -Edition Enhanced` e instale `LumenSante.dll` junto da pasta `LumenSante/assets` produzida em `artifacts/Enhanced`. O pacote usa ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8; a DLL da API permanece externa e não deve ser copiada do projeto para o jogo. Não há OIV, CEF, WebView2 ou processo de navegador.

O renderizador usa `CustomSprite`, natives de texto e imagens PNG pelo caminho do SHVDN. A composição da tela usa uma área lógica de 360 × 700, escalada pelo layout comum do desenho e do hit testing. Os assets do telefone ficam em `LumenSante/assets/phone`; `Assets/phone/README.md` descreve o preview e a geração das camadas estáticas.

`wallpaper.png`, `mazebank.png` e `mazebank_header.png` foram fornecidos pelo usuário. O projeto não recebeu metadados de licença para essas artes; mantenha a atribuição de origem e não as apresente como assets oficiais do GTA ou do Maze Bank. Os ícones derivados de Material Design Icons têm a licença Apache 2.0 em `Assets/material-icons/LICENSE`; a fonte e versão estão registradas em `Assets/material-icons/README.md`. A marca Maze Bank é usada como arte fornecida pelo usuário, sem vínculo com serviços bancários reais.

## Controles

- O controle de telefone abre a tela durante uma sessão válida de médico. O plugin reserva o controle vanilla nesse contexto e consulta a mesma pressão como controle desabilitado.
- Clicar no atalho Maze Bank abre o app. Escape volta do app para a Home; Escape novamente fecha o telefone. Na Home, clicar no indicador inferior também fecha.
- A barra inferior navega entre Início, Extrato, Cartões e Perfil. A rolagem no painel de transações percorre os lançamentos disponíveis.
- Transferir, pagar contas, cartão decorativo, recarga e os elementos de apresentação não executam operações financeiras. O saldo e as transações exibidos vêm da carteira do médico.
- Enquanto o telefone está aberto, o código bloqueia os controles de gameplay e libera apenas movimento a pé; o mundo continua rodando. Fechar ou invalidar a sessão remove a pose/prop e deixa os controles voltarem ao jogo.

O controle de abertura vanilla é desabilitado somente quando há médico ativo e o menu do personagem está fechado. Fora desse contexto, o plugin não mantém essa supressão. A integração não encerra scripts de terceiros nem intercepta chamadas arbitrárias a natives; a ausência de conflito em uma instalação precisa ser confirmada no jogo e não garante compatibilidade com qualquer mod.

## Dados financeiros

`scripts/LumenSante/doctor-wallets.json` guarda saldos e ledger por ID estável de médico. O schema atual é v2. A criação real da carteira registra uma abertura de $1.000 uma única vez; arquivos v1 preservam exatamente o saldo e recebem um registro `Saldo migrado`, sem inventar transações anteriores.

Cada crédito/débito grava saldo e lançamento juntos, com sequência durável, horário UTC, descrição, origem e ID de transação. IDs de comando tornam a repetição idempotente; uma tentativa com dados divergentes é recusada. O app lê snapshots em memória, invalidados após commit, sem ler o JSON por frame. Falhas de leitura não aparecem como saldo zero.

O arquivo `.bak` conserva a última gravação durável. Originais inválidos são preservados com sufixo `.invalid-*`; schemas futuros ou incompletos ficam somente para leitura em vez de serem sobrescritos. Como ainda não há fluxos de gameplay que chamem crédito/débito, o extrato normal só contém abertura de carteira ou saldo migrado até surgir uma fonte real de movimentações.

## Diagnóstico e validação

- `scripts/Build-Plugin.ps1 -Edition Enhanced` compila e monta o pacote. O manifest registra a API externa e declara que o runtime do jogo não foi validado pelo build.
- `scripts/Validate-Startup.ps1` roda regressões sem GTA em diretórios temporários. As fixtures da carteira cobrem abertura, migração v1, ordem/idempotência, commit com falha controlada, backup/corrupção e schema futuro. As verificações do telefone cobrem catálogo, contrato/ciclo de vida de um app de fixture, navegação, controles decorativos, estado de erro e alinhamento/hit testing lógico.
- `scripts/LumenSante/startup.log` registra runtime, abertura dos componentes e erros de leitura/renderização. O caminho real é a pasta `LumenSante` junto da instalação do plugin; `characters.log` registra eventos de personagens e limpeza da apresentação.
- Nenhuma fixture edita os dados do jogador: os testes usam diretórios temporários. Para uma análise local, preserve `doctor-wallets.json`, `.bak` e arquivos `.invalid-*` antes de compartilhar logs.

Build e regressões locais não provam escala, cursor, animação/prop, supressão vanilla, estabilidade em diferentes assentos nem compatibilidade com scripts no Enhanced. Essas observações pertencem ao checklist ingame da milestone.

## Adicionar um app interno

`src/LumenSante/Apps/PhoneAppContracts.cs` define contexto, view e entrada; `PhoneAppRegistry` registra fábrica por ID e verifica duplicidade e metadados. `MazeBankApp` é o módulo de referência: recebe snapshots e só trata navegação/rolagem do próprio conteúdo. O shell mantém abertura, fechamento, foco e apresentação do telefone.

`tests/LumenSante.StartupChecks/PhoneAppChecks.cs` registra um app de fixture, cria instâncias isoladas e percorre o contrato de abrir, atualizar, receber entrada, voltar, fechar e descartar sem alterar o shell nem o Banco. Um novo app de produção precisa de seu módulo, registro e arte/posição de Home correspondentes; não deve acessar JSON diretamente, mudar dinheiro vanilla ou chamar natives fora do runtime.
