# Entrada e retorno ao personagem

## Implementação

`Plugin` recebe Tick e Aborted do ScriptHookVDotNet; cada instância cria uma única `StartupFlow`. Carregar com o jogo e recarregar ingame entram pelo mesmo caminho. O relógio monotônico é injetado no coordenador e as APIs do jogo ficam em `NativeStartupWorld`, permitindo exercitar o fluxo sem executar GTA.

A entrada aguarda 1,5 segundo de estado seguro contínuo: jogador vivo, a pé, com colisão carregada, controle disponível, imagem visível e sem loading, missão, pause, cutscene ou outra troca de personagem. Durante a transição, morte, mudança externa do ped, loading, missão ou cutscene interrompem a sequência. O editor pode substituir o ped durante sua própria criação.

A subida usa `SWITCH_TO_MULTI_FIRSTPART(ped, 0, 1)` e aguarda `IS_SWITCH_TO_MULTI_FIRSTPART_FINISHED`. A chegada pede colisão e mantém o ped congelado até estar pronto; usa `SWITCH_TO_MULTI_SECONDPART` para descida ou `START_PLAYER_SWITCH(..., 64, 1)` quando uma criação já encerrou a subida. São chamadas vanilla, ainda sem resultado visual confirmado no Enhanced.

Subida, fade, colisão e descida possuem limites de 20, 5, 15 e 25 segundos. Quando o pause é detectado nos ticks, esse tempo não consome os limites. Colisão sem resposta tenta uma vez o destino seguro do perfil e depois retorna à posição de origem, desde que o mesmo ped continue ativo e não haja missão/cutscene externa em andamento. A limpeza encerra apenas a troca iniciada pelo plugin, libera o foco adquirido e restaura o congelamento anterior dos peds envolvidos. Uma falha de liberação não impede as demais; os recursos que falharam são mantidos para até quatro tentativas automáticas, com nova tentativa no unload. A criação recebe a tela escura; cancelamento/falha revela o mundo. Ausência do serviço de criação termina com diagnóstico explícito.

Referências das chamadas: [subida](https://raw.githubusercontent.com/citizenfx/natives/master/STREAMING/SwitchToMultiFirstpart.md), [descida](https://raw.githubusercontent.com/citizenfx/natives/master/STREAMING/SwitchToMultiSecondpart.md) e [flags da troca](https://raw.githubusercontent.com/citizenfx/natives/master/STREAMING/StartPlayerSwitch.md). Essas referências descrevem natives do jogo; exemplos FiveM não comprovam comportamento no modo história Enhanced.

## Contrato de Character Selection

`src/LumenSante/Characters/Contracts/ICharacterProvider.cs` define `ICharacterProvider`. Character Selection deve registrar `CharacterServices.Provider` no mesmo assembly/domínio antes do primeiro estado seguro da abertura. Esse serviço verifica IDs existentes, restaura/aplica o médico, confirma que ele está ativo, fornece destino seguro e controla a criação original em mugshot. Não basta um ID em JSON para aplicar um médico.

O retorno da criação informa `Pending`, `Confirmed`, `Cancelled` ou `Unavailable`. Confirmed precisa apontar para um perfil persistido e reconhecido por Contains. Pending não expira porque o usuário pode permanecer editando; o editor deve oferecer cancelamento e CloseCreation deve liberar todos os recursos que adquiriu. O editor é dono de revelar sua apresentação; o coordenador revela a tela em cancelamento ou erro.

**Estado real e divisão de escopo:** não há implementação de `ICharacterProvider` no build atual. O coordenador e o armazenamento compõem Plugin Start; o provider real, a restauração de aparência, a criação mugshot e a seleção real compõem Character Selection. Por decisão do usuário, essa integração não bloqueia o aceite de Plugin Start em seu escopo revisado. O simulador usa um provider de teste somente fora do jogo; ele não é distribuído na DLL.

Não foi comprovado que o criador original do GTA Online funcione no Story Mode Enhanced. A inspeção da API disponível oferece primitivas de aparência, mas não um contrato independente para abrir esse criador. A pesquisa pública encontrou criadores próprios de mods, sem comprovação de reutilização do criador original neste runtime. Isso mantém a questão em aberto, sem concluir que seja impossível. A decisão atual de Character Selection determina travar essa integração se o criador original não puder ser usado com estabilidade; não autoriza substituição automática por um editor próprio.

## Dados e recuperação

A pasta de dados é resolvida por `GTA.Script.BaseDirectory`, fornecida pelo host, em vez de `Assembly.Location`. O log identifica a API carregada, o caminho de dados e início/fim de unload. A falta esperada de Character Selection encerra a abertura normalmente, sem registrar `Startup recovery` nem exibir aviso de erro.

O caminho é `LumenSante/character-session.json` ao lado da DLL do plugin (normalmente `scripts/LumenSante/`). Ele contém versão, ID da última seleção e posições/orientações por ID; aparência e cadastro pertencem ao serviço de personagens. A sessão só confirma o ID após a chegada bem-sucedida. Autosave ocorre a cada cinco segundos em estado seguro e no unload, sempre confirmando que o médico/ped certo está ativo. Após falha, autosave fica desativado.

Gravação usa arquivo temporário, flush e substituição atômica com `.bak`. O estado em memória só muda após sucesso em disco. Principal corrompido é preservado como `.invalid-<id>` e recuperado da cópia anterior; principal ausente também permite recuperar backup. Principal com versão não suportada nunca é substituído por um backup antigo: escritas ficam desativadas. JSON sem esquema obrigatório é inválido; posições sem todos os campos numéricos não viram coordenadas zero por padrão. Se todas as cópias estiverem ilegíveis, escritas também ficam desativadas. Erros são registrados em `startup.log` na mesma pasta. A seleção só é persistida depois da limpeza bem-sucedida da chegada.

## Verificações

`scripts/Build-Plugin.ps1` compila Release. `scripts/Validate-Startup.ps1` compila e executa 42 verificações de comportamento com mundo/provider simulados. O projeto em `tests/LumenSante.StartupChecks` referencia a DLL de produção; os testes não recompilam cópias dos arquivos de implementação. Eles cobrem seleção por ID, restart, esquema, coordenadas incompletas, backup, versão futura com backup antigo, falha de escrita, cancelamento, confirmação, troca externa de ped, interrupção por missão, liberação com retry limitado, pause, sequência única e isolamento do autosave. Não verificam renderização, colisão real ou o criador do GTA.
