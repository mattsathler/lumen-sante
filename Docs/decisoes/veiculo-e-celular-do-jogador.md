# Veículo inicial, celular próprio e aplicativo bancário

**Data:** 13/12/2026. **Status:** direção confirmada pelo usuário; `player-vehicle` concluída em 13/12/2026 e `player-cellphone` concluída por aceite após validação ingame em 15/12/2026.

## Ordem e decisões confirmadas

1. [Milestone 3 — player-vehicle](../milestones/concluidas/player-vehicle.md): carro inicial Blista, livre para uso, persistente e marcado no mapa. Preparar propriedade de vários veículos para compras futuras, sem implementar compras agora.
2. [Milestone 4 — player-cellphone](../milestones/concluidas/player-cellphone.md): substituir o celular vanilla durante a sessão do médico por uma interface 2D própria, controlada pelo mouse e sem pausar o mundo. A entrega concluída inclui o app Maze Bank para consulta da carteira.

Os bens e os dados permanecem vinculados ao ID estável de cada médico, conforme [residência e carro por médico](residencia-e-carro-por-medico.md). Não se cria um cadastro paralelo de jogadores nem se alteram veículos, contas ou progresso dos protagonistas.

## Blista e recuperação

O primeiro Blista é concedido gratuitamente, uma única vez por médico, incluindo perfis já existentes quando a funcionalidade for instalada. O saldo não é debitado. O primeiro aparecimento ocorre em uma vaga segura perto do médico. Nas sessões seguintes, o carro permanece no local salvo, sem ser trazido automaticamente para perto do jogador.

Ao materializar novamente um carro disponível, tentar primeiro as coordenadas e o rumo salvos para aquele veículo. Procurar uma vaga segura próxima somente se o ponto salvo estiver bloqueado ou não puder receber o carro.

Cada médico mantém uma coleção `vehicles` e um `activeVehicleId` que aponta para exatamente um veículo não aposentado. O Blista inicial começa ativo. O ativo determina o veículo exibido no blip, o nome das ações e qual carro o F6 chama ou recupera; trocar o veículo ativo não transfere propriedade entre médicos.

Destruição ou perda permitem **recuperação gratuita pelo F6**, usando o mesmo fluxo de entrega por motorista: o mesmo veículo ativo é materializado reparado em uma via segura a algumas quadras do médico e um motorista dirige até deixá-lo próximo do jogador. Não há ponto fixo em Pillbox Hill. O veículo ativo disponível também pode ser chamado pelo F6, sem criar outra entidade. A ação é contextual e única: chamada quando disponível; recuperação quando perdido/destruído; materialização quando ainda reservado. Ao concluir a entrega, o motorista sai do carro e continua como ped ambient do mundo. Não depende de residência, garagem, app de celular, oficina ou seguro.

A posição de spawn deve estar aproximadamente entre 70 e 190 m do médico, em via livre, e a entrega termina perto do jogador. Se não houver ponto seguro, se o carro estiver ocupado ou se o motorista não puder iniciar, informar e preservar o registro; não liberar espaço apagando veículos de terceiros. Recuperação preserva a identidade/propriedade e não concede um segundo carro.

“Permanente” significa identidade, propriedade e localização duráveis, com presença gerenciada e marcador do veículo do médico ativo. Não significa invulnerabilidade ou desenho do modelo fora do alcance de streaming do GTA. Quando a entidade não estiver materializada, o marcador deve continuar representando sua posição/estado salvo. O jogador pode dirigir, estacionar, abandonar, danificar e destruir o carro; a recuperação impede perda definitiva do veículo inicial.

## Celular, mouse e tempo real

O formato aprovado é uma **interface 2D sobre o jogo**, sem aparelho 3D como moldura/tela obrigatória. A pedido do usuário em 14/12/2026, enquanto essa interface estiver ativa o personagem também segura um prop nativo e toca a pose de leitura do GTA V; isso não substitui a interface 2D. O mundo continua rodando enquanto o mouse opera o celular. Abrir o telefone não usa o pause vanilla nem congela o mundo.

A substituição deve cobrir a experiência do celular nativo no contexto do médico, não apenas remapear a tecla: entrada, tela, cursor, câmera e interações vanilla conflitantes devem ser interceptadas ou suprimidas. Fora da sessão do médico, devolver o comportamento anterior do jogo. Não desativar permanentemente scripts ou missões para conseguir essa substituição.

Enquanto aberto, o telefone captura cliques/rolagem e impede que a mesma entrada mire, dispare ou mova a câmera do jogo. Fechamento, morte, troca de personagem, abertura de outra interface e unload liberam o foco. O controle de abertura seguirá a intenção do telefone nativo, com remapeamento/configuração documentados; não criar um aplicativo para cada atalho do plugin.

O renderizador e a integração de cursor ainda não foram escolhidos. Uma prova técnica no Enhanced deve anteceder a consolidação da interface: 2D com mouse real, sem pause, ciclo de foco correto e desempenho viável em .NET Framework 4.8/SHVDN Enhanced. HTML/CEF, navegador externo, overlay do sistema ou APIs de FiveM não são dependências aprovadas por esta decisão.

## Aplicativo Banco

Foi confirmado: **usar a carteira atual de cada médico e permitir consulta de saldo e extrato**. Não haverá saldo bancário separado, depósito ou saque nesta milestone. O app não cria outra conta com $1.000 e não usa o dinheiro de Michael.

O saldo atual continua sendo a fonte de verdade da [carteira própria](carteira-e-interfaces-proprias.md). O extrato exige histórico durável das operações dessa mesma carteira. Hoje o armazenamento contém saldos, sem lançamentos: migrar preservando exatamente o valor existente, com um lançamento de abertura identificado como saldo migrado. Não inventar movimentações passadas, recompensar novamente a abertura da conta ou recalcular saldos antigos sem evidência.

Crédito/débito e seu lançamento devem ser gravados como uma operação durável coerente. Se a gravação falhar, não publicar saldo ou extrato parcialmente atualizados. Novas carteiras mantêm o saldo inicial de $1.000, registrado uma vez. O app é de consulta: compras, pagamentos, transferências, empréstimos, juros, depósito e saque ficam fora do escopo.

## Modularidade

O shell do celular é responsável por janela, cursor, navegação, tela inicial, registro de apps e ciclo de vida. Cada app fornece sua identidade, ícone e interface/comportamentos, usando serviços do plugin por contratos definidos, sem acessar diretamente arquivos de persistência ou a classe principal do script.

Adicionar um app deve exigir um módulo e seu registro, sem editar a navegação interna, o renderizador ou o código de outro app. Troca de médico invalida contexto e assinaturas anteriores. O Banco é o primeiro consumidor real desse contrato; não será um mock de integração.

Esses contratos são módulos internos do plugin nesta etapa. Carregamento de DLLs de terceiros em runtime, sandbox de apps e loja de aplicativos não foram solicitados.

## Limites e validação

Residência/garagem, aquisição de novos carros, seguro/oficina, compras e outros apps continuam para etapas posteriores. O celular não é pré-requisito para recuperar o Blista, e o banco não pode depender de uma compra futura para demonstrar seu extrato: os meios de diagnóstico/teste dessa carteira serão preparados pelo Codex.

As milestones terão checklists separados de implementação, validação local e observação no Enhanced. Esta decisão define o produto; não afirma disponibilidade de natives, compatibilidade de um renderizador ou resultado ingame.
