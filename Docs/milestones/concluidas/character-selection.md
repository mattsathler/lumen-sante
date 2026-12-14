# Milestone 2 — Character Selection

**Status:** concluída por aceite explícito do usuário em 13/12/2026, após a remoção final das setas decorativas à direita das ações. **Definida pelo usuário:** 12/12/2026. **Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced, sem RAGE Plugin Hook. **Base proibida:** não usar o repositório antigo `lspdfr-lumensante` como base de implementação ou modelo de dados desta milestone.

## Encerramento

O usuário encerrou a milestone com “Assim, fechamos essa milestone”, após pedir a retirada dos chevrons decorativos nas linhas de ação. Eles foram removidos de todos os menus que compartilham o layout; as setas funcionais dos seletores e do rodapé continuam indicando controles válidos.

Este é o aceite global da entrega, não um registro de execução individual de cada roteiro histórico abaixo. Checklists e observações anteriores permanecem como evidência cronológica, sem transformar itens não relatados em testes executados. O nome de Michael no pause vanilla continua como limitação conhecida, registrada em [pontos em aberto](../../roadmap/pontos-em-aberto.md); não é apresentado como resolvido pelo encerramento.

- [x] Remover chevrons decorativos à direita das ações em todo o layout compartilhado, conforme captura enviada pelo usuário.
- [x] Build Release final aprovado e 123 verificações de regressão aprovadas. O build registrou um aviso ambiental do ProjectData/VS Code ao tentar escrever fora do workspace, sem erro de compilação.
- [x] Arquivar em `Docs/milestones/concluidas` e atualizar os índices e links da documentação após o aceite de 13/12/2026.

## Objetivo

Entregar o ciclo completo de identidade dos médicos jogáveis: criar, selecionar, editar, excluir, personalizar, salvar e restaurar seus dados. Cada médico terá carteira própria e uma HUD de saldo ao lado do minimapa. O conteúdo do modo história associado a Michael deve ser ocultado seletivamente durante o uso do médico. O telefone vanilla ficará inativo até existir uma interface própria.

A [decisão atual](../../decisoes/carteira-e-interfaces-proprias.md) estabelece $1.000 iniciais por médico, persistência separada por ID e uma HUD própria. Compras e suas interfaces ficam para uma milestone posterior, conforme delimitação do usuário. O teste no navegador mostrou que a conta de Michael, embora visível, não serve às compras da médica freemode. O nome no pause continua como Michael; a solução de interface própria permanece em investigação.

## Dependências e relação com Plugin Start

- A [Milestone 1 — Plugin Start](../concluidas/plugin-start.md) fornece o fluxo inicial e transfere para esta milestone o destino de criação/seleção de médico.
- Esta milestone é dona da implementação completa de perfis, personalização e persistência. Plugin Start deve consumir seus serviços e identificadores, sem manter um cadastro paralelo.
- Por revisão de escopo do usuário, esta milestone também entrega a restauração efetiva do último médico e a abertura do criador próprio em mugshot. A ausência dessas funções não bloqueia o encerramento de Plugin Start após seus próprios testes ingame.
- A foto do médico já foi observada no pause. O nome ainda aparece como Michael e precisa de uma solução própria ou integração validada no Enhanced.

## Escopo funcional

### Seleção e perfis

- Permitir criar, listar, selecionar, editar e excluir vários médicos em janelas e HUDs próprios do Lumen Santé.
- Persistir por personagem um identificador estável, nome exibido, identidade/aparência, carteira e última posição/orientação, além dos metadados necessários à restauração.
- Isolar dados entre médicos. Trocar de personagem troca identidade, carteira, aparência e posição.
- Excluir um perfil exige confirmação e não pode deixar o jogo apontando para um registro inexistente; o comportamento sem perfis retorna ao fluxo de criação.
- Editar aparência e nome de um perfil existente e restaurá-lo após reiniciar o jogo.

### Personagem reconhecido pelo GTA

- O personagem usa aparência freemode e interfaces próprias de identidade e saldo, sem apresentar dinheiro ou missões de Michael como seus.
- O telefone vanilla fica inativo enquanto o médico está ativo. Uma interface própria de telefone e contatos será definida e implementada em etapa posterior; não representar o telefone vanilla como funcional para o médico.
- Usar o criador próprio na sala mugshot, conforme [decisão vigente](../../decisoes/criador-proprio.md). Modelos freemode e natives de aparência, com menus e persistência controlados pelo plugin.

### Carteira do médico

