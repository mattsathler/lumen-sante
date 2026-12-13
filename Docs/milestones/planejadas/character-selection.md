# Milestone 2 — Character Selection

**Status:** planejada. **Definida pelo usuário:** 12/12/2026. **Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced, sem RAGE Plugin Hook. **Base proibida:** não usar o repositório antigo `lspdfr-lumensante` como base de implementação ou modelo de dados desta milestone.

## Objetivo

Entregar o ciclo completo de identidade dos médicos jogáveis: criar, selecionar, editar, excluir, personalizar, salvar e restaurar seus dados. Cada médico deve ser interpretado pelo jogo como um personagem jogável, com identidade que aparece no menu de pausa, telefone funcional, contatos próprios e dinheiro utilizável em compras nativas do jogo.

O requisito financeiro principal é o uso do dinheiro do próprio personagem em compras do GTA, incluindo máquinas de refrigerante e outros pontos de compra compatíveis. Uma carteira apenas visual ou uma conta paralela que não seja reconhecida pelas compras nativas não atende ao objetivo.

## Dependências e relação com Plugin Start

- A [Milestone 1 — Plugin Start](../concluidas/plugin-start.md) fornece o fluxo inicial e transfere para esta milestone o destino de criação/seleção de médico.
- Esta milestone é dona da implementação completa de perfis, personalização e persistência. Plugin Start deve consumir seus serviços e identificadores, sem manter um cadastro paralelo.
- Por revisão de escopo do usuário, esta milestone também entrega a restauração efetiva do último médico e a abertura do criador original em mugshot. A ausência dessas funções não bloqueia o encerramento de Plugin Start após seus próprios testes ingame.
- A integração financeira é uma prova técnica prioritária. Não desenhar toda a arquitetura em torno de um método de dinheiro até confirmar que as compras nativas realmente consultam e debitam o saldo desse personagem no Enhanced.

## Escopo funcional

### Seleção e perfis

- Permitir criar, listar, selecionar, editar e excluir vários médicos em janelas e HUDs próprios do Lumen Santé.
- Persistir por personagem um identificador estável, nome exibido, identidade/aparência, dinheiro do personagem, telefone e contatos, além da última posição/orientação e metadados necessários à restauração.
- Isolar dados entre médicos. Trocar de personagem troca também a identidade em uso e não mistura saldo, contatos, aparência ou posição.
- Excluir um perfil exige confirmação e não pode deixar o jogo apontando para um registro inexistente; o comportamento sem perfis retorna ao fluxo de criação.
- Editar aparência e nome de um perfil existente e restaurá-lo após reiniciar o jogo.

### Personagem reconhecido pelo GTA

- O personagem deve ser tratado como protagonista jogável nos sistemas que compõem o escopo: aparência freemode, nome do personagem no menu de pausa, identidade no telefone e compras que consultam o dinheiro do jogador.
- O jogador pode usar livremente o telefone vanilla e guardar/usar contatos associados ao médico. O registro deve distinguir dados do personagem de dados globais do save.
- Avaliar o criador nativo do GTA Online em tela mugshot como a experiência de criação preferida, conforme Plugin Start. Se não puder ser reutilizado no modo história de forma estável, travar essa milestone.

### Sistema financeiro nativo

- Investigar como o Story Mode Enhanced determina a identidade do jogador, nome no pause/telefone e a conta consultada por cada categoria de compra.
- Fazer a prioridade técnica ser permitir que o médico compre com seu saldo em lojas e máquinas nativas do jogo, começando por máquina de refrigerante e cobrindo outras compras acessíveis no fluxo de testes.
- O saldo pertence ao perfil ativo e deve sobreviver a reload, troca de médico e reinício.
- Compras sem saldo suficiente devem seguir a resposta nativa do jogo; débitos não podem alterar o dinheiro de outro protagonista ou perfil.
- Se diferentes compras usarem caminhos financeiros incompatíveis, documentar a cobertura real e implementar uma integração consistente para as categorias acordadas. Não declarar suporte universal sem evidência.

## Fora do escopo

Carreira, especializações, passivas, plantão, pacientes, exames, salário, residência e carro. Esses dados devem poder ser associados ao identificador estável do médico em milestones futuras, sem antecipar sua implementação aqui.

## Checklist de implementação (Codex)

