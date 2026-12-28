# ui-rework

**Status:** entregue em 27/12/2026.

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-27.

O pedido de encerramento confirma o checklist em conjunto. O ambiente observado nos logs foi o GTA V Legacy. O Enhanced teve build local, sem registro de uma sessão de validação desta versão.

Após o commit de implementação `742dc56`, o comando `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Legacy` gerou o pacote final em `artifacts/Legacy` com zero erros e um aviso de permissão no cache ProjectData. A DLL foi copiada para `release/LumenSante.dll` e a pasta do pacote foi compactada com `ZipFile.CreateFromDirectory` em `release/LumenSante.zip`. O ZIP contém 59 entradas, incluindo LemonUI e o manifesto. O SHA-256 da DLL de entrega é `50F8646328BFFECA56DFF57662D8C7538FD97444E8E4EB09277891E3E3CBF07A`. As evidências seguintes registram as etapas anteriores à entrega.

A branch `milestone/ui-rework` partiu da `main` local em `4e7f77476b599bf61347eef06771bbceffa021e4`.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-27.

## Objetivo

Fazer o Lumen Santé parecer uma extensão da interface de GTA V. Substituir HUDs, telas e menus 2D próprios do plugin pelos componentes e padrões de navegação da LemonUI.

## Escopo acordado

- Migrar Character Selection, o criador e editor de médicos, Developer Settings (F6) e seus submenus.
- Exibir o plantão exclusivamente no LSHP. Manter os painéis interativos de Raio X e MRI em LemonUI e o saldo no Maze Bank.
- Migrar outros menus, seletores e diálogos 2D próprios fora das categorias acima, incluindo ferramentas de uniforme, ULSA, academia e Ride4U que não sejam telas do celular.
- Migrar o editor visual de uniformes aberto pelo app LSHP. A página do LSHP continua no renderer do celular, e o editor continua sendo um fluxo separado com preview 3D e menu próprio.
- Usar `NativeMenu`, `NativeItem`, `NativeListItem`, `NativeCheckboxItem`, `NativeSliderItem`, painéis e outros componentes nativos da LemonUI conforme cada ação.
- Simplificar o criador conforme a referência do EUP Menu, com cabeçalho compacto, faixas de seleção e descrição contextual.
- Mostrar textos e diagnósticos do plugin em inglês nas interfaces cobertas, conforme a decisão de idioma desta milestone.
- Preservar ações, regras, persistência, navegação, atalhos e condições de abertura existentes. A mudança de apresentação não deve alterar os contratos funcionais dos sistemas.
- Manter as informações e a hierarquia de ações legíveis e coerentes entre os fluxos, usando apresentação compatível com GTA V e convenções da LemonUI.
- Preservar prompts, notificações, fades e indicadores já renderizados pelo frontend nativo de GTA V. Coordenar sua abertura, conteúdo e limpeza com o ciclo de cada interação.
- Remover renderizadores, sprites, texturas de HUD e código de layout próprios que ficarem sem uso após a migração. Preservar assets do celular e visuais 3D ou efeitos de mundo que não componham uma interface 2D.

## Dependências

- LemonUI.SHVDN3 2.2.0, já incluída no build do plugin.
- [Character Selection](../concluidas/character-selection.md): seleção de médicos, criador, editor, roupas, uniformes e menus F6.
- [clinical-working](../concluidas/clinical-working.md): HUD de plantão, tarefas, progresso e carteira.
- [xray-mri](../em-andamento/xray-mri.md): painéis de preparação e execução dos exames.
- [decisão ui-rework](../../decisoes/ui-rework.md): apresentação LemonUI fora do celular e idioma inglês.
- Interfaces de ULSA, notificações, LSHP e Ride4U que usem menus ou HUD própria fora do celular.

## Fora do escopo

- A moldura, a navegação geral e os demais aplicativos do celular. As duas abas do LSHP são parte da revisão solicitada.
- Alterar regra de produto, conteúdo, recompensa ou persistência dos sistemas que fornecem dados às interfaces.
- Reescrever cabeçalhos e páginas que pertencem ao frontend vanilla do jogo, como o mapa e o menu de pausa.
- Criar uma segunda biblioteca ou um renderer de UI fora de LemonUI para os fluxos cobertos.
- Alterar modelos 3D, animações, props, câmeras e efeitos renderizados no mundo que não sejam componentes de HUD ou menus 2D.