- Iniciar cada carteira com $1.000, isolar por ID e persistir créditos/débitos de modo durável.
- Exibir o saldo do médico em uma HUD pequena ao lado do minimapa e ocultar o ticker de dinheiro nativo durante o uso do médico.
- Preparar operações duráveis de crédito e débito para uso por compras de uma milestone posterior, sem integrar interfaces de compra agora.

## Fora do escopo

Carreira, especializações, passivas, plantão, pacientes, exames, salário, residência, carro, compras e telefone próprio. Esses dados devem poder ser associados ao identificador estável do médico em milestones futuras, sem antecipar sua implementação aqui.

## Checklist de implementação (Codex)

- [x] Inspecionar o contrato de dados e a API efetivamente disponível na versão configurada de ScriptHookVDotNet Enhanced; não consultar nem reutilizar código/modelos do repositório antigo. API 3.9.0 e contrato `ICharacterProvider` conferidos; arquitetura financeira ainda não escolhida.
- [ ] Implementar a interface de identidade do médico e o isolamento dos elementos de Michael, com diagnósticos de ativação e restauração.
- [x] Registrar que a compra relatada no navegador falha com a conta de Michael apesar do saldo exibido.
- [x] Documentar a decisão atual de carteira e interfaces próprias, preservando o resultado da tentativa anterior.
- [x] Implementar perfil versão 1 com ID estável, nome, aparência e ponto seguro; seleção e posições são isoladas por ID na sessão.
- [ ] Completar a interface própria de identidade sem exibir Michael como médico.
- [x] Implementar persistência com gravação durável, backup, validação e proteção de versões futuras. Não existe formato anterior de perfis a migrar.
- [x] Implementar interface F6 para criar, listar, selecionar, editar e excluir médicos, com confirmação de exclusão.
- [x] Implementar criador próprio mugshot: ascendência, misturas, 20 traços, cabelo, olhos, sobreposições, roupas/texturas e acessórios; salvar ou descartar rascunho. Aparência e controles aguardam validação ingame.
- [x] Implementar `ICharacterProvider` e registrar `CharacterServices.Provider` antes da entrada, fornecendo validação de IDs, restauração de médico, destino seguro e controle do ciclo de criação.
- [x] Implementar restauração da aparência e posição/orientação individual integrada ao zoom in de Plugin Start. Resultado visual pendente no GTA.
- [x] Integrar a rota sem perfis ao criador mugshot após a subida e tela escura; confirmação segue para a entrada do médico e cancelamento/falha devolve o controle.
- [ ] Implementar aplicação/restauração de aparência, nome e seleção do personagem ativo sem afetar os protagonistas do modo história.
- [x] Bloquear o controle de abertura do telefone vanilla somente enquanto o médico está ativo; o resultado visual e abertura por scripts aguardam teste ingame.
- [x] Persistir carteiras independentes por ID, com $1.000 iniciais e operações duráveis de crédito/débito.
- [x] Implementar HUD de saldo junto ao minimapa e ocultação do ticker nativo enquanto há médico ativo; posicionamento aguarda teste ingame.
- [x] Implementar ocultação de todos os blips externos enquanto um médico está ativo, com restauração dos modos de exibição ao sair ou descarregar. Resultado no Enhanced aguarda teste.
- [x] Criar registro de propriedade dos blips do Lumen Santé para preservá-los durante a ocultação global.
- [x] Implementar fluxo para zero perfis, cancelamento, perfil corrompido, exclusão, arquivo ausente e falha de gravação.
- [x] Conectar Plugin Start ao provider, com preparação assíncrona do modelo e seleção explícita por ID.
- [x] Atualizar instruções de build, instalação, dados persistidos, backup e recuperação.

## Checklist de validação do Codex

- [x] Build Release contra API Enhanced 3.9, zero avisos e erros.
- [x] Verificar IDs únicos e isolamento de perfis/rascunhos, sem base no projeto antigo.
- [x] Verificar leitura/gravação/versionamento, corrupção, backup, arrays incompletos, coordenadas ausentes e falhas de gravação.
- [x] Verificar remoção persistida da seleção/posição do perfil excluído, preservando outros perfis.
- [ ] Verificar o provider real contra o contrato de Plugin Start, incluindo confirmação com ID persistido, indisponibilidade, cancelamento e limpeza do editor.
- [x] Confirmar por inspeção que não há RPH/RAGENativeUI nem escrita em saldo, contatos ou saves dos protagonistas.
- [ ] Registrar com fonte/API e resultado da prova quais campos nativos dirigem nome de pausa e abertura do telefone.
- [x] Confirmar por teste do Codex que crédito e débito são duráveis, limitados e isolados por ID.
- [ ] Verificar por inspeção e diagnóstico quais marcadores são criados pelos scripts do enredo e do veículo pessoal, com comparação antes/depois e sem remoção permanente de blips.
- [x] Registrar roteiro específico de validação do criador no Enhanced em [criador próprio](../../arquitetura/criador-proprio.md).

