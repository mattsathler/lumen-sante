# Milestone 4 — player-cellphone

**Status:** concluída por aceite do usuário em 15/12/2026, após confirmação de todos os itens ingame. Build Enhanced e 178 regressões locais passaram. **Definida pelo usuário:** 13/12/2026; direção visual do Maze Bank confirmada em 15/12/2026. **Ordem:** depois de [Legacy Version](../concluidas/legacy-version.md), inserida após [player-vehicle](../concluidas/player-vehicle.md). **Alvo:** modo história, ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8; preservar as edições qualificadas em [Legacy Version](../concluidas/legacy-version.md).

## Objetivo

Substituir a experiência do celular nativo, durante o uso do médico, por uma interface 2D própria sobre o jogo, mouse real e mundo em tempo real. A primeira entrega solicitada é somente a tela navegável, sem moldura/aparelho; não deve exigir OIV nem arquivos adicionais instalados no jogo. Por pedido posterior do usuário, enquanto essa tela estiver aberta o personagem também segura o prop nativo de telefone e usa a pose de leitura do GTA V. A milestone completa continua incluindo shell modular e o app Banco para consultar saldo e extrato da carteira existente de cada médico.

Decisões: [veículo e celular do jogador](../../decisoes/veiculo-e-celular-do-jogador.md), [carteira própria](../../decisoes/carteira-e-interfaces-proprias.md) e [identidade das interfaces](../../produto/interface-e-ia.md).

Plano técnico: [integração e contrato modular dos apps](../../arquitetura/veiculo-e-celular-do-jogador.md).

## Dependências e base atual

- Character Selection fornece identidade ativa, seleção/exclusão, editor e transições. O telefone só opera com contexto válido de médico e deve fechar ao perder esse contexto.
- `DoctorWalletStore` fornece $1.000 iniciais por ID e crédito/débito duráveis. O app Maze Bank adicionou ledger v2 e migração dos arquivos v1, preservando saldos; a verificação de migração e compatibilidade ainda precisa de regressões locais.
- O plugin atualmente bloqueia o controle de abertura vanilla; isso não equivale à substituição completa solicitada. Será necessário conferir entradas por scripts e os demais elementos nativos conflitantes no Enhanced.
- player-vehicle precede esta entrega no roadmap, mas o celular não deve ser necessário para usar/recuperar o Blista. Não adicionar app de veículos nesta etapa.
- Renderizador, mecanismo de mouse e estratégia de supressão vanilla exigem prova técnica. Nenhum motor de UI, navegador/CEF ou dependência externa está escolhido apenas por este documento.

## Escopo funcional

### Celular próprio e tempo real

- **Fatia inicial — tela navegável:** renderizar uma interface vertical de telefone sem moldura, com status, relógio e Home; abrir/fechar pelo controle de telefone; abrir o único app disponível, Maze Bank, e voltar à Home. Implementada localmente; a validação visual ingame continua pendente.
- **Fatia atual — Maze Bank:** abrir pelo ícone na tela inicial e consultar saldo e lançamentos reais da carteira ativa. O app está implementado localmente; shell completo, prova de escala/entrada, regressões financeiras e validação ingame continuam pendentes.
- **Moldura 2D:** acabamento metálico grafite, vidro arredondado, Dynamic Island decorativa no centro superior e três botões decorativos à esquerda. A caminhada permanece disponível com a interface aberta.
- **Escopo restante da milestone:** completar modularidade e ciclo de vida do shell, comprovar supressão completa das interfaces nativas e executar as validações especificadas abaixo.
- Abrir/fechar um celular 2D pelo controle de telefone/configuração documentada, com identidade visual do projeto, tela inicial, navegação de voltar/início e área de conteúdo dos apps.
- Enquanto o celular 2D estiver aberto, reproduzir no personagem a animação nativa de leitura do celular e mostrar o prop do jogo preso à mão direita; usar variantes feminina e de motorista/passageiro quando aplicável. Encerrar a animação e remover o prop ao fechar ou interromper a sessão.
- A interface moderna deve ser legível e usável no mouse, com foco/seleção/estado de carregamento claros e alvos de clique consistentes. A composição deve funcionar nas resoluções e proporções suportadas; validar escala, área segura e correspondência entre desenho e hit testing.
- O mundo continua em execução, com tempo, trânsito e NPCs ativos. Não abrir pause, definir time scale zero ou congelar o mundo para simular o telefone.
- Capturar clique, movimento e rolagem necessários ao celular. Impedir que os mesmos eventos disparem, mirem ou rotacionem a câmera no jogo. Definir claramente os controles de gameplay conflitantes e devolver seus estados ao fechar.
- O usuário pode voltar do app para a tela inicial e fechar o telefone sem ficar preso em navegação. Morte, cutscene, mudança/exclusão de médico, editor, transição do plugin, falha de UI e unload fecham/liberam o telefone de forma segura.
- A substituição abrange entrada e apresentação do telefone vanilla: nenhuma segunda interface, cursor/câmera ou interação telefônica nativa deve concorrer durante a sessão do médico. Investigar sons/aberturas disparados por scripts; não simplesmente suprimir uma tecla e declarar a substituição concluída.
- Fora da sessão do médico, restaurar o comportamento vanilla e os recursos temporariamente alterados. Não modificar progresso, contatos, contas ou saves dos protagonistas nem encerrar indiscriminadamente scripts do enredo.

