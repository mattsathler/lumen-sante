# Milestone 1 — Plugin Start

**Status:** planejada. **Definida pelo usuário:** 12/12/2026. **Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced, sem RAGE Plugin Hook.

## Objetivo

Fazer a entrada do Lumen Santé reconhecer o último médico jogado e apresentar uma transição de câmera no estilo vanilla do GTA V. Quando não existir médico criado, a abertura conduz à criação de personagem em uma tela de mugshot no estilo do criador do GTA Online.

## Fluxo A — médico existente

1. O plugin é carregado na inicialização do jogo **ou** durante uma sessão já aberta.
2. Aguarda o mundo, o jogador e a câmera estarem prontos, sem iniciar duas vezes para a mesma carga.
3. Lê o identificador do último médico jogado e sua última posição registrada, incluindo orientação.
4. A câmera faz o zoom out vanilla sobre a cidade.
5. O médico e o cenário de destino são carregados na última posição válida; o jogo faz zoom in até devolver o controle ao jogador.
6. A posição usada corresponde ao médico selecionado, sem misturar dados entre perfis.

## Fluxo B — nenhum médico criado

1. A abertura começa com o mesmo zoom out.
2. A imagem passa para uma tela escura, sem revelar o personagem padrão do modo história como se fosse um médico existente.
3. O plugin inicia a criação de médico em uma apresentação de mugshot, usando o sistema de criação de personagem do GTA Online **se sua reutilização no modo história do Enhanced for comprovada**.
4. O novo médico só é persistido após confirmação; cancelar ou falhar não produz perfil incompleto.
5. A conclusão da criação seleciona o novo médico e entrega o controle em uma posição inicial segura a definir.

O requisito visual é a experiência de criação na tela de mugshot. Se o criador original do GTA Online não puder ser chamado de modo estável no modo história, a solução precisa reproduzir a experiência com recursos do plugin; qualquer diferença de função ou aparência deve ser discutida antes de fechar a milestone.

## Dados mínimos

- Perfil com ID estável, identidade e aparência.
- ID do último médico jogado, gravado apenas quando uma seleção é concluída.
- Última posição e orientação por médico, com indicação de validade.
- Gravação recuperável para evitar perfil ou posição parcialmente escritos.

Persistência de residência, carro, carreira e agenda pertence às suas respectivas decisões de produto. Esta milestone não precisa implementar esses sistemas, mas não deve impedir sua vinculação futura ao ID do médico.

## Regras de segurança da transição

- Não interromper uma cutscene, tela de carregamento, troca de personagem, morte ou missão em andamento. Para carregamento ingame, aguardar um estado seguro; a política final de adiamento deve ser validada no jogo.
- Se o último ID não existir ou a posição for inválida/inacessível, usar um destino seguro registrado para o perfil e informar a recuperação. A coordenada desse destino ainda precisa ser escolhida e validada no Enhanced.
- Transições têm prazo máximo e limpeza garantida de câmera, fade, controles e entidades temporárias. Uma falha devolve o controle ao jogador em vez de mantê-lo em tela escura.
- O plugin não deve iniciar a transição novamente por um simples tick ou recarregamento de dados.

## Checklist de implementação (Codex)

- [ ] Inspecionar a API v3 disponível e implementar o ciclo de vida do plugin para carga inicial e carga ingame sem duplicar a sequência.
- [ ] Implementar persistência versionada de perfis, último médico selecionado e última posição válida por médico, incluindo orientação.
- [ ] Implementar recuperação de dados ausentes, corrompidos, posição inválida e gravação interrompida sem perder todos os perfis.
- [ ] Implementar espera por estado seguro e pronto do jogo, com adiamento em cutscene, carregamento, morte, troca de personagem ou missão incompatível.
- [ ] Implementar transição de câmera de zoom out, deslocamento/carregamento do destino e zoom in; garantir prazo máximo e restauração de câmera, controles e fade em sucesso e falha.
- [ ] Implementar seleção e restauração do médico salvo no destino individual, sem misturar perfis.
- [ ] Implementar a rota sem perfis: fade para escuro e entrada na criação em apresentação mugshot.
- [ ] Implementar e persistir o novo perfil apenas após confirmação; cancelamento ou erro não deve deixar perfil parcial nem substituir o último perfil válido.
- [ ] Investigar reutilização do criador GTA Online no Story Mode Enhanced; se indisponível, preparar uma experiência própria de mugshot compatível com a decisão de produto e registrar as diferenças funcionais.
- [ ] Integrar a milestone ao projeto e ao build Release; configurar instalação/saída da DLL conforme o fluxo do repositório.
- [ ] Atualizar a documentação de instalação, persistência e recuperação para refletir o comportamento implementado.

