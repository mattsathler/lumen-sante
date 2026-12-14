# Veículo e celular do jogador: plano de integração

**Status:** integração de veículo entregue e aceita na milestone [player-vehicle](../milestones/concluidas/player-vehicle.md); celular permanece planejado em [player-cellphone](../milestones/em-andamento/player-cellphone.md). **Decisão de produto:** [veículo e celular do jogador](../decisoes/veiculo-e-celular-do-jogador.md).

O veículo foi implementado em `Persistence/DoctorVehicleStore`, `Runtime/DoctorVehicleCoordinator` e `Runtime/NativeDoctorVehicleRuntime`; os contratos são internos e a prova sem GTA está em `tests/LumenSante.StartupChecks/DoctorVehicleChecks.cs`. A arquitetura do celular abaixo descreve o alvo completo; a primeira tela navegável sem moldura já começou separadamente.

## Limites dos módulos

| Módulo proposto | Responsabilidade | Não deve assumir |
|---|---|---|
| Coordenação do veículo | Concessão, ativação, reconciliação, checkpoints e recuperação | UI de compras ou identidade do médico |
| Persistência de veículos | IDs/donos, coleção, localização, estado e commit durável | Handles vivos ou chamadas GTA |
| Runtime de veículos | Modelo, vaga, entidade, ocupação e blip próprio | Política financeira ou leitura direta de JSON |
| Shell do telefone | Renderização, mouse/foco, registro, home/back/close e sessão | Regras de cada aplicativo |
| Módulo de app | View/comportamento e consumo de serviços autorizados pelo contexto | Supressão vanilla, foco global ou arquivos de outros módulos |
| Serviço da carteira | Fonte de verdade do saldo/extrato e commits financeiros | Layout do celular ou dinheiro dos protagonistas |
| App Banco | Consulta de titular/saldo/extrato e estados de UI | Criar outra conta ou gravar saldo por conta própria |

Os nomes de tipos/arquivos da implementação serão escolhidos ao codificar. Esta página não declara uma API pública já existente nem exige outro projeto/processo.

```mermaid
flowchart LR
    Profiles[Identidade ativa do médico] --> Vehicle[Coordenação do veículo]
    Vehicle --> VehicleStore[Persistência de veículos]
    Vehicle --> GTA[Runtime GTA e blips próprios]
    Profiles --> Shell[Shell do telefone]
    Shell --> Registry[Registro e ciclo dos apps]
    Registry --> Bank[App Banco]
    Bank --> Wallet[Serviço da carteira e extrato]
    Wallet --> WalletStore[Commit durável de saldo e lançamentos]
    Wallet --> HUD[HUD financeira existente]
```

## Integração com personagens e mapa

Uma prévia mugshot não ativa propriedade. Concessão/materialização do carro exige ID válido, personagem efetivamente ativo e chegada ao mundo concluída. Troca/exclusão deve sinalizar os módulos antes de descartar seu contexto. Cancelar uma seleção não cria veículo nem muda a conta do usuário.

Cada médico possui uma coleção de registros de veículo e um `ActiveVehicleId` persistido que seleciona um único veículo não aposentado. O Blista inicial migra para essa coleção e fica ativo por padrão. O F6, o blip e os nomes apresentados usam somente esse ativo. A transferência do esquema plano v1 para a coleção v2 preserva IDs, tokens, estado, customizações e posição.

O veículo possui ID estável independente de placa e handle. Registro do Blista inicial e marca de concessão são duráveis/idempotentes; modelo indisponível não volta o perfil ao estado “nunca recebeu carro”. O adaptador GTA reconcilia o registro com a entidade viva, verificando propriedade, antes de criar/substituir qualquer entidade. O nome mostrado vem do label localizado do modelo ativo, com fallback legível ao nome técnico.

