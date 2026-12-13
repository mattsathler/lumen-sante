# Milestone 2 — Character Selection

**Status:** em andamento desde 13/12/2026. **Definida pelo usuário:** 12/12/2026. **Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced, sem RAGE Plugin Hook. **Base proibida:** não usar o repositório antigo `lspdfr-lumensante` como base de implementação ou modelo de dados desta milestone.

## Objetivo

Entregar o ciclo completo de identidade dos médicos jogáveis: criar, selecionar, editar, excluir, personalizar, salvar e restaurar seus dados. Cada médico deve ser interpretado pelo jogo como um personagem jogável, com identidade que aparece no menu de pausa, telefone funcional, contatos próprios e dinheiro do Michael utilizável nas compras nativas disponíveis.

O dinheiro dos médicos será o dinheiro do Michael, conforme [decisão posterior](../../decisoes/dinheiro-do-michael.md). O plugin deve exibir o nome do médico no pause e deixar créditos, débitos e persistência do saldo ao GTA. Compras disponíveis ao ped freemode ainda exigem validação ingame.

## Dependências e relação com Plugin Start

- A [Milestone 1 — Plugin Start](../concluidas/plugin-start.md) fornece o fluxo inicial e transfere para esta milestone o destino de criação/seleção de médico.
- Esta milestone é dona da implementação completa de perfis, personalização e persistência. Plugin Start deve consumir seus serviços e identificadores, sem manter um cadastro paralelo.
- Por revisão de escopo do usuário, esta milestone também entrega a restauração efetiva do último médico e a abertura do criador próprio em mugshot. A ausência dessas funções não bloqueia o encerramento de Plugin Start após seus próprios testes ingame.
- A foto do médico já foi observada no pause. A prova técnica atual é o nome no cabeçalho e o comportamento das compras acessíveis com a conta do Michael.

## Escopo funcional

### Seleção e perfis

- Permitir criar, listar, selecionar, editar e excluir vários médicos em janelas e HUDs próprios do Lumen Santé.
- Persistir por personagem um identificador estável, nome exibido, identidade/aparência, telefone e contatos, além da última posição/orientação e metadados necessários à restauração.
- Isolar dados entre médicos. Trocar de personagem troca também a identidade em uso e não mistura contatos, aparência ou posição.
- Excluir um perfil exige confirmação e não pode deixar o jogo apontando para um registro inexistente; o comportamento sem perfis retorna ao fluxo de criação.
- Editar aparência e nome de um perfil existente e restaurá-lo após reiniciar o jogo.

### Personagem reconhecido pelo GTA

- O personagem deve ser tratado como protagonista jogável nos sistemas que compõem o escopo: aparência freemode, nome do personagem no menu de pausa, identidade no telefone e compras que usam o dinheiro do Michael.
- O jogador pode usar livremente o telefone vanilla e guardar/usar contatos associados ao médico. O registro deve distinguir dados do personagem de dados globais do save.
- Usar o criador próprio na sala mugshot, conforme [decisão vigente](../../decisoes/criador-proprio.md). Modelos freemode e natives de aparência, com menus e persistência controlados pelo plugin.

### Dinheiro do Michael\n\n- Compartilhar a conta de Michael entre os médicos; não persistir saldo por perfil.\n- Manter compras, débitos e créditos sob controle do GTA; validar no jogo quais compras estão disponíveis ao ped freemode.\n- Ler o saldo nativo para apresentação do cabeçalho, sem escrever nas stats de Michael.\n\n## Fora do escopo

Carreira, especializações, passivas, plantão, pacientes, exames, salário, residência e carro. Esses dados devem poder ser associados ao identificador estável do médico em milestones futuras, sem antecipar sua implementação aqui.

## Checklist de implementação (Codex)

- [x] Inspecionar o contrato de dados e a API efetivamente disponível na versão configurada de ScriptHookVDotNet Enhanced; não consultar nem reutilizar código/modelos do repositório antigo. API 3.9.0 e contrato `ICharacterProvider` conferidos; arquitetura financeira ainda não escolhida.
- [ ] Produzir uma prova técnica de identidade freemode no Enhanced que demonstre nome no pause, uso do telefone vanilla e acesso aos sistemas de compra selecionados.
- [ ] Validar ingame quais compras nativas funcionam com o ped freemode e a conta de Michael; registrar limitações.
- [x] Documentar a decisão de usar a conta de Michael e remover a carteira paralela do protótipo.
- [x] Implementar perfil versão 1 com ID estável, nome, aparência e ponto seguro; seleção e posições são isoladas por ID na sessão.
- [ ] Completar identidade no pause e dados de telefone/contatos após validação no Enhanced.
- [x] Implementar persistência com gravação durável, backup, validação e proteção de versões futuras. Não existe formato anterior de perfis a migrar.
- [x] Implementar interface F6 para criar, listar, selecionar, editar e excluir médicos, com confirmação de exclusão.
- [x] Implementar criador próprio mugshot: ascendência, misturas, 20 traços, cabelo, olhos, sobreposições, roupas/texturas e acessórios; salvar ou descartar rascunho. Aparência e controles aguardam validação ingame.
- [x] Implementar `ICharacterProvider` e registrar `CharacterServices.Provider` antes da entrada, fornecendo validação de IDs, restauração de médico, destino seguro e controle do ciclo de criação.
- [x] Implementar restauração da aparência e posição/orientação individual integrada ao zoom in de Plugin Start. Resultado visual pendente no GTA.
- [x] Integrar a rota sem perfis ao criador mugshot após a subida e tela escura; confirmação segue para a entrada do médico e cancelamento/falha devolve o controle.
- [ ] Implementar aplicação/restauração de aparência, nome e seleção do personagem ativo sem afetar os protagonistas do modo história.
- [ ] Integrar o personagem ativo com o telefone vanilla e persistir/recuperar sua lista de contatos sem perder ou sobrescrever contatos de outros personagens.
- [ ] Confirmar que as compras disponíveis com o médico usam o dinheiro de Michael, sem escrita financeira do plugin.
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
- [ ] Registrar com fonte/API e resultado da prova quais campos nativos dirigem nome de pausa, telefone e saldo.
- [ ] Comparar os caminhos de compra identificados e listar expressamente quais foram integrados e quais permanecem sem suporte.
- [ ] Confirmar que toda operação de compra suportada atualiza o saldo do perfil correto e que a persistência é idempotente.
- [ ] Manter uma matriz de cobertura por categoria de compra; não inferir suporte a todas as lojas a partir da máquina de refrigerante.
- [x] Registrar roteiro específico de validação do criador no Enhanced em [criador próprio](../../arquitetura/criador-proprio.md).

