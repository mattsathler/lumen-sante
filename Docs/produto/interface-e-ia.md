# Interface, identidade e IA

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 3.8–3.9, e [decisão posterior sobre múltiplos médicos](../decisoes/multiplos-medicos.md). **Status:** direção confirmada; implementação em aberto.

A interface deve ser própria, minimalista e reconhecível como Lumen Santé. A nova logo com traçado cardíaco e vermelho de destaque orienta a identidade. Para a HUD do criador, o usuário aprovou em 13/12/2026 somente `assets/logo.png`, vermelho da logo (`#ED1C24`), fundos escuros e texto branco. O cabeçalho de edição mostra apenas “Novo Médico” ou “Editar Médico”; a logo fica acima, sem repetição textual da marca. Seletores preservam a navegação atual e o layout de rótulo/valor. Ícones Material Icons são armazenados em assets com sua licença. Tipografia e demais interfaces continuam sem definição específica.

Revisão posterior: logo maior, com margem transparente removida somente na cópia de renderização; ícones semânticos variados em todos os menus de seleção; âmbar para ações destrutivas e verde-água para ações de conclusão (salvar/jogar). Sliders com cursor circular, sem campo de valor atual e com extremos descritivos apenas quando úteis: Pai/Mãe para mistura facial/pele e rótulos de traços com direção conhecida. Salvar ou descartar retorna por câmera animada do céu ao personagem com a aparência salva/restaurada, substituindo o retorno direto apenas com fade in da revisão anterior.

O plugin terá HUDs e janelas próprios para criar, selecionar, editar e excluir médicos. O [criador próprio](../decisoes/criador-proprio.md) usa a sala mugshot, modelos freemode e opções de aparência do GTA, com menus controlados pelo Lumen Santé.

Um menu próprio permitirá personalizar, visualizar e gerenciar as roupas dos médicos, com experiência semelhante à do EUP. O projeto anterior já oferece uma referência funcional para outfits por médico e uniformes da equipe; a [decisão sobre roupas](../decisoes/personalizacao-de-roupas.md) registra o que deve ser avaliado na migração.

Preservar como acertos conceituais o navegador ingame para o hospital e HUDs nativos nas interações com móveis, como cadeiras e computadores. A interface nativa de missões do GTA V não deve sustentar sozinha toda a experiência profissional.

Explorar conversas naturais por voz com pacientes, especialmente Gemini Live, mantendo sintomas na interação. Trata-se de direção desejada: viabilidade, arquitetura, custos, privacidade e fallback ainda não foram definidos. A integração não é dependência obrigatória da primeira implementação.

O telefone próprio está em andamento na [milestone player-cellphone](../milestones/em-andamento/player-cellphone.md): interface 2D controlada pelo mouse, mundo ativo e apps modulares, iniciada pela tela sem moldura. O Banco com saldo e extrato da carteira do médico continua pendente; não confundir com o bloqueio atual do controle de abertura do telefone vanilla.
