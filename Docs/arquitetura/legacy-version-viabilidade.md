# Legacy Version — estudo de viabilidade

**Data:** 13/12/2026. **Estado:** milestone concluída por aceite do usuário; checklist ingame completo confirmado nas instalações Legacy e Enhanced locais. Matriz validada: Legacy `1.0.3889.0` e Enhanced `1.0.1158.16`, SHVDNE 1.1.0.6+ / API 3.9. Isso registra as combinações testadas, não compatibilidade universal com outras builds. **Entrega:** [milestone Legacy Version](../milestones/concluidas/legacy-version.md).

## Conclusão

Viável, com reaproveitamento alto do código atual. O caminho recomendado é manter C# x64/.NET Framework 4.8, uma base de código e inicialmente o mesmo runtime ScriptHookVDotNet Enhanced (SHVDNE) nas duas edições. O nome do runtime não o limita ao jogo Enhanced: o mantenedor declara suporte a Legacy e Enhanced com os mesmos arquivos. Isso não comprova o funcionamento do Lumen Santé no Legacy. [README oficial do SHVDNE](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced)

A principal entrega é qualificar a compatibilidade e corrigir diferenças observadas, com instalação reproduzível. Não há evidência que justifique reescrever o criador, a HUD ou a persistência. Uma DLL comum é a primeira hipótese técnica; se os contratos/API não permitirem, usar builds separados a partir das mesmas fontes.

## Evidência local

Inspeção somente de leitura em `E:/SteamLibrary/steamapps/common/Grand Theft Auto V` e `.../Grand Theft Auto V Enhanced`:

- `ScriptHookV.log` registra `VER_1_0_3889_0`; isso identifica a última sessão registrada, não comprova a versão atual do executável.
- A inspeção inicial ocorreu durante o download; em verificação posterior, `GTA5.exe` Legacy está disponível na mesma pasta, FileVersion `1.0.3889.0`, SHA-256 `677E4E355CFBDB13273B1D992407E3C261B3A108DC4DD5C8A0C4C1DA651802E5`.
- `ScriptHookVDotNet3.dll`: AssemblyVersion/FileVersion `3.7.0.189`.
- `ScriptHookVDotNet.asi`: FileVersion `3.6.0.0`. Versões diferentes não bastam para provar mistura; conferir arquivo de origem e hashes do pacote antes de qualificá-lo.
- Log de ScriptHookV registra NVE e SimpleHUD. Não alterar esses mods; reproduzir eventuais conflitos em ambiente isolado e documentar limitações.
- Referência do projeto em `Dependencies/ScriptHookVDotNet3.dll`: AssemblyVersion `3.9.0.0`, SHA-256 `1E4D0BC4D34D05A6038FC87EEDE492D3DC4265522DE473EC19CDF6746B5B0E48`. A instalação Enhanced usa essa mesma API; SHVDNE ASI FileVersion `3.9.0.6` tem SHA-256 `C702E54A7E806ACB8BB21DE807FF3747E6C24269CE71797AA81E21580D14A08E`.
- Executáveis Enhanced `GTA5.exe` e `GTA5_Enhanced.exe`: FileVersion `1.0.1158.16`, SHA-256 `B48E80F5FC899EB89E5DCC9F3B68E9551CC8DCFAC78B2A940B207E569E9987EA`. O SHVDNE upstream `1.1.0.6` consultado destaca seu padrão para `1.0.1158.13`, portanto a instalação atual também permanece sem qualificação contra essa diferença.

O pacote 3.9 inicialmente falhou no loader Legacy porque o SHVDN instalado expunha API 3.7.0.189; a incompatibilidade era de identidade de assembly, anterior à instanciação do plugin. O usuário escolheu o runtime comum SHVDNE 1.1.0.6. Com o jogo fechado, o Legacy foi migrado para ASI 3.9.0.6, APIs pareadas 2.11.6/3.9.0 e MinHook 1.3.4.0, fazendo backup dos arquivos substituídos e registrando a dependência adicionada. Na primeira tentativa, o runtime encontrou `LumenSante.dll` na API 3.9, mas não inicializou `NativeMemory` porque MinHook ainda estava ausente; após copiar a dependência, o usuário confirmou que o Legacy iniciou. Isso comprova a carga inicial do host/plugin segundo o relato, mas não qualifica natives, HUD, editor, veículo ou estabilidade funcional.

## Diferenças e riscos por componente