## Checklist de validação no jogo (usuário)

- [ ] Criar dois médicos com nomes, aparência, contatos distintos; confirmar que ambos aparecem na lista do plugin.
- [ ] Selecionar cada médico e confirmar que o jogo mostra o personagem e nome correspondentes no mundo e no menu de pausa.
- [ ] Usar o telefone vanilla com cada médico, salvar um contato distinto e confirmar que a lista correta retorna após trocar de perfil e reiniciar o jogo.
- [ ] Confirmar que o telefone continua utilizável para suas funções vanilla cobertas, sem o menu do plugin bloquear a navegação normal.
- [ ] Com saldo suficiente, comprar um item na máquina de refrigerante; confirmar item/efeito nativo e débito no médico ativo.
- [ ] Testar outras categorias de compra que o Codex declarar suportadas e confirmar débito nativo no perfil ativo.
- [ ] Testar uma compra sem saldo suficiente e confirmar que o jogo a recusa sem criar saldo negativo ou debitar outro perfil.
- [ ] Trocar entre dois médicos e confirmar nome, aparência e contatos; repetir após reiniciar o GTA.
- [ ] Editar e salvar nome/aparência; reiniciar e confirmar que a edição persiste no médico correto.
- [ ] Excluir um perfil após confirmação; confirmar que ele deixa de ser selecionável e que a exclusão não altera os outros perfis nem os saves dos protagonistas.
- [ ] Cancelar a criação e confirmar que nenhum médico incompleto é persistido.
- [ ] Inicialização: com médico salvo, iniciar o jogo e confirmar subida, restauração do médico na última posição/orientação, zoom in e controle normal.
- [ ] Carga ingame: carregar/recarregar o plugin e confirmar a mesma sequência com o último médico, uma única vez.
- [ ] Com dois médicos em posições diferentes, reiniciar após selecionar cada um e confirmar a posição e aparência correspondentes.
- [ ] Sem perfis, confirmar subida, tela escura e abertura do criador próprio em mugshot; concluir e reiniciar para validar o novo perfil.
- [ ] Cancelar a criação ou testar um destino salvo inválido/inacessível pelos meios preparados pelo Codex; confirmar recuperação segura e ausência de perfil parcial ou fade preso.
- [ ] Testar as compras e o telefone com outros mods relevantes carregados, se fizerem parte da instalação normal, e relatar conflitos observáveis.

## Critérios de aceite

- Vários médicos podem ser criados, selecionados, editados, excluídos e restaurados, cada qual com identidade e dados isolados.
- O jogador é reconhecido como o médico selecionado nos sistemas nativos acordados, incluindo nome no menu de pausa e telefone vanilla.
- Contatos pertencem ao perfil correto e persistem entre sessões.
- O saldo do Michael permanece sob controle do GTA para compras nativas disponíveis ao ped freemode.
- Criação, cancelamento, exclusão, falhas de persistência e troca de personagem deixam o jogo em estado recuperável.
- Plugin Start e o provider real completam os dois fluxos integrados: retorno ao último médico na posição salva e criação própria em mugshot quando não há médico.
- O usuário confirma no Enhanced os comportamentos de criação/seleção, telefone, nome e compras listados acima.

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
- Usuário confirmou que limpeza no reload e movimento após a chegada funcionaram. Iniciado saldo isolado por médico: campo persistido, créditos/débitos validados e diagnóstico Ctrl+F9 comparando saldo do perfil com valores nativos de leitura. 78 verificações locais aprovadas. Nome/foto no pause e compras nativas ainda sem integração; [análise e prova seguinte](../../arquitetura/identidade-pause-e-dinheiro.md).
- Diagnóstico e observação ingame: retrato do pause acompanha o ped; nome/saldo continuam de Michael. Adicionado protótipo de nome e `LUMEN $0` via `SET_HEADING_DETAILS` no cabeçalho, condicionado ao perfil ativo e pause aberto. Build e 78 verificações locais aprovadas; visual no Enhanced e débito de compras nativas ainda pendentes.

- Decisão posterior: dinheiro compartilhado com Michael; carteira por médico removida, protótipo LUMEN  retirado. O cabeçalho lê SP0_TOTAL_CASH somente para apresentação e tenta mostrar o nome do perfil. Validação ingame do nome e das compras ainda pendente.
