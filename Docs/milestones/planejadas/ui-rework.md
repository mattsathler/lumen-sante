# ui-rework

**Status:** refinada e pronta para implementação. A execução depende da branch de milestone prevista pela skill `milestone-implementer`.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-27.

## Objetivo

Fazer o Lumen Santé parecer uma extensão da interface de GTA V. Substituir HUDs, telas e menus 2D próprios do plugin pelos componentes e padrões de navegação da LemonUI.

## Escopo acordado

- Migrar Character Selection, o criador e editor de médicos, Developer Settings (F6) e seus submenus.
- Migrar HUD de carreira médica, progresso e pontos, ordem clínica e os painéis de Raio X e MRI. O saldo do médico continua no app Maze Bank do celular.
- Migrar outros menus, seletores e diálogos 2D próprios fora das categorias acima, incluindo ferramentas de uniforme, ULSA, academia e Ride4U que não sejam telas do celular.
- Migrar o editor visual de uniformes aberto pelo app LSHP. A página do LSHP continua no renderer do celular, e o editor continua sendo um fluxo separado com preview 3D e menu próprio.
- Usar `NativeMenu`, `NativeItem`, `NativeListItem`, `NativeCheckboxItem`, `NativeSliderItem`, painéis e outros componentes nativos da LemonUI conforme cada ação.
- Usar os elementos escaláveis `ScaledText`, `ScaledRectangle` e `ScaledTexture` da LemonUI para informações persistentes que não funcionam como menus, mantendo layout e linguagem visual próprios do GTA V.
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

- O aplicativo e a moldura do celular, inclusive suas páginas, artwork, navegação, notificações internas e renderização por mouse.
- Alterar regra de produto, conteúdo, recompensa ou persistência dos sistemas que fornecem dados às interfaces.
- Reescrever cabeçalhos e páginas que pertencem ao frontend vanilla do jogo, como o mapa e o menu de pausa.
- Criar uma segunda biblioteca ou um renderer de UI fora de LemonUI para os fluxos cobertos.
- Alterar modelos 3D, animações, props, câmeras e efeitos renderizados no mundo que não sejam componentes de HUD ou menus 2D.

## Comportamento observável e critérios de aceite

1. A abertura do plugin, criação, seleção, edição e exclusão de médicos usam componentes LemonUI. O editor de aparência continua operável com câmera, ped de prévia e seleção de opções.
2. F6 e suas ferramentas usam menus LemonUI. Cada ação existente continua acessível e executa o mesmo comportamento, incluindo abertura de ferramentas dependentes da sessão.
3. As interfaces de carreira, tarefas clínicas, pontos e painéis de exame usam componentes LemonUI, exibem os estados e valores atuais e continuam respondendo aos controles já aprovados. O saldo do médico continua acessível pelo app Maze Bank do celular.
4. Menus auxiliares fora do celular, incluindo o editor de uniformes aberto pelo LSHP, academia, ULSA e Ride4U, também deixam de usar renderização própria quando essa renderização compõe a interface do fluxo.
5. Listas extensas, texto longo, ações indisponíveis, estado selecionado, conclusão e erros permanecem legíveis e acionáveis nas resoluções suportadas.
6. Abrir, navegar, confirmar, voltar, cancelar, fechar ou descarregar uma tela libera captura de input e recursos temporários. Nenhum menu impede o controle do jogo depois do encerramento.
7. O celular conserva sua apresentação, controles por mouse e comportamento atuais.
8. Os pacotes Legacy e Enhanced compilam com a versão distribuída da LemonUI e não mantêm caminhos de renderização próprios abandonados para as telas migradas.
9. Cada menu ativo recebe processamento e input uma única vez por quadro, mesmo com vários subsistemas registrados.
10. Todo texto mostrado ou registrado pelos fluxos migrados fica em inglês.

## Decisões confirmadas e técnicas resolvidas