- [ ] Inspecionar o contrato de dados e a API efetivamente disponível na versão configurada de ScriptHookVDotNet Enhanced; não consultar nem reutilizar código/modelos do repositório antigo.
- [ ] Produzir uma prova técnica de identidade freemode no Enhanced que demonstre nome no pause, uso do telefone vanilla e acesso aos sistemas de compra selecionados.
- [ ] Medir experimentalmente quais compras nativas consultam e debitam o saldo do personagem freemode, incluindo máquina de refrigerante; registrar caminhos suportados e limitações.
- [ ] Escolher e documentar uma estratégia de identidade/dinheiro baseada nas provas; proteger explicitamente dinheiro e saves dos protagonistas vanilla.
- [ ] Implementar um modelo de perfil versionado com ID estável e campos de identidade, aparência, saldo, contatos e posição necessários ao escopo.
- [ ] Implementar persistência com gravação segura, recuperação de interrupção, validação de dados e migração de versões do próprio formato novo.
- [ ] Implementar interface do plugin para criar, listar, selecionar, editar e excluir médicos, com confirmação de exclusão.
- [ ] Comprovar e implementar a abertura do criador original do GTA Online em mugshot no Story Mode Enhanced; se não funcionar de forma estável, registrar o bloqueio desta milestone, sem substituir automaticamente por editor próprio.
- [ ] Implementar `ICharacterProvider` e registrar `CharacterServices.Provider` antes da entrada, fornecendo validação de IDs, restauração de médico, destino seguro e controle do ciclo de criação.
- [ ] Restaurar o último médico salvo na posição/orientação individual e integrar sua chegada com o zoom in de Plugin Start, sem misturar perfis.
- [ ] Integrar a rota sem perfis ao criador mugshot após a subida e tela escura de Plugin Start; confirmação segue para a entrada do novo médico e cancelamento/falha devolve o controle.
- [ ] Implementar aplicação/restauração de aparência, nome e seleção do personagem ativo sem afetar os protagonistas do modo história.
- [ ] Integrar o personagem ativo com o telefone vanilla e persistir/recuperar sua lista de contatos sem perder ou sobrescrever contatos de outros personagens.
- [ ] Integrar o saldo do personagem ativo às compras nativas comprovadas, incluindo máquina de refrigerante; manter saldo isolado por perfil ao trocar de médico.
- [ ] Implementar fluxo para zero perfis, cancelamento de criação, perfil corrompido, exclusão do perfil ativo, arquivo ausente e falha de gravação.
- [ ] Conectar Plugin Start ao serviço de seleção/criação e remover qualquer estado duplicado de personagem que entre em conflito.
- [ ] Atualizar instruções de build, instalação, dados persistidos, backup e recuperação.

## Checklist de validação do Codex

- [ ] Build Release concluído contra a API configurada, registrando avisos e dependências de runtime.
- [ ] Inspecionar o armazenamento para confirmar IDs únicos, isolamento entre perfis e ausência de referências a tipos do projeto antigo.
- [ ] Verificar leitura/gravação/versionamento e recuperação em arquivos inválidos ou truncados sem apagar perfis válidos.
- [ ] Verificar exclusão e seleção para que o perfil ativo sempre aponte para um médico existente ou para o fluxo vazio.
- [ ] Verificar o provider real contra o contrato de Plugin Start, incluindo confirmação com ID persistido, indisponibilidade, cancelamento e limpeza do editor.
- [ ] Confirmar por inspeção que o caminho executável não carrega RPH/RAGENativeUI nem faz escrita indiscriminada em saves de protagonistas.
- [ ] Registrar com fonte/API e resultado da prova quais campos nativos dirigem nome de pausa, telefone e saldo.
- [ ] Comparar os caminhos de compra identificados e listar expressamente quais foram integrados e quais permanecem sem suporte.
- [ ] Confirmar que toda operação de compra suportada atualiza o saldo do perfil correto e que a persistência é idempotente.
- [ ] Manter uma matriz de cobertura por categoria de compra; não inferir suporte a todas as lojas a partir da máquina de refrigerante.
- [ ] Registrar qualquer comportamento que dependa da execução no GTA V Enhanced para a validação final do usuário.

## Checklist de validação no jogo (usuário)