## Comportamento observável e critérios de aceite

1. A abertura do plugin, criação, seleção, edição e exclusão de médicos usam componentes LemonUI. O editor de aparência continua operável com câmera, ped de prévia e seleção de opções.
2. F6 e suas ferramentas usam menus LemonUI. Cada ação existente continua acessível e executa o mesmo comportamento, incluindo abertura de ferramentas dependentes da sessão.
3. O painel de plantão desaparece do mundo. O LSHP abre em **Current shift** e mostra o cargo, os pontos, o tempo ou hora extra e as tarefas do médico atual. **Settings** mantém os controles anteriores. Raio X e MRI usam menus LemonUI.
4. Menus auxiliares fora do celular, incluindo o editor de uniformes aberto pelo LSHP, academia, ULSA e Ride4U, também deixam de usar renderização própria quando essa renderização compõe a interface do fluxo.
5. Listas extensas, texto longo, ações indisponíveis, estado selecionado, conclusão e erros permanecem legíveis e acionáveis nas resoluções suportadas.
6. Abrir, navegar, confirmar, voltar, cancelar, fechar ou descarregar uma tela libera captura de input e recursos temporários. Nenhum menu impede o controle do jogo depois do encerramento.
7. O celular conserva seus controles por mouse. Apenas **Settings** permite alterar as preferências do LSHP.
8. Os pacotes Legacy e Enhanced compilam com a versão distribuída da LemonUI e não mantêm caminhos de renderização próprios abandonados para as telas migradas.
9. Cada menu ativo recebe processamento e input uma única vez por quadro, mesmo com vários subsistemas registrados.
10. Todo texto mostrado ou registrado pelos fluxos migrados fica em inglês.

## Decisões confirmadas e técnicas resolvidas

- **Identidade visual:** componentes `NativeMenu` da LemonUI estabelecem a apresentação das telas navegáveis. Substituem a identidade visual própria aprovada em versões anteriores para esses menus. A exceção autorizada é o celular.
- Após avaliar a primeira versão, o usuário transferiu a consulta de plantão para o LSHP. O criador passa a agrupar os ajustes em **Character** e **Wardrobe**.
- **Idioma:** todos os textos de UI e diagnósticos associados às telas migradas passam para inglês. Essa escolha foi confirmada pelo usuário durante o refino.
- **Frontend nativo:** notificações, help text, pause e mapa que já usam componentes do GTA conservam esses componentes. Não são renderizadores próprios do plugin.
- **Aparência do médico:** a edição mantém preview 3D, câmera e valores. Componentes `NativeSliderItem` e `NativeListItem<T>` substituem os seletores desenhados pelo plugin. IDs diretos de roupas e props continuam disponíveis por meio do teclado virtual nativo do jogo.
- **Coexistência:** um host da UI mantém o `LemonUI.ObjectPool` de menus, processa-o uma vez no tick do plugin e controla visibilidade/foco. Sistemas atuais continuam donos de domínio, validação, ações e persistência.

## Plano arquitetural para implementação

`src/LumenSante/Interface` mantém as responsabilidades de apresentação. Um host compartilhado em `Interface/Shared` possui o único `ObjectPool` da LemonUI para menus, expõe registro, abertura, fechamento e consulta de visibilidade e fornece um ponto de processamento por tick. `Plugin.OnTick` chama o host uma vez. Cada subsistema continua declarando menus e reagindo a eventos de ativação em seus próprios adapters; nenhum adapter chama `ObjectPool.Process`.

`NativeMenu` e itens nativos representam navegação, lista e edição. `CharacterProvider` continua proprietário de perfis e drafts, mas entrega estado e ações ao menu LemonUI. O adapter de Character Selection constrói seletores sob demanda, atualiza widgets quando o draft muda e envia valores validados de volta ao provider. O preview e `CharacterEditorScene` conservam sua câmera, ped separado, streaming e cleanup. A entrada numérica direta abre o teclado virtual nativo do GTA, converte o resultado e reutiliza a validação atual.

