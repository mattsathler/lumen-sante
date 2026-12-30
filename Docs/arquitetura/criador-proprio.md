# Criador próprio: implementação e validação

Decisão vigente: [criador próprio](../decisoes/criador-proprio.md). Integra [Character Selection](../milestones/concluidas/character-selection.md), encerrada por aceite do usuário em 13/12/2026. O roteiro abaixo é o registro histórico de validação, não uma declaração de execução individual de cada cenário.

`CharacterProfile` define aparência e ponto inicial por ID. `CharacterProfileStore` valida o documento inteiro antes de aceitar dados e só atualiza a coleção em memória após gravação durável. Leitura/edição recebem cópias. Versão 1 não tem predecessora para migrar; versões posteriores são protegidas.

`CharacterProvider` controla menus, rascunhos, seleção e o contrato de Plugin Start. `CharacterEditorScene` usa ped separado na sala mugshot, interior fixado, câmera e foco próprios. `NativeCharacterAppearance` concentra as natives de aparência. `CharacterMenu` desenha a HUD a cada frame; criação não depende do frontend Online. A preparação assíncrona do modelo tem prazo de 15 segundos, sem bloquear a thread do ScriptHook. Falhas do editor são registradas em `characters.log`.

## Seletores de aparência

Todos os seletores inteiros aceitam Enter para abrir o teclado numérico e informar diretamente o ID. O valor digitado é validado contra o intervalo do campo. Para cabelo, roupa, textura e acessórios, o campo também exige que o ID esteja entre as variações que as natives consideram válidas no modelo freemode ativo. As setas percorrem somente esse catálogo filtrado. Cabelo mantém o tratamento especial do catálogo `mpclothes`; acessórios permitem `-1` para nenhum. Um ID inválido é rejeitado sem mudar o rascunho.

O catálogo de componentes e props é consultado em tempo de execução para o modelo freemode carregado. Isso não transforma arquivos indisponíveis no Story Mode em opções: o plugin filtra as variações expostas pelo jogo e as combinações inválidas, sem depender dos menus Online.

Coordenadas de referência da prévia Online: `409.02, -1000.8, -98.859`, orientação 0, identificadas na inspeção do maintransition Enhanced referenciada no [estudo de viabilidade](character-selection-viabilidade.md). Na cena própria do Story Mode, a prévia usa Z `-100`: o primeiro teste mostrou o ped acima do piso, com a cabeça atravessando o teto no Z original. O ponto de chegada do novo médico é a posição válida do jogador antes da edição; não é a sala subterrânea. Perfis existentes usam a posição individual salva por Plugin Start.