- [ ] Criar dois médicos com nomes, aparência, dinheiro e contatos distintos; confirmar que ambos aparecem na lista do plugin.
- [ ] Selecionar cada médico e confirmar que o jogo mostra o personagem e nome correspondentes no mundo e no menu de pausa.
- [ ] Usar o telefone vanilla com cada médico, salvar um contato distinto e confirmar que a lista correta retorna após trocar de perfil e reiniciar o jogo.
- [ ] Confirmar que o telefone continua utilizável para suas funções vanilla cobertas, sem o menu do plugin bloquear a navegação normal.
- [ ] Com saldo suficiente, comprar um item na máquina de refrigerante; confirmar item/efeito nativo e débito no médico ativo.
- [ ] Testar outras categorias de compra que o Codex declarar suportadas e confirmar débito nativo no perfil ativo.
- [ ] Testar uma compra sem saldo suficiente e confirmar que o jogo a recusa sem criar saldo negativo ou debitar outro perfil.
- [ ] Trocar entre dois médicos e confirmar isolamento de saldo, nome, aparência e contatos; repetir após reiniciar o GTA.
- [ ] Editar e salvar nome/aparência; reiniciar e confirmar que a edição persiste no médico correto.
- [ ] Excluir um perfil após confirmação; confirmar que ele deixa de ser selecionável e que a exclusão não altera os outros perfis nem os saves dos protagonistas.
- [ ] Cancelar a criação e confirmar que nenhum médico incompleto é persistido.
- [ ] Inicialização: com médico salvo, iniciar o jogo e confirmar subida, restauração do médico na última posição/orientação, zoom in e controle normal.
- [ ] Carga ingame: carregar/recarregar o plugin e confirmar a mesma sequência com o último médico, uma única vez.
- [ ] Com dois médicos em posições diferentes, reiniciar após selecionar cada um e confirmar a posição e aparência correspondentes.
- [ ] Sem perfis, confirmar subida, tela escura e abertura do criador original em mugshot; concluir e reiniciar para validar o novo perfil.
- [ ] Cancelar a criação ou testar um destino salvo inválido/inacessível pelos meios preparados pelo Codex; confirmar recuperação segura e ausência de perfil parcial ou fade preso.
- [ ] Testar as compras e o telefone com outros mods relevantes carregados, se fizerem parte da instalação normal, e relatar conflitos observáveis.

## Critérios de aceite

- Vários médicos podem ser criados, selecionados, editados, excluídos e restaurados, cada qual com identidade e dados isolados.
- O jogador é reconhecido como o médico selecionado nos sistemas nativos acordados, incluindo nome no menu de pausa e telefone vanilla.
- Contatos pertencem ao perfil correto e persistem entre sessões.
- O dinheiro efetivo do personagem paga compras nativas validadas, incluindo máquina de refrigerante; o saldo correto persiste e não contamina os protagonistas do modo história ou outros médicos.
- Criação, cancelamento, exclusão, falhas de persistência e troca de personagem deixam o jogo em estado recuperável.
- Plugin Start e o provider real completam os dois fluxos integrados: retorno ao último médico na posição salva e criação original em mugshot quando não há médico.
- O usuário confirma no Enhanced os comportamentos de criação/seleção, telefone, nome e compras listados acima.

## Evidência técnica inicial e limites

O uso de `Game.Player.Money` em freemode e os pontos nativos de compra não devem ser presumidos como equivalentes. Um projeto público, [FreemodeIdentity](https://github.com/KernelPryanic/FreemodeIdentity), descreve uma camada de identidade que faz sistemas do Story Mode reconhecerem um ped freemode e permite que leituras/escritas convencionais de dinheiro atinjam uma carteira. Isso é uma pista para investigação independente, não uma dependência aprovada nem evidência de compatibilidade com Enhanced, telefone, todos os serviços ou outras versões.

Para telefone/contatos, [iFruitJailbreak](https://github.com/sruckstar/iFruitJailbreak) descreve alterações em dados internos e Scaleform para injetar contatos. É evidência de que personalização pode exigir mais que a API de alto nível; não prova estabilidade na build alvo. Todo endereço de memória, global, script nativo e transação precisa de validação específica para a versão Enhanced suportada.

## Registro de execução

- Build: pendente.
- Validações do Codex: pendentes.
- Testes no jogo pelo usuário: pendentes.