`DeveloperSettingsMenu` e os menus já existentes em `ClinicalRuntime` registram seus `NativeMenu` no host compartilhado. Callbacks enviam comandos para seus runtimes atuais. Fechar, trocar médico, sair do plantão, entrar no pause e descarregar o script oculta os menus e libera o foco segundo as condições que cada fluxo já usa.

`ClinicalRuntime` fornece uma cópia do plantão salvo ao LSHP por meio de `PhoneAppContext`. O relógio reutiliza os dígitos do celular para atualizar a contagem. `ImagingPanel` vira menu de preparação/execução baseado em `NativeMenu`, `NativeItem` e painel nativo da LemonUI. `ImagingSession` continua controlando o exame; seu view lê o estado e emite somente as ações aprovadas de iniciar ou cancelar. Prompt nativo de interação e efeitos 3D permanecem sob seus runtimes.

Assets e helpers de Character Selection que só servem ao renderer antigo são removidos depois da migração. Helpers de `Interface/Shared` usados pelo celular permanecem. A interface do celular e seus apps continuam no renderer atual.

## Estado inicial inspecionado

- `Interface/CharacterSelection/CharacterMenu.cs` e `CharacterMenuLayout.cs` compõem o renderer 2D customizado usado por `CharacterProvider` e `DeveloperSettingsMenu`.
- `Interface/Hud/ClinicalHud.cs` e `ImagingPanel.cs` usam `CustomSprite` e texturas preparadas para desenhar a HUD clínica e os painéis de exames.
- `Runtime/ClinicalRuntime.cs` já cria três `NativeMenu` de LemonUI, mas possui um `ObjectPool` local e chama `Process` nesse runtime.
- `UniversityRuntime`, `DutyRuntime`, `ImagingSession`, `ClinicalRuntime` e outras interações mostram vários prompts/notificações pelo `GTA.UI` nativo.
- `DoctorWalletHud` apenas oculta componentes de dinheiro nativos. Não possui painel próprio a migrar.
- A renderização de `Interface/Phone` é própria por decisão explícita e fica intacta.
- O app LSHP continua desenhando sua página de uniformes no celular. `CharacterProvider.OpenUniform` abre o preview/editor de roupas fora dessa página, então o editor entra na migração.

## Checklist de implementação

- [x] Criar o host compartilhado de menus LemonUI e centralizar registro, processamento por tick, arbitragem de visibilidade e cleanup.
- [x] Migrar a seleção e exclusão de médicos, mantendo confirmação e retorno.
- [x] Migrar criação e edição de médicos, mantendo prévia, campos, validações, confirmação e retorno.
- [x] Migrar F6, ferramentas de desenvolvimento, seletores e ações contextuais sem remover comandos ou alterar permissões de sessão.
- [x] Levar o resumo do plantão e as tarefas para o LSHP e preservar o saldo no Maze Bank.
- [x] Migrar preparação e execução dos painéis de Raio X e MRI.
- [x] Migrar menus auxiliares de academia, uniformes, ULSA e Ride4U que não pertençam ao celular.
- [x] Remover `ClinicalHud` e separar **Current shift** e **Settings** com controles independentes.
- [x] Substituir os painéis preparados de `ImagingPanel` por `NativeMenu` e controles LemonUI, preservando iniciar, cancelar e o estado do exame.
- [x] Converter prompts de entrada numérica dos seletores em uso do teclado virtual nativo do jogo, mantendo intervalos, catálogos válidos e erros.
- [x] Atualizar para inglês os textos e diagnósticos nos fluxos abrangidos.
- [x] Preservar atalhos, foco, navegação, confirmação, cancelamento e bloqueio de input durante cada tipo de menu.
- [x] Remover renderizadores e assets 2D que ficaram sem referência, mantendo todos os recursos ainda usados pelo celular.
- [x] Atualizar documentação das interfaces e instruções de operação afetadas.
- [x] Gerar os builds Release Legacy e Enhanced.

## Validação pelo agente, sem GTA

