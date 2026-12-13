# Milestone — Legacy Version

**Status:** planejada; estudo concluído, implementação não iniciada. **Solicitada:** 13/12/2026. **Ordem:** depois de [player-vehicle](../concluidas/player-vehicle.md), antes de [player-cellphone](player-cellphone.md). A numeração histórica de player-cellphone é preservada; a ordem de execução está no roadmap. **Alvo:** GTA V Legacy, modo história, C# x64/.NET Framework 4.8, preservando suporte ao Enhanced.

## Objetivo e resultado observável

Executar no GTA V Legacy as funcionalidades atuais do Lumen Santé: abertura cinematográfica, criação/seleção/edição/exclusão de médicos, HUD e carteira próprias, Blista persistente por médico, blip e recuperação gratuita. O usuário instala um pacote documentado para sua edição e obtém a mesma experiência funcional já aceita no Enhanced.

Estudo: [viabilidade, diferenças, evidências locais e alternativas](../../arquitetura/legacy-version-viabilidade.md). Referências de escopo: [Character Selection](../concluidas/character-selection.md) e [player-vehicle](../concluidas/player-vehicle.md).

## Dependências e escolhas técnicas

- Usar a base atual do projeto. Não usar o protótipo antigo como base de Character Selection.
- Recomendação técnica inicial: mesma distribuição SHVDNE compatível com Legacy e Enhanced, mantendo uma base de código e tentando um artefato comum. Qualificar versão/build/hash antes de anunciar suporte. Não assumir que a DLL atual funciona no SHVDN original local 3.7.0.189.
- Se a DLL comum não for viável, produzir variantes por edição com mesmas fontes, contratos e esquema de dados; registrar a causa. Suporte obrigatório ao SHVDN original é uma ampliação a decidir, não condição implícita do port.
- Reutilizar camadas `Startup`, `Characters`, `Runtime` e `Persistence`. Isolar diferenças reais de host/edição, sem duplicar coordenadores, stores ou menus.
- Manter instalação/dados separados por pasta de jogo. Não substituir dependências/mods da instalação do usuário como efeito de um build; preparar pacote e instruções antes da instalação autorizada.

## Escopo

- Inventariar ambiente Legacy e qualificar uma combinação de executável, Script Hook V, ASI e APIs do SHVDNE.
- Qualificar referências de compilação, detecção/diagnóstico de edição e capacidades. Tratar indisponibilidade antes de chamar caminhos nativos incompatíveis, quando detectável; combinações não qualificadas não podem aparecer como suportadas.
- Adaptar abertura, interior/câmera mugshot, aparência, catálogo, texturas/HUD, controles, pause e bloqueio vanilla às diferenças comprovadas.
- Entregar persistência por médico e veículo no Legacy, sem criar outro médico ou dar novo saldo/carro ao recarregar.
- Conservar arquivos/IDs e backups. Transferência manual por cópia deve ser documentada; um item visual indisponível pode receber fallback temporário sem apagar o valor original persistido.
- Produzir artefatos e instruções de instalação/desinstalação/rollback por edição. Não distribuir a DLL de referência SHVDN nem instalar automaticamente ScriptHook, mods ou dependências externas.
- Conferir que o Enhanced continua funcionando após alterações compartilhadas.

## Fora do escopo

Celular próprio/Banco e outras funcionalidades futuras, GTA Online, RAGE Plugin Hook, conversão de saves de história, sincronização automática de JSON entre jogos, suporte a toda build histórica, paridade de efeitos gráficos e compatibilidade universal com mods externos. Não fazer downgrade ou atualizar o jogo automaticamente.

## Checklist de implementação — Codex

- [ ] Registrar versões/hashes do executável, Script Hook V, ASI e APIs de cada ambiente alvo; distinguir log histórico de versão atual.
- [ ] Qualificar o pacote SHVDNE comum e documentar a matriz suportada; investigar alternativa com build separado somente se necessário.
- [ ] Tornar referência/API e saída de artefatos explícitas no build, preservando o fluxo Enhanced existente e falhando com mensagem útil se dependência faltar.
- [ ] Registrar edição, build, API/runtime e versão do plugin nos diagnósticos; implementar guardas para capacidades incompatíveis detectáveis.
- [ ] Auditar assinaturas nativas, saídas/ponteiros e consultas de entidades/blips usadas no port; preservar correções anteriores de estabilidade.
- [ ] Adaptar carregamento/transições/câmeras/colisão e cleanup conforme as diferenças verificadas no Legacy.
- [ ] Qualificar interior mugshot, pin/cap/disabled, edição e retorno ao mundo; isolar constantes divergentes se existirem.
- [ ] Tratar limites e itens ausentes do catálogo de aparência sem perder os dados originais do perfil.
- [ ] Qualificar HUD/CustomSprite/RGBA8, controles, minimapa/carteira e Scaleform do pause na API escolhida.
- [ ] Qualificar propriedade por decorator, spawn, checkpoint, streaming, blip e recuperação do Blista no Legacy.
- [ ] Preservar esquemas/IDs de personagens, sessão, carteira e veículos; documentar cópia manual e evitar compartilhamento automático entre instalações.
- [ ] Integrar build/verificações e empacotamento reproduzíveis por edição; excluir APIs externas e dados pessoais do pacote.
- [ ] Preparar instruções de instalação, backup, rollback e diagnóstico de conflitos, sem remover mods de terceiros.
- [ ] Atualizar documentação e roteiro de regressão Enhanced com as diferenças reais e limitações remanescentes.