## Checklist de validação no jogo (usuário)

- [ ] Criar dois médicos com nomes e aparências distintos; confirmar que ambos aparecem na lista do plugin e começam com $1.000 cada.
- [ ] Selecionar cada médico e confirmar que o jogo mostra o personagem e nome correspondentes no mundo e no menu de pausa.
- [ ] Confirmar que o telefone vanilla não abre enquanto um médico estiver ativo e volta a funcionar com o protagonista.
- [ ] Confirmar saldo próprio na HUD ao lado do minimapa e ausência do ticker de dinheiro nativo durante o uso do médico.
- [ ] Com médico ativo, confirmar que missões e carro pessoal do Michael não aparecem no mapa; ao voltar ao protagonista, confirmar que seus marcadores retornam.
- [ ] Com médico ativo e marcadores de Michael visíveis, executar Ctrl+F9 e registrar captura do mapa para identificar exatamente os ícones que serão ocultados; repetir com Michael para comparação.
- [ ] Trocar entre dois médicos e confirmar nome, aparência e saldos isolados; repetir após reiniciar o GTA.
- [ ] Editar e salvar nome/aparência; reiniciar e confirmar que a edição persiste no médico correto.
- [ ] Excluir um perfil após confirmação; confirmar que ele deixa de ser selecionável e que a exclusão não altera os outros perfis nem os saves dos protagonistas.
- [ ] Cancelar a criação e confirmar que nenhum médico incompleto é persistido.
- [ ] Inicialização: com médico salvo, iniciar o jogo e confirmar subida, restauração do médico na última posição/orientação, zoom in e controle normal.
- [ ] Carga ingame: carregar/recarregar o plugin e confirmar a mesma sequência com o último médico, uma única vez.
- [ ] Com dois médicos em posições diferentes, reiniciar após selecionar cada um e confirmar a posição e aparência correspondentes.
- [ ] Sem perfis, confirmar subida, tela escura e abertura do criador próprio em mugshot; concluir e reiniciar para validar o novo perfil.
- [ ] Cancelar a criação ou testar um destino salvo inválido/inacessível pelos meios preparados pelo Codex; confirmar recuperação segura e ausência de perfil parcial ou fade preso.
- [ ] Testar a HUD e o bloqueio do telefone com outros mods relevantes carregados, se fizerem parte da instalação normal, e relatar conflitos observáveis.

## Critérios de aceite

- Vários médicos podem ser criados, selecionados, editados, excluídos e restaurados, cada qual com identidade e dados isolados.
- A interface de identidade do médico não apresenta nome, missões ou veículo pessoal de Michael como pertencentes a ele.
- O telefone vanilla fica inativo enquanto o médico está ativo; a implementação do telefone próprio permanece em etapa posterior.
- Carteiras independentes persistem por médico, a HUD exibe o saldo ativo e operações de crédito e débito estão disponíveis para uma milestone posterior.
- Criação, cancelamento, exclusão, falhas de persistência e troca de personagem deixam o jogo em estado recuperável.
- Plugin Start e o provider real completam os dois fluxos integrados: retorno ao último médico na posição salva e criação própria em mugshot quando não há médico.
- O usuário confirma no Enhanced os comportamentos de criação/seleção, HUD, telefone inativo e mapa listados acima.

## Evidência técnica inicial e limites