### Apps modulares

- Registro interno de módulos por ID único e nome, em ordem determinística, com criação controlada da instância. O catálogo de produção contém somente Maze Bank, conforme pedido do usuário.
- Contratos de abrir, atualizar, renderizar/fornecer view, tratar entrada, voltar e fechar/liberar. O shell não conhece regras específicas de banco; o app não controla o foco global nem a supressão do telefone vanilla.
- Contexto de sessão fornece ID do médico e serviços necessários do plugin. Uma mudança de perfil invalida o contexto antigo e remove assinaturas/callbacks pendentes; não deixar o Banco mostrar dados do médico anterior.
- UI acessa serviços por interfaces/DTOs, sem ler JSON diretamente, alterar dinheiro vanilla ou chamar o ponto de entrada do script. Natives continuam na camada Runtime e na thread apropriada; se houver thread de UI, usar fila de comandos/resultados validada por sessão.
- O contrato e o registro isolam a lógica do app do shell e do Banco; a fixture de teste comprova criação e ciclo de vida por esse contrato. Expor novos atalhos/renderizadores na Home não faz parte desta entrega, que mantém Maze Bank como único app visível.
- Falha de um app é registrada e apresenta uma rota de volta/fechamento utilizável. App duplicado, indisponível ou com erro de inicialização não pode capturar o mouse indefinidamente nem derrubar o plugin.
- Documentar o contrato e testar um módulo de fixture fora do catálogo de produção. Não expor apps fictícios como funcionalidades entregues nem prometer um carregador público de extensões.

### Banco: consulta de saldo e extrato

- O Maze Bank tem quatro abas navegáveis. Início exibe saldo e últimos lançamentos, Extrato permite rolar o histórico, Cartões exibe apenas o cartão decorativo e Perfil apresenta o médico ativo. A data de criação vem do primeiro salvamento do personagem em UTC, exibida na hora local. Perfis antigos sem data exibem “Não registrada”. Transferência, pagamento, recarga, o atalho visual “Meus cartões” e o cartão na Home não executam ações; as abas inferiores e a rolagem do extrato são os caminhos funcionais.
- Consultar a carteira persistente do médico: moeda `$`, saldo separado por médico, inicial de $1.000 somente na criação real da carteira. O app não concede dinheiro por abrir/reabrir e não cria um segundo saldo bancário. O saldo do médico aparece no Maze Bank, sem cópia na HUD de jogo ou no cabeçalho de pausa.
- Mostrar identificação do titular, saldo atual e até três lançamentos mais recentes; rolagem mostra lançamentos anteriores. Exibir data/hora local, descrição, valor e direção; preencher somente com lançamentos confirmados, sem copiar exemplos da arte como se fossem eventos reais. Permitir estado vazio e indisponibilidade/erro claros, sem mostrar saldo zero como substituto de uma falha de leitura.
- Os sistemas atuais ainda não chamam crédito/débito da carteira em fluxos de jogo; até surgirem essas fontes, o histórico contém somente a abertura real da carteira ou o saldo migrado. Não gerar salário ou compra fictícios a partir da imagem.
- Atualizar saldo/extrato de forma consistente quando uma operação da carteira for confirmada, inclusive com o app aberto. O app lê a fonte de verdade da carteira sem cópias financeiras divergentes.
- Evoluir o armazenamento da carteira para saldo e lançamentos confirmados coerentes, com IDs de transação, timestamps UTC e metadados mínimos de origem/descrição. Exibir datas no contexto local escolhido e documentado; não usar o relógio do jogo para garantir ordem durável de transações.
- Novas carteiras registram a concessão inicial uma vez. Carteiras existentes conservam exatamente o saldo atual, com lançamento de abertura explicitamente identificado como saldo migrado; histórico anterior não pode ser reconstruído/inventado.
- Crédito/débito publica saldo e lançamento somente após gravação durável conjunta. Falha não pode deixar saldo confirmado sem extrato ou extrato confirmado sem saldo. Impedir estouro, saldo negativo e repetição da mesma operação quando houver um ID de comando idempotente; operações legítimas de mesmo valor continuam distintas.
- Manter compatibilidade dos consumidores financeiros existentes ou migrá-los de forma explícita. Proteger versões futuras, recuperar backup e manter os originais corrompidos para diagnóstico, sem resetar carteiras silenciosamente.
- O primeiro app é somente consulta. Não oferecer botões de depósito, saque, transferência, pagamento, empréstimo ou compra não implementados.
- Os controles ilustrados na referência não navegam para fluxos adicionais. Escape e o indicador de início do shell continuam sendo os caminhos para voltar/sair do app.

