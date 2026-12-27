# Carteira e interfaces próprias do médico

**Data:** 13/12/2026. **Status:** decisão confirmada pelo usuário. Substitui [dinheiro do Michael](dinheiro-do-michael.md) como objetivo financeiro vigente.

Cada médico terá uma carteira própria, persistida por ID, com saldo inicial de **$1.000**. O saldo do médico será consultado pelo app Maze Bank; não será exibido como saldo persistente na HUD nem no cabeçalho do menu de pausa. O saldo de Michael e os sistemas financeiros do modo história não serão tratados como saldo do médico.

Em 27/12/2026, o usuário definiu que menus e HUDs próprios fora do celular devem usar componentes LemonUI. A decisão de interfaces próprias continua definindo propriedade e comportamento dos fluxos do médico. A apresentação visual de menus e HUDs é definida pela [decisão ui-rework](ui-rework.md).

O usuário optou por interfaces próprias para as atividades do médico, incluindo compras e, futuramente, telefone. Nesta etapa, o telefone vanilla deve permanecer inativo enquanto um médico estiver ativo, se o Enhanced permitir. O telefone próprio ainda não será apresentado como implementado.

Missões e marcador do carro pessoal do Michael não devem aparecer como atividades do médico. A ocultação desses marcadores deve ser seletiva e reversível; o plugin não altera progresso de missões nem dados do protagonista.

O protótipo antigo de carteira foi descartado porque armazenar saldo não integra compras nativas. O novo armazenamento é independente do perfil de aparência e fornece operações de crédito e débito duráveis. A implementação de cada interface de compra deve chamar a carteira uma única vez após confirmação da operação. Compras nativas do GTA que continuarem acessíveis ao ped freemode não são consideradas integradas apenas porque exibem um valor no pause.

## Revisão do mapa
O usuário determinou ocultar todos os blips externos durante o uso de um médico, preservando somente marcadores registrados como pertencentes ao Lumen Santé. Isso substitui a filtragem seletiva de Lester e veículo por posição. A regra vale também para outros protagonistas e novos marcadores criados pelo jogo. O descarregamento restaura os modos de exibição capturados.

## Planejamento do celular

Em 13/12/2026, o usuário definiu a milestone [player-cellphone](../milestones/concluidas/player-cellphone.md): substituir o telefone vanilla durante a sessão do médico por uma interface 2D com mouse, mantendo o mundo ativo. A entrega concluída consulta saldo e extrato da carteira existente pelo Maze Bank. Não há saldo bancário separado nem operações de transferência/pagamento nessa entrega.

Em 15/12/2026, o usuário decidiu que a carteira será consultada no Maze Bank, removendo o saldo atual das HUDs de jogo e pausa. A tela inicial do telefone também exibirá somente o Maze Bank; Perfil, Horário e Ajuda foram removidos como apps de exemplo. A estrutura modular permanece preparada para apps futuros.