Essas coordenadas posicionam a prévia. A busca do interior usa um ponto diferente: `399.9, -998.7, -100`, tipo `v_mugshot`, conforme `func_1374`/`func_1871` do [maintransition Enhanced inspecionado](https://github.com/acidlabsdev/gtav-enhanced-scripts/blob/main/scripts/maintransition.c). `NativeInteriorStreaming` usa essa busca tipada e uma cena de carregamento esférica de 60 metros. `StreamedInterior` habilita/desbloqueia o interior quando necessário, fixa sua memória e aguarda interior e cena prontos. Só encerra a cena que iniciou e restaura os estados anteriores ao sair. Não solicita um IPL inventado nem inicia sessão Online.

## Correção do primeiro teste do editor — 13/12/2026

O teste do usuário falhou. `characters.log`, às 04:37:30 UTC, registrou `TimeoutException: Interior mugshot indisponível`, em `CharacterEditorScene.Update`. `startup.log` registrou `Creation ended: Unavailable`; o log do SHVDN não mostrou abort da DLL nessa execução. Não houve evidência de corrupção dos perfis: o carregamento falhou antes da prévia.

A implementação anterior consultava o interior sem tipo na posição da prévia e aguardava prontidão sem iniciar uma cena de carregamento remoto. Foram corrigidos a busca, o preparo de streaming, a restauração dos estados disabled/capped e a propriedade dos recursos. Agora é possível cancelar durante a espera; o log registra interior encontrado, flags iniciais, início da cena e prontidão, ou inclui o estado no timeout.

Verificação local: `scripts/Validate-Startup.ps1 -DotNet 'C:\Program Files\dotnet\dotnet.exe'`, **76 verificações aprovadas**, Release sem avisos/erros. Os novos testes cobrem espera pela cena, interior bloqueado, cena de outro script, troca em andamento, recusa de carregamento e limpeza com falha/repetição. São testes da coordenação com backend simulado; a disponibilidade e renderização do interior Enhanced ainda exigem repetir o teste ingame com a DLL corrigida.

**Segundo teste, com imagens do usuário:** F6 mostrou a prévia, mas elevada e de costas; a abertura automática mostrou a câmera em área cinza. O log confirmou interior `94722` carregado e uma exceção `InvalidCastException` em `OutputArgument(int)` ao trocar modelo ou fechar. A exclusão da prévia agora usa `Entity.FromHandle(...).Delete()` da API v3; o ped foi baixado até o piso da sala e a câmera foi movida para o lado frontal. O resultado visual dessas correções ainda aguarda teste ingame.

**Correção do usuário após novo teste:** o personagem nunca esteve de costas; a cabeça ultrapassava o teto pela altura da prévia. O modelo feminino voltou a funcionar após a correção da exclusão. A câmera ainda falhava tanto no reload quanto pelo F6. A tentativa de movê-la para o outro lado colocou-a fora da geometria visível da sala. A câmera retorna ao lado observado como válido, com altura fixa em relação ao piso da prévia; a posição do osso não é usada durante o carregamento. O resultado dessa alteração de câmera ainda requer observação no jogo.

**Novo relato:** após `Reload()`, personagens de prévia antigos permaneciam, e o médico chegava ao mapa sem conseguir se mover. O código da chegada restaurava o estado de congelamento que o ped recém-criado poderia já trazer do switch. Ao concluir uma seleção válida, agora libera explicitamente o congelamento do ped ativo e reativa o controle do jogador. No carregamento do plugin e antes de abrir o editor, remove pedestres freemode congelados exatamente no ponto da prévia mugshot, incluindo as alturas usadas pelas versões anteriores; o ped do jogador é excluído da busca. O número removido vai para `characters.log`. A limpeza não altera os registros `characters.json`. Ambos os comportamentos aguardam confirmação ingame.

## Validação ingame desta entrega

Instale a DLL Release na pasta `scripts` e execute `Reload()` no console do SHVDN. Não é preciso apagar perfis ou editar JSON para testar.

- [ ] Sem médico salvo: observar subida, fade e abertura do editor com ped visível na sala mugshot.
- [ ] Alterar nome, modelo masculino/feminino, pais, misturas, traços, cabelo, olhos, sobreposições, roupas/texturas e acessórios. Observar cada alteração e a aproximação da câmera nas páginas faciais.
- [ ] Salvar e confirmar chegada ao mundo com aparência escolhida, zoom in e controle normal.
- [ ] F6: criar outro médico e trocar entre ambos; verificar nomes na lista, aparência e posições próprias.
- [ ] F6: editar um perfil existente, salvar e executar Reload(); verificar restauração do perfil e de sua aparência/posição.
- [ ] Cancelar uma criação e descartar uma edição; verificar que a aparência salva não muda e o controle retorna.
- [ ] Confirmar e cancelar exclusão. Excluir o ativo e verificar que ele desaparece da lista; ao recarregar, selecionar outro perfil ou criar quando a lista estiver vazia.
- [ ] Executar Reload() durante a edição e verificar liberação da câmera, da prévia, do foco e do jogador.
- [ ] Com um médico ativo, Ctrl+Shift+F9 gerar diagnóstico para a próxima prova de identidade/finanças. Essa leitura não modifica dinheiro nem contatos.

Não se infere desses testes suporte a nome no pause, compras nativas ou contatos. Esses itens permanecem abertos na milestone.

## Retorno animado após edição/criação

A direção vigente substitui o retorno direto com fade in: salvar ou descartar prepara uma câmera scripted a 650 unidades acima do ponto de retorno. O provider restaura o médico salvo antes de iniciar a descida; descarte usa o médico ativo anterior ou, sem médico ativo, preserva o protagonista sem criar um perfil. A coordenação aguarda modelo/colisão, interpola por 3 segundos até uma câmera atrás do personagem e só então libera câmera, foco e controle. Não inicia uma nova subida cinematográfica nem acrescenta fade out.

`IEditorReturnWorld` mantém a coordenação testável sem GTA. `NativeStartupWorld` possui e libera as duas câmeras de retorno, inclusive em falha/unload; HUD e controles ficam ocultos/inativos apenas durante esse retorno. A animação real, seu enquadramento e o handoff para a câmera do jogador exigem teste no Enhanced. As regressões verificam somente ordem, seleção, cancelamento e limpeza com backend simulado.