## Fora do escopo

Aparelho 3D como moldura/tela substituta, contatos/chamadas/mensagens, navegador web, câmera/galeria, GPS/app de veículos, compras de carros, loja de apps, downloads, integração com banco real, conta bancária separada, depósito/saque/transferência, juros/empréstimos e apps externos carregados por DLL. A animação e o prop nativo na mão foram adicionados ao escopo por pedido do usuário em 14/12/2026. O contrato modular prepara expansão, sem antecipar esses produtos.

## Checklist de implementação — Codex

- [x] Inspecionar o host Enhanced, as entradas atuais, persistência da carteira e ciclo de personagens/transições.
- [x] Renderizar moldura e adornos fora do mapa de cliques e recortar wallpaper e Banco pelo mesmo contorno. A transição do Banco usa opacidade sem deslocar o recorte.
- [x] Separar o conteúdo do cabeçalho e da navegação. A transição anterior de 180 ms não apareceu no GTA segundo o usuário. A nova entrada direcional usa escala e opacidade por 300 ms, ajusta o clique ao conteúdo e mantém as abas fixas. A confirmação visual segue pendente.
- [x] Implementar Home sem moldura com status, relógio e somente o atalho Maze Bank; abrir e voltar do app pelo shell, sem navegador ou runtime externo.
- [x] Remover Perfil, Horário, Ajuda e dock do telefone; a Home e o pacote exibem somente Maze Bank como app.
- [x] Confirmar visualmente no Enhanced a tela, cursor, clique, hit testing e navegação; usuário confirmou os itens ingame em 15/12/2026.
- [x] Concluir a substituição vanilla, a modularidade dos apps, o Banco e a carteira com extrato conforme os itens abaixo.
- [x] Implementar a primeira entrega navegável usando SHVDN/CustomSprite e assets PNG empacotados, sem navegador/CEF ou runtime adicional. A renderização real no Enhanced permanece sujeita ao checklist ingame.
- [x] Separar desenho/layout da sessão e da entrada em `PlayerPhoneRenderer`, centralizando coordenadas lógicas, sprites, texto, camadas e animações do telefone.
- [x] Integrar animação de leitura do celular e prop base do GTA V ao estado aberto, com variantes de ped e assento, carregamento assíncrono e encerramento/liberação no fechamento ou interrupção; sem arquivos instalados adicionais.
- [x] Definir e implementar propriedade de foco/cursor, captura de entrada e limpeza idempotente, sem efeitos residuais sobre o jogo.
- [x] Implementar shell visual, tela inicial, voltar/início, fechamento e escalonamento/hit testing para resoluções suportadas.
- [x] Implementar supressão/restauração do telefone vanilla no contexto do médico; os caminhos de abertura e a restauração foram confirmados no Enhanced do usuário.
- [x] Integrar disponibilidade e fechamento ao editor, cutscene, morte, seleção/exclusão e unload, sem pausar o mundo.
- [x] Implementar contratos, registro por ID, criação/ciclo de vida e isolamento de erros dos apps.
- [x] Implementar contexto de médico e interfaces de serviço; a sessão fecha quando o ID do perfil muda e a consulta não usa respostas assíncronas.
- [x] Implementar o módulo Banco, sem dependência direta dos arquivos ou da classe principal do script.
- [x] Implementar o ícone e a tela Maze Bank com a logo fornecida, saldo da carteira ativa e três transações recentes; manter os outros controles da referência visuais e sem ação.
- [x] Refinar a tela a partir das capturas: aumentar a margem interna da logo home, centralizar a marca e os rótulos/ícones das ações, usar símbolos no estilo Material na barra inferior e ampliar o cartão decorativo atrás dela.
- [x] Separar o subtítulo do cabeçalho, dimensionar o painel do extrato pela quantidade de lançamentos e reposicionar o número do cartão para evitar que a navbar o corte.
- [x] Usar `mazebank_header.png` no cabeçalho com contraste adequado, remover o sino e desenhar os cinco itens da bottom navbar em botões quadrados.
- [x] Manter o saldo fora da HUD de jogo e do detalhe financeiro da pausa, preservando a supressão do dinheiro vanilla durante a sessão do médico.
- [x] Evoluir o armazenamento financeiro para saldo e lançamentos duráveis, com migração da versão de saldos e sem inventar histórico.
- [x] Registrar abertura de carteiras novas/migradas uma única vez e adaptar crédito, débito e exclusão para manter o extrato junto ao saldo.
- [x] Implementar consulta de saldo/extrato com ordenação por sequência persistida, rolagem e atualização após commit, compartilhada com a mesma carteira persistente.
- [x] Implementar tratamento de leitura indisponível, corrupção, backup, versão futura e falha de escrita sem publicar saldo ou lançamento parcialmente.
- [x] Tratar IDs únicos de transação e comandos idempotentes, rejeitando repetição com dono, valor ou metadados divergentes.
- [x] Preparar fixtures para crédito/débito idempotentes, migração e falhas controladas em diretórios temporários, sem editar JSON do jogador ou depender de uma compra futura.
- [x] Documentar como adicionar um app e fornecer módulo de teste/fixture que percorre o contrato sem alterar o shell/Banco.
- [x] Documentar instalação, assets/licenças, controles, requisitos do renderizador, dados/migração, diagnóstico e limites comprovados em [celular-proprio-operacao](../../arquitetura/celular-proprio-operacao.md).

