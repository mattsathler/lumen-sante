# Pontos em aberto

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 4–6. Nenhum item desta página é requisito aprovado.

## Regras de carreira e mundo aberto

- Definir compras/trocas de carros e residências, garagens e compartilhamento de endereços por médico, além do comportamento ao trocar de personagem durante a sessão. A implementação local da concessão do Blista inicial e recuperação pelo F6 está na [player-vehicle](../milestones/concluidas/player-vehicle.md); falta validação no Enhanced.
- Validar endereços e interiores do protótipo antigo no GTA V Enhanced; a milestone player-vehicle documenta sua âncora de busca do ponto fixo e aguarda confirmar vaga/heading no jogo.
- Definir seleção e troca entre médicos, limites de perfis, persistência por personagem e comportamento de plantões ou missões ativos durante a troca.
- Definir atributos editáveis e regras de exclusão de médicos com carreira, agenda ou histórico existentes.
- Definir estado inicial e aquisição/progressão das especializações de carreira, independente da matrícula acadêmica na ULSA.
- Definir promoções, XP e recompensas de carreira e se XP geral para passivas difere do XP de cada especialização. A ULSA não concede XP nem altera a carreira; consulte [decisão ULSA](../decisoes/universidade-ulsa.md).
- Decidir se callouts de níveis anteriores continuam disponíveis e se o jogador pode ocupar várias chefias.
- Definir seleção, concorrência, cadência concreta, aceitação e recusa de callouts. A milestone [LSHP](../milestones/planejadas/lshp.md) oferece Nenhuma, Baixa, Média e Alta como configuração; os níveis com dispatch precisam receber intervalos definidos.
- Definir horários, duração, tolerância a atrasos e consequências dos compromissos de carreira. Os horários, frequência e formação acadêmica da ULSA estão definidos em [ULSA e formação acadêmica](../produto/universidade-ulsa.md).
- Decidir escopo de perfil persistente, residência, veículo e histórico de carreira.

## Atendimento e build

- Definir capacidade e seleção da fila na recepção, reserva de leitos, tempo de ocupação e liberação para sustentar a rotatividade desejada. A configuração de número máximo de pacientes está prevista em [LSHP](../milestones/planejadas/lshp.md), e seu escopo precisa distinguir fila de pacientes ativos da população visual de pacientes implementada em [Hospital Anchors](../milestones/concluidas/hospital-anchors.md).
- Diferenciar atendimento em leito, observação e internação clínica prolongada; definir seus desfechos.
- Definir catálogo de doenças e exames por especialização, tratamentos e conclusão do atendimento.
- Definir destaque, descarte, falha, repetição e consequência de diagnóstico incorreto.
- Avaliar garantias de que a doença verdadeira não seja descartada e de que o diagnóstico seja possível sem passivas.
- Decidir quando repetir exames é justificável e se o laboratório processa automaticamente uma coleta feita pelo jogador.
- Definir estrutura do grafo, custos, conexões, fórmulas, passivas gerais, nós notáveis e passivas futuras por especialização.

## Experiência e técnica

- Limitação conhecida no encerramento de Character Selection em 13/12/2026: o pause vanilla ainda pode apresentar Michael, apesar da identidade própria nos menus do plugin. O aceite global da milestone não registra a substituição desse nome como implementada; investigação em [identidade do pause](../arquitetura/identidade-pause-e-dinheiro.md). Compras continuam futuras; o telefone próprio e o Maze Bank foram concluídos em [player-cellphone](../milestones/concluidas/player-cellphone.md) em 15/12/2026.

- Definir peças, acessórios, roupas de plantão e casuais, prévia e aplicação do editor de roupas; validar os componentes de freemode no Enhanced.
- O app [LSHP](../milestones/planejadas/lshp.md) reutiliza o menu de roupas da edição de personagem, inclui padrões no plugin e salva as alterações do jogador em arquivos permanentes. Continuam a definir os modelos/componentes aceitos, a quantidade de presets por categoria e qualquer migração de outfits antigos.
- A milestone [Hospital Anchors](../milestones/concluidas/hospital-anchors.md) definiu posições e cenas para pacientes e acompanhantes e corrigiu as cadeiras dos consultórios. O hospital e a navmesh existentes foram validados em Legacy; a calibração da população e a integração com a LSHP estão em aberto.
- Validar o visual e os controles do [criador próprio autorizado](../decisoes/criador-proprio.md) no GTA V Enhanced; roteiro em [criador próprio](../arquitetura/criador-proprio.md).
- Distinguir atividades jogáveis, eventos cinematográficos e compromissos de deslocamento.
- Validar câmera, avanço de tempo e sincronização da agenda no GTA V Enhanced.
- Definir persistência, interfaces próprias e integração de voz, incluindo alternativa quando indisponível.
- Avaliar a portabilidade do [Eclipse Hospital](../milestones/concluidas/eclipse-hospital-navigation.md) para o Enhanced. A versão Legacy foi validada; Hospital Anchors usa o Eclipse 1.6 no Legacy.

## Acesso à cobertura do Eclipse Hospital

- Planejar em milestone futura a integração do elevador com a navegação de NPCs entre a rede principal e a cobertura. Definir embarque, desembarque, retomada do percurso e tratamento de indisponibilidade. A [milestone de navegação no Legacy](../milestones/concluidas/eclipse-hospital-navigation.md) valida separadamente a rede da garagem ao terceiro piso e a circulação entre terraço e hall.

Ao resolver um item, registrar a decisão em `../decisoes/` e atualizar a especificação de produto ou arquitetura correspondente. Só então detalhar milestones, se pertinente.