- [x] Confirmar que cada entry point inventariado cria a interface mapeada e conserva as ações originais.
- [x] Verificar estado selecionado, indisponibilidade, texto longo, listas extensas, retorno, cancelamento e erros dos fluxos migrados.
- [x] Verificar que fechamento, troca de perfil, descarregamento e interrupção liberam recursos e captura de input.
- [x] Verificar que o celular e renderizadores compartilhados que ele ainda usa permanecem no pacote e compilam.
- [x] Confirmar que recursos gráficos substituídos sem uso não são carregados nem empacotados.
- [x] Executar as regressões aplicáveis, gerar os dois builds e conferir dependências e manifests.

## Validação ingame, dependente do GTA do usuário

- [x] Conferir ícones e contraste no criador, no F6 e nos menus clínicos. Alternar a seleção entre salvar, descartar e voltar. Confirmar cinza para itens indisponíveis e as ações separadas de iniciar em verde e cancelar em vermelho. Clicar fora do painel deve manter o exame ativo.

- [x] Abrir Character Selection, selecionar um perfil e confirmar o retorno ao mundo.
- [x] Criar e editar um perfil, conferir **Character**, **Wardrobe**, retorno à seleção anterior, prévia e validação dos campos.
- [x] Excluir um perfil e conferir as confirmações e o retorno ao menu.
- [x] Abrir F6, visitar cada submenu existente, executar uma ação de teste e voltar ao jogo.
- [x] Confirmar que o plantão não ocupa a tela do jogo. Abrir LSHP fora de serviço, no plantão regular e em hora extra. Conferir o tempo, os pontos e cada tarefa após coleta, Raio X e MRI.
- [x] Alternar entre **Current shift** e **Settings**, testar limite e frequência, trocar de médico e conferir o isolamento de dados. Consultar o saldo no Maze Bank.
- [x] Repetir Raio X e MRI, confirmando navegação do menu, iniciar, cancelar e retorno ao controle.
- [x] Percorrer os menus auxiliares de academia, uniformes, ULSA, hospital e Ride4U que fazem parte da instalação e conferir sua leitura e operação.
- [x] Abrir o editor de uniformes pelo LSHP, editar e salvar uma opção, retornar ao celular e confirmar os dois fluxos.
- [x] Abrir o celular em diferentes fluxos e confirmar que a apresentação e os controles atuais continuam funcionando.
- [x] Repetir os fluxos em resoluções e escalas de HUD disponíveis e observar legibilidade, foco e clipping.
- [x] Confirmar que os textos das interfaces migradas e seus avisos aparecem em inglês.

## Critério de conclusão

Todo fluxo de interface fora do celular deve usar LemonUI ou componentes nativos de GTA V já aprovados. Os critérios funcionais e verificações locais precisam passar. Os itens de navegação, legibilidade e operação no mundo ficam abertos até confirmação no GTA V Enhanced.

## Evidências

Em 27/12/2026, o usuário confirmou inglês para os textos das interfaces migradas. A decisão está em [ui-rework](../../decisoes/ui-rework.md). A primeira versão usou elementos escaláveis da LemonUI para o painel contínuo, substituído pelas abas do LSHP após a avaliação no jogo. Menus e HUDs já feitos pelo jogo permanecem nativos.

A documentação de LemonUI 2.2.0 instalada no projeto contém `NativeMenu`, `NativeItem`, `NativeListItem`, `NativeCheckboxItem`, `NativeSliderItem`, `NativePanel`, `ObjectPool` e `Elements.ScaledText`, `ScaledRectangle` e `ScaledTexture`. `ObjectPool.Process` é chamado uma vez por tick. A conferência manual de links relativos nos documentos atualizados passou. `scripts/Validate-Docs.ps1` não existe nesta revisão do repositório e sua invocação falhou por ausência do arquivo. Build e execução ingame pertencem à etapa de implementação e seu checklist.

### Implementação e revisão local

