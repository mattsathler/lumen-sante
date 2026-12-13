# Veículo inicial, celular próprio e aplicativo bancário

**Data:** 13/12/2026. **Status:** direção confirmada pelo usuário; documentação das próximas milestones, sem autorização de início de implementação nesta solicitação.

## Ordem e decisões confirmadas

1. [Milestone 3 — player-vehicle](../milestones/planejadas/player-vehicle.md): carro inicial Blista, livre para uso, persistente e marcado no mapa. Preparar propriedade de vários veículos para compras futuras, sem implementar compras agora.
2. [Milestone 4 — player-cellphone](../milestones/planejadas/player-cellphone.md): substituir o celular vanilla durante a sessão do médico por uma interface própria moderna, 2D, controlada pelo mouse e sem pausar o mundo. Apps modulares; primeiro app: Banco.

Os bens e os dados permanecem vinculados ao ID estável de cada médico, conforme [residência e carro por médico](residencia-e-carro-por-medico.md). Não se cria um cadastro paralelo de jogadores nem se alteram veículos, contas ou progresso dos protagonistas.

## Blista e recuperação

O primeiro Blista é concedido gratuitamente, uma única vez por médico, incluindo perfis já existentes quando a funcionalidade for instalada. O saldo não é debitado. O primeiro aparecimento ocorre em uma vaga segura perto do médico. Nas sessões seguintes, o carro permanece no local salvo, sem ser trazido automaticamente para perto do jogador.

Destruição ou perda permitem **recuperação gratuita em um ponto seguro fixo**, acionada por uma ação própria no F6. A proposta de vaga inicial próxima, localização posterior persistida e recuperação pelo F6 foi aceita explicitamente pelo usuário. Não depende de residência, garagem, app de celular, oficina ou seguro.

O ponto fixo concreto será escolhido e registrado durante a implementação, após inspeção de espaço, acesso e colisão no Enhanced. Área ocupada ou indisponível deve adiar a recuperação com uma mensagem; não liberar espaço apagando veículos de terceiros. Recuperação preserva a propriedade e não concede um segundo carro.

“Permanente” significa identidade, propriedade e localização duráveis, com presença gerenciada e marcador do veículo do médico ativo. Não significa invulnerabilidade ou desenho do modelo fora do alcance de streaming do GTA. Quando a entidade não estiver materializada, o marcador deve continuar representando sua posição/estado salvo. O jogador pode dirigir, estacionar, abandonar, danificar e destruir o carro; a recuperação impede perda definitiva do veículo inicial.

## Celular, mouse e tempo real

O formato aprovado é uma **interface 2D sobre o jogo**, não um aparelho 3D obrigatório na mão. O mundo continua rodando enquanto o mouse opera o celular. Abrir o telefone não usa o pause vanilla nem congela o mundo.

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