## Checklist de validação local — Codex

- [x] Build Release e regressões locais após a fatia da tela; confirmar que o pacote contém DLL do plugin e mantém a API como referência externa.
- [x] Inspecionar as saídas de build: a tela não adiciona OIV, assets, runtime web ou outros arquivos obrigatórios de instalação.
- [x] Revisar os estados e transições da tela no código; verificação visual e de mouse real dependem do Enhanced.
- [x] Revisar o ciclo do prop/animação, os caminhos de erro/limpeza e o pacote sem arquivos de instalação extras; compilação não comprova pose, posicionamento do aparelho nem compatibilidade no Enhanced.
- [x] Build Release com `scripts/Build-Plugin.ps1 -Edition Enhanced` e regressões com `scripts/Validate-Startup.ps1`; o pacote contém só os arquivos previstos pelo build existente e não distribui a DLL da API.
- [x] Revisar prévia local da moldura gerada pela DLL com wallpaper e ícones de status. Em 15/12/2026, a prévia em `artifacts/phone-frame.png` mostra a ilha livre dos ícones, os três botões e os quatro cantos. `scripts/Build-Plugin.ps1 -Configuration Release` gerou a DLL Enhanced sem erros e com um aviso do cache ProjectData. Pendente confirmação no GTA.
- [x] Verificar registro único, ordenação, instâncias, abrir/voltar/fechar e liberação dos apps por fixtures.
- [x] Verificar com o módulo de teste que um novo app recebe contexto e entrada por contrato sem modificar o shell ou Banco.
- [x] Verificar erro de fábrica do app, carteira indisponível e descarte da instância sem estado financeiro falso.
- [x] Verificar hit testing lógico em 0,75×, 1× e 1,35× e correspondência do atalho à primeira coluna.
- [x] Verificar fechamento/invalidação por mudança de médico no fluxo síncrono, sem callbacks/respostas atrasadas.
- [x] Verificar migração da carteira atual preservando saldos, abertura única e ausência de histórico fictício.
- [x] Verificar crédito/débito com saldo/lançamento no mesmo commit, repetição de comando, erro de gravação, negativos e overflow.
- [x] Verificar backup, corrupção, versão futura, arquivo ausente e exclusão de carteira/histórico isolada por ID.
- [x] Revisar o caminho de snapshots: ledger ordenado em memória, cache invalidado após commit e sem leitura de disco por frame.
- [x] Verificar que a tela Maze Bank atualiza somente com lançamentos confirmados, mostra estado vazio/erro sem saldo falso e não atribui ações aos controles decorativos.
- [x] Compilar a versão Enhanced após os refinamentos visuais e revisar no código a camada da barra sobre o cartão decorativo.
- [x] Compilar a versão Enhanced após o ajuste dinâmico do extrato e inspecionar os limites do cartão com uma e três movimentações visíveis.
- [x] Compilar e conferir o pacote Enhanced com a nova arte horizontal do cabeçalho incluída.
- [x] Revisar os caminhos de renderização e hit testing para apenas Maze Bank; confirmar que a sprite do atalho usa a opacidade do fechamento e que não há desenho do saldo fora do app.
- [x] Verificar por inspeção que nenhuma operação usa dinheiro nativo ou pausa o mundo, e que a integração de GTA respeita a thread do host.
- [x] Registrar prova do renderizador e dos caminhos vanilla com suas limitações em [celular-proprio-operacao](../../arquitetura/celular-proprio-operacao.md); a validação real foi confirmada pelo usuário.