- **Identidade visual:** componentes `NativeMenu` da LemonUI estabelecem a apresentação das telas navegáveis. Substituem a identidade visual própria aprovada em versões anteriores para esses menus. A exceção autorizada é o celular.
- **HUD contínua:** informação que hoje permanece visível continua disponível por `LemonUI.Elements.ScaledText`, `ScaledRectangle` ou `ScaledTexture`. A interface não precisa se transformar em um menu aberto para consultar progresso.
- **Idioma:** todos os textos de UI e diagnósticos associados às telas migradas passam para inglês. Essa escolha foi confirmada pelo usuário durante o refino.
- **Frontend nativo:** notificações, help text, pause e mapa que já usam componentes do GTA conservam esses componentes. Não são renderizadores próprios do plugin.
- **Aparência do médico:** a edição mantém preview 3D, câmera e valores. Componentes `NativeSliderItem` e `NativeListItem<T>` substituem os seletores desenhados pelo plugin. IDs diretos de roupas e props continuam disponíveis por meio do teclado virtual nativo do jogo.
- **Coexistência:** um host da UI mantém o `LemonUI.ObjectPool` de menus, processa-o uma vez no tick do plugin e controla visibilidade/foco. Sistemas atuais continuam donos de domínio, validação, ações e persistência.

## Plano arquitetural para implementação

`src/LumenSante/Interface` mantém as responsabilidades de apresentação. Um host compartilhado em `Interface/Shared` possui o único `ObjectPool` da LemonUI para menus, expõe registro, abertura, fechamento e consulta de visibilidade e fornece um ponto de processamento por tick. `Plugin.OnTick` chama o host uma vez. Cada subsistema continua declarando menus e reagindo a eventos de ativação em seus próprios adapters; nenhum adapter chama `ObjectPool.Process`.

`NativeMenu` e itens nativos representam navegação, lista e edição. `CharacterProvider` continua proprietário de perfis e drafts, mas entrega estado e ações ao menu LemonUI. O adapter de Character Selection constrói seletores sob demanda, atualiza widgets quando o draft muda e envia valores validados de volta ao provider. O preview e `CharacterEditorScene` conservam sua câmera, ped separado, streaming e cleanup. A entrada numérica direta abre o teclado virtual nativo do GTA, converte o resultado e reutiliza a validação atual.

`DeveloperSettingsMenu` e os menus já existentes em `ClinicalRuntime` registram seus `NativeMenu` no host compartilhado. Callbacks enviam comandos para seus runtimes atuais. Fechar, trocar médico, sair do plantão, entrar no pause e descarregar o script oculta os menus e libera o foco segundo as condições que cada fluxo já usa.

`ClinicalHud` deixa de criar `CustomSprite` e rasterizar páginas. Uma view pequena desenha elementos `ScaledText`, `ScaledRectangle` e `ScaledTexture` da LemonUI usando posicionamento relativo a resolução/safe zone e as cores nativas do jogo. A carreira continua atualizando o modelo existente. `ImagingPanel` vira menu de preparação/execução baseado em `NativeMenu`, `NativeItem` e painel nativo da LemonUI. `ImagingSession` continua controlando o exame; seu view lê o estado e emite somente as ações aprovadas de iniciar ou cancelar. Prompt nativo de interação e efeitos 3D permanecem sob seus runtimes.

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

- [ ] Criar o host compartilhado de menus LemonUI e centralizar registro, processamento por tick, arbitragem de visibilidade e cleanup.
- [ ] Migrar a seleção e exclusão de médicos, mantendo confirmação e retorno.
- [ ] Migrar criação e edição de médicos, mantendo prévia, campos, validações, confirmação e retorno.
- [ ] Migrar F6, ferramentas de desenvolvimento, seletores e ações contextuais sem remover comandos ou alterar permissões de sessão.
- [ ] Migrar HUDs de carreira, tarefas, recompensa e progresso; manter acesso à carteira conforme o fluxo do celular.
- [ ] Migrar preparação e execução dos painéis de Raio X e MRI.
- [ ] Migrar menus auxiliares de academia, uniformes, ULSA e Ride4U que não pertençam ao celular.
- [ ] Substituir os `CustomSprite` e layouts de `ClinicalHud` por elementos escaláveis LemonUI, preservando as informações e a visibilidade atual.
- [ ] Substituir os painéis preparados de `ImagingPanel` por `NativeMenu` e controles LemonUI, preservando iniciar, cancelar e o estado do exame.
- [ ] Converter prompts de entrada numérica dos seletores em uso do teclado virtual nativo do jogo, mantendo intervalos, catálogos válidos e erros.
- [ ] Atualizar para inglês os textos e diagnósticos nos fluxos abrangidos.
- [ ] Preservar atalhos, foco, navegação, confirmação, cancelamento e bloqueio de input durante cada tipo de menu.
- [ ] Remover renderizadores e assets 2D que ficaram sem referência, mantendo todos os recursos ainda usados pelo celular.
- [ ] Atualizar documentação das interfaces e instruções de operação afetadas.
- [ ] Gerar os builds Release Legacy e Enhanced.