## Checklist de validação do Codex

- [ ] O build Release compila contra a DLL ScriptHookVDotNet Enhanced configurada, sem erros; registrar avisos relevantes.
- [ ] Inspecionar que os dois pontos de entrada (startup e carga ingame) convergem para uma sequência única e idempotente.
- [ ] Inspecionar que a persistência associa posição, orientação, aparência e seleção ao ID estável correto e recupera falhas sem sobrescrever perfis válidos.
- [ ] Inspecionar todos os caminhos de término da transição e confirmar que câmera, fade, controles e recursos temporários são restaurados.
- [ ] Inspecionar o fluxo sem médicos para confirmar que só cria perfil após confirmação e trata cancelamento/falha.
- [ ] Confirmar que não há referências ao RAGE Plugin Hook/RAGENativeUI no caminho executável da milestone.
- [ ] Registrar limitações técnicas ou comportamento que só possa ser confirmado no jogo.

## Checklist de validação no jogo (usuário)

- [ ] Inicialização: com um médico salvo, iniciar o GTA Enhanced com o plugin carregado; confirmar zoom out, retorno à última posição desse médico, zoom in e controle restaurado.
- [ ] Carga ingame: carregar/recarregar o plugin em uma sessão segura; confirmar que a mesma sequência acontece uma vez, sem ficar preso em fade ou controles bloqueados.
- [ ] Perfis separados: criar/selecionar dois médicos com posições diferentes, reiniciar após cada seleção e confirmar que cada um retorna à sua própria posição.
- [ ] Sem perfis: remover ou usar um save de teste sem médicos; confirmar transição para tela escura e abertura do criador em mugshot.
- [ ] Criação: confirmar um novo médico, reiniciar e verificar que aparece como perfil válido e selecionado.
- [ ] Cancelamento: cancelar a criação e confirmar que nenhum perfil incompleto é salvo e que o jogador recupera controle.
- [ ] Falha recuperável: testar uma posição inválida ou inacessível e confirmar retorno seguro sem tela escura permanente.
- [ ] Interrupção: tentar carga ingame durante os estados de jogo cobertos pela milestone e confirmar adiamento ou recuperação segura, sem transição duplicada.

## Critérios de aceite

- Com dois médicos, reiniciar o jogo restaura o último selecionado na posição dele; selecionar o outro e reiniciar restaura o segundo, sem troca de posições.
- Carregar o plugin durante o jogo executa o mesmo fluxo uma vez, quando o estado do jogo permitir.
- Sem perfis, a transição chega à tela escura e abre a criação em mugshot. Criar e confirmar persiste um único perfil; reiniciar segue o fluxo de médico existente.
- Cancelamento, erro de gravação, posição inválida e timeout da câmera não deixam o jogador preso nem criam perfil parcial.
- O zoom out e o zoom in são observados no GTA V Enhanced, não apenas inferidos de chamadas de API.

Cada critério deve permanecer coberto pelos checklists acima. Só a validação no GTA V Enhanced depende do usuário; implementação e verificações de repositório/build pertencem ao Codex.

## Base antiga e validação técnica

O projeto antigo tem `Gameplay/NativeStartupIntro.cs`, que usa `START_PLAYER_SWITCH` com descida para uma residência já carregada; ele **não** implementa o fluxo completo de zoom out, viagem e zoom in desta milestone. `Interface/DoctorMenu.cs` e `Gameplay/DoctorProfiles.cs` oferecem referências para aparência e perfis, mas dependem de RPH/RAGENativeUI. Inspecionar e adaptar comportamento e dados; não copiar a integração diretamente.

A [documentação pública do ScriptHookVDotNet Enhanced](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced) confirma execução de scripts .NET no Legacy e Enhanced, mas não comprova acesso ao criador original do GTA Online no modo história. A [descrição do criador do GTA Online](https://thegta.wiki/wiki/character-creator/) confirma a apresentação em mugshot, não sua reutilização por mods. Fazer uma prova in-game antes de escolher a implementação final dessa tela.

## Fora desta milestone

Plantão, pacientes, exames, roupas, residência, carro, carreira e callouts. O protótipo atual de início do plantão permanece separado até a entrada de personagem estar funcional.
