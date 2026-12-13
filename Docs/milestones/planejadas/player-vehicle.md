# Milestone 3 — player-vehicle

**Status:** planejada; implementação não iniciada. **Definida pelo usuário:** 13/12/2026. **Ordem:** depois de [Character Selection](../concluidas/character-selection.md), antes de [player-cellphone](player-cellphone.md). **Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8.

## Objetivo

Entregar o carro particular inicial de cada médico: um Blista gratuito, utilizável normalmente, com propriedade e estado persistidos e um blip permanente no mapa. Permitir sua recuperação gratuita após perda/destruição. Preparar a coleção de veículos para aquisição futura sem implementar compra ou concessionária.

Decisões de referência: [veículo e celular do jogador](../../decisoes/veiculo-e-celular-do-jogador.md), [bens por médico](../../decisoes/residencia-e-carro-por-medico.md) e [carteira/interfaces próprias](../../decisoes/carteira-e-interfaces-proprias.md).

Plano técnico: [integração de veículo, celular e serviços](../../arquitetura/veiculo-e-celular-do-jogador.md).

## Dependências e integração

- Consumir os IDs estáveis, seleção, restauração, exclusão e retorno ao mundo de Character Selection. Não duplicar perfis nem exigir que o usuário recrie médicos existentes.
- Registrar o blip no mecanismo de propriedade de `StoryBlipVisibility`: o marcador precisa sobreviver à ocultação dos blips externos. Handles de entidade/blip não são identidades persistentes.
- Usar a camada Runtime para GTA e a camada Persistence para estado durável. A referência SHVDN não integra o pacote distribuído.
- O F6 fornece a ação de recuperação; não depende do celular, de residência ou de uma interface de compras ainda inexistente.

## Escopo e comportamento observável

### Concessão e uso

- Na primeira ativação elegível de cada médico, reservar de forma durável um único Blista (`blista`) antes de materializá-lo. Perfis novos e anteriores à milestone recebem a concessão uma vez; reload, falha de spawn ou perda da entidade não concedem outro veículo.
- O primeiro spawn ocorre em vaga/ponto viário seguro próximo do médico, após sua chegada ao mundo, fora do editor mugshot e das transições. Validar espaço, piso, colisão e distância; não sobrepor jogador, tráfego ou objetos. Sem vaga válida, informar e tentar novamente com prazo/retentativa controlados.
- O jogador pode entrar, dirigir, estacionar, deixar longe, danificar e destruir o carro, sem vínculo obrigatório com plantão. Não torná-lo invulnerável nem teletransportá-lo para acompanhar o jogador.
- Concessão e recuperação são gratuitas; a carteira permanece inalterada.

### Persistência e presença

- Identidade do veículo própria e estável, dono por ID de médico, modelo, placa, posição/orientação, estado de disponibilidade e dados de aparência/funcionamento. Uma coleção por dono permite novos carros no futuro, embora apenas o Blista seja concedido agora.
- Persistir, no mínimo, cores, placa, modificações suportadas e saúde de motor/carroceria. Catalogar os campos efetivamente restauráveis na API alvo; reprodução exata de deformações de malha, sujeira e todos os efeitos transitórios não é requisito desta etapa.
- Salvar ao estacionar/sair, periodicamente, ao trocar médico, antes da recuperação e no unload quando possível. Definir/documentar a cadência; fechamento abrupto pode perder alterações posteriores ao último checkpoint, sem perder a propriedade já confirmada em disco.
- Manter o carro onde foi deixado entre sessões e grandes deslocamentos. A entidade pode ser desmaterializada pelo streaming, mas o registro e o blip de posição permanecem; restaurar sem duplicar quando necessário.
- Mostrar o veículo do médico ativo no mapa e radar, mesmo distante, com nome/ícone que o distingam de carros do enredo. Estado destruído/perdido deve ser identificado; o marcador não pode apontar para um carro novo inexistente.
- Trocar médico salva e isola seus veículos. Outros médicos não assumem a propriedade nem o marcador. Não remover entidades ocupadas; adiar uma limpeza necessária até ser segura. Não apagar o carro em que o jogador/NPC está para concluir a troca.
- Reload/reinício adota ou restaura somente entidades cuja propriedade puder ser comprovada. Modelo, placa ou proximidade isolados não autorizam limpar carros de terceiros.

### Recuperação

- Oferecer uma ação contextual no F6 para recuperar o carro inicial perdido ou destruído, com informação de gratuidade e destino. Usar um ponto seguro fixo, selecionado e registrado tecnicamente durante a implementação, sem depender de garagem/residência.
- O comando é idempotente: repetição não cria múltiplas entidades ou registros. Preservar o ID do veículo e seus dados de personalização; restaurá-lo em condição utilizável.
- Antes de substituir uma entidade anterior, conferir propriedade e ocupação. Veículo ocupado ou ponto de recuperação bloqueado gera recusa/adiamento informado, sem remover terceiros nem fazer spawn sobre eles.
- Falha de modelo, streaming, arquivo ou spawn mantém um estado recuperável. O registro não indica veículo ativo antes de existir uma materialização válida; o blip deve refletir essa indisponibilidade.

## Fora do escopo

Compra/venda/troca de carros, concessionária, garagem e residência, seguro, cobrança de recuperação, oficina própria, combustível próprio, delivery de carro, roubo com perda definitiva, veículo de serviço/ambulância e app de veículos. Preparar contratos/coleção não equivale a implementar essas funcionalidades.

## Checklist de implementação — Codex