| Área | Situação encontrada | Trabalho para Legacy |
|---|---|---|
| Host/API | Build exige SHVDNE API v3.9+ e instala/roda pela distribuição SHVDNE compatível; SHVDN local 3.7 é recusado | Usar ASI/API2/API3/INI do mesmo arquivo SHVDNE; registrar hashes/versões e não presumir que API v3 significa compatibilidade entre hosts |
| Recursos de memória do host | `DecoratorInterface.IsLocked`, pools `World.GetAllVehicles/GetNearby*`, blips e propriedades de entidades dependem do host | Conferir presença dos membros e suporte à build Legacy; revisar assinaturas/ponteiros e instrumentar falhas |
| Abertura/câmeras | `NativeStartupWorld`, streaming, switches e freeze usam natives | Validar tempos, foco, colisão, restauração de controles e Reload nas duas edições |
| Criador mugshot | `NativeInteriorStreaming` ancora `v_mugshot` em 399.9/-998.7/-100, obtido no Enhanced | Conferir existência/cap/disabled/pin e posição/câmeras no Legacy; parametrizar somente divergências comprovadas |
| Aparência | Freemode masculino/feminino, IDs de roupas/props e texturas são numéricos; alguns limites já são consultados no jogo | Consultar limites por build/modelo, tratar itens ausentes sem apagar o perfil persistido; índices iguais não provam conteúdo igual |
| HUD | `CustomSprite` usa PNGs preparados em RGBA8; nomes de natives incluem aliases da API atual | Validar criação de textura, alfa, proporção, slider, resolução e safe zone; preservar correções dos crashes de textura |
| Dinheiro/pause | Carteira própria; cabeçalho Scaleform e bloqueio do telefone vanilla | Conferir saldo, teclas, menu pause e conflitos com HUDs de terceiros; não ampliar para substituir todo o frontend |
| Veículo | Blista, token por decorator, snapshots, posição por dono, busca viária, blip, recuperação e chamada F6 com motorista | Validar identificação, enumeração, spawn a 70–190 m em quadras próximas, rota, chegada, chão e persistência; preservar correção do ponteiro de saída e ausência de filtros `null` |
| Disco | Stores sem GTA, IDs estáveis, JSON versionado, backup e recuperação | Mesmo esquema lógico; dados separados por instalação. Migração por cópia manual com plugin descarregado, sem sincronização automática |
| Renderização/streaming do jogo | Edições têm executáveis e caminhos internos distintos | Não portar offsets ou assumir segurança de APIs de memória pelo nome do método; resultado depende da combinação exata jogo/ScriptHook/SHVDNE |

Não foi localizada no plugin uma implementação própria de scanner de memória ou offsets absolutos. Isso reduz o custo do port; o host ainda executa operações internas de memória. Não há dependência de RAGE Plugin Hook.

## Estratégias de runtime

1. **Recomendada: SHVDNE nas duas edições.** Aproveita a referência 3.9 atual e reduz variação de API. Selecionar release exata durante implementação, conferir hashes e usar ASI/API do mesmo pacote. O projeto upstream exige atualizar os arquivos em conjunto. [Instalação oficial](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced#installation)
2. **Alternativa: SHVDN original no Legacy.** Exige build contra referência própria, inventário dos membros usados, adaptação de diferenças e outra matriz de testes. A DLL atual não é qualificada nesse host. Não incluir suporte obrigatório a ambos os hosts Legacy nesta primeira entrega sem decisão posterior.

O Script Hook V oficial publica builds compatíveis com as duas edições; sua página consultada lista `3889.0 / 1158.13`. Verificar novamente no início da implementação e registrar a versão efetivamente instalada. [Script Hook V](https://mail.dev-c.com/gtav/scripthookv/)

Não recomendar indiscriminadamente o SHVDN estável 3.6.0: a própria release documenta incompatibilidade em builds Legacy recentes, incluindo crash ao abrir console/recarregar. Isso não diagnostica a instalação local somente pela FileVersion da ASI. [Aviso upstream](https://github.com/scripthookvdotnet/scripthookvdotnet/releases/tag/v3.6.0)

Há histórico upstream de crash em `World.GetAllBlips` especificamente no Legacy, corrigido no SHVDNE 1.1.0.4. A versão 1.1.0.6 também anuncia correção de padrão de memória para uma build Enhanced. Isso fundamenta fixar versões e testar ambas as edições. [Histórico de releases](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced/releases)

## Dados e paridade

O port cobre as funcionalidades já aceitas: abertura, médicos/editor/HUD/carteira e Blista. Celular próprio ainda não implementado fica para a milestone seguinte. Implementações futuras devem considerar as duas edições após o aceite deste port.

Usar pastas `scripts/LumenSante` independentes em cada instalação. Formatos de personagens, sessão, carteiras e veículos devem continuar compatíveis. Transferência de perfis precisa preservar IDs/saldos/propriedade, validar catálogo em memória e evitar que um fallback Legacy sobrescreva personalização que existe no Enhanced. Caches de textura são regeneráveis; não precisam ser migrados. Não converter saves de história do GTA.

## Sequência e diagnóstico

Primeiro qualificar ambiente e dependências; depois carregar plugin com diagnóstico de edição/build/host; validar abertura/editor/HUD; por último, spawn/snapshot/blips/recuperação. Repetir os fluxos afetados no Enhanced. Introduzir adaptadores apenas nas diferenças reais e manter contratos/persistência compartilhados.

Logs devem incluir versão do plugin, jogo, edição, host e etapa crítica. Já foram implementados detector não nativo de executável/build/API/ASI, relatório no `startup.log`/Ctrl+Shift+F9 e recusa da inicialização para API <3.9 ou ASI <3.9.0.6. O piso de runtime evita o SHVDNE 1.1.0.3, cuja release documenta crash no Legacy ao chamar `World.GetAllBlips`; o fix está no 1.1.0.4. [Release notes SHVDNE](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced/releases). Build `-Edition Enhanced|Legacy` gera pacote isolado em `artifacts/<Edition>` com manifest/hash/instruções, sem incluir API ou dados do jogador. `try/catch` só contém exceções gerenciadas: não impede escrita nativa inválida ou acesso de memória que encerre o processo. Falhas fatais exigem correção de chamada/host e investigação de logs/dumps disponíveis, não retentativas automáticas em loop.

O build de referência local e 159 checks de regressão passaram. Em 13/12/2026, o usuário confirmou os fluxos ingame completos no Legacy e a regressão no Enhanced `1.0.1158.16`, incluindo estabilidade, mugshot, catálogo visual, HUD, carteira, persistência por médico e entrega/recuperação do veículo. O escopo desta milestone está aceito nas instalações locais registradas; builds futuras do jogo/runtime ainda exigem sua própria qualificação.

Viabilidade e compatibilidade funcional foram confirmadas para as combinações locais da matriz. Outras builds do jogo ou do runtime seguem fora da qualificação realizada nesta milestone.
