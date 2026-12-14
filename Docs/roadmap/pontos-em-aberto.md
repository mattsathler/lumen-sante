# Pontos em aberto

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 4–6. Nenhum item desta página é requisito aprovado.

## Regras de carreira e mundo aberto

- Definir compras/trocas de carros e residências, garagens e compartilhamento de endereços por médico, além do comportamento ao trocar de personagem durante a sessão. A implementação local da concessão do Blista inicial e recuperação pelo F6 está na [player-vehicle](../milestones/concluidas/player-vehicle.md); falta validação no Enhanced.
- Validar endereços e interiores do protótipo antigo no GTA V Enhanced; a milestone player-vehicle documenta sua âncora de busca do ponto fixo e aguarda confirmar vaga/heading no jogo.
- Definir seleção e troca entre médicos, limites de perfis, persistência por personagem e comportamento de plantões ou missões ativos durante a troca.
- Definir atributos editáveis e regras de exclusão de médicos com carreira, agenda ou histórico existentes.
- Definir estado inicial e ingresso em especializações: evento agendado, escolha livre ou requisito de nível.
- Definir promoção, XP, recompensas, formação e se XP geral para passivas difere do XP de cada especialização.
- Decidir se callouts de níveis anteriores continuam disponíveis e se o jogador pode ocupar várias chefias.
- Definir seleção, concorrência, frequência, aceitação e recusa de callouts.
- Definir horários, duração, tolerância a atrasos e consequências de compromissos perdidos.
- Decidir escopo de perfil persistente, residência, veículo e histórico de carreira.

## Atendimento e build

- Definir capacidade e seleção da fila na recepção, reserva de leitos, tempo de ocupação e liberação para sustentar a rotatividade desejada.
- Diferenciar atendimento em leito, observação e internação clínica prolongada; definir seus desfechos.
- Definir catálogo de doenças e exames por especialização, tratamentos e conclusão do atendimento.
- Definir destaque, descarte, falha, repetição e consequência de diagnóstico incorreto.
- Avaliar garantias de que a doença verdadeira não seja descartada e de que o diagnóstico seja possível sem passivas.
- Decidir quando repetir exames é justificável e se o laboratório processa automaticamente uma coleta feita pelo jogador.
- Definir estrutura do grafo, custos, conexões, fórmulas, passivas gerais, nós notáveis e passivas futuras por especialização.

## Experiência e técnica

- Limitação conhecida no encerramento de Character Selection em 13/12/2026: o pause vanilla ainda pode apresentar Michael, apesar da identidade própria nos menus do plugin. O aceite global da milestone não registra a substituição desse nome como implementada; investigação em [identidade do pause](../arquitetura/identidade-pause-e-dinheiro.md). Compras continuam futuras; o telefone próprio está em andamento em [player-cellphone](../milestones/em-andamento/player-cellphone.md), iniciado pela tela sem moldura.

- Definir peças, acessórios, roupas de plantão e casuais, prévia e aplicação do editor de roupas; validar os componentes de freemode no Enhanced.
- Decidir se uniformes da equipe NPC e migração de outfits antigos entram no escopo.
- Validar o visual e os controles do [criador próprio autorizado](../decisoes/criador-proprio.md) no GTA V Enhanced; roteiro em [criador próprio](../arquitetura/criador-proprio.md).
- Distinguir atividades jogáveis, eventos cinematográficos e compromissos de deslocamento.
- Validar câmera, avanço de tempo e sincronização da agenda no GTA V Enhanced.
- Definir persistência, interfaces próprias e integração de voz, incluindo alternativa quando indisponível.
- Validar instalação e comportamento do hospital customizado no Enhanced.

Ao resolver um item, registrar a decisão em `../decisoes/` e atualizar a especificação de produto ou arquitetura correspondente. Só então detalhar milestones, se pertinente.
