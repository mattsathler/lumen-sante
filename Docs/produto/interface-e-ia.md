# Interface, identidade e IA

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 3.8–3.9, e [decisão posterior sobre múltiplos médicos](../decisoes/multiplos-medicos.md). **Status:** direção confirmada; implementação em aberto.

A interface deve ser própria, minimalista e reconhecível como Lumen Santé. A nova logo com traçado cardíaco e vermelho de destaque orienta a identidade. Para a HUD do criador, o usuário aprovou em 13/12/2026 somente `assets/logo.png`, vermelho da logo (`#ED1C24`), fundos escuros e texto branco. O cabeçalho de edição mostra apenas “Novo Médico” ou “Editar Médico”; a logo fica acima, sem repetição textual da marca. Seletores preservam a navegação atual e o layout de rótulo/valor. Ícones Material Icons são armazenados em assets com sua licença. Tipografia e demais interfaces continuam sem definição específica.

Em 27/12/2026, a decisão [ui-rework](../decisoes/ui-rework.md) substituiu a apresentação visual própria de menus e HUDs pelo LemonUI, mantendo o celular como exceção. As escolhas visuais anteriores do criador documentam a interface substituída; os campos, opções, regras e prévia de aparência continuam válidos.

Diretrizes visuais de revisão anterior, substituídas em 27/12/2026 para os menus e HUDs migrados: logo maior, ícones semânticos variados, âmbar para ações destrutivas, verde-água para ações de conclusão e sliders com aparência personalizada. A transição de câmera ao salvar ou descartar continua válida como comportamento da cena do editor, com a aparência salva ou restaurada.

O plugin mantém os fluxos de criar, selecionar, editar e excluir médicos. O [criador próprio](../decisoes/criador-proprio.md) usa a sala mugshot, modelos freemode e opções de aparência do GTA; os menus seguem a decisão [ui-rework](../decisoes/ui-rework.md).

Um menu permitirá personalizar, visualizar e gerenciar as roupas dos médicos, com experiência semelhante à do EUP. O projeto anterior já oferece uma referência funcional para outfits por médico e uniformes da equipe; a [decisão sobre roupas](../decisoes/personalizacao-de-roupas.md) registra o que deve ser avaliado na migração. A apresentação visual segue a decisão [ui-rework](../decisoes/ui-rework.md).

Preservar como acertos conceituais o navegador ingame para o hospital e HUDs nativos nas interações com móveis, como cadeiras e computadores. A interface nativa de missões do GTA V não deve sustentar sozinha toda a experiência profissional.

Explorar conversas naturais por voz com pacientes, especialmente Gemini Live, mantendo sintomas na interação. Trata-se de direção desejada: viabilidade, arquitetura, custos, privacidade e fallback ainda não foram definidos. A integração não é dependência obrigatória da primeira implementação.

O telefone próprio foi concluído na [milestone player-cellphone](../milestones/concluidas/player-cellphone.md): interface 2D controlada pelo mouse, mundo ativo e Maze Bank para saldo/extrato da carteira do médico. As ações de transferir/pagar continuam decorativas; o telefone vanilla só é substituído durante a sessão de médico.