O blip pertence ao veículo do médico ativo, com uma representação de entidade quando disponível e de posição quando necessário. Registrar sua propriedade antes da varredura que oculta blips externos; desregistrar/remover apenas os recursos desse módulo. A atual instância de `StoryBlipVisibility` pertence ao plugin: expor sua capacidade por serviço/integração, sem criar um segundo registro desconectado.

Cadastro e recuperação devem aceitar repetição da mesma intenção sem conceder outro veículo. Interromper uma recuperação não apaga o último registro válido. Validação de área, ocupação e carregamento precede materialização; save falho não pode confirmar em memória uma mudança de dono/local que não foi persistida.

## Contrato de aplicativos

O registro deve receber um descritor com ID, nome, ícone, ordem e fábrica de app. A interface do módulo deve cobrir abertura com contexto, atualização/view, entrada, voltar e fechamento/dispose. O shell seleciona o módulo pelo registro, não por um `switch` que conhece cada app.

O contexto oferece uma identificação imutável da sessão/médico e serviços pequenos, como consulta financeira. Apps não recebem a classe `Plugin`, stores de arquivos ou um acesso irrestrito a operações nativas apenas para ler saldo. Implementar primeiro o contrato necessário ao Banco, permitindo serviços adicionais sem acoplar o shell a eles.

Respostas assíncronas e eventos carregam a geração da sessão. Ao trocar médico, fechar ou descarregar, cancelar trabalho/subscrições e rejeitar resultados do contexto anterior. Caso o renderizador tenha outra thread, a ponte ao jogo deve enfileirar comandos e executar natives na thread do host; DTOs de leitura não contêm entidades/handles mutáveis.

O renderizador deve sustentar hit testing, captura de mouse e mundo em execução. A prova técnica inclui clique, rolagem, escala, fechamento e recursos vanilla concorrentes. Não escolher tecnologia web com base em APIs disponíveis apenas em outro host; registrar dependências reais e instruções de instalação antes de consolidar a UI.

## Carteira e extrato

O armazenamento atual `doctor-wallets.json` tem versão 1 e um mapa de saldos. Planejar uma evolução versionada que possa confirmar saldo e lançamento no mesmo commit, reutilizando as garantias de flush/backup/substituição durável. Não dividir saldo e histórico em duas gravações independentes sem um protocolo real de recuperação.

Uma carteira migrada recebe saldo de abertura equivalente ao valor existente, identificado como migração, sem creditar esse montante novamente. A concessão inicial de $1.000 para carteira nova ocorre uma vez; abrir o Banco só consulta. O saldo/extrato devem sair de um snapshot coerente de memória, atualizado após commit, em vez de reler disco a cada frame.

Transações possuem ID, dono, ordem/data, origem/descrição e valor/direção. Comando com ID idempotente repetido deve devolver seu resultado anterior ou rejeitar divergência de conteúdo, sem executar novo débito/crédito. Não deduplicar operações apenas porque têm mesmo valor: duas operações legítimas iguais precisam de IDs distintos.

Os caminhos existentes de `Ensure`, crédito, débito e exclusão devem participar da evolução. Adaptar consumidores ou oferecer uma fachada compatível, sem manter um segundo livro-caixa no app. O Banco recebe apenas os serviços de consulta necessários; operações de teste são ferramentas de diagnóstico do Codex, não botões financeiros fictícios no produto.

## Verificação e documentação de falhas

Testes sem GTA cobrem coordenação de entidades, concessão/repetição, isolamento, persistência/migração, lifecycle de apps, contexto antigo e foco com backend controlado. Não comprovam streaming, aparência, mouse real ou substituição vanilla no Enhanced.

Cada milestone deve registrar seus próprios erros, estados e IDs nos diagnósticos, sem incluir dados financeiros de outro médico na UI. Conteúdo corrompido ou versão futura deve resultar em indisponibilidade explícita e preservação do arquivo, não em recriação silenciosa de bens ou saldo. O usuário recebe os roteiros ingame prontos, sem precisar editar JSON nem implementar ferramentas de teste.