## Checklist ingame — usuário

- [x] Com médico ativo, abrir o celular enquanto caminha. Conferir o horário do jogo, abrir o Maze Bank, voltar à Home e fechar sem interromper a caminhada.
- [x] Na Home e no Banco, conferir os quatro cantos durante as transições, a ilha central e os três botões esquerdos (um curto acima dos dois longos). Clicar nos adornos não deve disparar ações.
- [x] Repetir em resolução/proporção habitual e durante movimento de pedestres/trânsito; conferir cursor/hit testing e que o mundo continua rodando.
- [x] Abrir o celular a pé com médicos masculino e feminino: conferir o telefone na mão direita e a pose de leitura; fechar por Home/Escape e confirmar que pose e prop desaparecem. Repetir no banco do motorista e no passageiro.
- [x] Com médico ativo, abrir/fechar pelo controle documentado: aparecer somente o celular próprio, com mouse, sem telefone vanilla concorrente.
- [x] Observar trânsito/NPCs/tempo enquanto navega e rola o extrato: o mundo continua ativo, sem pause ou congelamento global.
- [x] Clicar e rolar o telefone: não atirar, mirar ou girar a câmera por vazamento do mesmo evento; ao fechar, recuperar controles e cursor anteriores.
- [x] Conferir que o saldo do médico não aparece na HUD de jogo nem no cabeçalho da pausa; abrir Maze Bank e conferir titular/saldo da carteira. Reabrir e reiniciar sem receber outros $1.000.
- [x] Alternar entre Início, Extrato, Cartões e Perfil. Conferir a rolagem do histórico, o cartão único sem ações, a ausência de Serviços e do olho no saldo.
- [x] Alternar rapidamente entre abas, rolar o extrato e sair durante a transição. Conferir que a última aba selecionada aparece, a barra permanece alinhada e a reabertura começa em Início sem exibir a página anterior.
- [x] Após recarregar o plugin, conferir em `startup.log` a mensagem `Phone and Maze Bank pages ready.` e abrir o banco caminhando. Conferir fluidez na primeira abertura e na primeira visita às quatro abas. Repetir abrindo antes da conclusão da carga e observar a tela vermelha com moldura até os dados ficarem prontos.
- [x] Trocar de médico durante a preparação e conferir que o banco exibe somente dados do perfil atual.
- [x] Conferir a data do personagem novo após edição e reinício, e “Não registrada” para perfis antigos sem data.
- [x] Carregar uma carteira anterior à migração: confirmar saldo preservado e lançamento explícito de saldo migrado, sem movimentações inventadas.
- [x] Conferir saldo/extrato atualizados após os fluxos disponíveis, uma única movimentação por comando e persistência após reiniciar; não há operações de crédito/débito acessíveis ao jogador nesta etapa.
- [x] Trocar entre dois médicos e excluir um perfil: conferir conta/extrato isolados e ausência de dados antigos na nova sessão.
- [x] Voltar do Banco, fechar, abrir outra interface, morrer ou entrar em transição: conferir fechamento seguro e nenhum cursor/controle preso.
- [x] Reproduzir erro de app/arquivo pelos meios preparados e executar Reload com o telefone aberto: conferir recuperação sem saldo falso, foco preso ou app residual.
- [x] Testar nas resoluções habituais, incluindo proporção diferente se disponível: conferir escala, leitura e clique exatamente sobre o alvo exibido.
- [x] Verificar os caminhos de abertura por scripts identificados na prova e a restauração vanilla fora da sessão do médico; relatar conflitos com mods usados normalmente.

## Critérios de aceite e conclusão

O celular próprio substitui a experiência vanilla no contexto do médico, funciona com mouse e mantém o mundo em tempo real. Durante o uso, o personagem apresenta a animação e o prop do telefone; fecha e restaura foco/controles e remove recursos em todos os caminhos previstos. O shell hospeda um registro interno de módulos e Maze Bank usa seu contrato para mostrar saldo e extrato reais da carteira existente, sem duplicação de saldo, histórico fictício ou vazamento entre médicos. O catálogo de produção permanece limitado a Maze Bank.

Os checklists mapeiam UI/entrada, substituição, contrato interno de apps, integração financeira, persistência e recuperação. O contrato não é um carregador público de apps nem registra atalhos de produção além do Maze Bank. A milestone foi concluída após terminar as verificações do Codex e receber confirmação ingame do usuário em 15/12/2026.