- [ ] Inspecionar a API instalada e o ciclo atual de personagens/blips antes de escolher natives e pontos de integração.
- [ ] Definir registro versionado por veículo/dono e coleção apta a receber compras futuras, sem handles persistidos.
- [ ] Implementar concessão durável/idempotente do Blista para perfis novos e já existentes, sem débito.
- [ ] Implementar espera de modelo e escolha de vaga inicial segura, com timeout, cancelamento e retentativa limitada.
- [ ] Implementar propriedade comprovável das entidades e reconciliação no reload, sem varrer/remover Blistas por modelo apenas.
- [ ] Capturar/restaurar posição, orientação, placa, cores, modificações e estado mecânico definido no escopo.
- [ ] Integrar snapshots periódicos e checkpoints de saída, troca, recuperação e unload.
- [ ] Implementar estados disponível, materialização pendente, perdido e destruído, com transições persistentes coerentes.
- [ ] Implementar blip de entidade/posição que continue representando o veículo quando distante ou desmaterializado.
- [ ] Integrar registro/desregistro de blips próprios antes da ocultação de marcadores externos.
- [ ] Integrar ação de recuperação gratuita no F6, com ponto fixo documentado, verificação de ocupação/espaço e proteção contra repetição.
- [ ] Isolar veículos na troca de médico e remover registros do perfil excluído sem atingir veículos de terceiros/ocupados.
- [ ] Implementar gravação durável com backup, validação, recuperação de corrupção, proteção de versões futuras e preservação do último estado válido após falha.
- [ ] Liberar recursos próprios, modelos e blips no unload; preservar registro e reconciliar entidades sem duplicação no retorno.
- [ ] Preparar diagnósticos de ID/dono/estado/posição/entidade/blip e meios seguros de reproduzir perda, destruição e recuperação.
- [ ] Atualizar instalação, formato de dados, política de streaming, cadência de salvamento e roteiro de recuperação.

## Checklist de validação local — Codex

- [ ] Build Release com `scripts/Build-Plugin.ps1`, usando a referência Enhanced instalada e sem distribuí-la.
- [ ] Regressões com `scripts/Validate-Startup.ps1`, acrescentando testes da coordenação de veículos contra produção, sem supor resultado de natives.
- [ ] Verificar concessão uma vez, inclusive após falha de spawn, reload repetido e perfis preexistentes.
- [ ] Verificar isolamento de dois médicos, identidade da coleção e ausência de alteração no saldo.
- [ ] Verificar leitura/gravação, backup, arquivo ausente/corrompido, versões futuras, coordenadas inválidas e erro de disco.
- [ ] Verificar reconciliação de entidade desaparecida/reaproveitamento de handle sem assumir propriedade de terceiros.
- [ ] Verificar checkpoints e estados perdido/destruído sem perder o registro ou anunciar uma entidade inexistente.
- [ ] Verificar recuperação repetida, vaga ocupada, modelo indisponível e entidade ocupada sem duplicação nem remoção indevida.
- [ ] Verificar troca/exclusão e limpeza idempotente, inclusive erro parcial de cleanup.
- [ ] Verificar integração com o registro de blips próprios por inspeção/testes da coordenação; não tratar isso como prova do mapa no Enhanced.
- [ ] Registrar evidências, artefatos, ponto fixo escolhido e limitações reais da API.

## Checklist ingame — usuário

- [ ] Ativar um médico existente e criar outro: cada um recebe um Blista próprio em vaga segura, sem reduzir os $1.000 iniciais ou outro saldo existente.
- [ ] Dirigir livremente, estacionar longe e viajar: confirmar presença do marcador correto no mapa/radar, inclusive com os blips externos ocultos.
- [ ] Deixar o carro em local identificável, executar Reload e reiniciar o GTA: confirmar um único veículo, mesma propriedade/posição e estado restaurado.
- [ ] Alternar entre dois médicos: conferir bens e marcadores isolados e ausência de exclusão de veículo ocupado.
- [ ] Danificar/personalizar pelos meios disponíveis, salvar/recarregar e conferir os campos que o escopo declara persistidos.
- [ ] Destruir e simular perda pelos diagnósticos preparados: recuperar pelo F6, gratuitamente, no ponto fixo; repetir a ação e conferir ausência de duplicatas.
- [ ] Ocupar a área de recuperação e tentar recuperar: receber recusa/adiamento sem sumiço de veículos de terceiros ou spawn sobre eles.
- [ ] Executar Reload durante materialização/recuperação e excluir um médico: conferir limpeza dos recursos próprios e preservação dos demais perfis/veículos.

## Critérios de aceite e conclusão

O Blista pertence ao médico, pode ser usado normalmente, conserva identidade/posição/estado definido entre sessões e tem marcador durável. Médico novo/existente recebe exatamente uma concessão gratuita. Perda/destruição têm recuperação utilizável pelo F6 sem custo/duplicação. Troca, reload e exclusão não misturam donos nem alteram carros de terceiros. A estrutura admite outros veículos sem oferecer compras nesta milestone.

Cada comportamento acima é coberto pelos checklists de implementação/local/ingame. Considerar implementada somente após todos os itens do Codex e suas evidências; concluir e mover para `concluidas` somente após confirmação do usuário no Enhanced.

## Registro e decisões restantes

- 13/12/2026: documentação criada por solicitação do usuário. Confirmadas recuperação gratuita em ponto fixo, ação no F6 e primeira vaga próxima; não há implementação ou teste desta milestone.
- Coordenadas do ponto fixo, ícone/cor do blip e mecanismos de streaming são escolhas técnicas a fundamentar durante implementação/observação no Enhanced. Não bloqueiam a definição de produto nem representam resultados já validados.