O uso de `Game.Player.Money` em freemode e os pontos nativos de compra não devem ser presumidos como equivalentes. Um projeto público, [FreemodeIdentity](https://github.com/KernelPryanic/FreemodeIdentity), descreve uma camada de identidade que faz sistemas do Story Mode reconhecerem um ped freemode e permite que leituras/escritas convencionais de dinheiro atinjam uma carteira. Isso é uma pista para investigação independente, não uma dependência aprovada nem evidência de compatibilidade com Enhanced, telefone, todos os serviços ou outras versões.

Para telefone/contatos, [iFruitJailbreak](https://github.com/sruckstar/iFruitJailbreak) descreve alterações em dados internos e Scaleform para injetar contatos. É evidência de que personalização pode exigir mais que a API de alto nível; não prova estabilidade na build alvo. Todo endereço de memória, global, script nativo e transação precisa de validação específica para a versão Enhanced suportada.

## Registro de execução

- Teste Ctrl+F8 pelo usuário em 13/12/2026: frontend abriu sem botões; log confirmou o hash e fechamento pelo limite de 15 segundos. Criador completo segue não validado, sem marcar como concluído o item de criação.
- Documentação oficial do LSPDFR consultada por solicitação do usuário. Referência funcional confirmada e análise registrada no estudo de viabilidade; não foi encontrada nessas páginas uma instrução de abertura autônoma do criador completo por SHVDN.

- Iniciada em 13/12/2026 após o aceite de Plugin Start. A exigência inicial do criador original foi posteriormente substituída pela autorização explícita do criador próprio.
- Maintransition do Enhanced inspecionado diretamente; a abertura do frontend e a lógica de criação são etapas distintas. Teste Ctrl+F8 preparado para observar a tela original, sem considerar a criação concluída.
- Investigação e instruções do diagnóstico de leitura: [viabilidade técnica](../../arquitetura/character-selection-viabilidade.md).
- Build atual: provider e criador próprios implementados, com menu F6 e diagnóstico Ctrl+F9; o teste Ctrl+F8 foi retirado.
- Validações de startup: 63 verificações de regressão, perfis e preparação assíncrona; não equivalem à validação de personagens, finanças ou telefone.
- Testes no jogo pelo usuário: pendentes.

- Criador próprio implementado em 13/12/2026: [arquitetura e roteiro ingame](../../arquitetura/criador-proprio.md). Nome no pause, finanças e telefone continuam pendentes; a milestone não está concluída.
- Primeiro teste do criador próprio falhou por timeout do interior às 04:37:30 UTC. Corrigidos busca tipada no ponto de carregamento, streaming remoto e restauração das flags do interior; cancelamento durante a espera e diagnóstico acrescentados. Validação local: 76 verificações aprovadas, Release sem avisos/erros. Repetição ingame pendente; detalhes no documento do criador.
- Segundo teste: interior carregou, mas a prévia apareceu elevada/de costas; troca de modelo e fechamento lançaram `InvalidCastException` no ponteiro de exclusão. Corrigidos piso/câmera e exclusão via entidade da API v3. 76 verificações locais aprovadas; reteste ingame pendente.
- Retificação do usuário: a prévia não estava de costas; o modelo estava alto demais. A troca para feminino voltou a funcionar. A câmera continuou incorreta no reload e no F6; ajustada novamente ao lado da sala que já mostrou o ped, com altura fixa. Novo reteste da câmera pendente.
- Após novo relato, adicionadas limpeza de prévias freemode antigas no reload e liberação explícita de movimento após chegada válida. Build Release e 76 verificações locais aprovadas; confirmação ingame pendente.
- Usuário confirmou que limpeza no reload e movimento após a chegada funcionaram. Iniciado saldo isolado por médico: campo persistido, créditos/débitos validados e diagnóstico Ctrl+F9 comparando saldo do perfil com valores nativos de leitura. 78 verificações locais aprovadas. Nome no pause e compras nativas ainda sem validação; [análise e prova seguinte](../../arquitetura/identidade-pause-e-dinheiro.md).
- Diagnóstico e observação ingame: retrato do pause acompanha o ped; nome/saldo continuam de Michael. Adicionado protótipo de nome e `LUMEN $0` via `SET_HEADING_DETAILS` no cabeçalho, condicionado ao perfil ativo e pause aberto. Build e 78 verificações locais aprovadas; visual no Enhanced e débito de compras nativas ainda pendentes.

- Decisão posterior: dinheiro compartilhado com Michael; carteira por médico removida. O cabeçalho lê SP0_TOTAL_CASH somente para apresentação e tenta mostrar o nome do perfil. Validação ingame do nome e das compras ainda pendente.
- Revisão da decisão: formato experimental com campo `Cash` carrega e o remove na próxima gravação; 77 verificações passaram. Build Release contra Enhanced 3.9 sem avisos/erros. Falha eventual do Scaleform é registrada sem abortar o plugin. Teste do nome no pause e da compra com dinheiro de Michael segue pendente.
- Teste ingame da primeira tentativa de cabeçalho: o nome continuou Michael. A investigação encontrou que `Tick` não é despachado durante o pause vanilla no ScriptHookVDotNet. Acrescentada atualização por `KeyDown`/`KeyUp` e diagnóstico de aceitação da chamada em `characters.log`. Build Release e 77 verificações locais passaram; houve aviso ambiental do ProjectData do VS Code ao escrever fora do workspace. Resultado visual do novo caminho aguarda teste ingame, sem marcar o nome como concluído.
- Novo relato ingame: o nome continua Michael; navegador acusa fundos insuficientes mesmo com saldo exibido; missões e carro pessoal do Michael permanecem no mapa. O teste de compra reprova a hipótese de que somente exibir `SP0_TOTAL_CASH` oferece gasto nativo ao ped freemode. Investigação e limpeza seletiva do mapa foram adicionadas ao checklist; nenhum desses itens foi marcado como concluído.
- Mudança de direção aprovada pelo usuário: carteira própria com $1.000 iniciais por médico, HUD junto ao minimapa, interfaces próprias e telefone vanilla temporariamente inativo. A persistência da carteira foi implementada separadamente dos perfis; 84 verificações locais passaram. A HUD e o bloqueio de abertura do telefone foram compilados, mas aguardam teste no Enhanced. O diagnóstico Ctrl+F9 registra blips observáveis para selecionar os marcadores do enredo e veículo sem ocultação indiscriminada.


- Revisão aprovada pelo usuário: ocultar todos os blips externos, independentemente de protagonista, missão ou posição; preservar somente os registrados pelo Lumen Santé. Implementado SET_BLIP_DISPLAY(0) com restauração no unload, varredura de novos blips e limpeza de handles desaparecidos. Build Release passou; validação visual pendente.



- Ajustes pedidos: símbolos monetários do plugin padronizados para $; câmera recua com animação ao abrir edição de perfil existente; tons de overlays reaplicados depois de finalizar head blend para manter blush e maquiagem ao vivo. Build Release concluído sem erros. Teste visual no Enhanced aguarda confirmação do usuário.
Correção após captura do usuário: a entrada no editor agora aguarda o término de IS_PLAYER_SWITCH_IN_PROGRESS após STOP_PLAYER_SWITCH, mantém a tela escura até a prévia pronta e reafirma a câmera scripted durante o editor. Transição tem timeout e limpeza no unload. Build Release aprovado; resultado visual aguarda confirmação ingame.
Usuário confirmou a câmera corrigida. Sobrancelha e blush ainda não atualizam a cor imediatamente. Corrigido o caminho de atualização do editor: alterações comuns preservam o head blend existente; só ascendência e criação de ped reconstroem a mistura facial. O menu usa a paleta de cabelo para sobrancelhas e a de maquiagem para blush/batom, omitindo controles de cor sem suporte. Build Release passou sem erros; atualização visual das cores continua aguardando confirmação no Enhanced.

## Refatoração da HUD do criador — 13/12/2026

Escopo aprovado: manter seletores e navegação existentes no layout rótulo/valor da captura, usar somente `assets/logo.png` acima do cabeçalho, mostrar “Novo Médico”/“Editar Médico” sem repetir a marca, importar Material Icons e adotar vermelho da logo com fundo escuro e texto branco. Não altera câmera, aparência nem persistência.

### Implementação e verificação do Codex

- [x] Substituir o título textual da marca pela logo PNG com proporção preservada, em área própria acima do cabeçalho.
- [x] Distinguir criação e edição nos títulos, inclusive nas páginas de personalização.
- [x] Aplicar vermelho `#ED1C24`, fundo `#0F1014` e texto branco; preservar destaque da seleção e colunas de rótulo/valor.
- [x] Integrar cinco Material Icons PNG oficiais com licença e fonte em `assets/material-icons`; indicar navegação, ajuste, confirmação e retorno.
- [x] Redimensionar textos para a largura da coluna e manter rodapé ligado à altura da lista.
- [x] Copiar assets para a saída do build e documentar instalação junto da DLL, sem distribuir a API externa.
- [x] Usar o diretório fornecido pelo host ao provider para localizar assets, evitando depender de Assembly.Location em carregamento por shadow copy. Arquivos ausentes são registrados uma vez em characters.log, preservando controles textuais.
- [x] Executar `scripts/Build-Plugin.ps1 -DotNet 'C:\Program Files\dotnet\dotnet.exe'`: Release compilado, zero erros. Um aviso ambiental de ProjectData/VS Code por acesso fora do workspace.
- [x] Executar `scripts/Validate-Startup.ps1 -DotNet 'C:\Program Files\dotnet\dotnet.exe'`: 85 verificações aprovadas. Não verificam renderização no Enhanced.

### Validação visual no Enhanced (usuário)

Copiar a DLL Release e a pasta `LumenSante/assets` da saída para `scripts`, preservando os dados existentes; executar Reload().

- [ ] Abrir F6 e criar médico: confirmar logo sem distorção, cabeçalho “Novo Médico”, vermelho da logo e ícones visíveis.
- [ ] Editar perfil existente e entrar nas páginas faciais/roupas: confirmar cabeçalho “Editar Médico”, valores legíveis e setas nos campos ajustáveis.
- [ ] Percorrer uma lista longa até o final: confirmar seleção, contador, ausência de sobreposição de textos e rodapé legível; verificar também na resolução habitual do usuário.
- [ ] Alterar valores com setas, confirmar com Enter e voltar/cancelar com Esc; confirmar que os controles anteriores continuam funcionando.

A entrega visual aguarda observação no GTA V Enhanced. Não encerra os demais itens abertos de Character Selection.

### Correção após comparação visual do usuário

A primeira HUD foi reprovada pelo usuário: conservou a estrutura antiga com blocos grandes, ícones pretos em quadrados brancos e rodapé vertical, distante da referência detalhada. Essa captura confirma somente que a logo e o cabeçalho são desenhados; não constitui aceite visual.

- [x] Substituir os blocos anteriores por painel arredondado com borda discreta, gradiente escuro, seleção arredondada em vermelho e badge por linha.
- [x] Importar 15 ícones oficiais brancos da tag 3.0.1, preservando licença e origem, e remover as teclas brancas dos seletores.
- [x] Representar floats e cores por sliders com limites reais e valor em campo próprio; preservar seletores por setas em cápsulas para demais opções. Nenhum limite é copiado do exemplo ilustrativo.
- [x] Reduzir a logo, remover seu retângulo de fundo e reunir paginação, navegação, alteração, confirmação e retorno em uma faixa horizontal.
- [x] Separar o layout em `CharacterMenuLayout`, compartilhado pelo renderer do jogo e por `scripts/Preview-CharacterHud.ps1`. Prévia gerada e inspecionada em `artifacts/character-hud-preview.png`; usa fonte do Windows e não representa captura do GTA.
- [x] Build Release sem erros e 85 regressões aprovadas; persiste somente o aviso ambiental de ProjectData do VS Code.
- [ ] Usuário: reinstalar DLL e assets, executar Reload(), comparar painel de aparência com a referência e conferir legibilidade, cantos/bordas e ícones sem quadrados brancos.
- [ ] Usuário: verificar sliders nos valores mínimo/máximo, seletores em cápsulas, rodapé de uma linha e estabilidade de FPS com dez opções visíveis.

As formas arredondadas e os gradientes são desenhados por primitivas nativas; os ícones PNG são sprites. Não há alteração de arquivos da imagem de referência nem substituição da logo aprovada. Tipografia e composição finais continuam dependentes do renderizador do Enhanced; as verificações locais não validam desempenho nem aparência no jogo.

### Crash ao abrir F6 — diagnóstico e correção de texturas

Usuário relatou fechamento do jogo ao abrir F6. Leitura dos logs da instalação `E:\SteamLibrary\steamapps\common\Grand Theft Auto V Enhanced`: `ScriptHookV.log`, 11:47:26, registra `FATAL: directx texture ... material-icons\add.png creation failed`. O SHVDN não registrou exceção gerenciada nessa execução. O cabeçalho do PNG original confirma escala de cinza de 1 bit, também presente em `tune.png`. A falha fatal ocorreu ao criar a textura de `add`, não ao executar sua ação no menu.

- [x] Recodificar logo e 15 ícones para PNG RGBA8, sem alterar seu desenho ou transparência; todos os 16 cabeçalhos conferidos como bit depth 8/color type 6.
- [x] Acrescentar `HudTextureFiles`: decodificar e rasterizar em RGBA antes de chamar CustomSprite. Usar caminho de cache baseado no conteúdo, reconstruir cache parcial e rejeitar imagens inválidas em código gerenciado. Não confiar em catch para recuperar falha fatal do ScriptHookV.
- [x] Acrescentar seis regressões com o PNG exato que falhou: formato de saída, dimensões/transparência, caminho estável, reparo do cache, troca de conteúdo e rejeição de arquivo inválido. 91 verificações aprovadas em Validate-Startup com o SDK configurado.
- [ ] Usuário: iniciar o jogo com DLL/assets corrigidos, abrir F6, percorrer a lista e abrir a criação; confirmar ausência de fechamento e ícones visíveis. A correção não é considerada validada ingame antes desse retorno.

Os logs identificam precisamente a falha de criação da textura; os testes locais verificam a conversão, sem simular sucesso do DirectX no Enhanced.

### Sliders ausentes e ícones recortados — retorno visual seguinte

As capturas seguintes mostram o editor aberto e a direção visual aprovada, mas formas desaparecem nas linhas posteriores e no rodapé; ícones aparecem parcialmente. Ausência de crash nessa abertura não valida os demais componentes.

- [x] Substituir a subdivisão livre de formas por uma pré-contagem do layout e tesselação com limite de 320 DRAW_RECT por frame. Todas as formas recebem bandas completas; não se corta o desenho ao alcançar o orçamento. O limite interno também impede ultrapassagem futura sem enviar chamadas excedentes ao jogo.
- [x] Remover acumulação da borda clara sob preenchimento translúcido: o interior dos controles com borda agora é opaco, evitando círculos/campos esbranquiçados.
- [x] Preparar texturas RGBA8 em canvas integral com dimensões em potência de dois, preservando a proporção no tamanho de desenho. Cache `rgba-pot-v2` evita reutilizar a representação anterior. Esta alteração elimina dimensões NPOT do caminho; o recorte no Enhanced ainda precisa ser observado após a correção, sem afirmar que sua causa foi provada localmente.
- [x] Acrescentar regressão de ocupação completa do canvas não quadrado e testes de rasterização de todas as seleções em telas de 5, 9 e 10 sliders, cobrindo valores mínimo, intermediário e máximo, continuidade das bandas e orçamento. Piores contagens nessas três fixtures: 289, 307 e 252 retângulos; todos os controles são percorridos.
- [x] Validate-Startup: 95 verificações aprovadas. Build-Plugin: Release aprovado. Evidências locais em `artifacts/hud-validation.log` e `artifacts/hud-build.log` (ignorados pelo Git). A validação gerenciada não prova o resultado das natives no Enhanced.
- [ ] Usuário: atualizar a DLL e executar Reload(); selecionar “Tom de pele”, mover entre mínimo/meio/máximo e confirmar trilho, preenchimento e cursor presentes na linha selecionada.
- [ ] Usuário: percorrer as 9 opções do editor e uma página de 10 opções; confirmar badges, seleção e rodapé inteiros, sem desaparecimento das linhas finais.
- [ ] Usuário: verificar ícones completos de pessoa/rosto/setas e logo sem recortes após a criação do cache v2. Não é necessário apagar o cache antigo manualmente.

### Acabamento dos contornos, ações e retorno do editor

Usuário pediu cinco ajustes, sem sexto item: remover pontas nos contornos, diferenciar ícones destrutivos, badges arredondados semitransparentes, retorno de salvar/descartar somente com fade in e ícone compartilhado entre item/cor/textura.

- [x] Eliminar recortes em faixas nas superfícies grandes usando contorno retangular regular; manter o orçamento nativo. Os badges deixam de usar retângulos sobrepostos.
- [x] Compor cada badge em PNG RGBA8 de 256x256, com cantos suavizados, fundo de alfa 125–145 e borda discreta. Ícone e fundo são um único sprite; a transparência não depende de sobrepor um preenchimento opaco.
- [x] Usar âmbar `#FFB454` somente no ícone de excluir, confirmar exclusão e descartar, inclusive na seleção; manter fundo e texto consistentes. Cancelar uma confirmação não é marcado como ação destrutiva.
- [x] Centralizar associação de ícones por assunto, removendo prefixos de cor/textura/intensidade. Cabelo/cor/luzes usam tesoura; vestuário e calçado têm símbolos próprios. Importar três complementos oficiais com origem/licença documentadas e formato RGBA8 validado.
- [x] Salvar pelo F6 usa chegada direta com restauração, colisão, validação e persistência existentes; não reinicia subida/descida cinematográfica. Criação confirmada também pula a nova descida. Descartar encerra a cena com fade in de 500 ms, sem adicionar fade out.
- [x] Testes locais: 108 verificações aprovadas, incluindo retorno direto sem fade out, seleção/posição/controle preservados, transparência/cantos dos badges, cor destrutiva e associação dos ícones. Build Release aprovado. Prévia do layout regenerada/inspecionada; não constitui validação visual no Enhanced.
- [ ] Usuário: atualizar DLL e assets, abrir F6 e conferir contornos sem pontas e badges arredondados semitransparentes.
- [ ] Usuário: abrir confirmações de exclusão/descarte e conferir ícone âmbar, inclusive selecionado, sem alterar a cor dos botões de cancelar/continuar.
- [ ] Usuário: comparar cabelo/cor/luzes e peças de roupa/calçado com suas texturas; confirmar mesmo ícone em cada família.
Roteiro de retorno direto substituído pela revisão seguinte, que solicita descida animada do céu.

### Sliders, identidade visual e descida animada — revisão vigente

O usuário pediu logo maior, correção de seletores/rodapé, cursor circular, ausência de valor atual nos sliders, rótulos contextuais, ícone edit, variedade em todos os menus, cor de conclusão e retorno do céu ao personagem já alterado após salvar/descartar. Esta decisão substitui o retorno direto da revisão anterior.

- [x] Renderizar `logo.png` a 270x120 unidades de layout, recortando sua grande área transparente apenas em cache `logo-crop-v3`. O PNG original permanece preservado.
- [x] Compor seletor inteiro (borda, setas, valor), botões do rodapé e slider inteiro (trilho, preenchimento e cursor circular) como PNGs RGBA8 suavizados. Não dependem mais de sobrepor faixas de retângulos; valores de sliders são quantizados em 257 posições visuais reutilizáveis em cache.
- [x] Remover todos os campos de valor atual dos sliders. Intensidade/cor não exibem limites numéricos genéricos; ascendência mostra Pai à esquerda e Mãe à direita, seguindo a ordem real dos IDs passada ao head blend. Largura do nariz/maxilar, abertura dos olhos e espessura do pescoço têm rótulos descritivos; demais traços não recebem extremos sem semântica segura.
- [x] Conferir índices de traços pela [referência da native](https://github.com/citizenfx/natives/blob/master/PED/SetPedFaceFeature.md), sem tratar a documentação como validação do Enhanced. O índice 18 corresponde à covinha do queixo; corrigido seu rótulo anterior de largura. Abertura dos olhos usa Aberto/Fechado, nessa ordem.
- [x] Importar 23 ícones adicionais, total de 41, com fonte/licença documentadas e RGBA8 conferido. Editar usa edit; acessórios, aparência, navegação, gerenciamento e roupas recebem símbolos variados. Item/cor/textura/intensidade preservam o mesmo ícone por assunto.
- [x] Usar destaque verde-água para ações de conclusão (salvar/jogar), mantendo âmbar nos ícones destrutivos.
- [x] Implementar retorno do céu ao salvar e descartar, incluindo descarte sem perfil ativo: preparar câmera alta, restaurar aparência/posição, aguardar colisão, descer em 3 segundos e liberar recursos/controle. Sem médico, não criar/persistir perfil. Sem nova subida ou fade out.
- [x] Cobrir preparação assíncrona, restauração antes da descida, descarte com protagonista, limpeza em reload, cursores no início/meio/fim, cantos dos seletores, recorte da logo, textos de sliders e cor de conclusão. `Validate-Startup`: 123 verificações aprovadas. `Build-Plugin`: Release aprovado. Geradas e inspecionadas prévias Appearance, Heritage, Profile e Accessories pelo mesmo gerador dos controles do jogo.
- [ ] Usuário: atualizar DLL e assets; conferir logo maior, ícones edit/acessórios variados, seletores e botões sem pontas.
- [ ] Usuário: abrir ascendência e percorrer todos os sliders; confirmar cursor circular também selecionado, ausência do valor atual e rótulos Pai/Mãe nos dois blends. Conferir visualmente o sentido dos traços descritivos no Enhanced.
- [ ] Usuário: selecionar Salvar/Jogar e conferir destaque verde-água; excluir/descartar continua com ícone âmbar.
- [ ] Usuário: salvar uma edição e descartar outra; observar início no céu e descida até a aparência salva/restaurada, sem movimento preso nem câmera residual. Repetir descartando criação sem médico ativo e executar Reload durante a preparação/descida para verificar limpeza.

Todas as verificações locais de animação usam backend simulado; não validam natives, streaming ou enquadramento no Enhanced. As prévias verificam os componentes PNG e medidas, não são capturas do jogo.

### Correção pós-aceite — congelamento ao descartar edição

- O usuário relatou congelamento ao descartar uma edição. O `startup.log` Legacy parou em `Editor return: sky camera prepared before restoring appearance.`, antes do estado `Streaming`; o fluxo tentava reaplicar por `SET_PLAYER_MODEL` o médico que já estava ativo, embora a prévia de edição seja um ped separado.
- O descarte agora marca que a aparência não precisa ser restaurada: se o médico ativo continua atual, o retorno mantém o ped e a posição de origem e executa apenas a descida cinematográfica. Salvar e trocar de médico continuam usando restauração completa.
- Builds Legacy e Enhanced passaram, DLLs idênticas SHA-256 `A0A8F5545F27E0682E68077855A9F09AD3A7BB4B3E6CC1449A0D6FA7D17793DA`. GTA Legacy está aberto e a DLL instalada continua no hash anterior `D4EE8935423A6A3ADD4EC34664109EDF452ED70AE90684283A985C9FF91C2F91`; não foi substituída. Repetir descarte ingame com a nova DLL ainda está pendente.