## Validação pelo agente, sem GTA

- [ ] Confirmar que cada entry point inventariado cria a interface mapeada e conserva as ações originais.
- [ ] Verificar estado selecionado, indisponibilidade, texto longo, listas extensas, retorno, cancelamento e erros dos fluxos migrados.
- [ ] Verificar que fechamento, troca de perfil, descarregamento e interrupção liberam recursos e captura de input.
- [ ] Verificar que o celular e renderizadores compartilhados que ele ainda usa permanecem no pacote e compilam.
- [ ] Confirmar que recursos gráficos substituídos sem uso não são carregados nem empacotados.
- [ ] Executar as regressões aplicáveis, gerar os dois builds e conferir dependências e manifests.

## Validação ingame, dependente do GTA do usuário

- [ ] Abrir Character Selection, selecionar um perfil e confirmar o retorno ao mundo.
- [ ] Criar e editar um perfil, conferindo prévia, campos e validação de valores.
- [ ] Excluir um perfil e conferir as confirmações e o retorno ao menu.
- [ ] Abrir F6, visitar cada submenu existente, executar uma ação de teste e voltar ao jogo.
- [ ] Durante um plantão, conferir a HUD, estados das tarefas e ações clínicas; consultar o saldo pelo app Maze Bank do celular.
- [ ] Repetir Raio X e MRI, confirmando navegação do menu, iniciar, cancelar e retorno ao controle.
- [ ] Percorrer os menus auxiliares de academia, uniformes, ULSA, hospital e Ride4U que fazem parte da instalação e conferir sua leitura e operação.
- [ ] Abrir o editor de uniformes pelo LSHP, editar e salvar uma opção, retornar ao celular e confirmar os dois fluxos.
- [ ] Abrir o celular em diferentes fluxos e confirmar que a apresentação e os controles atuais continuam funcionando.
- [ ] Repetir os fluxos em resoluções e escalas de HUD disponíveis e observar legibilidade, foco e clipping.
- [ ] Confirmar que os textos das interfaces migradas e seus avisos aparecem em inglês.

## Critério de conclusão

Todo fluxo de interface fora do celular deve usar LemonUI ou componentes nativos de GTA V já aprovados. Os critérios funcionais e verificações locais precisam passar. Os itens de navegação, legibilidade e operação no mundo ficam abertos até confirmação no GTA V Enhanced.

## Evidências

Em 27/12/2026, o usuário confirmou inglês para os textos das interfaces migradas. A decisão está em [ui-rework](../../decisoes/ui-rework.md). O contrato confirmado permite usar menus LemonUI para navegação e elementos escaláveis da própria LemonUI para HUD contínua. Menus e HUDs já feitos pelo jogo permanecem nativos.

A documentação de LemonUI 2.2.0 instalada no projeto contém `NativeMenu`, `NativeItem`, `NativeListItem`, `NativeCheckboxItem`, `NativeSliderItem`, `NativePanel`, `ObjectPool` e `Elements.ScaledText`, `ScaledRectangle` e `ScaledTexture`. `ObjectPool.Process` é chamado uma vez por tick. A conferência manual de links relativos nos documentos atualizados passou. `scripts/Validate-Docs.ps1` não existe nesta revisão do repositório e sua invocação falhou por ausência do arquivo. Build e execução ingame pertencem à etapa de implementação e seu checklist.
