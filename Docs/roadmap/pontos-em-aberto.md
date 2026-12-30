# Pontos em aberto

- Validar [3655 Wild Oats Drive](../milestones/em-andamento/ls-real-estate-wild-oats.md) pela porta externa após a compra e trocar a ilustração quando houver uma captura do jogo.

- Validar o [piloto de alto padrão](../milestones/em-andamento/ls-real-estate-high-end.md) e a entrada comercial em Pillbox Hill. Substituir a ilustração provisória quando houver uma captura da fachada.

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 4–6. Nenhum item desta página é requisito aprovado.

## Regras de carreira e mundo aberto

- Definir compras/trocas de carros, garagens, compartilhamento de endereços e comportamento ao trocar de personagem durante a sessão. Compra, venda e portfólio de residências estão detalhados na [milestone LS Real Estate](../milestones/em-andamento/ls-real-estate.md). A implementação local da concessão do Blista inicial e recuperação pelo F6 está na [player-vehicle](../milestones/concluidas/player-vehicle.md); falta validação no Enhanced.
- Qualificar no GTA V Enhanced os endereços e interiores candidatos descritos em [LS Real Estate](../milestones/em-andamento/ls-real-estate.md). A milestone [player-vehicle](../milestones/concluidas/player-vehicle.md) documenta separadamente a âncora de busca do ponto fixo e aguarda confirmar vaga/heading no jogo.
- Definir seleção e troca entre médicos, limites de perfis, persistência por personagem e comportamento de plantões ou missões ativos durante a troca.
- Definir atributos editáveis e regras de exclusão de médicos com carreira, agenda ou histórico existentes.
- Definir estado inicial e aquisição/progressão das especializações de carreira, independente da matrícula acadêmica na ULSA.
- A carreira de oito níveis, XP, salários e jornadas está registrada em [clinical-working](../milestones/concluidas/clinical-working.md), encerrada por solicitação do usuário em 22/12/2026. Os cenários ingame ainda aguardam validação. A ULSA não concede XP nem altera a carreira; consulte [decisão ULSA](../decisoes/universidade-ulsa.md).
- Decidir se callouts de níveis anteriores continuam disponíveis e se o jogador pode ocupar várias chefias.
- Definir seleção, concorrência, aceitação e recusa de callouts. A milestone [LSHP](../milestones/concluidas/lshp.md) oferece Nenhuma, Baixa, Média e Alta com intervalos de 60, 30 e 15 minutos de jogo para os três níveis ativos.
- Definir persistência de veículos e histórico de carreira, além do comportamento ao trocar de médico. A residência usa portfólio separado associado ao ID persistente do médico, conforme a [decisão LS Real Estate](../decisoes/ls-real-estate.md).

## Atendimento e build

- [patients-pilot](../milestones/concluidas/patients-pilot.md) — ciclo autônomo e persistente de recepção, espera na Clínica, consulta com médico NPC e saída.
- [patients-diseases](../milestones/concluidas/patients-diseases.md) implementa o piloto NPC→NPC com dez doenças confirmadas, diagnóstico correto, exames e tratamentos autônomos.
- [player-diagnostic](../milestones/concluidas/player-diagnostic.md) entrega o ciclo do jogador durante o plantão, da fila Clinic à alta, com exames diagnósticos e internação na enfermaria.
- Diferenciar atendimento em leito, observação e internação clínica prolongada; definir seus desfechos.
- Permanecem futuros o catálogo por especialização e a evolução de doença. A matriz abstrata de cinco resultados foi entregue em [player-diagnostic](../milestones/concluidas/player-diagnostic.md), sem permitir que os resultados removam a doença verdadeira.
- A coleta manual foi entregue em [blood-driver](../milestones/concluidas/blood-driver.md). A [entrega da amostra à farmácia](../milestones/planejadas/clinical-lab-delivery.md) e o processamento laboratorial continuam para etapas futuras. Avaliação, temperatura e tratamento do jogador foram entregues em [player-diagnostic](../milestones/concluidas/player-diagnostic.md). Prontuários e documentação seguem propostas separadas.
- Definir estrutura do grafo, custos, conexões, fórmulas, passivas gerais, nós notáveis e passivas futuras por especialização.

## Experiência e técnica

- Limitação conhecida no encerramento de Character Selection em 13/12/2026: o pause vanilla ainda pode apresentar Michael, apesar da identidade própria nos menus do plugin. O aceite global da milestone não registra a substituição desse nome como implementada; investigação em [identidade do pause](../arquitetura/identidade-pause-e-dinheiro.md). Compras continuam futuras; o telefone próprio e o Maze Bank foram concluídos em [player-cellphone](../milestones/concluidas/player-cellphone.md) em 15/12/2026.

- Definir peças, acessórios, roupas de plantão e casuais, prévia e aplicação do editor de roupas; validar os componentes de freemode no Enhanced.
- O app [LSHP](../milestones/concluidas/lshp.md) reutiliza o menu de roupas da edição de personagem, inclui padrões no plugin e salva as alterações do jogador em arquivos permanentes. Falta decidir se haverá migração de outfits antigos.
- A milestone [Hospital Anchors](../milestones/concluidas/hospital-anchors.md) definiu posições e cenas para pacientes e acompanhantes e corrigiu as cadeiras dos consultórios. O hospital e a navmesh existentes foram validados em Legacy; o usuário confirmou a integração com a LSHP em 21/12/2026.
- Validar o visual e os controles do [criador próprio autorizado](../decisoes/criador-proprio.md) no GTA V Enhanced; roteiro em [criador próprio](../arquitetura/criador-proprio.md).
- Distinguir atividades jogáveis, eventos cinematográficos e compromissos de deslocamento.
- Validar câmera, avanço de tempo e sincronização da agenda no GTA V Enhanced.
- Definir integração de voz, incluindo alternativa quando indisponível. A apresentação de menus e HUDs fora do celular foi definida na [decisão ui-rework](../decisoes/ui-rework.md).
- Avaliar a portabilidade do [Eclipse Hospital](../milestones/concluidas/eclipse-hospital-navigation.md) para o Enhanced. A versão Legacy foi validada; Hospital Anchors usa o Eclipse 1.6 no Legacy.

## Acesso à cobertura do Eclipse Hospital

- Planejar em milestone futura a integração do elevador com a navegação de NPCs entre a rede principal e a cobertura. Definir embarque, desembarque, retomada do percurso e tratamento de indisponibilidade. A [milestone de navegação no Legacy](../milestones/concluidas/eclipse-hospital-navigation.md) valida separadamente a rede da garagem ao terceiro piso e a circulação entre terraço e hall.

Ao resolver um item, registrar a decisão em `../decisoes/` e atualizar a especificação de produto ou arquitetura correspondente. Só então detalhar milestones, se pertinente.