## Checklist de validação local — Codex

- [ ] Build Release contra a referência escolhida para cada artefato, com identidade de assembly/dependências registrada.
- [ ] Executar `scripts/Validate-Startup.ps1` e regressões adicionais pertinentes a detecção/guardas/catálogos; nenhuma inferência de comportamento nativo.
- [ ] Verificar perfis, posições, carteiras e veículos após recriar os stores, mantendo IDs, saldo e concessão idempotente.
- [ ] Verificar fallback de aparência sem modificar o perfil persistido de origem.
- [ ] Verificar dados ausentes/corrompidos/futuros e backup, sem reset silencioso na troca de edição.
- [ ] Verificar caminhos de build/pacote, ausência da DLL SHVDN e ausência de dados/logs do jogador distribuídos.
- [ ] Revisar membros da API, assinaturas e limites de chamadas contra referência real; registrar o que somente o jogo pode confirmar.
- [ ] Preparar artefato, hashes e instruções exatas para cada combinação da matriz, com evidências e roteiro ingame pronto.

## Checklist ingame — usuário

Executar na combinação Legacy qualificada e registrar jogo/host/plugin. Preparar backup dos dados e uma instalação de teste autorizada. Não marcar itens por sucesso no Enhanced ou em simuladores.

- [ ] Iniciar história com plugin: abertura termina, câmera/controles são liberados e não ocorre abort/crash nos logs.
- [ ] Criar médico masculino e feminino; navegar por ascendência, rosto, cabelo, roupas e acessórios; salvar, editar e descartar com retorno cinematográfico correto.
- [ ] Conferir HUD, logo, badges, sliders e seletores em resolução/safe zone usadas; pausar/retomar e conferir carteira e controles.
- [ ] Usar dois médicos, trocar e reiniciar/Reload: preservar seleção, posição, aparência e saldo individual sem duplicar perfis/concessões.
- [ ] Receber Blista e dirigir/estacionar: blip acompanha o carro; ao reiniciar, restaurar posição e estado pelo médico correto.
- [ ] Destruir/simular perda e recuperar pelo F6; repetir e testar ocupação do ponto/entidade sem duplicação ou exclusão de terceiros.
- [ ] Fechar/recarregar/excluir médico durante fluxos previstos: liberar recursos/câmeras/foco sem misturar dados dos outros médicos.
- [ ] Com cópia manual de backup Enhanced, abrir no Legacy e conferir dados/itens ausentes; ao retornar uma cópia ao Enhanced, preservar IDs e personalização original.
- [ ] Executar regressão no Enhanced: abertura, editor/HUD, persistência, carteira e Blista após mudanças compartilhadas.
- [ ] Registrar uma sessão normal no Legacy sem crash/abort; se houver conflito com mods instalados, documentar combinação e reprodução sem removê-los automaticamente.

## Aceite e encerramento

Legacy possui paridade funcional com o escopo entregue até player-vehicle, instalação reproduzível, dados duráveis por médico e Enhanced preservado. Os itens executáveis pelo Codex devem estar concluídos com evidência; os itens ingame dependem de confirmação do usuário. Um build, inspeção de API ou declaração upstream de suporte às duas edições não conclui a milestone.

Mover para `em-andamento` ao iniciar implementação e para `concluidas` após aceite do usuário, registrando matriz, resultados e limitações. O estudo não altera runtime, DLL ou instalação de nenhum jogo.

## Registro

- 13/12/2026: estudo e milestone criados por solicitação do usuário; prioridade inserida antes de player-cellphone. Inspecionados projeto/build/referência, runtime/natives/HUD/stores e arquivos/log histórico da instalação Legacy. Fontes oficiais e alternativas estão no estudo. Nenhum port, build Legacy ou teste ingame executado nesta etapa.