## Registro e decisões restantes

- Experimento HTML/CSS autorizado pelo usuário: prévia navegável em `assets/phone/index.html`, exportador `scripts/Export-PhoneArtwork.ps1` e papel de parede CSS exportado em 360 × 700 integrado ao `PlayerPhoneScreen`. Apenas a arte estática usa CSS no jogo; status, apps, dados e mouse continuam em C#. O pacote agora inclui `LumenSante/assets/phone/wallpaper.png`, sem OIV nem runtime web. Exportação inspecionada visualmente, build Enhanced passou e 159 regressões passaram (aviso de cache MSBuild fora do workspace). Validar ingame que o wallpaper aparece atrás do texto/ícones, com clique correspondente e sem mudança de foco; captura anterior não comprova esta composição. Ingame permanece pendente.
- Captura do usuário revelou que CustomSprite é composto acima do cursor e do texto nativo. O PNG de wallpaper agora preserva transparência nos espaços de conteúdo; um ponteiro PNG é desenhado por último na camada de sprites. Rebuild Enhanced passou; usuário deve confirmar texto e cursor sobre a imagem no jogo.

- 13/12/2026: documentação criada por solicitação do usuário. Confirmadas interface 2D sem pause e consulta de saldo/extrato da carteira existente. Não há implementação ou teste desta milestone.
- 13/12/2026: usuário direcionou o início pela tela navegável sem moldura. Primeira fatia desenhada via natives do jogo/SHVDN, sem novos arquivos de instalação; teste ingame segue pendente.
- Captura ingame enviada pelo usuário mostrou a tela e o nome do médico corretamente, mas também revelou uma escala excessiva: o painel ocupava quase toda a imagem. A geometria foi reduzida proporcionalmente e o build Enhanced foi refeito; cursor, hit testing, navegação e escala corrigida aguardam nova validação do usuário.
- Usuário forneceu referência visual de home screen com papel de parede escuro, status e ícones. A tela foi remodelada com status, ícones dos assets já existentes e rotas funcionais de Perfil, Horário e Ajuda; Banco e apps futuros não são exibidos como prontos. A atualização usa somente assets já inclusos no pacote atual.
- Estudo de HTML/CSS registrado em [celular-proprio-viabilidade](../../arquitetura/celular-proprio-viabilidade.md): possível, mas o backend completo para textura ao vivo não está comprovado. Nenhum runtime web foi adicionado; uma prova CEF isolada só vale a pena se HTML/CSS/JS ao vivo for requisito sobre templates pré-renderizados.
- Evidências locais da primeira fatia: build Release concluído; `Validate-Startup.ps1` concluiu com 159 verificações. A primeira tentativa de regressão encontrou o fake de veículo e a versão da fixture desatualizados; o harness foi alinhado ao contrato atual. O build emitiu apenas avisos do cache do VS Code bloqueado fora do workspace. Nenhum arquivo `.oiv`, navegador, runtime web ou asset novo foi adicionado.
- Renderizador, dependências, método de cursor e interceptação vanilla serão decisões técnicas fundamentadas pela prova no Enhanced. Layout específico do aparelho/Banco deve ser preparado para revisão visual; não há marca bancária nem motor de UI aprovados por inferência.
- 13/12/2026: tela inicial refinada com classes CSS de ícone reutilizáveis e gradientes glossy por app, dock inferior com atalhos de navegação, exports PNG transparentes por camada e transições de abrir/fechar apps no preview e no jogo. O pacote Enhanced inclui wallpaper, home, dock e cursor; sem OIV ou runtime de navegador. Build Enhanced passou; validação visual ingame desta atualização permanece pendente.
- 13/12/2026: ao abrir um app, o dock desaparece e a tela mantém o controle inferior para voltar à Home; o dock reaparece com transição ao retornar. O botão de retorno interno agora usa o Material Icon `arrow_back`, tanto no preview quanto no jogo. Build Enhanced passou; conferir a navegação ingame continua pendente.
- 13/12/2026: o bloco de boas-vindas da Home foi substituído por um widget glossy com hora grande e data local; a hora/data são desenhadas ao vivo em C# no jogo e no HTML do preview. Grade de apps deslocada para baixo com hit testing alinhado. PNG regenerado e build Enhanced passou; validar ingame ainda está pendente.
- 14/12/2026: usuário trocou `assets/phone/wallpaper.png`; o preview usa a imagem diretamente e o exportador gera overlays transparentes específicos para Home/apps, sem alterar o original, abrindo áreas para o texto nativo aparecer sobre a camada de sprites. Ícones Wi-Fi e bateria Material são renderizados como camada PNG transparente. Build Enhanced passou; confirmar horário/data e demais textos ingame permanece pendente.
- 14/12/2026: captura ingame mostrou faixas escuras atrás da hora/data da Home, causadas pelos recortes que expunham o fundo nativo e também atravessavam o cartão glossy. `scripts/Export-PhoneArtwork.ps1` agora preserva o wallpaper e o cartão inteiros; o horário de status e o widget da Home são texturas RGBA transparentes recarregadas quando o minuto muda. `scripts/Build-Plugin.ps1 -Edition Enhanced` passou; PNGs 360 × 700 conferidos, regiões do cartão preservadas, pacote sem OIV e `wallpaper.png` com o mesmo SHA-256. O único aviso do build foi a falha de escrita no cache ProjectData do VS Code fora do workspace. Teste visual no Enhanced continua pendente.
- 14/12/2026: a apresentação do telefone foi migrada para `PlayerPhoneRenderer`; `PlayerPhoneScreen` mantém sessão, navegação e entrada, compartilhando o layout lógico para hit testing. O renderer compõe arte, textos dinâmicos, natives e cursor em C#, sem navegador/CEF. `scripts/Build-Plugin.ps1 -Edition Enhanced` passou; validação de navegação, escala e composição no Enhanced continua pendente.
- 14/12/2026: o usuário relatou fundo azul escuro atrás dos textos. A causa restante eram recortes no overlay das páginas que expunham os retângulos nativos. Perfil, Horário e Ajuda agora usam camadas RGBA transparentes do renderizador, e os dois overlays preservam o wallpaper, exceto pelo indicador inferior. `scripts/Export-PhoneArtwork.ps1` e `scripts/Build-Plugin.ps1 -Edition Enhanced` passaram; conferi alfa opaco nas áreas das páginas, transparência só no indicador, wallpaper original inalterado e pacote sem OIV. Teste visual no Enhanced continua pendente.
- 14/12/2026: para corrigir ícones achatados e aproximar a posição do telefone nativo, o layout passou a usar a proporção real de 360 × 700 na largura e a ancorar o aparelho a 4% da borda inferior. O hit testing compartilha o mesmo layout do desenho. Build Enhanced passou; confirmar aparência e clique no jogo continua pendente.
- 14/12/2026: o usuário apontou fundo azul atrás do botão inferior. Era a última janela transparente dos overlays; ela foi removida, e o indicador passou a ser um sprite RGBA com sombra/tom de hover. `scripts/Export-PhoneArtwork.ps1` e `scripts/Build-Plugin.ps1 -Edition Enhanced` passaram; a conferência no jogo continua pendente.
- 14/12/2026: o usuário autorizou adicionar a pose nativa do personagem com o telefone na mão enquanto a UI estiver ativa. `NativePlayerPhonePresentation` usa dicionários base de leitura, variantes por sexo/assento e `prop_amb_phone`, carrega os recursos de forma assíncrona e limpa animação/prop no fechamento e em interrupções; não adiciona OIV ou asset externo. Build local concluído; confirmar alinhamento visual e comportamento no Enhanced permanece pendente.
- Build desta integração: `scripts/Build-Plugin.ps1 -Edition Enhanced` concluiu sem erros (um aviso do cache ProjectData do VS Code fora do workspace). Inspecionei `artifacts/Enhanced`: contém a DLL e os assets já existentes, sem `.oiv` nem novo asset. A animação, o encaixe do prop e as variantes continuam aguardando observação no Enhanced.
- O usuário reportou crash do jogo ao fechar o celular. A limpeza do prop foi alterada para `Entity.Delete()` do SHVDN, e as etapas de parada da animação, remoção do prop e liberação dos dicionários/modelos agora deixam marcações em `LumenSante/startup.log`. O build Enhanced após a correção passou; a correção só pode ser confirmada repetindo o fechamento no jogo.
- 15/12/2026: usuário definiu Maze Bank como primeiro app de consulta e forneceu `Assets/phone/mazebank.png`. A tela mostra o saldo e o titular da carteira ativa, três lançamentos recentes com direção/valor/data local e rolagem; as ações e abas da referência são visuais sem hit targets. O armazenamento v2 registra concessões, créditos/débitos e migra v1 preservando o saldo com um evento explícito, em gravação conjunta e idempotente. `scripts/Build-Plugin.ps1 -Edition Enhanced` passou e o pacote inclui a logo; houve um aviso do cache ProjectData do VS Code fora do workspace. A exportação `Export-PhoneArtwork.ps1` falhou ao iniciar o Edge headless, então o ícone Maze Bank é sobreposto pelo renderizador e o PNG estático existente foi preservado. Não rodei regressões locais neste passo. A validação visual e financeira no Enhanced continua pendente.
- Capturas ingame enviadas em 15/12 mostraram o logo home sem fundo e a página bancária escondida atrás do wallpaper, pois o desenho nativo ficava abaixo das camadas CustomSprite. A tela completa do Banco e o ícone home agora são rasterizados como sprites, com a logo composta sobre superfícies claras; build Enhanced passou. Repetir no jogo e confirmar a composição permanece pendente.
- Capturas ingame de 15/12 mostraram a logo home sem margem, letras no lugar dos ícones da barra, cabeçalho deslocado, ações desalinhadas e cartão decorativo baixo. A logo foi reduzida dentro do tile, marca e ações foram centralizadas, a barra recebeu símbolos vetoriais no estilo Material e o cartão foi ampliado para ficar parcialmente sob a barra. Preview HTML atualizado para refletir a margem da logo e o alinhamento do cabeçalho. `scripts/Build-Plugin.ps1 -Edition Enhanced` passou sem erros; o único aviso foi a escrita bloqueada no cache ProjectData do VS Code fora do workspace. Confirmar o resultado visual e o recorte do cartão no jogo continua pendente.
- Captura ingame de 15/12 mostrou as linhas do cabeçalho muito próximas, espaço vazio excessivo no extrato com um lançamento e o número decorativo cortado pela navbar. O subtítulo foi deslocado para baixo; o painel do extrato agora cresce conforme 1–3 lançamentos e move o bloco de cartões junto; o número foi elevado para permanecer legível antes do recorte. Build Enhanced passou com zero erros e um aviso de acesso ao cache ProjectData do VS Code fora do workspace. A comparação ingame entre uma e três movimentações permanece pendente.
- Captura ingame de 15/12 mostrou o conteúdo do cartão sobreposto e o pedido do usuário substituiu o logo antigo por `Assets/phone/mazebank_header.png`, removeu o sino e pediu botões quadrados na bottom navbar. O cabeçalho agora usa a arte horizontal tintada de branco para contrastar no fundo vermelho, o sino foi retirado, o número do cartão fica à direita do chip/contactless e cada item da navbar usa uma superfície quadrada. O novo PNG foi incluído no pacote Enhanced; `scripts/Build-Plugin.ps1 -Edition Enhanced` passou com zero avisos e zero erros, e `git diff --check` passou. A inspeção desses detalhes no GTA continua pendente.
- 15/12/2026: usuário pediu fade também para a sprite do Maze Bank, remoção do saldo persistente da tela/HUD e remoção dos apps de exemplo. O ícone agora multiplica a opacidade da animação do aparelho; a HUD customizada e o saldo no cabeçalho de pausa foram removidos, mantendo a ocultação do ticker de dinheiro vanilla; Perfil, Horário, Ajuda e dock foram removidos da Home, entrada, renderizador, preview e pacote. O único app visível é Maze Bank; a arquitetura modular permanece para futuras adições.
- Build de 15/12/2026: `scripts/Build-Plugin.ps1 -Edition Enhanced` concluiu com sucesso, zero erros e um aviso não bloqueante de acesso ao cache ProjectData do VS Code fora do workspace. Removi também os PNGs antigos de apps/dock das pastas de saída e confirmei que o pacote Enhanced contém somente os assets atuais. `git diff --check` passou; conferir o fade e a HUD dentro do GTA continua pendente.
- 15/12/2026: captura ingame mostrou o único atalho Maze Bank centralizado. O sprite e seu hitbox foram movidos para a primeira coluna à esquerda, e o preview usa a mesma margem; o build Enhanced passou sem erros (com o mesmo aviso não bloqueante do cache ProjectData do VS Code). Confirmar a posição no GTA continua pendente.
- 15/12/2026: o usuário confirmou que todos os itens do checklist ingame passaram, incluindo escala/hit testing, navegação e retorno vanilla, pose/prop em pé e nos assentos, saldo/extrato/migração e limpeza em interrupções. As ações financeiras e o cartão decorativo permanecem sem alvo de clique; as quatro abas inferiores são navegáveis.
- Fechamento: `scripts/Validate-Startup.ps1` passou com 178 verificações, incluindo fixtures de migração v1, ledger/idempotência/falha controlada, app de fixture, navegação e hit testing em três escalas. `scripts/Build-Plugin.ps1 -Edition Enhanced` passou com zero avisos/erros; o pacote contém somente os assets ativos do Maze Bank e do telefone, sem dock/apps removidos ou OIV. `git diff --check` passou.