- `Plugin.OnTick` chama `MenuHost.Process` uma vez. Os menus do paciente, exames e dispensa usam o mesmo pool de F6, médicos e uniformes. Cada tela de cena renova o foco a cada quadro. O host oculta a tela quando o teclado nativo assume a entrada, ao pausar e ao descarregar.
- Na revisão dos fluxos de perfil e F6, conferimos os callbacks de seleção, criação, edição, exclusão, descarte, relógio, saldo, teleporte e fim de turno. `CharacterMenu` limita o título e mostra o conteúdo completo na descrição, conserva o índice ao reconstruir itens e desabilita linhas sem ação. Os catálogos e a validação de IDs continuam no provider.
- A revisão removeu `ClinicalHud`. As prévias locais do LSHP em `artifacts/lshp-shift.png`, `artifacts/lshp-settings.png` e `artifacts/lshp-off.png` foram renderizadas com dados ilustrativos e inspecionadas fora do GTA. O tipo da tarefa determina o nome em inglês inclusive para visitas anteriores. `ImagingPanel` usa um item de início ou cancelamento e `NativeStatsPanel` para o progresso. A sessão controla a cadeira, a duração, o cancelamento e o resultado.
- A inspeção não encontrou outros menus 2D próprios fora do celular. A ULSA mantém um escurecimento de cena temporário. O Ride4U usa quatro ícones compartilhados no celular. A página LSHP continua no telefone e o editor externo compartilha o menu de médicos. Foram retirados o script de prévia e as três suítes específicas do desenho antigo de badges, controles e retângulos. As verificações de texturas compartilhadas permanecem.
- `scripts/Validate-Startup.ps1` passou com 746 verificações usando `NUGET_PACKAGES` em `.nuget/packages` após falha de SSL na restauração inicial. A suíte cobre regressões de domínio, persistência e startup. A revisão da navegação LemonUI foi estática.
- `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` geraram os pacotes Release em `artifacts/Legacy` e `artifacts/Enhanced`. Os hashes da DLL e da LemonUI conferem com os dois manifests. O SHA-256 de `debug/LumenSante.dll` e da DLL dos dois pacotes é `E641E02C823C65F979685D9CBD810ACEFD413F94CF6796F4ABA295389E891B3E`. Os pacotes incluem os ícones do Ride4U e recursos do celular, sem a logo antiga na raiz dos assets nem a DLL de referência do ScriptHook.
- Ao chegar à lateral do leito, o paciente é teleportado para a cama. A pose é alinhada enquanto o paciente está oculto. Os builds Legacy e Enhanced passaram. Conferir a transição no jogo em leitos comuns e elevados.
- Durante a escolta, **Lay patient in bed** depende da proximidade do médico a um leito livre no mesmo andar. A distância horizontal até a cama ou seu acesso deve ser inferior a 2,2 m. Removidas as exigências de exame anterior e de chegada prévia do paciente ao acesso. Os dois builds Release passaram. Conferir no jogo antes e depois do exame.
- O log de 27/12 registrou o cancelamento da escolta 29 ms após abrir o telefone, com Raio X e MRI já salvos. A correção mantém a navegação do paciente durante a consulta ao LSHP e recupera os exames da mesma visita ao retomar a escolta. Os builds Release passaram e as cópias coincidem. Falta confirmar no jogo o retorno com **E** após fechar o celular junto a um leito livre.
- Em 27/12/2026, o log do Legacy mostrou três cancelamentos de Raio X entre a abertura do painel e o início da varredura. O painel compartilhado com MRI passou a ignorar o fechamento sem comando de voltar e a separar início e cancelamento. Os builds Release passaram e os hashes das três cópias coincidem. A reprodução no GTA continua pendente.
- Os ícones passaram de 78% para 62,4% do espaço reservado pela LemonUI. A margem segue o recuo do texto e o centro vertical acompanha a linha. O alinhamento visual aguarda confirmação no jogo.
- A revisão dos menus usa `NativeItem.LeftBadge` com 32 Material Icons incorporados à DLL. Os PNGs das duas edições foram decodificados localmente e a licença está nos pacotes. Ações positivas usam verde, destrutivas usam vermelho e a seleção clara usa tons mais escuros. As verificações de startup anteriores precedem esta revisão visual.
- No GTA, abrir **F6 → Manage doctors** e usar um perfil descartável para testar exclusão. Conferir o teclado de IDs, a volta após cancelamento e o foco ao alternar entre menus. Na cadeira de cada exame, testar **Start scan**, **Cancel scan** e uma execução completa. Em caso de erro, registrar a tela e o horário para comparar com `characters.log` e `startup.log` em `scripts/LumenSante`.
